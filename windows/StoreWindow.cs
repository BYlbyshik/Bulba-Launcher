using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using static Bulba.Art;

namespace Bulba;

sealed partial class StoreWindow:Window
{
    const string Gold="FFD475", Green="C0E393", White="F9F9EF", Dim="ADB5A9", Surface="252D27", Bg="171D19";
    AppInfo[] apps=AppInfo.Read();
    readonly Dictionary<string,Package[]> releases=[];
    readonly Dictionary<string,Installed?> installed=[];
    readonly Dictionary<string,string> errors=[], messages=[];
    readonly Dictionary<string,CancellationTokenSource> jobs=[];
    readonly Dictionary<string,(long Bytes,long Total,Stopwatch Time)> speeds=[];
    readonly Dictionary<string,TextBlock> counters=[];
    readonly Dictionary<string,ProgressBar> tracks=[];
    readonly SemaphoreSlim downloads=new(2);
    readonly CancellationTokenSource lifetime=new();
    readonly Library library;
    readonly DockPanel root=new();
    readonly StackPanel menu=new(), body=new();
    readonly ScrollViewer scroll=new(){HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    readonly TextBox search=new(){Background=Brushes.Transparent, BorderThickness=new Thickness(0),FontSize=14,
        Foreground=Ink(White),CaretBrush=Ink(Gold),VerticalContentAlignment=VerticalAlignment.Center,MaxLength=60};
    readonly Border rail;
    readonly TextBlock pageTitle=Text("",26,White,true);
    readonly Button sync;
    readonly Border searchBox;
    readonly bool demo;
    int tab;
    Action<double>? fitForTest;
    bool narrow,compact,fetching;
    string? detail;
    string edition="complete";
    Package? selected;
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr wnd,int key,ref int value,int size);

