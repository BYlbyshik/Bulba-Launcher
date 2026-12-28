using Microsoft.Win32;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Diagnostics;
using NuGet.Versioning;

namespace Bulba;

sealed record Installed(string Path,string Version,bool Managed,string Edition="");
sealed class Library
{
    internal static readonly string Local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    internal static string Root {get; private set;}=Path.Combine(Local,"Bulba");
    internal static string Config => Path.Combine(Root,"preferences.json");
    static bool testing;
    internal static void Isolate()
    {
        Root=Path.Combine(Path.GetTempPath(),"bulba-install-"+Guid.NewGuid().ToString("N"));
        testing=true;
    }
    public string Folder {get;set;}=Path.Combine(Local,"Programs","Bulba");
    public bool Desktop {get;set;}=true;
    public bool Preview {get;set;}
    public Dictionary<string,Installed> Apps {get;set;}=new();
    public List<Installed> Previous {get;set;}=new();
    public Library() {}
    internal static Library Open()
    {
        if(File.Exists(Config))
        {
            var lib=JsonSerializer.Deserialize<Library>(File.ReadAllText(Config));
            if(lib?.Apps!=null && lib.Previous!=null && Path.IsPathFullyQualified(lib.Folder)) return lib;
            throw new InvalidDataException("Проверьте preferences.json в папке Бульбы.");
        }
        return new();
    }
    internal void Save()
    {
        Directory.CreateDirectory(Root);
        var temp=Config+"."+Guid.NewGuid().ToString("N");
        File.WriteAllText(temp,JsonSerializer.Serialize(this));
        File.Move(temp,Config,true);
    }
    internal static string Version(string exe,string fallback)
    {
        try
        {
            string? number=FileVersionInfo.GetVersionInfo(exe).ProductVersion?.Split('+')[0];
            if(!string.IsNullOrEmpty(number) && SemanticVersion.TryParse(number,out var version)) return version.ToNormalizedString();
        }
        catch(IOException) {}
        return fallback;
    }
    internal static string Exe(string id) => id switch
    {
        "aura"=>"AURA.exe","im"=>"ImLauncher.exe","disk"=>"DiskScope.exe","boxes"=>"BoxInventory-Windows.exe",
        "bulba"=>"Bulba-Launcher.exe","orbit"=>"Orbit.exe","noxis"=>"NOXIS.exe",_=>throw new ArgumentException()
    };
    internal Installed? Find(string id)
    {
        const string keyPath=@"Software\Microsoft\Windows\CurrentVersion\Uninstall";
        if(id=="bulba") return new(Environment.ProcessPath!,Version(Environment.ProcessPath!,"1.2.0"),false);
        if(id=="noxis"){
            if(testing)return null;
            using var k=Registry.CurrentUser.OpenSubKey(keyPath+@"\NOXIS_is1");
            using var path=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\NOXIS.exe");
            string? version=k?.GetValue("DisplayVersion") as string;
            string directory=k?.GetValue("InstallLocation") as string ?? Path.Combine(Local,"Programs","NOXIS");
            foreach(string? file in new[]{path?.GetValue("") as string,Path.Combine(directory,"NOXIS.exe")}){
                if(!string.IsNullOrEmpty(file) && Path.IsPathFullyQualified(file) &&
                    Path.GetFileName(file).Equals(Exe(id),StringComparison.OrdinalIgnoreCase) && File.Exists(file))
                    return new(file,version??Version(file,""),false);
            }
            return null;
        }
        if(id=="orbit")
        {
            using var k=Registry.CurrentUser.OpenSubKey(keyPath+@"\OrbitLauncher");
            if(k?.GetValue("InstallLocation") is string dir && Path.IsPathFullyQualified(dir) && File.Exists(Path.Combine(dir,"Orbit.exe")))
            {
                var mode=Path.Combine(dir,"Orbit.components");
                string edition=File.Exists(mode)?File.ReadAllText(mode).Trim() switch {"orbit"=>"launcher","transport"=>"messenger",_=>"complete"}:"complete";
                string file=Path.Combine(dir,edition=="messenger"?"Orbit Messenger.exe":"Orbit Launcher.exe");
                string core=Path.Combine(dir,"Orbit.exe");
                return new(File.Exists(file)?file:core,Version(core,k.GetValue("DisplayVersion") as string??""),false,edition);
            }
        }
        if(Apps.TryGetValue(id,out var app) && File.Exists(app.Path) &&
            Path.GetFileName(app.Path).Equals(Exe(id),StringComparison.OrdinalIgnoreCase))
            return app;
        if(testing)return null;
        if(id=="aura")
        {
            string standard=Path.Combine(Local,"Programs","AURA","AURA.exe");
            if(File.Exists(standard)) return new(standard,Version(standard,""),false);
            using var keys=Registry.CurrentUser.OpenSubKey(keyPath);
            foreach(string k in keys?.GetSubKeyNames()??[])
            {
                using var item=keys!.OpenSubKey(k);
                if(item?.GetValue("DisplayName") as string!="AURA" || item.GetValue("InstallLocation") is not string dir ||
                   !Path.IsPathFullyQualified(dir)) continue;
                string path=Path.Combine(dir,"AURA.exe");
                if(File.Exists(path)) return new(path,Version(path,""),false);
            }
        }
        if(id=="im")
        {
            string catalog=Path.Combine(Local,"ImLauncher","orbit-catalog-v1.json");
            if(File.Exists(catalog) && new FileInfo(catalog).Length<4_194_304)
            {
                using var doc=JsonDocument.Parse(File.ReadAllText(catalog));
                foreach(var field in doc.RootElement.EnumerateObject())
                    if(field.Name.Equals("executable",StringComparison.OrdinalIgnoreCase) && field.Value.GetString() is string exe &&
                       Path.IsPathFullyQualified(exe) && Path.GetFileName(exe).Equals(Exe(id),StringComparison.OrdinalIgnoreCase) && File.Exists(exe))
                        return new(exe,Version(exe,""),false);
            }
        }
        return null;
    }

