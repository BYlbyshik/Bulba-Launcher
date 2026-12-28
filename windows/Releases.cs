using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using NuGet.Versioning;

namespace Bulba;

sealed record AppInfo(string Id,string Repo,string Name,string Description,string? Windows,string? Android)
{
    internal string Source => $"https://github.com/BYlbyshik/{Repo}";
    internal string Releases => Source+"/releases";
    internal bool Preview => Id=="im";
    internal bool Discovered => Id.StartsWith("repo:",StringComparison.Ordinal);
    internal bool AndroidOnly => Windows==null;
    internal static AppInfo[] Read()
    {
        using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Catalog")!;
        using var doc=JsonDocument.Parse(stream);
        return doc.RootElement.GetProperty("apps").Deserialize<AppInfo[]>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
}

sealed record Package(string Name,string Tag,SemanticVersion Version,long Bytes,string Hash,Uri Link,string Notes,bool Preview)
{
    internal Package? AuraInstaller { get; init; }
    internal DateTimeOffset? Published { get; init; }
    public override string ToString() => Version.ToNormalizedString()+(Preview && !Version.IsPrerelease ? " · Preview" : "");
}

static class Releases
{
    static readonly HttpClient http = NewClient();
    static HttpClient NewClient()
    {
        var client=new HttpClient(new HttpClientHandler {AllowAutoRedirect=false,UseCookies=false,AutomaticDecompression=DecompressionMethods.GZip})
            { Timeout=TimeSpan.FromSeconds(30), MaxResponseContentBufferSize=5*1024*1024 };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Bulba-Launcher/1.2.0");
        return client;
    }
    static bool Match(string file,string pattern)
    {
        if(!pattern.Contains("{build}",StringComparison.Ordinal))return file==pattern;
        string safe=Regex.Escape(pattern).Replace(Regex.Escape("{build}"),@"[0-9]{8}\.[0-9]{1,6}");
        return Regex.IsMatch(file,@"\A"+safe+@"\z",RegexOptions.CultureInvariant);
    }
    internal static Package[] Parse(AppInfo app,string data,bool allowTests)
    {
        if(app.Windows==null)return [];
        using var doc=JsonDocument.Parse(data);
        var packages=new List<Package>();
        foreach(var release in doc.RootElement.EnumerateArray())
        {
            if(release.GetProperty("draft").GetBoolean()) continue;
            bool preview=release.GetProperty("prerelease").GetBoolean();
            string tag=release.GetProperty("tag_name").GetString()!;
            if(!Regex.IsMatch(tag,@"^v?[0-9][0-9a-zA-Z.+_-]{0,90}$") ||
               !SemanticVersion.TryParse(tag.TrimStart('v'),out var version)) continue;
            if(app.Discovered && (tag!="v"+version.ToNormalizedString() || version.IsPrerelease || preview))continue;
            if(app.Id=="orbit" && version < new SemanticVersion(3,0,14)) continue;
            preview|=version.IsPrerelease;
            if(preview && !app.Preview && !allowTests) continue;
            Package? portable=null, installer=null;
            foreach(var asset in release.GetProperty("assets").EnumerateArray())
            {
                string name=asset.GetProperty("name").GetString()!;
                bool full=app.Id=="aura" && name=="AURA-"+version.ToNormalizedString()+"-Windows-x64-Setup.exe";
                if((!full && !Match(name,app.Windows.Replace("*",version.ToNormalizedString()))) || !Regex.IsMatch(name,@"^[A-Za-z0-9_.+-]{1,140}$")) continue;
                if(app.Discovered && Regex.IsMatch(name,@"\A(?:CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])\.",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))continue;
                long bytes=asset.GetProperty("size").GetInt64();
                if(bytes is <= 0 or > 1073741824 || !asset.TryGetProperty("digest",out var digest) ||
                    digest.GetString() is not string hash || !Regex.IsMatch(hash,"^sha256:[0-9a-fA-F]{64}$")) continue;
                string url=asset.GetProperty("browser_download_url").GetString()!;
                if(url!=app.Releases+"/download/"+tag+"/"+name) continue;
                var notes=release.TryGetProperty("body",out var raw)? raw.GetString()??"" : "";
                var package=new Package(name,tag,version,bytes,hash[7..],new Uri(url),notes[..Math.Min(notes.Length,5000)],preview){
                    Published=release.TryGetProperty("published_at",out var date) && date.ValueKind==JsonValueKind.String &&
                              date.TryGetDateTimeOffset(out var stamp) ? stamp : null
                };
                if(full)installer=package;else portable=package;
            }
            if(portable!=null)packages.Add(portable with {AuraInstaller=installer});
        }
        return packages.OrderByDescending(x=>x.Version).ToArray();
    }

    internal static async Task<Package[]> List(AppInfo app,bool allowTests,CancellationToken cancel)
    {
        if(app.AndroidOnly)return [];
        string api="https://api.github.com/repos/BYlbyshik/"+app.Repo+"/releases?per_page=24";
        using var reply=await http.GetAsync(api,cancel);
        if(reply.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
            throw new IOException("Ограничение GitHub. Повторите проверку позже.");
        if(reply.StatusCode==HttpStatusCode.NotFound && app.Id=="bulba") return [];
        reply.EnsureSuccessStatusCode();
        return Parse(app,await reply.Content.ReadAsStringAsync(cancel),allowTests);
    }

    internal static async Task Transfer(Stream data,Stream output,Package file,Action<long> progress,CancellationToken cancel)
    {
        using var hashing=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer=new byte[131072];
        long read=0,stamp=Environment.TickCount64;
        while(true)
        {
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromSeconds(40));
            int n=await data.ReadAsync(buffer,timeout.Token).ConfigureAwait(false);
            if(n==0) break;
            read+=n;
            if(read>file.Bytes) throw new InvalidDataException("Сервер прислал больше данных, чем заявлено.");
            hashing.AppendData(buffer,0,n);
            await output.WriteAsync(buffer.AsMemory(0,n),cancel).ConfigureAwait(false);
            if(Environment.TickCount64-stamp>=140) { progress(read); stamp=Environment.TickCount64; }
        }
        if(read!=file.Bytes || !Convert.ToHexString(hashing.GetHashAndReset()).Equals(file.Hash,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Не совпали размер или SHA-256. Установка отменена.");
        progress(read);
    }

    internal static async Task Download(Package file,string path,Action<long> progress,CancellationToken cancel)
    {
        Uri address=file.Link;
        for(int i=0;i<4;i++)
        {
            if(address.Scheme!="https" || !address.IsDefaultPort || address.UserInfo.Length!=0 ||
               address.Host is not ("github.com" or "release-assets.githubusercontent.com" or "objects.githubusercontent.com" or "github-releases.githubusercontent.com"))
                throw new InvalidDataException("GitHub перенаправил запрос за пределы хранилища релизов.");
            using var response=await http.GetAsync(address,HttpCompletionOption.ResponseHeadersRead,cancel).ConfigureAwait(false);
            if((int)response.StatusCode is >=300 and <400 && response.Headers.Location is {} location)
            { address=new Uri(address,location); continue; }
            response.EnsureSuccessStatusCode();
            await using var target=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,true);
            await using var input=await response.Content.ReadAsStreamAsync(cancel).ConfigureAwait(false);
            await Transfer(input,target,file,progress,cancel).ConfigureAwait(false);
            return;
        }
        throw new IOException("Слишком много перенаправлений при загрузке.");
    }
}
