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
    const string Gold="FFD47E", Green="B5E7A8", White="F4F7F1", Dim="A6B7AE", Surface="202C27", Bg="121C19";
    const string Line="32413A", Accent="304D39";
    const int Home=0, InstalledPage=1, Updates=2, Downloads=3, Settings=4, Sources=5, History=6;
    int platform, columns;
    double previousOffset;
    bool switching;
    readonly StackPanel footer=new();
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
    readonly TextBlock pageTitle=Text("",25,White,true);
    readonly Button sync;
    readonly Border searchBox;
    readonly bool demo;
    int tab=Home;
    Action<double,double>? fitForTest;
    bool narrow,compact,shortWindow,fetching;
    string? detail;
    string edition="complete";
    Package? selected;
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr wnd,int key,ref int value,int size);

    static readonly ControlTemplate pill=(ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
          <Border x:Name="fill" CornerRadius="11" Background="{TemplateBinding Background}" RenderTransformOrigin=".5,.5" BorderThickness="{TemplateBinding BorderThickness}" BorderBrush="{TemplateBinding BorderBrush}">
            <Grid>
              <Border x:Name="glow" CornerRadius="10" Background="White" Opacity="0"/>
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
            Padding=Pad(14,9),Background=Ink(primary?Gold:"32433B"),BorderBrush=Brushes.Transparent,BorderThickness=new(1)};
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
        Title="Бульба  ·  Проекты BYlbyshik"; Icon=Mascot;
        Background=Ink(Bg); Foreground=Ink(White); FontFamily=new("Segoe UI Variable Text, Segoe UI");FontSize=14;
        Width=Math.Min(1250,SystemParameters.WorkArea.Width-36); Height=Math.Min(850,SystemParameters.WorkArea.Height-35);
        MinWidth=660;MinHeight=485;WindowStartupLocation=WindowStartupLocation.CenterScreen;UseLayoutRounding=true;
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        SourceInitialized+=(_,_)=>{int value=1;DwmSetWindowAttribute(new WindowInteropHelper(this).Handle,20,ref value,4);};
        var left=new DockPanel();
        rail=Box(left,"18241F",0);rail.BorderBrush=Ink("293831");rail.BorderThickness=new Thickness(0,0,1,0);Add(root,rail);
        Add(left,footer,Dock.Bottom);left.Children.Add(menu);
        var main=new DockPanel{MaxWidth=1520};
        root.Children.Add(main);Content=root;
        var tools=new DockPanel{Margin=new Thickness(0,0,0,19)};
        Add(main,tools,Dock.Top);
        sync=Btn(Mark("refresh",18,White),async()=>await Refresh(),false,"Обновить каталог и проверить версии");
        sync.Width=sync.Height=41;sync.Padding=new Thickness(0);sync.Margin=new Thickness(10,0,0,0);
        sync.Background=Ink(Surface);sync.BorderBrush=Ink(Line);Add(tools,sync,Dock.Right);
        var holder=new DockPanel();
        var mag=Mark("search");mag.Margin=new Thickness(0,0,9,0);Add(holder,mag);
        var hint=Text("Поиск по проектам",13,Dim);
        var key=Box(Text("Ctrl + F",11,Dim),Bg,6,Pad(7,3));key.VerticalAlignment=VerticalAlignment.Center;
        var clear=Btn(Mark("clear",15),()=>{search.Clear();search.Focus();},false,"Очистить поиск");
        clear.Padding=new Thickness(4);clear.Background=Brushes.Transparent;clear.Visibility=Visibility.Collapsed;
        Add(holder,clear,Dock.Right);Add(holder,key,Dock.Right);
        AutomationProperties.SetName(search,hint.Text);
        holder.Children.Add(new Grid{Children={hint,search}});
        searchBox=Box(holder,Surface,12,new Thickness(13,0,9,0));searchBox.Height=41;
        searchBox.BorderThickness=new Thickness(1);searchBox.BorderBrush=Ink(Line);
        searchBox.MouseLeftButtonDown+=(_,_)=>search.Focus();
        search.GotKeyboardFocus+=(_,_)=>searchBox.BorderBrush=Ink(Green);
        search.LostKeyboardFocus+=(_,_)=>searchBox.BorderBrush=Ink(Line);
        Add(tools,searchBox,Dock.Right);tools.Children.Add(pageTitle);
        scroll.Resources.Add(typeof(ScrollBar),XamlReader.Parse("""
            <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ScrollBar">
              <Setter Property="Width" Value="10"/>
              <Setter Property="Template"><Setter.Value>
                <ControlTemplate TargetType="ScrollBar">
                  <Track x:Name="PART_Track" IsDirectionReversed="True" Focusable="False">
                    <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType="Thumb">
                      <Border Background="#475E51" CornerRadius="2" Width="4" Margin="1,1,0,1" MinHeight="16"/>
                    </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
                  </Track>
                </ControlTemplate>
              </Setter.Value></Setter>
            </Style>
            """));
        scroll.Content=body;main.Children.Add(scroll);
        scroll.SizeChanged+=(_,e)=>{if(openText!=null)openText.MaxHeight=Math.Max(180,e.NewSize.Height-155);};
        search.TextChanged+=(_,_)=>{
            bool empty=search.Text.Length==0;
            hint.Visibility=empty?Visibility.Visible:Visibility.Collapsed;
            key.Visibility=empty && !narrow?Visibility.Visible:Visibility.Collapsed;
            clear.Visibility=empty?Visibility.Collapsed:Visibility.Visible;
            if(switching)return;
            if(!empty){
                if(tab is not (Sources or History))tab=Home;
                CloseSource();detail=null;selected=null;
            }
            Render();scroll.ScrollToTop();
        };
        PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape){
                if(sourceApp!=null)SourceBack();
                else if(detail!=null)BackToList();
                else if(search.Text!="")search.Clear();
                else ShowTab(Home);
                e.Handled=true;
            }
            if(e.Key==Key.F && Keyboard.Modifiers==ModifierKeys.Control){search.Focus();search.SelectAll();e.Handled=true;}
        };
        void Fit(double width,double height)
        {
            bool small=width<960, iconsOnly=width<1050;
            double available=width-(iconsOnly?78:216)-(small?44:68);
            int count=Math.Clamp((int)(available/291),1,4);
            if(columns==count && narrow==small && compact==iconsOnly && shortWindow==(height<545))return;
            shortWindow=height<545;
            narrow=small;compact=iconsOnly;columns=count;
            rail.Width=compact?78:216;
            rail.Padding=Pad(compact?11:15,shortWindow?10:19);
            key.Visibility=search.Text.Length==0 && !narrow?Visibility.Visible:Visibility.Collapsed;
            searchBox.Width=narrow?205:302;
            main.Margin=new Thickness(narrow?17:28,20,narrow?17:28,0);
            Render();
        }
        fitForTest=Fit;
        SizeChanged+=(_,e)=>Fit(e.NewSize.Width,e.NewSize.Height);
        if(!demo){
            StartDiscovery();
            Loaded+=async (_,_)=>await Refresh(false);
            Closing+=(_,e)=>{
                if(jobs.Count>0 && MessageBox.Show(this,"Прервать загрузки и закрыть Бульбу? Уже запущенные установщики останутся открыты.","Загрузки",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)e.Cancel=true;
            };
            Closed+=(_,_)=>lifetime.Cancel();
            Activated+=(_,_)=>{ if(!fetching && jobs.Count==0 && detail==null && sourceApp==null){Scan();Render();} };
        }
        Fit(Width,Height);
    }
    static readonly string[] pages=["Главная","Установлено","Обновления","Загрузки","Настройки","Исходный код","Релизы"];
    static readonly string[] symbols=["home","installed","refresh","download","","code","release"];
    void Navigation()
    {
        menu.Children.Clear();footer.Children.Clear();
        var brand=Row(Logo("bulba",compact?42:46));
        if(!compact)brand.Children.Add(new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,0,0),
            Children={Text("Бульба",21,White,true),Text("BYlbyshik",12,Dim)}});
        var logo=Btn(brand,()=>ShowTab(Home),false,"Бульба · Главная");
        logo.Background=Brushes.Transparent;logo.Padding=Pad(4,1);logo.Margin=new Thickness(0,0,0,shortWindow?9:25);
        logo.HorizontalContentAlignment=compact?HorizontalAlignment.Center:HorizontalAlignment.Left;
        menu.Children.Add(logo);
        void Nav(int i,StackPanel group){
            bool active=tab==i;
            string color=active?Green:"CFDAD3";
            var row=new DockPanel();
            var icon=i==Settings?(FrameworkElement)Glyph("\uE713",18,color):Mark(symbols[i],19,color);
            icon.HorizontalAlignment=HorizontalAlignment.Center;
            Add(row,icon);
            if(!compact){
                int count=i==Updates?apps.Count(x=>Library.Update(Latest(x),Here(x))):i==Downloads?jobs.Count:0;
                if(count>0)Add(row,Box(Text(count.ToString(),11,Bg,true),Gold,9,Pad(6,1)),Dock.Right);
                var title=Text(pages[i],14,color,active);title.Margin=new Thickness(13,0,0,0);row.Children.Add(title);
            }
            var b=Btn(row,()=>ShowTab(i),false,compact?pages[i]:null);
            AutomationProperties.SetName(b,pages[i]);b.Height=shortWindow?38:43;
            b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=Pad(compact?4:13,0);
            b.Background=active?Ink(Accent):Brushes.Transparent;
            b.Margin=new Thickness(0,0,0,4);group.Children.Add(b);
        }
        Nav(Home,menu);Nav(Sources,menu);Nav(History,menu);
        menu.Children.Add(new Border{Height=1,Background=Ink(Line),Margin=new Thickness(9,12,9,15)});
        Nav(InstalledPage,menu);Nav(Updates,menu);Nav(Downloads,menu);
        Nav(Settings,footer);
        if(!compact && !shortWindow){
            var foot=new DockPanel();
            Add(foot,Mark("external",14),Dock.Right);
            foot.Children.Add(Text("BYlbyshik на GitHub",12,Dim));
            var profile=Btn(foot,()=>Visit("https://github.com/BYlbyshik"));
            profile.Background=Brushes.Transparent;profile.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            footer.Children.Add(profile);
        }
    }
    internal void ShowTab(int n)
    {
        CloseSource();tab=n;detail=null;selected=null;platform=0;
        switching=true;search.Clear();switching=false;
        Render(true);scroll.ScrollToTop();
    }
    void BackToList()
    {
        detail=null;selected=null;Render(true);scroll.ScrollToVerticalOffset(previousOffset);
    }
    internal void OpenDetails(string id,Package? version=null)
    {
        previousOffset=scroll.VerticalOffset;
        detail=id;
        var a=apps.Single(x=>x.Id==id);selected=version??Latest(a);edition=Here(a)?.Edition is {Length:>0} ed?ed:"complete";
        if(tab!=Home || platform!=2)_=CheckProject(a);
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
        if(SystemParameters.ClientAreaAnimation){
            var spin=new RotateTransform();
            var arrow=(FrameworkElement)sync.Content;
            arrow.RenderTransformOrigin=new Point(.5,.5);arrow.RenderTransform=spin;
            spin.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(0,360,TimeSpan.FromSeconds(1.15)){RepeatBehavior=RepeatBehavior.Forever});
        }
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
            ((FrameworkElement)sync.Content).RenderTransform=Transform.Identity;
            if(detail!=null && !jobs.ContainsKey(detail))
                selected=releases.GetValueOrDefault(detail)?.FirstOrDefault(p=>p.Tag==selected?.Tag)??Latest(apps.Single(x=>x.Id==detail));
            Render();
        }
    }
    void Render(bool animate=false)
    {
        Navigation();pageTitle.Text=sourceApp!=null?pages[Sources]:detail==null?pages[tab]:"О проекте";
        counters.Clear();tracks.Clear();body.Children.Clear();
        if(sourceApp!=null)SourceBrowser(sourceApp);
        else if(detail!=null)Details(apps.Single(x=>x.Id==detail));
        else if(tab==Settings)Preferences();
        else if(tab==Sources)Repositories();
        else if(tab==History)ReleaseHistory();
        else Catalog();
        if(animate && SystemParameters.ClientAreaAnimation && !demo)
            body.BeginAnimation(OpacityProperty,new DoubleAnimation(.55,1,TimeSpan.FromMilliseconds(145)){FillBehavior=FillBehavior.Stop});
    }
}
