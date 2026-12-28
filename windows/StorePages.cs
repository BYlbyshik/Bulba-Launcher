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
        int height=narrow?195:columns>=4?266:228;
        var grid=new Grid{Height=height,ClipToBounds=true};
        var art=new Image{Source=Landscape,HorizontalAlignment=HorizontalAlignment.Right,
            Height=height,Width=height*3,Stretch=Stretch.Fill,IsHitTestVisible=false};
        RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.HighQuality);
        var mist=new LinearGradientBrush(Colors.Transparent,Colors.White,0);
        mist.GradientStops.Add(new GradientStop(Colors.White,.30));art.OpacityMask=mist;
        grid.Children.Add(art);
        var fade=new LinearGradientBrush{StartPoint=new(0,0),EndPoint=new(1,0)};
        fade.GradientStops.Add(new(Color("E00B3022"),0));fade.GradientStops.Add(new(Color("B40D3023"),.30));
        fade.GradientStops.Add(new(Color("000D3023"),narrow?.59:.66));
        grid.Children.Add(new Border{Background=fade});
        var stack=new StackPanel{Margin=new Thickness(narrow?21:32,0,0,0),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};
        var title=Text("Проекты BYlbyshik",narrow?25:35,"FFFAE9",true);
        title.FontWeight=FontWeights.Bold;stack.Children.Add(title);
        var sub=Copy(narrow?"Приложения, исходный код\nи история версий.":"Приложения для Windows и Android,\nисходный код и история версий.",narrow?13:15,"DCEDDD");
        sub.Margin=new Thickness(0,6,0,narrow?16:21);stack.Children.Add(sub);
        var arrow=Mark("arrow",16,"31240E");arrow.Margin=new Thickness(11,1,0,0);
        var code=Btn(Row(Text("Исходный код",14,"31240E",true),arrow),()=>ShowTab(Sources),true);
        code.HorizontalAlignment=HorizontalAlignment.Left;code.Padding=Pad(16,10);stack.Children.Add(code);
        var touch=new Border{Background=Brushes.Transparent,HorizontalAlignment=HorizontalAlignment.Right,
            Width=height*1.48,Cursor=Cursors.Hand,ToolTip="Погладить котёнка"};
        var heart=new Image{Source=PopHeart,IsHitTestVisible=false,Width=36,Height=36,VerticalAlignment=VerticalAlignment.Center,Opacity=0};
        var lift=new TranslateTransform();
        heart.RenderTransform=lift;touch.Child=heart;
        touch.MouseLeftButtonDown+=(_,e)=>{
            e.Handled=true;
            if(!SystemParameters.ClientAreaAnimation)return;
            var duration=TimeSpan.FromMilliseconds(790);
            lift.X=e.GetPosition(touch).X-touch.ActualWidth/2;
            lift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(28,-74,duration){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
            var beat=new DoubleAnimationUsingKeyFrames{Duration=duration,FillBehavior=FillBehavior.Stop};
            beat.KeyFrames.Add(new LinearDoubleKeyFrame(0,TimeSpan.Zero));
            beat.KeyFrames.Add(new LinearDoubleKeyFrame(1,TimeSpan.FromMilliseconds(140)));
            beat.KeyFrames.Add(new LinearDoubleKeyFrame(1,TimeSpan.FromMilliseconds(480)));
            beat.KeyFrames.Add(new LinearDoubleKeyFrame(0,duration));
            heart.BeginAnimation(OpacityProperty,beat);
        };
        grid.Children.Add(touch);grid.Children.Add(stack);
        var wrapper=Box(grid,"092319",22);wrapper.Background=Blend("14392A","061C11",0);
        wrapper.SizeChanged+=(_,e)=>wrapper.Clip=new RectangleGeometry(new Rect(e.NewSize),22,22);
        body.Children.Add(wrapper);
    }
    bool Matches(AppInfo a)
    {
        string system=(a.Windows!=null?" Windows":"")+(a.Android!=null?" Android APK":"");
        string editions=a.Id=="orbit"?" Messenger Launcher Complete Мессенджер Лаунчер":"";
        string text=$"{a.Name} {a.Id} {a.Repo} {a.Description} {Category(a)}{system}{editions} {github.Info(a.Repo)?.Language}";
        return text.Contains(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase);
    }
    bool OnPlatform(AppInfo a)=>platform switch{1=>a.Windows!=null,2=>a.Android!=null,_=>true};
    void Filters(int count,bool banner)
    {
        var line=new DockPanel{Margin=new Thickness(0,banner?22:0,0,15)};
        var filters=Row();
        string[] labels=["Все","Windows","Android"];
        for(int i=0;i<labels.Length;i++){
            int index=i;
            bool active=i==platform;
            string color=active?White:Dim;
            var content=Row();
            if(i!=0){
                var mark=Mark(i==1?"windows":"android",i==1?13:17,color);
                mark.Margin=new Thickness(0,0,7,0);content.Children.Add(mark);
            }
            content.Children.Add(Text(labels[i],13,color,active));
            var btn=Btn(content,()=>{platform=index;Render(true);});
            btn.Padding=Pad(narrow?10:14,6);btn.Background=active?Ink("395346"):Brushes.Transparent;
            System.Windows.Automation.AutomationProperties.SetName(btn,labels[i]);filters.Children.Add(btn);
        }
        Add(line,Box(filters,Surface,13,new Thickness(3)),Dock.Right);
        var label=Text(!banner?"Найдено":platform==0?"Все проекты":platform==1?"Для Windows":"Для Android",narrow?19:22,White,true);
        var total=Text(count.ToString(),15,Dim,true);total.Margin=new Thickness(10,3,0,0);
        line.Children.Add(Row(label,total));body.Children.Add(line);
    }
    void Notice(string? message)
    {
        if(string.IsNullOrEmpty(message))return;
        var note=Copy(message,13,Gold);note.Margin=new Thickness(0,1,0,12);body.Children.Add(note);
    }
    void Empty(string info)
    {
        body.Children.Add(new Image{Source=Purr,Width=190,Height=142,Margin=new Thickness(0,30,0,0)});
        var empty=Copy(info,17,Dim);empty.Margin=new Thickness(0,16,0,26);empty.HorizontalAlignment=HorizontalAlignment.Center;body.Children.Add(empty);
    }
    void Catalog()
    {
        bool banner=tab==Home && search.Text.Trim().Length==0;
        if(banner)Banner();
        var rows=apps.Where(a=> tab switch{
            Home=>OnPlatform(a) && Matches(a),
            InstalledPage=>Here(a)!=null && a.Id!="bulba",
            Updates=>Library.Update(Latest(a),Here(a)),
            _=>jobs.ContainsKey(a.Id)||messages.ContainsKey(a.Id)
        }).ToArray();
        if(tab==Home)Filters(rows.Length,banner);
        var canUpdate=rows.Where(a=>!jobs.ContainsKey(a.Id) && (Here(a)?.Managed==true || a.Id is "orbit" or "bulba" or "noxis")).ToArray();
        if(tab==Updates && canUpdate.Length>0)
        {
            var updateAll=Btn("Обновить всё  ·  "+canUpdate.Length,()=> {
                foreach(var a in canUpdate)
                    Start(a,Latest(a)!,Here(a)?.Edition??"complete");
                ShowTab(Downloads);
            },true);
            updateAll.HorizontalAlignment=HorizontalAlignment.Left;updateAll.Margin=new Thickness(0,0,0,14);body.Children.Add(updateAll);
        }
        if(tab==Home)Notice(discoveryWarning);
        if(tab is Home or Updates)Notice(errors.Values.FirstOrDefault());
        if(rows.Length==0){
            Empty(tab switch{Home=>"Ничего не найдено",InstalledPage=>"Здесь появятся установленные приложения",Updates=>fetching?"Проверяем GitHub…":
                errors.Count>0?"Не все приложения удалось проверить":"Все приложения обновлены",_=>"Пока нет загрузок"});
            return;
        }
        var grid=new Grid{Margin=new Thickness(-7,-7,-7,16)};
        int across=tab==Downloads?1:columns;
        for(int i=0;i<across;i++)grid.ColumnDefinitions.Add(new ColumnDefinition());
        for(int i=0;i<rows.Length;i++){
            if(i%across==0)grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            var tile=Tile(rows[i]);Grid.SetColumn(tile,i%across);Grid.SetRow(tile,i/across);grid.Children.Add(tile);
        }
        body.Children.Add(grid);
    }
    static Border PanelCard(UIElement child)
    {
        var card=Box(child,Surface,17,new Thickness(17));
        card.BorderThickness=new Thickness(1);card.BorderBrush=Ink(Line);
        return card;
    }
    static void Pressable(Border card,Action open)
    {
        card.Cursor=Cursors.Hand;
        card.MouseEnter+=(_,_)=>card.BorderBrush=Ink("638B71");
        card.MouseLeave+=(_,_)=>card.BorderBrush=Ink(Line);
        card.MouseLeftButtonUp+=(_,e)=>{open();e.Handled=true;};
    }
    static StackPanel Platforms(AppInfo a)
    {
        var result=Row();result.VerticalAlignment=VerticalAlignment.Top;
        void AddMark(string key,string name,int size)
        {
            var icon=Mark(key,size,"ACBEB2");icon.ToolTip=name;
            icon.Margin=new Thickness(8,3,0,0);result.Children.Add(icon);
        }
        if(a.Windows!=null)AddMark("windows","Windows",15);
        if(a.Android!=null)AddMark("android","Android",19);
        if(a.Windows==null && a.Android==null)AddMark("code","Исходный код",18);
        return result;
    }
    UIElement Tile(AppInfo a)
    {
        var p=Latest(a);var here=Here(a);bool upgrade=Library.Update(p,here);bool busy=jobs.ContainsKey(a.Id);
        bool mobile=tab==Home && platform==2;
        var line=new DockPanel();
        var icon=Logo(a.Id,48);icon.Margin=new Thickness(0,0,13,0);Add(line,icon);
        Add(line,Platforms(a),Dock.Right);
        var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        text.Children.Add(Text(a.Name,17,White,true));
        string small=here!=null && !mobile ? here.Edition!=""?Edition(here.Edition):"Установлено":Category(a);
        var label=Text(small,12,here!=null && !mobile?Green:Dim);label.Margin=new Thickness(0,2,0,0);text.Children.Add(label);
        line.Children.Add(text);
        var tile=new StackPanel();tile.Children.Add(line);
        string blurb=a.Id switch{
            "aura"=>"Музыкальная библиотека с эквалайзером и визуальными эффектами.",
            "noxis"=>"Файлы, переписка и обмен данными между устройствами.",
            "orbit"=>"Рабочий стол, мессенджер и общая сеть. Три редакции на выбор.",
            "bulba"=>"Единый центр приложений, исходного кода и обновлений.",
            _=>a.Description
        };
        var summary=Copy(blurb,13,"C2CFC6");
        summary.LineHeight=19;summary.Height=38;summary.Margin=new Thickness(0,12,0,15);
        tile.Children.Add(summary);
        var bottom=new DockPanel();
        bool external=here!=null && !here.Managed && a.Id is not ("orbit" or "bulba" or "noxis");
        string action=mobile?"Выпуски  ↗":busy?"Подробнее":a.Discovered || a.AndroidOnly || (a.Id=="bulba" && !upgrade)?"Подробнее":
            a.Id=="orbit"?"Выбрать":upgrade?external?"Подробнее":"Обновить":here!=null?"Открыть":"Установить";
        var right=Btn(Text(action,13,Green,true),()=>{
            if(mobile)Web(a);
            else if(here!=null && !upgrade && !busy && a.Id is not ("orbit" or "bulba"))Run(here.Path);
            else OpenDetails(a.Id);
        });
        right.Background=Ink(Accent);right.Margin=new Thickness(7,0,0,0);right.Padding=Pad(13,7);
        Add(bottom,right,Dock.Right);
        var caption=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        string version=mobile || a.AndroidOnly ? a.Id=="im"?"Android · Beta":a.Android!=null?"Android":"GitHub":
            p!=null?(p.Preview && !p.Version.IsPrerelease?"Beta   ·   ":"")+p.Version.ToNormalizedString():here?.Version??(fetching && !a.Discovered?"Проверка…":"GitHub");
        if(!mobile && !upgrade && here?.Version is {Length:>0} installedVersion)version=installedVersion;
        caption.Children.Add(Text(version,12,!mobile && p?.Preview==true?Gold:Dim));
        if(p!=null && !mobile && (here==null || upgrade || p.Version.ToNormalizedString()==here.Version))
            caption.Children.Add(Text(SizeLabel(p.Bytes),11,Dim));
        bottom.Children.Add(caption);tile.Children.Add(bottom);
        if(busy)Progress(a,tile);
        else if(tab==Downloads)tile.Children.Add(Copy(messages.GetValueOrDefault(a.Id)??"",13,Green));
        var border=PanelCard(tile);border.Margin=new Thickness(7);
        Pressable(border,()=>OpenDetails(a.Id));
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
        var back=Btn("←  "+pages[tab],BackToList);back.HorizontalAlignment=HorizontalAlignment.Left;body.Children.Add(back);
        var group=new StackPanel();
        var header=new DockPanel();
        var icon=Logo(a.Id,72,a.Id=="orbit"?edition:null);icon.Margin=new Thickness(0,0,20,0);Add(header,icon);
        var desc=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        desc.Children.Add(Text(a.Name,27,White,true));
        desc.Children.Add(Copy(a.Description));
        header.Children.Add(desc);group.Children.Add(header);
        group.Children.Add(ProjectActions(a));
        var hero=Box(group,Surface,22,new Thickness(22));hero.Margin=new Thickness(0,16,0,0);body.Children.Add(hero);
        if(a.Android!=null && (a.AndroidOnly || tab==Home && platform==2)){
            group.Children.Add(TitleLine(a.Id=="im"?"ImLauncher Beta для Android":"Доступно на Android"));
            group.Children.Add(Copy("Откройте Бульбу на телефоне или скопируйте ссылку на выпуски с APK."));
            var links=new WrapPanel{Margin=new Thickness(0,16,0,0)};
            links.Children.Add(CopyValue("Скопировать ссылку",a.Releases));
            group.Children.Add(links);
            return;
        }
        if(a.Discovered){ProjectInfo(a,group);return;}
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
        if(selected!=null){
            body.Children.Add(TitleLine("О выпуске "+selected.Version.ToNormalizedString()));
            body.Children.Add(Copy(selected.Notes.Length>0 ? PlainNotes(selected.Notes) : "Версия для Windows x64"));
            var link=Btn("Этот выпуск на GitHub  ↗",()=>Visit(a.Releases+"/tag/"+selected.Tag));link.Margin=new Thickness(0,14,0,20);
            link.HorizontalAlignment=HorizontalAlignment.Left;body.Children.Add(link);
        }
    }
    void Preferences()
    {
        var setup=new StackPanel();
        setup.Children.Add(Text("Установка приложений",18,White,true));
        var folder=Copy(library.Folder);folder.Margin=new Thickness(0,8,0,0);
        setup.Children.Add(folder);
        var choose=Btn("Изменить папку",()=>{
            var picker=new OpenFolderDialog{Title="Папка для новых установок"};
            if(picker.ShowDialog(this)!=true)return;
            library.Folder=picker.FolderName;Save();Render();
        });
        choose.HorizontalAlignment=HorizontalAlignment.Left;choose.Margin=new Thickness(0,10,0,10);setup.Children.Add(choose);
        void Flag(string label,bool value,Action<bool> apply,bool enabled=true)
        {
            var box=new CheckBox{Content=Text(label),IsEnabled=enabled,IsChecked=value,Margin=new Thickness(0,7,0,7)};
            box.Click+=(_,_)=>{apply(box.IsChecked==true);Save();};setup.Children.Add(box);
        }
        Flag("Создавать ярлыки на рабочем столе",library.Desktop,v=>library.Desktop=v);
        Flag("Показывать тестовые версии",library.Preview,v=>{library.Preview=v;releases.Clear();_=Refresh();},!fetching);
        setup.Children.Add(Copy("ImLauncher доступен в бета-версии. Папку и ярлыки для Orbit можно выбрать в его установщике.",13));
        body.Children.Add(PanelCard(setup));
        body.Children.Add(TitleLine("Бульба для Windows"));
        var about=apps.Single(x=>x.Id=="bulba");
        var current=Here(about);var row=new DockPanel();
        var logo=Logo("bulba",43);logo.Margin=new Thickness(0,0,14,0);Add(row,logo);
        Add(row,Btn(Library.Update(Latest(about),current)?"Обновить":"Подробнее",()=>OpenDetails(about.Id)),Dock.Right);
        row.Children.Add(Text("Версия "+current?.Version,16,Green,true));
        var card=PanelCard(row);card.Margin=new Thickness(0,0,0,12);body.Children.Add(card);
        body.Children.Add(Copy("Проверяем размер и контрольную сумму каждого файла по данным GitHub Releases. Установки запускаются только по вашему выбору.",13));
    }
    void Save(){try{library.Save();}catch(Exception e){MessageBox.Show(this,e.Message,Title);}}
    void Web(AppInfo a)=>Visit(a.Releases);
    void Visit(string url){try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch(Exception e){MessageBox.Show(this,e.Message,Title);}}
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
