using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Bulba;

sealed class SourceReader
{
    internal sealed record Entry(string Name,bool Folder,long Size);
    internal sealed record Listing(Entry[] Entries,string? Text);
    internal const int FileLimit=256*1024;
    const int PathLimit=1024;
    const string Unsupported="Здесь можно открыть только текстовые файлы UTF-8 до 256 КБ.";
    static readonly UTF8Encoding Utf8=new(false,true);
    static readonly HttpClient Http=new(new HttpClientHandler{
        AllowAutoRedirect=false,UseCookies=false,AutomaticDecompression=DecompressionMethods.GZip
    }){Timeout=TimeSpan.FromSeconds(15),MaxResponseContentBufferSize=3*1024*1024};

    static bool SafeName(string? name)=>name is {Length:>0 and <=255} and not ("." or "..") &&
        !Regex.IsMatch(name,@"[/\\:\p{Cc}\p{Cf}\p{Zl}\p{Zp}]|%[a-fA-F0-9]{2}");

    // Always reconstruct an API path. Never follow URLs supplied by a repository or a listing.
    static string Address(string repo,string path)
    {
        if(repo is null or "." or ".." || !Regex.IsMatch(repo,@"\A[A-Za-z0-9._-]{1,100}\z") ||
           path is null || path.Length>PathLimit)throw new IOException("Недопустимый адрес проекта.");
        string root=$"https://api.github.com/repos/BYlbyshik/{repo}/contents";
        if(path.Length==0)return root;
        var parts=path.Split('/');
        if(!parts.All(SafeName))throw new IOException("Недопустимый путь к файлу.");
        return root+"/"+string.Join("/",parts.Select(Uri.EscapeDataString));
    }

    internal async Task<Listing> Read(AppInfo app,string path,CancellationToken cancel)
    {
        using var request=new HttpRequestMessage(HttpMethod.Get,Address(app.Repo,path));
        request.Headers.UserAgent.ParseAdd("Bulba-Launcher/1.2.0");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        try{
            // Buffered completion applies the response size limit and timeout to the whole body.
            using var reply=await Http.SendAsync(request,HttpCompletionOption.ResponseContentRead,cancel).ConfigureAwait(false);
            return await Decode(reply,path,cancel).ConfigureAwait(false);
        }catch(OperationCanceledException) when(!cancel.IsCancellationRequested){
            throw new IOException("GitHub не ответил вовремя. Повторите попытку.");
        }catch(HttpRequestException e){
            throw new IOException("Не удалось загрузить исходники с GitHub. Проверьте соединение или откройте проект в браузере.",e);
        }
    }

    static string? Field(JsonElement item,string key)=>item.ValueKind==JsonValueKind.Object &&
        item.TryGetProperty(key,out var value) && value.ValueKind==JsonValueKind.String ? value.GetString() : null;
    static long Size(JsonElement item)=>item.TryGetProperty("size",out var size) &&
        size.ValueKind==JsonValueKind.Number && size.TryGetInt64(out long n)?n:-1;

