using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using Microsoft.Win32;
using System.IO;
using System.Diagnostics;
using static Bulba.Art;

namespace Bulba;

sealed partial class StoreWindow
{
    static string SizeLabel(long bytes)=> bytes<1048576 ? $"{bytes/1024d:0} КБ" : $"{bytes/1048576d:0.#} МБ";
    static string Category(AppInfo app)=>app.Discovered?"Проект на GitHub":app.Id switch{"orbit"=>"Система и общение","aura"=>"Музыка","im"=>"Игры","boxes"=>"Организация","disk"=>"Инструменты","noxis"=>"Файлы и общение","sigil"=>"Узоры и коды",_=>"Система"};
    static string Edition(string key)=>key switch{"launcher"=>"Orbit Launcher","messenger"=>"Orbit Messenger",_=>"Orbit Complete"};
    static TextBlock TitleLine(string text)
    {
        var title=Text(text,19,White,true);title.Margin=new Thickness(0,19,0,12);return title;
    }
    void Banner()
    {
        var grid=new Grid{Height=narrow?195:218,ClipToBounds=true};
        var mist=new LinearGradientBrush(Colors.Transparent,Colors.White,0);mist.GradientStops.Add(new GradientStop(Colors.White,.18));
        grid.Children.Add(new Image{Source=Landscape,OpacityMask=mist,HorizontalAlignment=HorizontalAlignment.Right,
            VerticalAlignment=VerticalAlignment.Bottom,Height=narrow?179:218});
        var fade=new LinearGradientBrush{StartPoint=new(0,0),EndPoint=new(1,0)};
        fade.GradientStops.Add(new(Color("354629"),0));fade.GradientStops.Add(new(Color("354629"),narrow?.38:.40));
        fade.GradientStops.Add(new(Color("00354629"),narrow?.59:.63));
        grid.Children.Add(new Border{Background=fade});
        var stack=new StackPanel{Margin=new Thickness(narrow?21:30,0,0,0),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};
        stack.Children.Add(Text("BYLBYSHIK    /    WINDOWS",11,"D6E99F",true));
        var title=Text("Всё под рукой",narrow?28:35,"FFFAE3",true);title.Margin=new Thickness(0,5,0,5);stack.Children.Add(title);
        var count=apps.Count(a=>a.Id!="bulba" && Here(a)!=null);
        stack.Children.Add(Text($"Всего в каталоге {apps.Length}    ·    Установлено {count}",14,"D1DABD"));
        var b=Btn("Выбрать версию Orbit   →",()=>OpenDetails("orbit"),true);b.Margin=new Thickness(0,19,0,0);
        b.HorizontalAlignment=HorizontalAlignment.Left;b.Padding=Pad(18,10);stack.Children.Add(b);
        var touch=new Border{Background=Brushes.Transparent,HorizontalAlignment=HorizontalAlignment.Right,
            Width=narrow?198:284,Cursor=Cursors.Hand,ToolTip="Погладить котёнка"};
        var heart=new Image{Source=PopHeart,IsHitTestVisible=false,Width=36,Height=36,VerticalAlignment=VerticalAlignment.Center,
            Margin=new Thickness(0,0,narrow?156:196,0),Opacity=0};
        var lift=new TranslateTransform();
        heart.RenderTransform=lift;touch.Child=heart;
        touch.MouseLeftButtonDown+=(_,e)=>{
            e.Handled=true;
            if(!SystemParameters.ClientAreaAnimation)return;
            var duration=TimeSpan.FromMilliseconds(790);
            lift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(28,-74,duration){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
            var beat=new DoubleAnimationUsingKeyFrames{Duration=duration,FillBehavior=FillBehavior.Stop};
            beat.KeyFrames.Add(new LinearDoubleKeyFrame(0,TimeSpan.Zero));
            beat.KeyFrames.Add(new LinearDoubleKeyFrame(1,TimeSpan.FromMilliseconds(140)));
            beat.KeyFrames.Add(new LinearDoubleKeyFrame(1,TimeSpan.FromMilliseconds(480)));
            beat.KeyFrames.Add(new LinearDoubleKeyFrame(0,duration));
            heart.BeginAnimation(OpacityProperty,beat);
        };
        grid.Children.Add(touch);
        grid.Children.Add(stack);
        var wrapper=Box(grid,"354629",24);wrapper.Background=Blend("354629","996737",12);
        wrapper.SizeChanged+=(_,e)=>wrapper.Clip=new RectangleGeometry(new Rect(e.NewSize),24,24);
        body.Children.Add(wrapper);
    }
    void Catalog()
    {
        string filter=search.Text.Trim();
        if(tab==0 && filter.Length==0)Banner();
        var rows=apps.Where(a=> tab switch{
            0=>(a.Name+" "+a.Id+" "+a.Repo+" "+a.Description+" "+Category(a)+(a.AndroidOnly?" Android APK":a.Android==null?" Windows":" Windows Android")+(a.Id=="orbit"?" Messenger Launcher Complete Мессенджер Лаунчер":""))
                     .Contains(filter,StringComparison.CurrentCultureIgnoreCase),
            1=>Here(a)!=null && a.Id!="bulba", 2=>Library.Update(Latest(a),Here(a)),
            _=>jobs.ContainsKey(a.Id)||messages.ContainsKey(a.Id)
        }).ToArray();
        if(tab==0)body.Children.Add(TitleLine(filter==""?"Приложения":"Результаты поиска"));
        var canUpdate=rows.Where(a=>!jobs.ContainsKey(a.Id) && (Here(a)?.Managed==true || a.Id is "orbit" or "bulba" or "noxis")).ToArray();
        if(tab==2 && canUpdate.Length>0)
        {
            var updateAll=Btn("Обновить через Бульбу  ·  "+canUpdate.Length,()=> {
                foreach(var a in canUpdate)
                    Start(a,Latest(a)!,Here(a)?.Edition??"complete");
                ShowTab(3);
            },true);
            updateAll.HorizontalAlignment=HorizontalAlignment.Left;updateAll.Margin=new Thickness(0,0,0,14);body.Children.Add(updateAll);
        }
        if(discoveryWarning!=null && tab==0)body.Children.Add(Copy(discoveryWarning,13,Gold));
        if(errors.Count!=0 && tab is 0 or 2){
            var note=Copy(errors.Values.First(),13,Gold);note.Margin=new Thickness(0,2,0,12);body.Children.Add(note);
        }
        if(rows.Length==0){
            string info=tab switch{0=>"Ничего не найдено",1=>"Здесь появятся установленные приложения",2=>fetching?"Проверяем GitHub…":
                errors.Count>0?"Не все приложения удалось проверить":"Все приложения обновлены",_=>"Пока нет загрузок"};
            body.Children.Add(new Image{Source=Purr,Width=190,Height=142,Margin=new Thickness(0,30,0,0)});
            var empty=Text(info,18,Dim,true);empty.Margin=new Thickness(0,16,0,26);empty.HorizontalAlignment=HorizontalAlignment.Center;body.Children.Add(empty);
            return;
        }
        var grid=new Grid{Margin=new Thickness(-6,-6,-6,16)};
        int columns=narrow || tab==3?1:2;
        for(int i=0;i<columns;i++)grid.ColumnDefinitions.Add(new ColumnDefinition());
        for(int i=0;i<rows.Length;i++){
            if(i%columns==0)grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            var tile=Tile(rows[i]);Grid.SetColumn(tile,i%columns);Grid.SetRow(tile,i/columns);grid.Children.Add(tile);
        }
        body.Children.Add(grid);
    }
    UIElement Tile(AppInfo a)
    {
        var p=Latest(a);var here=Here(a);bool upgrade=Library.Update(p,here);bool busy=jobs.ContainsKey(a.Id);
        var line=new DockPanel{LastChildFill=true};
        var icon=Logo(a.Id,53);icon.Margin=new Thickness(0,0,15,0);Add(line,icon);
        bool external=here!=null && !here.Managed && a.Id is not ("orbit" or "bulba" or "noxis");
        var right=Btn(a.Discovered || a.AndroidOnly?"Подробнее":busy?"Загрузка":a.Id=="bulba" && !upgrade?"Подробнее":a.Id=="orbit"?"Выбрать":upgrade?external?"В приложении":"Обновить":here!=null?"Открыть":"Установить",
            ()=>{if(here!=null && !upgrade && !busy && a.Id is not ("orbit" or "bulba"))Run(here.Path);else OpenDetails(a.Id);});
        right.Margin=new Thickness(8,0,0,0);right.Padding=Pad(12,8);Add(line,right,Dock.Right);
        var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        text.Children.Add(Text(a.Name,17,White,true));
        string small=here!=null?here.Edition!=""?Edition(here.Edition):"Установлено":Category(a);
        var label=Text(small,12,here!=null?Green:Dim);label.Margin=new Thickness(0,3,0,0);text.Children.Add(label);
        line.Children.Add(text);
        var tile=new StackPanel{VerticalAlignment=VerticalAlignment.Center};tile.Children.Add(line);
        var caption=new DockPanel{Margin=new Thickness(0,13,0,0)};
        var size=Text(a.AndroidOnly?"":p!=null?SizeLabel(p.Bytes):fetching?"Проверка…":"",12,Dim);
        Add(caption,size,Dock.Right);
        var version=Text(a.Discovered?"BYlbyshik/"+a.Repo:a.AndroidOnly?"Только Android":p!=null ? (p.Preview && !p.Version.IsPrerelease?"Beta   ·   ":"")+p.Version.ToNormalizedString():here?.Version??"GitHub Releases",12,p?.Preview==true?Gold:Dim);
        caption.Children.Add(version);
        if(busy)Progress(a,tile);
        else if(tab==3)tile.Children.Add(Copy(messages.GetValueOrDefault(a.Id)??"",13,Green));
        else tile.Children.Add(caption);
        var border=Box(tile,Surface,19,Pad(17,16));border.Margin=new Thickness(6);border.MinHeight=111;
        border.Cursor=Cursors.Hand;border.BorderBrush=Ink("333D33");border.BorderThickness=new Thickness(1);
        border.MouseEnter+=(_,_)=>border.BorderBrush=Ink("758969");
        border.MouseLeave+=(_,_)=>border.BorderBrush=Ink("333D33");
        border.MouseLeftButtonUp+=(_,e)=>{if(!right.IsMouseOver){OpenDetails(a.Id);e.Handled=true;}};
        return border;
    }
    void Progress(AppInfo a,StackPanel group)
    {
        tracks[a.Id]=new ProgressBar{Minimum=0,Maximum=1,Height=5,Foreground=Ink(Green),Background=Ink("485242"),
            Margin=new Thickness(0,14,0,6),BorderThickness=default};
        counters[a.Id]=Text("В очереди",13,Green);
        group.Children.Add(tracks[a.Id]);group.Children.Add(counters[a.Id]);
        PaintProgress(a.Id);
    }
    void PaintProgress(string id)
    {
        if(!speeds.TryGetValue(id,out var data) || !tracks.TryGetValue(id,out var progress))return;
        progress.Value=data.Bytes<0?1:(double)data.Bytes/data.Total;
        counters[id].Text=data.Bytes<0 ? id=="orbit"?"Завершите установку в окне Orbit":"Установка…" :
            $"{SizeLabel(data.Bytes)} из {SizeLabel(data.Total)}   ·   {SizeLabel((long)(data.Bytes/Math.Max(1,data.Time.Elapsed.TotalSeconds)))}/с";
    }
    void Details(AppInfo a)
    {
        var back=Btn("←  "+pages[tab],()=>ShowTab(tab));back.HorizontalAlignment=HorizontalAlignment.Left;body.Children.Add(back);
        var group=new StackPanel();
        var header=new DockPanel();
        var icon=Logo(a.Id,72,a.Id=="orbit"?edition:null);icon.Margin=new Thickness(0,0,20,0);Add(header,icon);
        var desc=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        desc.Children.Add(Text(a.Name,27,White,true));
        desc.Children.Add(Copy(a.Description));
        header.Children.Add(desc);group.Children.Add(header);
        var hero=Box(group,Surface,22,new Thickness(22));hero.Margin=new Thickness(0,16,0,0);body.Children.Add(hero);
        if(a.Discovered){ProjectInfo(a,group);return;}
        if(a.AndroidOnly){
            group.Children.Add(TitleLine("Доступно на Android"));
            group.Children.Add(Copy("Версии для Windows пока нет. Откройте Бульбу на телефоне или скопируйте ссылку на выпуск с APK."));
            var links=new WrapPanel{Margin=new Thickness(0,18,0,0)};
            links.Children.Add(Btn("Открыть выпуски  ↗",()=>Web(a),true));
            var copied=Copy("",13,Green);
            var copy=Btn("Скопировать ссылку",()=>{
                try {Clipboard.SetText(a.Releases);copied.Text="Ссылка скопирована";}
                catch(System.Runtime.InteropServices.COMException){copied.Text="Буфер обмена занят. Повторите попытку.";}
            });
            copy.Margin=new Thickness(8,0,0,0);links.Children.Add(copy);
            group.Children.Add(links);group.Children.Add(copied);
            return;
        }
        var here=Here(a);var busy=jobs.ContainsKey(a.Id);
        if(here!=null){ var status=Text((a.Id=="orbit"?Edition(here.Edition):"Установлено")+"   ·   "+here.Version,13,Green,true); status.Margin=new Thickness(0,16,0,0);group.Children.Add(status); }
        if(a.Id=="orbit"){
            group.Children.Add(TitleLine("Что установить"));
            var modes=new Grid();
            int index=0;
            foreach(var (id,name,sub) in new[]{("launcher","Launcher","Док, виджеты и игры"),("messenger","Messenger","Чаты, звонки и сети"),("complete","Complete","Все функции вместе")}){
                var stack=new StackPanel();
                var marks=Row(Logo("orbit",36,id));
                marks.HorizontalAlignment=HorizontalAlignment.Left;
                if(id=="complete"){
                    var chat=Logo("orbit",36,"messenger");
                    chat.Margin=new Thickness(5,0,0,0);
                    marks.Children.Add(chat);
                }
                var top=new Grid{Children={marks}};
                if(id==edition){
                    var tick=Glyph("\uE73E",15,Gold);
                    tick.HorizontalAlignment=HorizontalAlignment.Right;
                    top.Children.Add(tick);
                }
                stack.Children.Add(top);
                var title=Text(name,15,id==edition?Gold:White,true);title.Margin=new Thickness(0,8,0,2);
                stack.Children.Add(title);stack.Children.Add(Copy(sub,13));
                var button=Btn(stack,()=>{edition=id;Render();},false,name);
                button.Padding=new Thickness(13);button.Margin=new Thickness(0,0,8,0);button.VerticalAlignment=VerticalAlignment.Stretch;
                button.HorizontalContentAlignment=HorizontalAlignment.Stretch;button.IsEnabled=!busy;
                if(id==edition){button.BorderBrush=Ink(Gold);button.Background=Ink("47432A");}
                modes.ColumnDefinitions.Add(new ColumnDefinition());Grid.SetColumn(button,index++);modes.Children.Add(button);
            }
            group.Children.Add(modes);
            var help=Copy("Папку и ярлыки выберите в установщике Orbit. При смене редакции профиль сохраняется.",13);
            help.Margin=new Thickness(0,11,0,0);group.Children.Add(help);
        }else if(a.Id=="disk")group.Children.Add(Copy("Для запуска требуется .NET 8 Desktop Runtime x64.",13,Gold));
        if(a.Id=="noxis"){
            var note=Copy("Установщик NOXIS для Windows x64 предложит папку и ярлыки. Серверные сборки доступны отдельно на GitHub.",13);
            note.Margin=new Thickness(0,14,0,0);group.Children.Add(note);
        }
        if(a.Id is "im" or "aura"){
            var note=Copy(a.Id=="im"
                ?"Откройте ImLauncher после установки. В виджете Orbit можно будет выбрать сборку и сервер."
                :"Для запуска из музыкального виджета Orbit выберите полную установку AURA. Портативную версию можно открыть вручную.",13);
            note.Margin=new Thickness(0,14,0,0);group.Children.Add(note);
        }
        if(busy)Progress(a,group);
        var controls=new WrapPanel{Margin=new Thickness(-3,15,0,0)};
        void Action(string title,Action click,bool primary=false){
            var b=Btn(title,click,primary);b.Margin=new Thickness(3,3,3,3);controls.Children.Add(b);
        }
        if(releases.TryGetValue(a.Id,out var picks) && picks.Length>0 && !busy){
            selected??=picks[0];
            var versions=new ContextMenu();
            foreach(var pick in picks){
                var mi=new MenuItem{Header=pick.ToString(),IsChecked=pick==selected};mi.Click+=(_,_)=>{selected=pick;Render();};versions.Items.Add(mi);
            }
            var choice=Btn(selected.ToString()+"  ▾",()=>versions.IsOpen=true,false,"Доступные версии");
            choice.Margin=new Thickness(3);versions.PlacementTarget=choice;controls.Children.Add(choice);
            if(a.Id=="aura" && selected.AuraInstaller is {} setup && here?.Managed!=true){
                Action("Полная установка  ·  "+SizeLabel(setup.Bytes),()=>Start(a,setup,""),true);
                if(here==null)Action("Портативная  ·  "+SizeLabel(selected.Bytes),()=>Start(a,selected!,""));
            }
            else if(a.Id is not ("orbit" or "bulba" or "noxis") && here!=null && !here.Managed)
                Action("Открыть релизы",()=>Web(a),true);
            else if(a.Id!="bulba" || Library.Update(selected,here))
                Action((a.Id=="orbit"?"Продолжить":here==null?"Установить":Library.Update(selected,here)?"Обновить":"Установить заново")+"  ·  "+SizeLabel(selected.Bytes),
                    ()=>Start(a,selected!,edition),true);
        }else if(!busy)Action(fetching?"Проверка…":"Повторить проверку",async()=>await Refresh());
        if(busy && (!speeds.TryGetValue(a.Id,out var s) || s.Bytes>=0))Action("Отменить",()=>jobs.GetValueOrDefault(a.Id)?.Cancel());
        if(here!=null && !busy && a.Id!="bulba"){
            Action("Открыть",()=>Run(here.Path));
            if(a.Id=="orbit" && here.Edition=="complete"){
                var messenger=Path.Combine(Path.GetDirectoryName(here.Path)!,"Orbit Messenger.exe");
                if(File.Exists(messenger))Action("Чаты",()=>Run(messenger));
            }
            if(here.Managed)Action("Удалить",()=>Remove(a));
            else Action("Управление",()=>Process.Start(new ProcessStartInfo("ms-settings:appsfeatures"){UseShellExecute=true}));
        }
        if(!busy && library.Previous.Any(old=>Path.GetFileName(old.Path)==Library.Exe(a.Id))){
            Action("Старые версии…",()=>{
                if(MessageBox.Show(this,"Переместить предыдущие версии "+a.Name+" в корзину? Текущая установка сохранится.","Освободить место",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                try{messages[a.Id]="Удалено старых версий · "+library.Clean(a.Id);Render();}catch(Exception e){MessageBox.Show(this,e.Message,Title);}
            });
        }
        group.Children.Add(controls);
        if(messages.TryGetValue(a.Id,out var result))group.Children.Add(Copy(result,14,Green));
        if(errors.TryGetValue(a.Id,out var err))group.Children.Add(Copy(err,14,Gold));
        body.Children.Add(TitleLine("О выпуске"));
        if(selected!=null)body.Children.Add(Copy(selected.Notes.Length>0 ? selected.Notes : "Версия "+selected.Version.ToNormalizedString()+" для Windows x64"));
        var link=Btn("Репозиторий  ↗",()=>Web(a));link.Margin=new Thickness(0,14,0,20);
        link.HorizontalAlignment=HorizontalAlignment.Left;body.Children.Add(link);
    }
    void Preferences()
    {
        body.Children.Add(TitleLine("Установка приложений"));
        body.Children.Add(Copy(library.Folder));
        var choose=Btn("Изменить папку",()=>{
            var picker=new OpenFolderDialog{Title="Папка для новых установок"};
            if(picker.ShowDialog(this)!=true)return;
            library.Folder=picker.FolderName;Save();Render();
        });
        choose.HorizontalAlignment=HorizontalAlignment.Left;choose.Margin=new Thickness(0,10,0,10);body.Children.Add(choose);
        void Flag(string label,bool value,Action<bool> apply,bool enabled=true)
        {
            var box=new CheckBox{Content=Text(label),IsEnabled=enabled,IsChecked=value,Margin=new Thickness(0,7,0,7)};
            box.Click+=(_,_)=>{apply(box.IsChecked==true);Save();};body.Children.Add(box);
        }
        Flag("Создавать ярлыки на рабочем столе",library.Desktop,v=>library.Desktop=v);
        Flag("Показывать тестовые версии",library.Preview,v=>{library.Preview=v;releases.Clear();_=Refresh();},!fetching);
        body.Children.Add(Copy("ImLauncher пока доступен только в бета-версии. Для Orbit папка и ярлыки выбираются отдельно."));
        body.Children.Add(TitleLine("Бульба для Windows"));
        body.Children.Add(Tile(apps.Single(x=>x.Id=="bulba")));
        body.Children.Add(Copy("Проверяем размер и контрольную сумму каждого файла по данным GitHub Releases. Установки запускаются только по вашему выбору.",13));
    }
    void Save(){try{library.Save();}catch(Exception e){MessageBox.Show(this,e.Message,Title);}}
    void Web(AppInfo a,bool project=false){try{Process.Start(new ProcessStartInfo(project?"https://github.com/BYlbyshik/"+a.Repo:a.Releases){UseShellExecute=true});}catch(Exception e){MessageBox.Show(this,e.Message,Title);}}
    void Run(string file){try{Library.Launch(file);}catch(Exception e){MessageBox.Show(this,e.Message,Title);}}
    void Remove(AppInfo a)
    {
        if(MessageBox.Show(this,"Переместить папку текущей версии "+a.Name+" в корзину?","Удаление",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        try{library.Remove(a.Id);messages.Remove(a.Id);Scan();Render();}
        catch(Exception e){MessageBox.Show(this,e.Message,Title);}
    }
    string? restart;
    async void Start(AppInfo a,Package p,string mode)
    {
        if(demo || a.AndroidOnly || jobs.ContainsKey(a.Id))return;
        using var request=CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        jobs.Add(a.Id,request);messages.Remove(a.Id);errors.Remove(a.Id);Render();
        try{
            await downloads.WaitAsync(request.Token);
            try{
                var watch=Stopwatch.StartNew();
                var progress=new Progress<long>(read=>{
                    if(jobs.GetValueOrDefault(a.Id)!=request)return;
                    speeds[a.Id]=(read,p.Bytes,watch);
                    if(read<0)Render();else PaintProgress(a.Id);
                });
                messages[a.Id]=a.Discovered ? await SaveProject(a,p,progress,request.Token) : await library.Install(a,p,mode,progress,request.Token);
                if(a.Id=="bulba")restart=library.Apps[a.Id].Path;
            }finally{downloads.Release();}
        }
        catch(OperationCanceledException){messages[a.Id]=request.IsCancellationRequested?"Загрузка отменена":"Сервер не ответил вовремя.";}
        catch(Exception e){messages[a.Id]="Не удалось установить. "+e.Message;}
        finally{
            jobs.Remove(a.Id);speeds.Remove(a.Id);
            if(!lifetime.IsCancellationRequested){
                Scan();Render();
                if(jobs.Count==0 && restart!=null){
                    try{Library.Launch(restart);Close();}catch(Exception e){restart=null;MessageBox.Show(this,e.Message,Title);}
                }
            }
        }
    }
}
