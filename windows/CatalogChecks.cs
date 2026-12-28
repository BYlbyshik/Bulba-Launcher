using System.IO;
using System.Text;
using System.Text.Json;

namespace Bulba;

static class CatalogChecks
{
    internal static async Task Run(Action<string> pass)
    {
        string directory=Path.Combine(Path.GetTempPath(),"bulba-catalog-"+Guid.NewGuid().ToString("N"));
        bool offline=false,remove=false;
        int requests=0;
        var source=typeof(Art).Assembly.GetManifestResourceStream("Bulba.Icon.orbit")!;
        using var ico=new BinaryReader(source);
        ico.BaseStream.Position=14;
        int count=ico.ReadInt32(),start=ico.ReadInt32();
        ico.BaseStream.Position=start;
        byte[] art=ico.ReadBytes(count);
        Task<byte[]?> Fake(string url,int limit,CancellationToken cancel)
        {
            Interlocked.Increment(ref requests);
            if(offline)throw new IOException();
            byte[]? body=null;
            if(url.StartsWith("https://api.github.com/users/BYlbyshik/repos?",StringComparison.Ordinal)){
                object Project(int id,string name,string who="BYlbyshik",bool hidden=false,bool fork=false)=>
                    new{id,name,owner=new{login=who},@private=hidden,fork,
                        pushed_at=id==17?"unknown":"2026-03-19T13:42:00Z",language=id==17?null:"C#",stargazers_count=id};
                body=JsonSerializer.SerializeToUtf8Bytes(remove ? Array.Empty<object>() : new[]{
                    Project(10,"Sample"),Project(11,"Box-Inventory"),Project(12,"Fake","Other"),
                    Project(13,"Internal",hidden:true),Project(14,"Copy",fork:true),Project(15,"../bad"),
                    Project(16,"sample"),Project(17,"WithLogo")
                });
            }else if(url=="https://raw.githubusercontent.com/BYlbyshik/Sample/HEAD/bulba.json")
                body=Encoding.UTF8.GetBytes("""{"name":"Sample project","windows":{"asset":"Sample-*.exe"},"icon":"images/p.png"}""");
            else if(url.EndsWith("/Sample/HEAD/images/p.png") || url.EndsWith("/WithLogo/HEAD/assets/logo.png"))body=art;
            else if(!url.StartsWith("https://raw.githubusercontent.com/BYlbyshik/"))throw new Exception("Unexpected host");
            return Task.FromResult(body);
        }
        var api=new GitHubCatalog(directory,Fake);
        var apps=await api.Discover(true,default);
        if(apps.Length!=2 || apps[0].Repo!="Sample" || apps[0].Name!="Sample project" || apps[0].Windows!="Sample-*.exe" ||
           apps[1].Windows!=null || apps.Any(p=>api.Icon(p) is not {IsFrozen:true}))throw new Exception("Discovery failed");
        pass("Discovery, original PNG, conventions, manifest, owner and fork filters, deduplication");
        void CheckDetails(GitHubCatalog catalog)
        {
            var pushed=new DateTimeOffset(2026,3,19,13,42,0,TimeSpan.Zero);
            if(catalog.Info("box-inventory")!=new GitHubCatalog.Metadata("C#",pushed,11) ||
               catalog.Info("SAMPLE")!=new GitHubCatalog.Metadata("C#",pushed,10) ||
               catalog.Info("WithLogo")!=new GitHubCatalog.Metadata(null,null,17) ||
               catalog.Info("Fake")!=null || catalog.Info("Internal")!=null || catalog.Info("Copy")!=null)
                throw new Exception("Repository details");
        }
        CheckDetails(api);
        string file="Sample-1.0.0.exe";
        var project=apps[0].App;
        string data=JsonSerializer.Serialize(new[]{new{tag_name="v1.0.0",draft=false,prerelease=false,assets=new[]{
            new{name=file,browser_download_url=project.Releases+"/download/v1.0.0/"+file,digest="sha256:"+new string('b',64),size=10}}}});
        if(Releases.Parse(project,data,false).Single().Name!=file ||
            Releases.Parse(project,data.Replace("Sample-1.0.0.exe","Other.exe"),false).Length!=0 ||
            Releases.Parse(project,data.Replace("github.com","example.org"),false).Length!=0 ||
            Releases.Parse(project with {Windows="NUL.exe"},data.Replace(file,"NUL.exe"),false).Length!=0 ||
            Releases.Parse(project,data.Replace("v1.0.0","1.0.0"),false).Length!=0)
            throw new Exception("Release asset matching");
        foreach(var bad in new[]{"../bad.png","/icon.png","https://example.org/i.png","i.png?x","a\\b.png","%2f.png"})
            if(GitHubCatalog.IsIcon(bad))throw new Exception("Unsafe path accepted");
        byte[] badPng=(byte[])art.Clone();badPng[16]=0x70;
        if(GitHubCatalog.Decode(badPng)!=null || GitHubCatalog.Decode([0,5,7])!=null)throw new Exception("Bad icon");
        pass("Dynamic asset allowlist and invalid path, host and image rejection");
        offline=true;
        var reopened=new GitHubCatalog(directory,Fake);
        int before=requests;
        if((await reopened.Discover(false,default)).Length!=2 || before!=requests)throw new Exception("Cache");
        CheckDetails(reopened);
        try{await reopened.Discover(true,default);throw new Exception("Missed offline failure");}catch(IOException){}
        CheckDetails(reopened);
        reopened=new GitHubCatalog(directory,Fake);
        if(reopened.Cached().Length!=2 || reopened.Icon(apps[1])==null)throw new Exception("Offline cache lost");
        CheckDetails(reopened);
        remove=true;offline=false;
        if((await reopened.Discover(true,default)).Length!=0 || reopened.Info("Sample")!=null || reopened.Info("box-inventory")!=null ||
            reopened.Cached().Length!=0 || reopened.Info("Sample")!=null)throw new Exception("Stale repo");
        pass("Offline reopen, throttle, failed refresh, removed projects");
        File.WriteAllBytes(Path.Combine(directory,"projects.json"),JsonSerializer.SerializeToUtf8Bytes(new{Checked=1,Projects=apps}));
        if(reopened.Cached().Length!=2 || reopened.Info("Sample")!=null)throw new Exception("Legacy cache");
        pass("Built-in and discovered GitHub details, offline recovery, removal and legacy cache");
    }
}
