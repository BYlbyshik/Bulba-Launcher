using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static Bulba.Art;

namespace Bulba;

sealed partial class StoreWindow
{
    readonly SourceReader sourceReader=new();
    AppInfo? sourceApp;
    string sourcePath="";
    string? sourceError;
    double sourceOffset;
    SourceReader.Listing? listing;
    CancellationTokenSource? loading;
    // Keep parent directory listings while drilling down. Files are never written to disk.
    readonly Dictionary<string,(SourceReader.Listing Listing,double Offset)> parents=[];
    TextBox? openText;

    static Button Link(string label,Action action,string icon,bool active=false)
    {
        string color=active?Green:White;
        var mark=Mark(icon,15,color);mark.Margin=new Thickness(0,0,8,0);
        var b=Btn(Row(mark,Text(label,13,color,true)),action);
        System.Windows.Automation.AutomationProperties.SetName(b,label);
        b.Background=Ink(active?Accent:"304038");b.Margin=new Thickness(0,0,7,6);
        b.Padding=Pad(12,8);return b;
    }
    static Button CopyValue(string title,string value)
    {
        var b=Link(title,()=>{},"copy");
        b.Click+=async (_,_)=>{
            if(!b.IsEnabled)return;
            var old=b.Content;b.IsEnabled=false;
            try{Clipboard.SetText(value);b.Content=Text("Скопировано",13,Green);}
            catch(System.Runtime.InteropServices.COMException){b.Content=Text("Буфер обмена занят",13,Gold);}
            await Task.Delay(1300);b.Content=old;b.IsEnabled=true;
        };
        return b;
    }
    WrapPanel ProjectActions(AppInfo a,bool list=false)
    {
        var links=new WrapPanel{Margin=new Thickness(0,16,0,0)};
        links.Children.Add(Link(list?"Файлы":"Исходный код",()=>OpenSource(a),"code",true));
        links.Children.Add(Link("GitHub",()=>Visit(a.Source),"external"));
        links.Children.Add(Link("Релизы",()=>Web(a),"release"));
        if(list)links.Children.Add(CopyValue("URL для Git",a.Source+".git"));
        return links;
    }
    void Repositories()
    {
        Notice(discoveryWarning);
        var rows=apps.Where(Matches).OrderByDescending(a=>github.Info(a.Repo)?.Pushed).ToArray();
        if(rows.Length==0){Empty("Проекты не найдены");return;}
        foreach(var a in rows){
            var header=new DockPanel();
            var icon=Logo(a.Id,41);icon.Margin=new Thickness(0,0,14,0);Add(header,icon);
            Add(header,Platforms(a),Dock.Right);
            var project=Text("BYlbyshik / "+a.Repo,16,White,true);
            var meta=github.Info(a.Repo);
            var tags=new List<string>();
            if(meta?.Language is {} language)tags.Add(language);
            if(meta?.Pushed is {} stamp)tags.Add("Изменения от "+stamp.ToLocalTime().ToString("dd.MM.yyyy"));
            if(meta?.Stars>0)tags.Add("★ "+meta.Stars);
            if(tags.Count==0)tags.Add(a.Name);
            header.Children.Add(new StackPanel{Children={project,Text(string.Join("   ·   ",tags),13,Dim)}});
            var info=Copy(a.Description,14,"C2CFC6");info.Margin=new Thickness(0,12,0,0);
            var card=PanelCard(new StackPanel{Children={header,info,ProjectActions(a,true)}});
            card.Margin=new Thickness(0,0,0,12);card.Padding=new Thickness(19,17,19,11);
            Pressable(card,()=>OpenDetails(a.Id));body.Children.Add(card);
        }
    }

