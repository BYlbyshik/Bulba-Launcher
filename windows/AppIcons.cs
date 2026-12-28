using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Xml.Linq;
using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Bulba;

// All catalog artwork is available before the first network request.
// One cache per window; only the frozen EXE bitmap crosses threads.
sealed class AppIcons
{
    readonly Dictionary<string,BitmapSource> bundled=[];
    readonly Dictionary<string,(Installed App,Task<BitmapSource?> Read)> local=[];

    internal BitmapSource Bundled(string key)
    {
        if(bundled.TryGetValue(key,out var image))return image;
        if(key=="sigil")return bundled[key]=AndroidVector(key);
        using var ico=typeof(AppIcons).Assembly.GetManifestResourceStream("Bulba.Icon."+key)
            ?? throw new InvalidDataException($"Missing catalog icon: {key}");
        var decoder=new IconBitmapDecoder(ico,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
        var best=decoder.Frames.OrderByDescending(f=>f.PixelWidth).ThenByDescending(f=>f.Format.BitsPerPixel).First();
        best.Freeze();
        return bundled[key]=best;
    }

    // SIGIL ships only on Android. Render its two source paths directly.
    static BitmapSource AndroidVector(string key)
    {
        using var data=typeof(AppIcons).Assembly.GetManifestResourceStream("Bulba.Vector."+key)!;
        var vector=XElement.Load(data);
        XNamespace android="http://schemas.android.com/apk/res/android";
        double Dimension(XElement node,string attr)=>double.Parse((string)node.Attribute(android+attr)!,CultureInfo.InvariantCulture);
        Brush Fill(XElement node,string attr)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString((string)node.Attribute(android+attr)!));
        var drawing=new DrawingVisual();
        const int size=216;
        using(var d=drawing.RenderOpen()){
            double width=Dimension(vector,"viewportWidth"), height=Dimension(vector,"viewportHeight");
            d.PushTransform(new ScaleTransform(size/width,size/height));
            d.PushClip(new RectangleGeometry(new Rect(0,0,width,height),width*.2,height*.2));
            foreach(var path in vector.Elements("path")){
                var pen=path.Attribute(android+"strokeColor")==null ? null : new Pen(Fill(path,"strokeColor"),Dimension(path,"strokeWidth"));
                d.DrawGeometry(Fill(path,"fillColor"),pen,Geometry.Parse((string)path.Attribute(android+"pathData")!));
            }
            d.Pop();d.Pop();
        }
        var bitmap=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);
        bitmap.Render(drawing);bitmap.Freeze();return bitmap;
    }

    internal static string Key(string id,string? edition) =>
        id=="orbit" && edition=="messenger" ? "messenger" : id;

    internal void Update(string id,Installed? app,bool refresh=false)
    {
        if(id=="bulba")return;
        if(id!="orbit"){
            SetIcon(id,Library.Exe(id),app,refresh);
            return;
        }
        // Complete installs both Windows entry points next to each other.
        var chat=app?.Edition=="messenger" ? app : null;
        if(app?.Edition=="complete" && Path.GetDirectoryName(app.Path) is string directory)
            chat=app with {Path=Path.Combine(directory,"Orbit Messenger.exe"),Edition="messenger"};
        SetIcon("orbit","Orbit Launcher.exe",app,refresh);
        SetIcon("messenger","Orbit Messenger.exe",chat,refresh);
    }

    void SetIcon(string key,string expected,Installed? app,bool refresh)
    {
        if(local.TryGetValue(key,out var old) && old.App==app && (!refresh || !old.Read.IsCompleted))return;
        local.Remove(key);
        if(app==null || !Path.IsPathFullyQualified(app.Path) || app.Path.StartsWith('\\') ||
            !string.Equals(Path.GetFileName(app.Path),expected,StringComparison.OrdinalIgnoreCase))return;
        local[key]=(app,Task.Run(()=>ReadExecutable(app.Path)));
    }

    internal Task<BitmapSource?>? InstalledIcon(string key) =>
        local.TryGetValue(key,out var current) ? current.Read : null;

    // Extract the primary icon resource directly, without running the app,
    // resolving shortcut overlays or requesting generic shell icons.
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int SHDefExtractIconW(string file,int index,uint flags,out nint large,nint small,uint size);
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(nint icon);

    internal static BitmapSource? ReadExecutable(string path)
    {
        nint icon=0;
        try{
            if(!File.Exists(path) || SHDefExtractIconW(path,0,0,out icon,0,128)!=0 || icon==0)return null;
            var bitmap=Imaging.CreateBitmapSourceFromHIcon(icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            bitmap.Freeze();
            return bitmap;
        }
        catch(Exception ex) when(ex is ArgumentException or IOException or ExternalException or NotSupportedException or InvalidOperationException or UnauthorizedAccessException or EntryPointNotFoundException){
            return null;
        }
        finally{if(icon!=0)DestroyIcon(icon);}
    }
}
