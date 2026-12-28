using System.Buffers.Binary;
using System.Collections.Frozen;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;

namespace Bulba;

// A public project can describe its own artwork and a release filename.
// It cannot choose a download host, executable arguments or an install path.
sealed class GitHubCatalog
{
    const string Owner="BYlbyshik";
    const int IconLimit=1024*1024;
    internal sealed record Project(long Id,string Repo,string Name,string Description,string? Windows,
        string? Android,string Revision,string? Art,long Checked)
    {
        internal AppInfo App=>new("repo:"+Id,Repo,Name,Description,Windows,Android);
    }
    internal sealed record Metadata(string? Language,DateTimeOffset? Pushed,int Stars);
    sealed record Snapshot(long Checked,Project[] Projects,Dictionary<string,Metadata>? Details=null);
    volatile FrozenDictionary<string,Metadata> details=FrozenDictionary<string,Metadata>.Empty;
    internal Metadata? Info(string repo)=>details.GetValueOrDefault(repo);
    readonly string folder;
    string Index=>Path.Combine(folder,"projects.json");
    readonly Func<string,int,CancellationToken,Task<byte[]?>> request;
    static readonly HttpClient http=new(new HttpClientHandler{
        AllowAutoRedirect=false,UseCookies=false,AutomaticDecompression=DecompressionMethods.GZip});
    internal GitHubCatalog(string directory,Func<string,int,CancellationToken,Task<byte[]?>>? get=null)
    {
        folder=directory;
        request=get??Fetch;
    }