    internal static bool Update(Package? file,Installed? info) => file!=null && info!=null &&
        SemanticVersion.TryParse(info.Version,out var old) && file.Version>old;

    internal static void Launch(string file)
    {
        Process.Start(new ProcessStartInfo(file) {UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(file)!})?.Dispose();
    }

    internal static void Unpack(string zip,string destination)
    {
        using var archive=ZipFile.OpenRead(zip);
        long total=0;
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var entry in archive.Entries)
        {
            var name=entry.FullName.Replace('\\','/');
            bool directory=name.EndsWith('/');
            if(directory) name=name[..^1];
            if(!seen.Add(name) || name.Split('/').Any(s=>s.Length==0 || s.EndsWith('.') || s.EndsWith(' ') ||
               s.IndexOfAny(Path.GetInvalidFileNameChars())!=-1) || name.StartsWith('/') || entry.Length>512L*1024*1024 ||
               (total+=entry.Length)>1024L*1024*1024 || seen.Count>4000) throw new InvalidDataException("Неверная структура архива.");
            string path=Path.GetFullPath(Path.Combine(destination,name));
            if(!path.StartsWith(Path.GetFullPath(destination)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Неверный путь в архиве.");
            if(directory) Directory.CreateDirectory(path);
            else {Directory.CreateDirectory(Path.GetDirectoryName(path)!);entry.ExtractToFile(path,false);}
        }
        if(!File.Exists(Path.Combine(destination,Exe("im")))) throw new InvalidDataException("В архиве отсутствует ImLauncher.exe.");
    }

    static string Link(string id) => Path.Combine(testing?Root:Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        (id switch {"boxes"=>"Коробки","aura"=>"AURA","disk"=>"DiskScope","im"=>"ImLauncher","bulba"=>"Бульба",_=>throw new ArgumentException()})+".lnk");
    static bool Shortcut(string id,string target,string? previous,bool remove=false,bool create=true)
    {
        string path=Link(id);
        if(!create && !File.Exists(path))return true;
        var shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        dynamic link=((dynamic)shell).CreateShortcut(path);
        if(File.Exists(path) && !string.Equals((string)link.TargetPath,previous,StringComparison.OrdinalIgnoreCase) &&
           !string.Equals((string)link.TargetPath,target,StringComparison.OrdinalIgnoreCase)) return false;
        if(remove){if(File.Exists(path)) File.Delete(path); return true;}
        link.TargetPath=target;
        link.WorkingDirectory=Path.GetDirectoryName(target);
        link.IconLocation=target+",0";
        link.Save();
        return true;
    }

    internal static bool Owned(string id,string exe)
    {
        string folder=Path.GetDirectoryName(exe)!;
        var marker=Path.Combine(folder,".bulba");
        return new DirectoryInfo(folder).Parent?.Name==AppInfo.Read().Single(a=>a.Id==id).Repo &&
            System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(folder),@"^[0-9][0-9a-zA-Z.+_-]*-[a-f0-9]{8}$") &&
            Path.GetFileName(exe).Equals(Exe(id),StringComparison.OrdinalIgnoreCase) && File.Exists(marker) &&
            !File.GetAttributes(folder).HasFlag(FileAttributes.ReparsePoint) && File.ReadAllText(marker)=="Bulba/1/"+id;
    }

