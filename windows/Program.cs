using System.Windows;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Security.Cryptography;
using System.IO.Compression;
using NuGet.Versioning;

namespace Bulba;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        bool test=args is ["--self-test"] or ["--check-feed"] or ["--check-install"] or ["--write-icon"];
        try {
            var app=new Application();
            if(args is ["--write-icon"]){Art.WriteIcon("Bulba.ico");return 0;}
            if(test){
                string log="report.txt";
                File.WriteAllText(log,"");
                void Pass(string name)=>File.AppendAllText(log,"PASS "+name+Environment.NewLine);
                if(args is ["--check-feed"]){
                    Library.Isolate();
                    new StoreWindow(true).Feed(Pass);
                    return 0;
                }
                if(args is ["--check-install"]){
                    Library.Isolate();
                    Task.Run(async()=>{
                        var lib=new Library{Folder=Path.Combine(Library.Root,"Apps")};
                        foreach(var app in AppInfo.Read().Where(a=>a.Id is "disk" or "im")){

                        var releases=await Releases.List(app,false,default);
                        var copy=releases[0];
                        await lib.Install(app,copy,"",new Progress<long>(),default);
                        var opened=Library.Open();
                        var installed=opened.Find(app.Id)??throw new Exception("Detection");
                        string shortcut=Path.Combine(Library.Root,app.Name+".lnk");
                        if(!Library.Owned(app.Id,installed.Path) || !File.Exists(shortcut) || installed.Version!=copy.Version.ToNormalizedString())
                            throw new Exception("Installed file, version or shortcut");
                        var icons=new AppIcons();
                        icons.Update(app.Id,installed);
                        var read=icons.InstalledIcon(app.Id)??throw new Exception("Missing EXE icon task");
                        icons.Update(app.Id,installed);
                        if(await read is not {IsFrozen:true} || read!=icons.InstalledIcon(app.Id))
                            throw new Exception("Native icon extraction or cache");
                        Pass(app.Name+" downloaded, verified, deployed to isolated folder, shortcut created, library reloaded, native icon cached. Installed executable not launched.");
                        }
                    }).GetAwaiter().GetResult();
                    return 0;
                }
                Task.Run(()=>CatalogChecks.Run(Pass)).GetAwaiter().GetResult();
                Task.Run(()=>SourceReader.Checks(Pass)).GetAwaiter().GetResult();
                Checks(Pass);
                var window=new StoreWindow(true);
                window.Screens(Pass);
                return 0;
            }
            return app.Run(new StoreWindow());
        }catch(Exception e){
            if(test)File.AppendAllText("report.txt",e.ToString());
            else MessageBox.Show(e.Message,"Бульба");
            return 1;
        }
    }

    static void Checks(Action<string> pass)
    {
        var icons=new AppIcons();
        foreach(string key in AppInfo.Read().Select(x=>x.Id).Where(x=>x!="bulba").Append("messenger")){
            var image=icons.Bundled(key);
            if(!image.IsFrozen || image.PixelWidth<48 || !ReferenceEquals(image,icons.Bundled(key)))
                throw new Exception($"Bundled icon: {key}");
            pass($"Offline icon {key} {image.PixelWidth}x{image.PixelHeight}");
        }
        if(AppIcons.Key("orbit","messenger")!="messenger" || AppIcons.Key("orbit","complete")!="orbit"
            || AppIcons.Key("orbit","launcher")!="orbit")throw new Exception("Edition artwork");
        var missing=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"),"Orbit Messenger.exe");
        icons.Update("orbit",new(missing,"3.0.14",false,"messenger"));
        if(icons.InstalledIcon("messenger") is not {} read || read.GetAwaiter().GetResult()!=null
            || icons.InstalledIcon("orbit")!=null)throw new Exception("Missing app fallback");
        var launcher=Path.Combine(Path.GetDirectoryName(missing)!,"Orbit Launcher.exe");
        icons.Update("orbit",new(launcher,"3.0.14",false,"complete"));
        if(icons.InstalledIcon("orbit")==null || icons.InstalledIcon("messenger")==null)
            throw new Exception("Complete edition artwork");
        icons.Update("orbit",null);
        if(icons.InstalledIcon("messenger")!=null || icons.InstalledIcon("orbit")!=null)
            throw new Exception("Removed app artwork");
        var native=Task.Run(()=>AppIcons.ReadExecutable(Environment.ProcessPath!)).GetAwaiter().GetResult();
        if(native==null || !native.IsFrozen || native.PixelWidth<32)throw new Exception("Native icon");
        pass("Installed EXE icon on worker, edition selection, missing and removed app fallback");
        var a=AppInfo.Read().Single(x=>x.Id=="disk");
        byte[] bytes=[5,7,9,13];
        string hash=Convert.ToHexString(SHA256.HashData(bytes));
        var data=System.Text.Json.JsonSerializer.Serialize(new[]{new{tag_name="v1.3.0",draft=false,prerelease=false,published_at="2026-01-02T03:04:05Z",assets=new[]{
            new{name="DiskScope.exe",size=4,digest="sha256:"+hash,browser_download_url=a.Releases+"/download/v1.3.0/DiskScope.exe"}}}});
        var p=Releases.Parse(a,data,false).Single();
        if(p.Published?.Day!=2 || Releases.Parse(a,data.Replace("github.com","github.local"),false).Length>0 ||
            Releases.Parse(a,data.Replace(hash,"abc"),false).Length>0 ||
            Releases.Parse(a,data.Replace("prerelease\":false","prerelease\":true"),false).Length>0)throw new Exception("Feed selection");
        pass("Owner, asset, digest and channel");
        var nx=AppInfo.Read().Single(x=>x.Id=="noxis");
        string setup="NOXIS-1.3.0-20261224.1-Setup.exe";
        string feed=data.Replace("DiskScope.exe",setup).Replace(a.Releases,nx.Releases);
        if(Releases.Parse(nx,feed,false).Single().Name!=setup ||
            Releases.Parse(nx,feed.Replace(setup,"NOXIS-Server-1.3.0-Setup.exe"),false).Length>0 ||
            Releases.Parse(nx,feed.Replace(setup,"NOXIS-1.3.0-alpha-Setup.exe"),false).Length>0 ||
            Releases.Parse(nx,feed.Replace(setup,"NOXIS-0.1.1-20261224.1-Setup.exe"),false).Length>0 ||
            Releases.Parse(AppInfo.Read().Single(x=>x.Id=="sigil"),feed,false).Length>0)
            throw new Exception("Platform or NOXIS installer selection");
        pass("Only the Windows client installer with the correct NOXIS build and release version");
        var lib=new Library {Folder=Path.Combine(Path.GetTempPath(),"example"),Desktop=false,Preview=true};
        lib.Apps["disk"]=new("DiskScope.exe","1.3.0",true);
        lib.Apps["im"]=new("ImLauncher.exe","0.2.0-beta.23",true);
        var persisted=System.Text.Json.JsonSerializer.Deserialize<Library>(System.Text.Json.JsonSerializer.Serialize(lib))!;
        if(persisted.Apps.Count!=2 || persisted.Apps["disk"]!=lib.Apps["disk"] || persisted.Desktop || !persisted.Preview || persisted.Folder!=lib.Folder)
            throw new Exception("Settings roundtrip");
        pass("Library settings and two installed apps after reopen");
        void Run(byte[] input)=>Releases.Transfer(new MemoryStream(input),Stream.Null,p,_=>{},default).GetAwaiter().GetResult();
        Run(bytes);
        foreach(var bad in new byte[][]{[5,7,9,14],[1,2],[5,7,9,13,16]}){
            try{Run(bad);throw new Exception("Bad download accepted");}catch(InvalidDataException){}
        }
        pass("SHA-256 and exact length");
        string folder=Path.Combine(Path.GetTempPath(),"bulba-unpack-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        foreach(bool valid in new[]{true,false}){
            string zip=Path.Combine(folder,valid?"valid.zip":"invalid.zip");
            using(var z=ZipFile.Open(zip,ZipArchiveMode.Create))z.CreateEntry(valid?"ImLauncher.exe":"../outside.txt");
            try{Library.Unpack(zip,Path.Combine(folder,valid?"good":"bad"));if(!valid)throw new Exception("Unsafe path accepted");}
            catch(InvalidDataException) when(!valid){}
        }
        pass("Portable extraction and containment");
    }
}
sealed partial class StoreWindow
{
    void Capture(string name,int w,int h,Action<string> pass){
        fitForTest!(w,h);
        root.Width=w;root.Height=h;
        root.Measure(new Size(w,h));root.Arrange(new Rect(0,0,w,h));root.UpdateLayout();
        var render=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        var view=new DrawingVisual();
        using(var drawing=view.RenderOpen()){
            drawing.DrawRectangle(InkBg(),null,new Rect(0,0,w,h));
            drawing.DrawRectangle(new VisualBrush(root){Stretch=Stretch.None, AlignmentX=AlignmentX.Left,AlignmentY=AlignmentY.Top},null,new Rect(0,0,w,h));
        }
        render.Render(view);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(render));
        using var output=File.Create(name+".png");png.Save(output);
        pass(name);
    }

    internal void Feed(Action<string> Pass)
    {
        var items=apps;
        var discovered=Task.Run(()=>github.Discover(true,default)).GetAwaiter().GetResult();
        Pass("GitHub public projects: "+items.Length+" built in, "+discovered.Length+" discovered");
        var bulba=items.Single(a=>a.Id=="bulba");
        var reader=sourceReader;
        var root=reader.Read(bulba,"",default).GetAwaiter().GetResult();
        if(!root.Entries.Any(e=>e.Name=="README.md") || string.IsNullOrEmpty(reader.Read(bulba,"README.md",default).GetAwaiter().GetResult().Text))
            throw new Exception("Public repository contents unavailable");
        Pass("GitHub repository listing and README");
        foreach(var a in items){
            if(a.AndroidOnly){Pass(a.Id+" Android-only, no PC download");continue;}
            var files=Task.Run(()=>Releases.List(a,false,default)).GetAwaiter().GetResult();
            releases[a.Id]=files;
            if(files.Length==0 && a.Id!="bulba")throw new Exception(a.Name+" no packages");
            if(a.Id=="aura" && files.FirstOrDefault()?.AuraInstaller==null)throw new Exception("AURA full setup missing");
            Pass(a.Id+" "+files.FirstOrDefault()?.Name+" "+files.FirstOrDefault()?.AuraInstaller?.Name);
        }
        foreach(var p in discovered)projectArt[p.App.Id]=github.Icon(p) is {} icon?icon:Monogram(p.Repo);
        apps=[..apps,..discovered.Select(p=>p.App)];
        installed["bulba"]=library.Find("bulba");
        ShowTab(Home);Capture("live-catalog",1520,845,Pass);
        ShowTab(Sources);Capture("live-sources",1110,800,Pass);
        OpenSource(bulba);listing=root;Render();Capture("live-files",960,740,Pass);
        ShowTab(History);Capture("live-history",1180,800,Pass);
    }
    internal void Screens(Action<string> pass)
    {
        if(Summary("[APK](https://example.com)\n\n## **Выпуск** с [текстом](https://example.com)")!="Выпуск с текстом")
            throw new Exception("Release summary");
        pass("Release summary without Markdown download links");
        foreach(var a in apps){
            if(a.AndroidOnly)continue;
            string tag=a.Id switch{"noxis"=>"0.11.5","orbit"=>"3.0.14","im"=>"0.2.0-beta.23","boxes"=>"1.4.0","disk"=>"1.3.0","aura"=>"0.3.11",_=>"1.2.0"};
            int size=a.Id switch{"noxis"=>260682340,"orbit"=>95300000,"im"=>42167232,"boxes"=>74558363,"disk"=>348825,"aura"=>110987259,_=>74500000};
            releases[a.Id]=[new(a.Name,"v"+tag,SemanticVersion.Parse(tag),size,"",new Uri(a.Releases),"",a.Preview)];
        }
        void Capture(string name,int w,int h)=>this.Capture(name,w,h,pass);
        installed["bulba"]=new("Bulba-Launcher.exe","1.2.0",false);
        ShowTab(Home);Capture("catalog",1230,880);
        Capture("wide",1550,880);
        var im=apps.Single(a=>a.Id=="im");
        platform=2;Render();
        if(!OnPlatform(im) || apps.Where(OnPlatform).Any(a=>a.Id=="disk"))throw new Exception("Android filter");
        Capture("android-filter",1160,820);
        OpenDetails("im");Capture("android-detail",736,620);BackToList();
        platform=1;Render();
        if(!OnPlatform(im) || apps.Where(OnPlatform).Any(a=>a.Id=="sigil"))throw new Exception("Windows filter");
        ShowTab(Sources);Capture("sources",1120,790);
        OpenSource(im);
        listing=new([new("android",true,0),new("README.md",false,3943)],null);Render();
        Capture("files",890,620);
        OpenSource(im,"README.md");listing=new([],"# ImLauncher\n\nТестовый файл");Render();Capture("readme",736,620);
        SourceBack();SourceBack();
        if(tab!=Sources || sourceApp!=null)throw new Exception("Source navigation");
        ShowTab(History);Capture("history",1160,740);
        OpenDetails("im",Latest(im));BackToList();
        if(tab!=History || detail!=null)throw new Exception("Release navigation");
        pass("Platform filters, source browser, release navigation");
        ShowTab(Home);
        OpenDetails("sigil");Capture("sigil",880,620);
        OpenDetails("noxis");Capture("noxis",880,620);
        OpenDetails("orbit");Capture("editions",1160,730);
        edition="messenger";Render();Capture("messenger",736,720);
        Width=736;ShowTab(0);Capture("compact",736,720);
        Capture("minimum",644,446);Capture("short",1120,446);
        ShowTab(4);Capture("settings",736,620);
        ShowTab(3);Capture("rest",736,620);
        // Fixture kept inside the offline layout test, never shown to real users.
        var sample=new AppInfo("repo:101","Luna","Луна","Тестовый проект · Лунный календарь","Luna-*.exe",null);
        apps=[..apps,sample];
        projectArt[sample.Id]=Monogram(sample.Name);
        releases[sample.Id]=[new("Luna-1.0.0.exe","v1.0.0",SemanticVersion.Parse("1.0.0"),3410000,"",new Uri(sample.Releases),"",false)];
        ShowTab(0);search.Text="Луна";Capture("project-search",736,620);
        OpenDetails(sample.Id);Capture("project",736,620);
        BackToList();if(search.Text!="Луна" || !Matches(sample) || Matches(im))throw new Exception("Search navigation");
        ShowTab(Sources);if(search.Text.Length>0)throw new Exception("Stale search");
        pass("Back preserves the search query and changing sections clears it");
    }
    static Brush InkBg()=>Art.Ink(Bg);
}