    static async Task<byte[]?> Fetch(string url,int limit,CancellationToken cancel)
    {
        using var cts=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        cts.CancelAfter(TimeSpan.FromSeconds(9));
        using var req=new HttpRequestMessage(HttpMethod.Get,url);
        req.Headers.UserAgent.ParseAdd("Bulba-Launcher/1.2.0");
        using var res=await http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,cts.Token).ConfigureAwait(false);
        if(res.StatusCode==HttpStatusCode.NotFound)return null;
        res.EnsureSuccessStatusCode();
        if(res.Content.Headers.ContentLength>limit)throw new InvalidDataException();
        using var data=new MemoryStream();
        await using var stream=await res.Content.ReadAsStreamAsync(cts.Token);
        byte[] buffer=new byte[16384];
        while(true){
            int n=await stream.ReadAsync(buffer,cts.Token);
            if(n==0)break;
            if(data.Length+n>limit)throw new InvalidDataException();
            data.Write(buffer,0,n);
        }
        return data.ToArray();
    }

    static string? Field(JsonElement obj,string name) =>
        obj.ValueKind==JsonValueKind.Object && obj.TryGetProperty(name,out var prop) && prop.ValueKind==JsonValueKind.String ? prop.GetString() : null;
    static bool IsRepo(string? value)=>value is not (null or "." or "..") && Regex.IsMatch(value,@"\A[A-Za-z0-9._-]{1,100}\z");
    internal static bool IsIcon(string? value)=>value is {Length:>0 and <=180}
        && value.EndsWith(".png",StringComparison.OrdinalIgnoreCase)
        && value.Split('/').All(p=>IsRepo(p));
    static string Clean(string? value,int limit,string fallback)
    {
        string text=Regex.Replace(value??"", @"[\p{Cc}\p{Cf}\s]+"," ").Trim();
        if(text.Length==0)return fallback;
        return text.Length<=limit?text:text[..(char.IsHighSurrogate(text[limit-1])?limit-1:limit)];
    }
    static string? Asset(string? value,string suffix) =>
        value is {Length:>4 and <=120} && value.EndsWith(suffix,StringComparison.OrdinalIgnoreCase)
        && Regex.IsMatch(value,@"\A[A-Za-z0-9][A-Za-z0-9._+-]*\*?[A-Za-z0-9._+-]*\z") ? value : null;

    internal static Project? ParseRepo(JsonElement item)
    {
        if(item.ValueKind!=JsonValueKind.Object || !item.TryGetProperty("id",out var id) || !id.TryGetInt64(out long n) || n<=0 ||
            !item.TryGetProperty("owner",out var owner) || !Owner.Equals(Field(owner,"login"),StringComparison.OrdinalIgnoreCase) ||
            !item.TryGetProperty("private",out var hidden) || hidden.ValueKind!=JsonValueKind.False ||
            !item.TryGetProperty("fork",out var fork) || fork.ValueKind!=JsonValueKind.False ||
            (item.TryGetProperty("disabled",out var disabled) && disabled.ValueKind==JsonValueKind.True) ||
            Field(item,"visibility") is not (null or "public"))return null;
        var repo=Field(item,"name");
        if(!IsRepo(repo))return null;
        return new(n,repo!,repo!,Clean(Field(item,"description"),320,"Публичный проект BYlbyshik"),null,null,
            (Field(item,"pushed_at")??"")+"/"+Field(item,"updated_at"),null,0);
    }

    internal static Project Apply(Project project,JsonElement manifest,out string? icon)
    {
        string? Package(string key,string extension) => manifest.ValueKind==JsonValueKind.Object && manifest.TryGetProperty(key,out var target)
            ? Asset(Field(target,"asset"),extension) : null;
        string? path=Field(manifest,"icon");
        icon=IsIcon(path)?path:null;
        return project with {Name=Clean(Field(manifest,"name"),55,project.Name),
            Description=Clean(Field(manifest,"description"),320,project.Description),
            Windows=Package("windows",".exe"),Android=Package("android",".apk")};
    }

    static byte[]? SmallFile(string path,int limit)
    {
        var file=new FileInfo(path);
        if(!file.Exists || file.Length>limit)return null;
        return File.ReadAllBytes(path);
    }
    static void Save(string path,byte[] data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary=path+"."+Guid.NewGuid().ToString("N");
        try{File.WriteAllBytes(temporary,data);File.Move(temporary,path,true);}
        finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
    static bool Recoverable(Exception e)=> e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException
        or HttpRequestException or OperationCanceledException or ArgumentException or FormatException or NotSupportedException;
    Snapshot Read()
    {
        try{
            if(SmallFile(Index,2*1024*1024) is {} bytes && JsonSerializer.Deserialize<Snapshot>(bytes) is {Projects:{} items} snap){
                var seen=new HashSet<long>();
                var names=AppInfo.Read().Select(a=>a.Repo).ToHashSet(StringComparer.OrdinalIgnoreCase);
                return snap with {Projects=items.Where(p=>p!=null && p.Id>0 && IsRepo(p.Repo) && seen.Add(p.Id) && names.Add(p.Repo)
                    && p.Name is {Length:>0 and <=100} && p.Description is {Length:<=320} && p.Windows==Asset(p.Windows,".exe") &&
                    p.Android==Asset(p.Android,".apk") && (p.Art==null || IsIcon(p.Art))).ToArray()};
            }
        }catch(Exception e) when(Recoverable(e)){}
        return new(0,[]);
    }
    // Built-in apps also have repository details, but never need a manifest request.
    Project[] Publish(Snapshot snapshot)
    {
        var all=new Dictionary<string,Metadata>(StringComparer.OrdinalIgnoreCase);
        if(snapshot.Details!=null){
            foreach(var (repo,info) in snapshot.Details){
                if(!IsRepo(repo) || info==null)continue;
                var language=Clean(info.Language,48,"");
                all.TryAdd(repo,new(language.Length==0?null:language,info.Pushed,Math.Max(0,info.Stars)));
            }
        }
        details=all.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
        return snapshot.Projects;
    }
    internal Project[] Cached()=>Publish(Read());
    internal static BitmapSource? Decode(byte[]? png)
    {
        if(png==null || png.Length<33 || png.Length>IconLimit ||
           !png.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}) ||
           !png.AsSpan(12,4).SequenceEqual("IHDR"u8) ||
           BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(16)) is 0 or >2048 ||
           BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(20)) is 0 or >2048)return null;
        try{
            using var stream=new MemoryStream(png,false);
            var image=new BitmapImage();
            image.BeginInit();image.StreamSource=stream;image.CacheOption=BitmapCacheOption.OnLoad;
            image.DecodePixelWidth=Math.Min(180,(int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(16)));
            image.EndInit();image.Freeze();
            return image;
        }catch(Exception e) when(Recoverable(e) || e is InvalidOperationException or System.Runtime.InteropServices.COMException){return null;}
    }
    string IconFile(Project p)=>Path.Combine(folder,p.Id+".png");
    internal BitmapSource? Icon(Project p)
    {
        try{return p.Art==null?null:Decode(SmallFile(IconFile(p),IconLimit));}
        catch(Exception e) when(Recoverable(e)){return null;}
    }

    async Task<Project> Enrich(Project project,Project? last,long now,bool force,CancellationToken token)
    {
        if(last?.Repo!=project.Repo)last=null;
        if(!force && last!=null && last.Revision==project.Revision && now-last.Checked is >=0 and <86400 &&
            (last.Art==null || File.Exists(IconFile(last))))return last;
        string raw=$"https://raw.githubusercontent.com/{Owner}/{project.Repo}/HEAD/";
        try{
            string? custom=null;
            byte[]? metadata=await request(raw+"bulba.json",32*1024,token);
            if(metadata!=null){
                try{
                    using var json=JsonDocument.Parse(metadata,new JsonDocumentOptions{MaxDepth=12});
                    project=Apply(project,json.RootElement,out custom);
                }catch(JsonException){} // The public project is still browseable.
            }
            foreach(string? name in new[]{custom,"icon.png","assets/icon.png","logo.png","assets/logo.png"}.Distinct()){
                if(name==null)continue;
                var icon=await request(raw+name,IconLimit,token);
                if(Decode(icon)==null)continue;
                Save(IconFile(project),icon!);
                return project with {Art=name,Checked=now};
            }
            return project with {Checked=now};
        }catch(Exception ex) when(Recoverable(ex) && !token.IsCancellationRequested){
            return last??project;
        }
    }

    internal async Task<Project[]> Discover(bool force,CancellationToken cancel)
    {
        long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var cache=Read();
        if(!force && now-cache.Checked is >=0 and <3600)return Publish(cache);
        var known=AppInfo.Read().Select(a=>a.Repo).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var projects=new Dictionary<long,Project>();
        var info=new Dictionary<string,Metadata>(StringComparer.OrdinalIgnoreCase);
        for(int page=1; ;page++){
            var bytes=await request($"https://api.github.com/users/{Owner}/repos?type=owner&per_page=100&page={page}",4*1024*1024,cancel);
            if(bytes==null)throw new InvalidDataException();
            using var json=JsonDocument.Parse(bytes);
            if(json.RootElement.ValueKind!=JsonValueKind.Array)throw new InvalidDataException();
            foreach(var item in json.RootElement.EnumerateArray()){
                if(ParseRepo(item) is not {} p || info.ContainsKey(p.Repo))continue;
                if(!known.Contains(p.Repo) && !projects.TryAdd(p.Id,p))continue;
                var pushed=item.TryGetProperty("pushed_at",out var date) && date.ValueKind==JsonValueKind.String &&
                    date.TryGetDateTimeOffset(out var value)?value:(DateTimeOffset?)null;
                var stars=item.TryGetProperty("stargazers_count",out var count) && count.ValueKind==JsonValueKind.Number &&
                    count.TryGetInt32(out int n)?n:0;
                info.Add(p.Repo,new(Field(item,"language"),pushed,stars));
            }
            if(json.RootElement.GetArrayLength()<100)break;
            if(page>=25)throw new InvalidDataException();
        }
        var result=projects.Values.OrderBy(x=>x.Repo,StringComparer.OrdinalIgnoreCase).ToArray();
        var previous=cache.Projects.ToDictionary(p=>p.Id);
        await Parallel.ForEachAsync(Enumerable.Range(0,result.Length),new ParallelOptions{MaxDegreeOfParallelism=3,CancellationToken=cancel},async (index,token)=>{
            var project=result[index];
            result[index]=await Enrich(project,previous.GetValueOrDefault(project.Id),now,force,token);
        });
        cancel.ThrowIfCancellationRequested();
        var snapshot=new Snapshot(now,result,info);
        Save(Index,JsonSerializer.SerializeToUtf8Bytes(snapshot));
        return Publish(snapshot);
    }
}