    internal int Clean(string id)
    {
        int count=0;
        foreach(var old in Previous.ToArray())
        {
            if(Path.GetFileName(old.Path)!=Exe(id) || old.Path==Apps.GetValueOrDefault(id)?.Path)continue;
            if(Owned(id,old.Path))
            {
                Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(Path.GetDirectoryName(old.Path)!,
                    Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,
                    Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);
                count++;
            }
            Previous.Remove(old);
            Save();
        }
        return count;
    }

    internal void Remove(string id)
    {
        if(!Apps.TryGetValue(id,out var installed) || !installed.Managed || !Owned(id,installed.Path))
            throw new IOException("Эта установка не принадлежит Бульбе.");
        string directory=Path.GetDirectoryName(installed.Path)!;
        Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(directory,Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);
        Shortcut(id,installed.Path,null,true);
        Apps.Remove(id);Save();
    }

    internal async Task<string> Install(AppInfo app,Package pkg,string edition,IProgress<long> progress,CancellationToken cancel)
    {
        bool auraSetup=app.Id=="aura" && pkg.Name.EndsWith("-Windows-x64-Setup.exe",StringComparison.Ordinal);
        if(app.Discovered || app.AndroidOnly)throw new InvalidOperationException("Приложение доступно только на Android.");
        bool setup=app.Id is "orbit" or "noxis" || auraSetup;
        bool self=app.Id=="bulba";
        var before=Find(app.Id);
        if(before!=null && !setup && !self && !before.Managed)
            throw new InvalidOperationException("Установка вне Бульбы. Используйте обновление внутри приложения.");
        var parent=Path.Combine(setup?Path.Combine(Root,"Setup"):Folder,app.Repo);
        Directory.CreateDirectory(parent);
        if(File.GetAttributes(parent).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Выберите обычную папку.");
        string stage=Path.Combine(parent,".tmp-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        var archive=Path.Combine(stage,pkg.Name);
        var desired=Path.Combine(stage,Exe(app.Id));
        try
        {
            await Releases.Download(pkg,archive,progress.Report,cancel);
            cancel.ThrowIfCancellationRequested();
            progress.Report(-1);
            if(setup)
            {
                var start=new ProcessStartInfo(archive){UseShellExecute=true,WorkingDirectory=stage};
                if(app.Id=="orbit"){
                    if(edition is not ("launcher" or "messenger" or "complete")) throw new InvalidDataException();
                    start.ArgumentList.Add("--edition");start.ArgumentList.Add(edition);
                }
                using var process=Process.Start(start)??throw new IOException("Не удалось открыть установщик.");
                await process.WaitForExitAsync();
                var result=Find(app.Id);
                return result!=null && (app.Id!="orbit" || result.Edition==edition) && result.Version==pkg.Version.ToNormalizedString() ? "Установка завершена" :
                    "Установщик закрыт. Проверьте выбранную версию.";
            }
            if(app.Id=="im"){ await Task.Run(()=>Unpack(archive,stage),cancel); File.Delete(archive); }
            else if(archive!=desired) File.Move(archive,desired);
            File.WriteAllText(Path.Combine(stage,".bulba"),"Bulba/1/"+app.Id);
            cancel.ThrowIfCancellationRequested();
            string folder=Path.Combine(parent,pkg.Version.ToNormalizedString()+"-"+Guid.NewGuid().ToString("N")[..8]);
            Directory.Move(stage,folder);
            string target=Path.Combine(folder,Exe(app.Id));
            var installed=new Installed(target,pkg.Version.ToNormalizedString(),true);
            if(before?.Managed==true && Owned(app.Id,before.Path)) Previous.Add(before);
            Apps[app.Id]=installed;
            Save();
            bool linked;
            try {linked=Shortcut(app.Id,target,before?.Path,create:Desktop);}
            catch(Exception e) when (e is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            { return "Установлено, но не удалось записать ярлык."; }
            if(self)return "Обновление готово. Перезапуск после завершения загрузок.";
            return !linked?"Установлено. Существующий ярлык оставлен без изменений.":"Установка завершена";
        }
        finally
        {
            if(Directory.Exists(stage))
            {
                try{Directory.Delete(stage,true);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
}