    void CloseSource()
    {
        loading?.Cancel();loading=null;openText=null;
        sourceApp=null;sourcePath="";sourceError=null;listing=null;parents.Clear();
    }
    void SourceBack()
    {
        if(sourceApp!=null && sourcePath!=""){
            int slash=sourcePath.LastIndexOf('/');
            OpenSource(sourceApp,slash<0?"":sourcePath[..slash]);return;
        }
        CloseSource();Render(true);scroll.ScrollToVerticalOffset(sourceOffset);
    }
    async void OpenSource(AppInfo a,string path="",bool reload=false)
    {
        if(sourceApp==null)sourceOffset=scroll.VerticalOffset;
        if(listing is {Text:null} && !reload){
            if(parents.Count>=16)parents.Clear();
            parents[sourcePath]=(listing,scroll.VerticalOffset);
        }
        loading?.Cancel();loading=null;openText=null;
        sourceApp=a;sourcePath=path;sourceError=null;listing=null;
        if(!reload && parents.TryGetValue(path,out var parent)){
            listing=parent.Listing;Render(true);scroll.ScrollToVerticalOffset(parent.Offset);return;
        }
        if(reload)parents.Remove(path);
        scroll.ScrollToTop();
        Render();
        if(demo)return;
        using var request=CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        loading=request;
        try{
            var result=await sourceReader.Read(a,path,request.Token);
            if(request.IsCancellationRequested)return;
            listing=result;
        }catch(OperationCanceledException) when(request.IsCancellationRequested){return;}
        catch(IOException e){if(!request.IsCancellationRequested)sourceError=e.Message;}
        finally{
            if(loading==request){
                loading=null;
                if(!request.IsCancellationRequested)Render(true);
            }
        }
    }
    void SourceBrowser(AppInfo a)
    {
        string path=sourcePath;
        var tools=new DockPanel{Margin=new Thickness(0,0,0,12)};
        var back=Btn(path==""?"←  Назад":"←  Выше",SourceBack);
        back.Margin=new Thickness(0,0,12,0);Add(tools,back);
        var web=Link("GitHub",()=>Visit(a.Source),"external");web.Margin=new Thickness(8,0,0,0);Add(tools,web,Dock.Right);
        var address=Copy(a.Repo+(path.Length==0?"":" / "+path.Replace("/"," / ")),15,Green);
        tools.Children.Add(address);body.Children.Add(tools);
        if(sourceError!=null){
            Notice(sourceError);
            var retry=Btn("Повторить",()=>OpenSource(a,path,true));
            retry.HorizontalAlignment=HorizontalAlignment.Left;body.Children.Add(retry);return;
        }
        if(listing==null){body.Children.Add(Copy("Загружаем файлы с GitHub…"));return;}
        if(listing.Text is {} text){
            var bar=new DockPanel{Margin=new Thickness(0,0,0,7)};
            if(text.Length>0)Add(bar,CopyValue("Копировать",text),Dock.Right);
            bar.Children.Add(Text("UTF-8   ·   Только чтение",13,Dim));body.Children.Add(bar);
            var code=openText??=new TextBox{IsReadOnly=true,Text=text,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,
                BorderThickness=new Thickness(0),FontFamily=new FontFamily("Cascadia Mono, Consolas"),FontSize=14,
                Foreground=Ink("DFEAE0"),Background=Brushes.Transparent,CaretBrush=Ink(Green),SelectionBrush=Ink("688D73"),
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            if(code.Parent is Border prior)prior.Child=null;
            code.MaxHeight=Math.Max(180,scroll.ActualHeight-155);
            body.Children.Add(PanelCard(code));return;
        }
        var actions=new WrapPanel();
        actions.Children.Add(CopyValue("URL для Git",a.Source+".git"));
        actions.Children.Add(Link("Обновить папку",()=>OpenSource(a,path,true),"refresh"));
        body.Children.Add(actions);
        if(listing.Entries.Length==0){Empty("В этой папке нет доступных файлов");return;}
        var rows=new StackPanel();
        foreach(var item in listing.Entries){
            var row=new DockPanel();
            var icon=Mark(item.Folder?"folder":"file",17,item.Folder?Gold:Dim);
            icon.Margin=new Thickness(0,0,11,0);Add(row,icon);
            bool large=!item.Folder && item.Size>SourceReader.FileLimit;
            if(!item.Folder)Add(row,Text(item.Size<1024?item.Size+" Б":SizeLabel(item.Size),12,Dim),Dock.Right);
            var name=Text(item.Name,14,item.Folder?Green:White,item.Folder);name.Margin=new Thickness(0,0,6,0);
            row.Children.Add(name);
            var next=path==""?item.Name:path+"/"+item.Name;
            var open=Btn(row,()=>OpenSource(a,next),false,large?"Файлы больше 256 КБ доступны на GitHub":item.Name);
            open.HorizontalContentAlignment=HorizontalAlignment.Stretch;open.Background=Brushes.Transparent;
            open.IsEnabled=!large;ToolTipService.SetShowOnDisabled(open,true);open.Padding=Pad(11,8);rows.Children.Add(open);
        }
        var panel=PanelCard(rows);panel.Padding=new Thickness(7);panel.Margin=new Thickness(0,8,0,20);body.Children.Add(panel);
    }
    // Release notes are untrusted Markdown. Show labels as text and keep navigation on GitHub.
    static readonly Regex noteLinks=new(@"!?\[([^\]\n]*)\]\([^\)\n]*\)",RegexOptions.NonBacktracking);
    static string PlainNotes(string notes)=>noteLinks.Replace(notes,"$1").Replace("**","").Replace("\x60","");
    static string Summary(string notes)
    {
        foreach(var raw in notes.Split('\n')){
            var line=raw.Trim().TrimStart('#',' ','*','-').Trim();
            if(line.Length==0 || line.StartsWith('[') || line.StartsWith('<') || line.StartsWith("![") ||
               line.StartsWith("http",StringComparison.OrdinalIgnoreCase))continue;
            return PlainNotes(line);
        }
        return "";
    }
    void ReleaseHistory()
    {
        var matches=apps.Where(Matches).ToArray();
        if(matches.Length==0){Empty("Проекты не найдены");return;}
        var options=new WrapPanel();
        foreach(var a in matches)options.Children.Add(Link(a.Name,()=>Web(a),"external"));
        body.Children.Add(Copy("Все выпуски на GitHub, включая Android"));
        options.Margin=new Thickness(0,11,0,0);body.Children.Add(options);
        body.Children.Add(TitleLine("Выпуски для Windows"));
        Notice(errors.Values.FirstOrDefault());
        var feed=matches.Where(a=>!a.Discovered).SelectMany(a=>(releases.GetValueOrDefault(a.Id)??[]).Select(p=>(app:a,package:p)))
            .OrderByDescending(item=>item.package.Published).ToArray();
        if(feed.Length==0){Empty(fetching?"Проверяем GitHub…":"Нет доступных выпусков для Windows");return;}
        foreach(var (a,p) in feed){
            var line=new DockPanel();
            var icon=Logo(a.Id,37);icon.Margin=new Thickness(0,0,14,0);Add(line,icon);
            var more=Btn("Подробнее",()=>OpenDetails(a.Id,p));more.Margin=new Thickness(14,0,0,0);
            Add(line,more,Dock.Right);
            string date=p.Published?.ToLocalTime().ToString("dd.MM.yyyy   ·   ")??"";
            var group=new StackPanel{Children={Text(a.Name+"   "+p,16,White,true),Text(date+SizeLabel(p.Bytes),12,Dim)}};
            if(!string.IsNullOrWhiteSpace(p.Notes)){
                string summary=Summary(p.Notes);
                if(summary.Length>0)group.Children.Add(Text(summary,13,Dim));
            }
            line.Children.Add(group);
            var card=PanelCard(line);card.Margin=new Thickness(0,0,0,10);
            Pressable(card,()=>OpenDetails(a.Id,p));body.Children.Add(card);
        }
    }
}