    static async Task<Listing> Decode(HttpResponseMessage reply,string path,CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        if(reply.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
            throw new IOException("GitHub ограничил число запросов. Попробуйте позже.");
        if(reply.StatusCode==HttpStatusCode.NotFound)throw new IOException("Файл или папка больше недоступны на GitHub.");
        if(reply.StatusCode!=HttpStatusCode.OK)throw new IOException("GitHub не вернул исходники. Откройте проект в браузере.");
        try{
            var data=await reply.Content.ReadAsByteArrayAsync(cancel).ConfigureAwait(false);
            using var doc=JsonDocument.Parse(data,new JsonDocumentOptions{MaxDepth=12});
            var root=doc.RootElement;
            if(root.ValueKind==JsonValueKind.Array){
                if(root.GetArrayLength()>1000)throw new IOException("Слишком много файлов. Откройте папку на GitHub.");
                var entries=new List<Entry>();
                var seen=new HashSet<string>(StringComparer.Ordinal);
                string prefix=path.Length==0?"":path+"/";
                foreach(var item in root.EnumerateArray()){
                    string? type=Field(item,"type"),name=Field(item,"name");
                    if(type is not ("dir" or "file") || name==null || !SafeName(name) ||
                       prefix.Length+name.Length>PathLimit || Field(item,"path")!=prefix+name ||
                       item.TryGetProperty("submodule_git_url",out _) || Size(item)<0 || !seen.Add(name))continue;
                    entries.Add(new(name,type=="dir",Size(item)));
                }
                return new(entries.OrderByDescending(e=>e.Folder).ThenBy(e=>e.Name,StringComparer.OrdinalIgnoreCase).ToArray(),null);
            }
            if(path.Length==0 || Field(root,"type")!="file" || Field(root,"path")!=path ||
               root.TryGetProperty("submodule_git_url",out _) || Size(root) is <0 or >FileLimit ||
               Field(root,"encoding")!="base64" || Field(root,"content") is not string encoded)
                throw new IOException(Unsupported);
            byte[] bytes=Convert.FromBase64String(encoded);
            if(bytes.Length!=Size(root))throw new IOException("GitHub вернул неполный файл.");
            string text=Utf8.GetString(bytes).TrimStart('\uFEFF');
            if(text.Any(c=>char.IsControl(c) && c is not ('\t' or '\r' or '\n') ||
                c is '\u061C' or '\u200E' or '\u200F' or >= '\u202A' and <= '\u202E' or >= '\u2066' and <= '\u2069'))
                throw new IOException(Unsupported);
            return new([],text);
        }catch(DecoderFallbackException){throw new IOException(Unsupported);}
        catch(Exception e) when(e is JsonException or FormatException or InvalidOperationException){
            throw new IOException("Не удалось прочитать ответ GitHub.",e);
        }
    }

    internal static async Task Checks(Action<string> pass)
    {
        static async Task<Listing> Sample(object result,string path="",HttpStatusCode status=HttpStatusCode.OK){
            using var reply=new HttpResponseMessage(status){Content=new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(result))};
            return await Decode(reply,path,default);
        }
        static async Task Reject(Task<Listing> task){
            try{await task;throw new Exception("Unsafe source accepted");}catch(IOException){}
        }
        const string root="https://api.github.com/repos/BYlbyshik/Test/contents";
        if(Address("Test","")!=root || Address("Test","src/C# ?.cs")!=root+"/src/C%23%20%3F.cs")throw new Exception("Source URL");
        foreach(var path in new[]{"../foo","a\\b","a//b","/src","src/.","src/%2e%2e","\u202Ebad",new string('a',256),new string('a',1025)}){
            try{Address("Test",path);throw new Exception("Unsafe path accepted");}catch(IOException){}
        }
        try{Address("../other","");throw new Exception("Unsafe repo accepted");}catch(IOException){}
        var folder=await Sample(new[]{
            new{type="file",name="A",path="src/A",size=5},new{type="dir",name="Б",path="src/Б",size=0},
            new{type="file",name="B",path="other/B",size=1},new{type="symlink",name="C",path="src/C",size=1}
        },"src");
        if(folder.Text!=null || !folder.Entries.SequenceEqual(new[]{new Entry("Б",true,0),new Entry("A",false,5)}))
            throw new Exception("Source directory");
        pass("Source URL escaping, path restrictions, folder order and entry filtering");
        static object File(byte[] bytes)=>new{type="file",path="a",encoding="base64",size=bytes.Length,content=Convert.ToBase64String(bytes)};
        if((await Sample(File(Utf8.GetBytes("\uFEFFПривет\n")),"a")).Text!="Привет\n")throw new Exception("UTF-8");
        foreach(byte[] bytes in new byte[][]{[0], [255], Utf8.GetBytes("\u202E"), new byte[FileLimit+1]})
            await Reject(Sample(File(bytes),"a"));
        await Reject(Sample(File([65]),"b"));
        await Reject(Sample(File([65]),"a",HttpStatusCode.TooManyRequests));
        await Reject(Sample(File([65]),"a",HttpStatusCode.Found));
        pass("Source text, size, binary, invalid UTF-8, bidirectional formatting, rate limits and redirects");
    }
}
