using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static Bulba.Art;

namespace Bulba;

sealed partial class StoreWindow
{
    readonly GitHubCatalog github=new(Path.Combine(Library.Root,"GitHub"));
    readonly Dictionary<string,ImageSource> projectArt=[];
    readonly Dictionary<string,string> saved=[];
    readonly HashSet<string> checking=[];
    DateTimeOffset nextSync;
    string? discoveryWarning;
    bool discovering;
    readonly System.Windows.Threading.DispatcherTimer projectClock=new(){Interval=TimeSpan.FromHours(1)};

    void StartDiscovery()
    {
        projectClock.Tick+=(_,_)=>{if(IsActive)_=SyncProjects(true);};
        projectClock.Start();
        Activated+=(_,_)=>{if(IsLoaded && DateTimeOffset.UtcNow>=nextSync)_=SyncProjects(false);};
        Closed+=(_,_)=>projectClock.Stop();
    }
    async Task SyncProjects(bool force)
    {
        if(demo || discovering)return;
        discovering=true;
        nextSync=DateTimeOffset.UtcNow.AddHours(1);
        try{
            async Task Show(GitHubCatalog.Project[] projects){
                var pictures=await Task.Run(()=>projects.Select(p=>(p.App,Picture:github.Icon(p))).ToArray());
                if(lifetime.IsCancellationRequested)return;
                var before=apps.Where(a=>a.Discovered).ToDictionary(a=>a.Id);
                var fresh=pictures.Select(p=>p.App).ToArray();
                var keep=before.Values.Where(a=>jobs.ContainsKey(a.Id) && fresh.All(b=>b.Id!=a.Id));
                apps=[..apps.Where(a=>!a.Discovered),..fresh,..keep];
                foreach(var (a,bitmap) in pictures){
                    projectArt[a.Id]=bitmap is null ? Monogram(a.Repo) : bitmap;
                    if(!before.TryGetValue(a.Id,out var prior) || prior!=a){
                        releases.Remove(a.Id);
                        errors.Remove(a.Id);
                    }
                }
                foreach(var id in before.Keys.Where(id=>apps.All(a=>a.Id!=id))){
                    projectArt.Remove(id);releases.Remove(id);errors.Remove(id);messages.Remove(id);saved.Remove(id);
                }
                if(sourceApp!=null && !apps.Contains(sourceApp))CloseSource();
                if(detail!=null && !apps.Any(a=>a.Id==detail)){detail=null;selected=null;}
                if(detail!=null && apps.First(a=>a.Id==detail) is {Discovered:true} active){
                    selected=Latest(active);
                    _=CheckProject(active);
                }
                if(before.Count+fresh.Length>0 || discoveryWarning!=null || tab==Sources)Render();
            }
            if(!force && !apps.Any(a=>a.Discovered))await Show(await Task.Run(github.Cached));
            var projects=await Task.Run(()=>github.Discover(force,lifetime.Token));
            bool hadError=discoveryWarning!=null;
            discoveryWarning=null;
            await Show(projects);
            if(hadError && !lifetime.IsCancellationRequested)Render();
        }catch(Exception) when(!lifetime.IsCancellationRequested){
            discoveryWarning="Не удалось обновить список проектов. Доступен сохранённый каталог.";
            nextSync=DateTimeOffset.UtcNow.AddMinutes(10);
            if(tab is Home or Sources)Render();
        }catch(Exception) when(lifetime.IsCancellationRequested){}finally{discovering=false;}
    }