    static readonly ControlTemplate pill=(ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
          <Border x:Name="fill" CornerRadius="13" Background="{TemplateBinding Background}" RenderTransformOrigin=".5,.5" BorderThickness="{TemplateBinding BorderThickness}" BorderBrush="{TemplateBinding BorderBrush}">
            <Grid>
              <Border x:Name="glow" CornerRadius="12" Background="White" Opacity="0"/>
              <ContentPresenter VerticalAlignment="Center" HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" Margin="{TemplateBinding Padding}"/>
            </Grid>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName="glow" Storyboard.TargetProperty="Opacity" To=".1" Duration="0:0:0.11"/></Storyboard></BeginStoryboard></Trigger.EnterActions>
              <Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName="glow" Storyboard.TargetProperty="Opacity" To="0" Duration="0:0:0.13"/></Storyboard></BeginStoryboard></Trigger.ExitActions>
            </Trigger>
            <Trigger Property="IsPressed" Value="True"><Setter TargetName="fill" Property="Opacity" Value=".72"/></Trigger>
            <Trigger Property="IsEnabled" Value="False"><Setter TargetName="fill" Property="Opacity" Value=".52"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="fill" Property="BorderBrush" Value="#F8D168"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);
    static Thickness Pad(double x,double y=0)=>new(x,y,x,y);
    static TextBlock Text(string text,double size=14,string ink=White,bool bold=false) => new(){
        Text=text,FontSize=size,Foreground=Ink(ink),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
        TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
    static TextBlock Copy(string text,double size=14,string color=Dim)
    {
        var label=Text(text,size,color);label.TextWrapping=TextWrapping.Wrap;label.LineHeight=size*1.45;return label;
    }
    static TextBlock Glyph(string glyph,double size=17,string ink=Dim)
    {var t=Text(glyph,size,ink);t.FontFamily=new("Segoe Fluent Icons, Segoe MDL2 Assets");return t;}
    readonly AppIcons icons=new();
    Image Logo(string id,int size,string? requestedEdition=null)
    {
        string key=AppIcons.Key(id,requestedEdition??installed.GetValueOrDefault(id)?.Edition);
        var image=new Image{Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center,SnapsToDevicePixels=true,
            Source=id=="bulba"?Mascot:projectArt.TryGetValue(id,out var custom)?custom:icons.Bundled(key)};
        if(id=="noxis")image.Clip=new RectangleGeometry(new Rect(0,0,size,size),size*.21,size*.21);
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
        if(icons.InstalledIcon(key) is {} source) _=UseLocalIcon(image,source);
        return image;
    }
    static async Task UseLocalIcon(Image image,Task<System.Windows.Media.Imaging.BitmapSource?> source)
    {
        // Each render owns its own Image, so an old result cannot replace
        // another edition's icon after a user changes tabs or selection.
        if(await source is {} icon)image.Source=icon;
    }
    static Border Box(UIElement child,string background,double radius=18,Thickness? padding=null) => new(){
        Child=child,Padding=padding??default,Background=Ink(background),CornerRadius=new(radius)};
    static Button Btn(object content,Action click,bool primary=false,string? hint=null)
    {
        var b=new Button{Content=content is string s?Text(s,13,primary?"32250E":White,true):content,Template=pill,Cursor=Cursors.Hand,
            HorizontalContentAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,
            Padding=Pad(14,9),Background=Ink(primary?Gold:"374139"),BorderBrush=Brushes.Transparent,BorderThickness=new(1)};
        if(hint!=null){b.ToolTip=hint;AutomationProperties.SetName(b,hint);}
        b.Click+=(_,_)=>click();
        return b;
    }
    static void Add(DockPanel parent,UIElement child,Dock at=Dock.Left){DockPanel.SetDock(child,at);parent.Children.Add(child);}
    static StackPanel Row(params UIElement[] items)
    {
        var line=new StackPanel{Orientation=Orientation.Horizontal};
        foreach(var item in items)line.Children.Add(item);
        return line;
    }
    internal StoreWindow(bool preview=false)
    {
        demo=preview; library=demo ? new Library():Library.Open();
        Title="Бульба  ·  Каталог приложений"; Icon=Mascot;
        Background=Ink(Bg); Foreground=Ink(White); FontFamily=new("Segoe UI Variable Text, Segoe UI");FontSize=14;
        Width=Math.Min(1190,SystemParameters.WorkArea.Width-36); Height=Math.Min(794,SystemParameters.WorkArea.Height-35);
        MinWidth=660;MinHeight=485;WindowStartupLocation=WindowStartupLocation.CenterScreen;UseLayoutRounding=true;
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        SourceInitialized+=(_,_)=>{int value=1;DwmSetWindowAttribute(new WindowInteropHelper(this).Handle,20,ref value,4);};
        var left=new DockPanel();
        rail=Box(left,"1E261F",0,Pad(14,22));Add(root,rail);
        var bottom=Btn(Glyph("\uE713",18),()=>ShowTab(4),false,"Настройки");
        bottom.HorizontalContentAlignment=HorizontalAlignment.Stretch;bottom.Background=Brushes.Transparent;
        Add(left,bottom,Dock.Bottom);left.Children.Add(menu);
        var main=new DockPanel{Margin=new Thickness(26,21,24,0)};
        root.Children.Add(main);Content=root;
        var tools=new DockPanel{Margin=new Thickness(0,0,0,19)};
        Add(main,tools,Dock.Top);
        sync=Btn(Glyph("\uE72C",17,White),async()=>await Refresh(),false,"Проверить обновления");
        sync.Width=sync.Height=41;sync.Padding=new Thickness(0);sync.Margin=new Thickness(10,0,0,0);
        Add(tools,sync,Dock.Right);
        var holder=new DockPanel();
        var mag=Glyph("\uE721",15);mag.Margin=new Thickness(0,0,9,0);Add(holder,mag);
        var hint=Text("Найти приложение",13);
        AutomationProperties.SetName(search,hint.Text);
        holder.Children.Add(new Grid{Children={hint,search}});
        searchBox=Box(holder,Surface,14,Pad(13,0));searchBox.Width=235;searchBox.Height=41;
        searchBox.MouseLeftButtonDown+=(_,_)=>search.Focus();
        Add(tools,searchBox,Dock.Right);tools.Children.Add(pageTitle);
        scroll.Resources.Add(typeof(ScrollBar),XamlReader.Parse("""
            <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ScrollBar">
              <Setter Property="Width" Value="10"/>
              <Setter Property="Template"><Setter.Value>
                <ControlTemplate TargetType="ScrollBar">
                  <Track x:Name="PART_Track" IsDirectionReversed="True" Focusable="False">
                    <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType="Thumb">
                      <Border Background="#54654E" CornerRadius="3" Margin="4,1,1,1" MinHeight="16"/>
                    </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
                  </Track>
                </ControlTemplate>
              </Setter.Value></Setter>
            </Style>
            """));
        scroll.Content=body;main.Children.Add(scroll);
        search.TextChanged+=(_,_)=>{hint.Visibility=search.Text==""?Visibility.Visible:Visibility.Collapsed;
            if(search.Text.Length>0){tab=0;detail=null;}Render();scroll.ScrollToTop();};
        PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape){if(search.Text!="")search.Clear();else if(detail!=null) ShowTab(tab);else ShowTab(0);e.Handled=true;}
            if(e.Key==Key.F && Keyboard.Modifiers==ModifierKeys.Control){search.Focus();search.SelectAll();e.Handled=true;}
        };
        bool fitted=false;
        void Fit(double width)
        {
            if(fitted && narrow==(width<945) && compact==(width<1040))return;
            narrow=width<945;compact=width<1040;fitted=true;
            rail.Width=compact?79:218;
            rail.Padding=Pad(compact?10:14,22);
            bottom.Content=NavLine("\uE713","Настройки",false);bottom.Padding=Pad(compact?4:12,11);
            searchBox.Width=narrow?175:235;
            main.Margin=new Thickness(narrow?18:26,21,narrow?16:24,0);
            Render();
        }
        fitForTest=Fit;
        SizeChanged+=(_,e)=>Fit(e.NewSize.Width);
        if(!demo){
            StartDiscovery();
            Loaded+=async (_,_)=>await Refresh(false);
            Closing+=(_,e)=>{
                if(jobs.Count>0 && MessageBox.Show(this,"Прервать загрузки и закрыть Бульбу? Уже запущенные установщики останутся открыты.","Загрузки",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)e.Cancel=true;
            };
            Closed+=(_,_)=>lifetime.Cancel();
            Activated+=(_,_)=>{ if(!fetching && jobs.Count==0 && detail==null){Scan();Render();} };
        }
        Fit(Width);
    }
    UIElement NavLine(string icon,string title,bool active)
    {
        string color=active?Gold:"D3DACD";
        var line=new DockPanel();
        var mark=Glyph(icon,18,color);mark.HorizontalAlignment=HorizontalAlignment.Center;
        if(!compact)mark.Margin=new Thickness(0,0,13,0);
        Add(line,mark);
        if(!compact)line.Children.Add(Text(title,14,color,true));else ToolTipService.SetToolTip(line,title);
        return line;
    }
    static readonly string[] pages=["Каталог","Установлено","Обновления","Загрузки","Настройки"];
    static readonly string[] symbols=["\uE80F","\uE8B7","\uE895","\uE896"];
    void Navigation()
    {
        menu.Children.Clear();
        var logo=Logo("bulba",compact?45:50);var brand=Row(logo);
        brand.Margin=new Thickness(compact?5:6,0,0,30);
        if(!compact)brand.Children.Add(new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,0,0),
            Children={Text("Бульба",21,White,true),Text("LAUNCHER",10,Green,true)}});
        menu.Children.Add(brand);
        for(int i=0;i<4;i++){
            int idx=i;
            var row=(DockPanel)NavLine(symbols[i],pages[i],tab==i);
            int count=i==2?apps.Count(x=>Library.Update(Latest(x),Here(x))):i==3?jobs.Count:0;
            if(count>0 && !compact){
                var number=Box(Text(count.ToString(),11,"2D280D",true),Gold,9,Pad(6,1));
                DockPanel.SetDock(number,Dock.Right);row.Children.Insert(0,number);
            }
            var b=Btn(row,()=>ShowTab(idx),false,compact?pages[i]:null);
            b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=Pad(compact?4:12,12);
            b.Background=tab==i?Ink("3D422D"):Brushes.Transparent;
            b.Margin=new Thickness(0,0,0,5);menu.Children.Add(b);
        }
    }
    internal void ShowTab(int n)
    {
        tab=n;detail=null;selected=null;search.Clear();Render(true);scroll.ScrollToTop();
    }
    internal void OpenDetails(string id)
    {
        detail=id;
        var a=apps.Single(x=>x.Id==id);selected=Latest(a);edition=Here(a)?.Edition is {Length:>0} ed?ed:"complete";
        _=CheckProject(a);
        Render(true);scroll.ScrollToTop();
    }
    Package? Latest(AppInfo app)=>releases.GetValueOrDefault(app.Id)?.FirstOrDefault();
    Installed? Here(AppInfo app)=>installed.GetValueOrDefault(app.Id);
    void Scan(bool refreshIcons=false){
        foreach(var app in apps){
            if(app.AndroidOnly || app.Discovered)continue;
            try {installed[app.Id]=library.Find(app.Id);}
            catch(Exception e){installed.Remove(app.Id);errors[app.Id]=e.Message;}
            icons.Update(app.Id,Here(app),refreshIcons);
        }
    }
    async Task Refresh(bool force=true)
    {
        if(fetching || demo)return;
        fetching=true;sync.IsEnabled=false;
        var syncProjects=SyncProjects(force);
        Scan(refreshIcons:true);Render();
        try{
            await Task.WhenAll(apps.Where(a=>!a.AndroidOnly && !a.Discovered).Select(async a=>{
                try{
                    var result=await Releases.List(a,library.Preview,lifetime.Token);
                    if(result.Length>0)releases[a.Id]=result;
                    else releases.Remove(a.Id);
                    errors.Remove(a.Id);
                }
                catch(Exception e){errors[a.Id]=e is HttpRequestException?"GitHub недоступен. Проверьте подключение.":e.Message;}
            }));
            await syncProjects;
        }finally{
            fetching=false;sync.IsEnabled=true;
            if(detail!=null && !jobs.ContainsKey(detail))selected=Latest(apps.Single(x=>x.Id==detail));
            Render();
        }
    }
    void Render(bool animate=false)
    {
        Navigation();pageTitle.Text=detail==null?pages[tab]:"Приложение";
        counters.Clear();tracks.Clear();body.Children.Clear();
        if(detail!=null)Details(apps.Single(x=>x.Id==detail));
        else if(tab==4) Preferences();
        else Catalog();
        if(animate && SystemParameters.ClientAreaAnimation && !demo)
            body.BeginAnimation(OpacityProperty,new DoubleAnimation(.55,1,TimeSpan.FromMilliseconds(145)){FillBehavior=FillBehavior.Stop});
    }
}