    static ImageSource Monogram(string name)
    {
        var group=new DrawingGroup();
        using(var dc=group.Open()){
            dc.DrawRoundedRectangle(Blend("456241","263C31"),null,new Rect(0,0,80,80),20,20);
            var label=new FormattedText(name[..1].ToUpperInvariant(),System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),40,Ink("E5F5BC"),1);
            dc.DrawText(label,new Point((80-label.Width)/2,(80-label.Height)/2));
        }
        var image=new DrawingImage(group);image.Freeze();return image;
    }
    async Task CheckProject(AppInfo app)
    {
        if(!app.Discovered || app.Windows==null || demo || jobs.ContainsKey(app.Id) || !checking.Add(app.Id))return;
        errors.Remove(app.Id);
        try{
            var results=await Releases.List(app,false,lifetime.Token);
            if(apps.Contains(app))releases[app.Id]=results;
        }
        catch(Exception) when(!lifetime.IsCancellationRequested){
            if(apps.Contains(app))errors[app.Id]="Выпуски временно недоступны. Откройте проект на GitHub.";
        }catch(Exception) when(lifetime.IsCancellationRequested){}
        finally{
            checking.Remove(app.Id);
            if(!lifetime.IsCancellationRequested && detail==app.Id){
                var current=apps.FirstOrDefault(a=>a.Id==app.Id);
                if(current!=null && current!=app)_=CheckProject(current);
                selected=current==null?null:Latest(current);Render();
            }
        }
    }

    void ProjectInfo(AppInfo app,StackPanel group)
    {
        string id=app.Id;
        group.Children.Add(Copy("BYlbyshik/"+app.Repo,14,Green));
        bool busy=jobs.ContainsKey(id);
        var links=new WrapPanel{Margin=new Thickness(0,15,0,0)};
        void Choice(string label,Action action,bool primary=false){
            var b=Btn(label,action,primary);b.Margin=new Thickness(0,0,7,6);links.Children.Add(b);
        }
        if(busy){
            Progress(app,group);
            Choice("Отменить",()=>jobs.GetValueOrDefault(id)?.Cancel());
        }else if(checking.Contains(id)){
            group.Children.Add(Copy("Проверяем выпуск для Windows…"));
        }else if(Latest(app) is {} package){
            group.Children.Add(Copy(package.Name+"   ·   "+SizeLabel(package.Bytes)));
            if(saved.TryGetValue(id,out var path) && File.Exists(path)){
                Choice("Показать в папке",()=>Run(Path.GetDirectoryName(path)!),true);
            }
            Choice("Скачать EXE",()=>Start(app,package,""),true);
        }else{
            group.Children.Add(Copy(app.Android!=null && app.Windows==null?"Доступна версия для Android.":
                "Посмотрите доступные файлы в выпусках проекта."));
        }
        if(messages.TryGetValue(id,out var result))group.Children.Add(Copy(result,14,Green));
        if(errors.TryGetValue(id,out var error))group.Children.Add(Copy(error,14,Gold));
        group.Children.Add(links);
    }

    async Task<string> SaveProject(AppInfo app,Package pkg,IProgress<long> progress,CancellationToken cancel)
    {
        if(!app.Discovered || app.Windows==null || !pkg.Name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) ||
            !pkg.Link.AbsoluteUri.StartsWith(app.Releases+"/download/",StringComparison.Ordinal) ||
            Path.GetFileName(pkg.Name)!=pkg.Name || !LatestMatches())throw new InvalidDataException("Проверьте выпуск ещё раз.");
        bool LatestMatches()=>Latest(app)==pkg && apps.Contains(app);
        // Never pass repository-supplied filenames to the shell as commands.
        var chooser=new Microsoft.Win32.SaveFileDialog{FileName=pkg.Name,DefaultExt=".exe",AddExtension=true,
            Filter="Приложение Windows (*.exe)|*.exe",Title="Куда сохранить установщик?",OverwritePrompt=true};
        if(chooser.ShowDialog(this)!=true)return "Сохранение отменено";
        string destination=chooser.FileName;
        if(!destination.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))throw new IOException("Выберите имя с расширением EXE.");
        bool replace=File.Exists(destination);
        string part=destination+"."+Guid.NewGuid().ToString("N")+".part";
        try{
            await Releases.Download(pkg,part,progress.Report,cancel);
            cancel.ThrowIfCancellationRequested();
            await File.WriteAllTextAsync(part+":Zone.Identifier","[ZoneTransfer]\r\nZoneId=3\r\nHostUrl="+pkg.Link.AbsoluteUri+"\r\n",cancel);
            File.Move(part,destination,replace);
            saved[app.Id]=destination;
            return "Файл проверен и сохранён. Откройте его, чтобы продолжить.";
        }finally{if(File.Exists(part))File.Delete(part);}
    }
}
