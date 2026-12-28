package dev.bylbyshik.bulba;

import android.animation.ValueAnimator;
import android.app.Activity;
import android.app.AlertDialog;
import android.content.*;
import android.content.pm.PackageManager;
import android.content.res.Configuration;
import android.graphics.*;
import android.graphics.drawable.*;
import android.net.Uri;
import android.os.Bundle;
import android.os.Build;
import android.provider.Settings;
import android.util.TypedValue;
import android.view.*;
import android.widget.*;
import java.io.*;
import java.net.*;
import java.util.*;
import java.util.concurrent.*;
import org.json.JSONException;

import dev.bylbyshik.bulba.Catalog.App;

public final class BulbaActivity extends Activity {
    private static final int BASE=0xFF131710, CARD=0xFF22281E, SURFACE=0xFF30382B;
    private static final int HONEY=0xFFFFCE70, LEAF=0xFFC5E68A, INK=0xFFF9F8EE, SUB=0xFFB4BFA9, RED=0xFFFFB49A;
    private static final int MATCH=-1, WRAP=-2;
    private final ExecutorService worker=Executors.newFixedThreadPool(3);
    private final Map<App,Future<?>> jobs=new HashMap<>();
    private final Map<App,Integer> progress=new HashMap<>();
    private final Map<App,TextView> progressButtons=new HashMap<>();
    private final Map<App,Long> started=new HashMap<>();
    private final Map<App,String> downloadErrors=new HashMap<>();
    private final Map<App,Release> ready=new HashMap<>();
    private List<App> apps;
    private ScrollView scroll;
    private LinearLayout body,top,bottom;
    private String detail;
    private int page, savedY, width;
    private boolean refreshing, revealKitten, discovering;
    private long lastManual=-15000,lastRefresh;
    private int projectLimit=8;
    private String directoryNotice;
    private Bitmap friends;
    private App awaitingPermission;
    private int generation;

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        getWindow().setStatusBarColor(BASE);
        getWindow().setNavigationBarColor(BASE);
        try {apps=Catalog.read(this);}
        catch(Exception e){
            TextView problem=text("Не удалось прочитать каталог приложений.",16,INK,true);
            problem.setGravity(Gravity.CENTER);
            problem.setBackgroundColor(BASE);
            setContentView(problem);
            return;
        }
        if(state!=null){
            detail=state.getString("detail");
            if(detail!=null && detail.startsWith("repo:"))detail=null;
            page=state.getInt("page");
            savedY=state.getInt("savedY");
        }
        LinearLayout root=column();
        root.setBackgroundColor(BASE);
        root.setOnApplyWindowInsetsListener((view,insets)->{
            view.setPadding(insets.getSystemWindowInsetLeft(),insets.getSystemWindowInsetTop(),
                insets.getSystemWindowInsetRight(),insets.getSystemWindowInsetBottom());
            return insets.consumeSystemWindowInsets();
        });
        top=row();bottom=row();
        scroll=new ScrollView(this);
        scroll.setVerticalScrollBarEnabled(false);
        scroll.setClipToPadding(false);
        body=column();
        scroll.addView(body,new ScrollView.LayoutParams(MATCH,WRAP));
        root.addView(top,new LinearLayout.LayoutParams(MATCH,WRAP));
        root.addView(scroll,new LinearLayout.LayoutParams(MATCH,0,1));
        root.addView(bottom,new LinearLayout.LayoutParams(MATCH,WRAP));
        setContentView(root);
        worker.submit(()->Catalog.clean(getApplicationContext()));
        refresh(false);
    }

    @Override protected void onSaveInstanceState(Bundle out){
        super.onSaveInstanceState(out);
        out.putString("detail",detail);out.putInt("page",page);out.putInt("savedY",savedY);
    }
    @Override public void onConfigurationChanged(Configuration c){super.onConfigurationChanged(c); draw(false);}
    @Override protected void onResume(){
        super.onResume();
        if(apps==null)return;
        boolean changed=false;
        for(App a:apps) {
            String previous=a.installed;
            long previousUpdate=a.installedAt;
            a.inspect(getPackageManager());
            if(a.installedAt!=previousUpdate || !Objects.equals(a.installed,previous)){ready.remove(a);changed=true;}
        }
        if(changed)draw(false);
        if(android.os.SystemClock.elapsedRealtime()-lastRefresh>=3600000)refresh(false);
        if(awaitingPermission!=null){
            App target=awaitingPermission;
            awaitingPermission=null;
            if(ready.containsKey(target) && getPackageManager().canRequestPackageInstalls())install(target);
            else toast("Чтобы установить APK, разрешите Бульбе установку приложений в настройках.");
        }
    }
    @Override protected void onDestroy(){worker.shutdownNow();super.onDestroy();}
    @Override public void onBackPressed(){if(detail!=null)back();else if(page!=0)navigate(0);else super.onBackPressed();}
    private void navigate(int index){page=index;detail=null;draw(true);}
    private void back(){detail=null;draw(true);int y=savedY;scroll.post(()->scroll.scrollTo(0,y));}
    private void show(String id){
        if(detail==null)savedY=scroll.getScrollY();
        detail=id;
        if(id.startsWith("repo:")){
            App a=byId(id);
            if(a.packageId!=null && !a.checking && a.release==null && a.error==null){
                a.checking=true;refreshing=true;
                refreshGroups(Collections.singletonMap(a.repo,Collections.singletonList(a)),false);
            }
        }
        draw(true);
    }
    private App byId(String id){for(App a:apps)if(a.id.equals(id))return a;throw new IllegalArgumentException(id);}
    private static boolean orbit(App a){return "orbit-launcher".equals(a.repo);}
    private void toast(String text){Toast.makeText(this,text,Toast.LENGTH_LONG).show();}

    private void refresh(boolean force) {
        if(refreshing)return;
        long now=android.os.SystemClock.elapsedRealtime();
        if(force && now-lastManual<15000){toast("Подождите несколько секунд перед повторной проверкой.");return;}
        if(force)lastManual=now;
        lastRefresh=now;
        refreshing=true;
        discovering=true;
        Map<String,List<App>> groups=new LinkedHashMap<>();
        for(App a:apps){
            if(a.windowsOnly() || a.discovered())continue;
            a.checking=true;
            groups.computeIfAbsent(a.repo,k->new ArrayList<>()).add(a);
        }
        draw(false);
        Context context=getApplicationContext();
        Discovery index=new Discovery(context,apps,Discovery::read);
        worker.submit(()->{
            List<App> projects=index.sync(force);
            for(App a:projects)a.inspect(context.getPackageManager());
            runOnUiThread(()->{
                if(isDestroyed())return;
                discovering=false;directoryNotice=index.notice;
                Map<String,App> before=new HashMap<>();
                for(App a:apps)if(a.discovered())before.put(a.id,a);
                apps.removeIf(App::discovered);
                for(App a:projects){
                    App old=before.remove(a.id);
                    if(old!=null && (jobs.containsKey(old)||ready.containsKey(old)||old.checking)){
                        if(!Objects.equals(old.packageId,a.packageId)||!Objects.equals(old.glob,a.glob)){
                            stopJob(old);ready.remove(old);
                        }else{apps.add(old);continue;}
                    }
                    apps.add(a);
                }
                for(App gone:before.values()){
                    stopJob(gone);ready.remove(gone);downloadErrors.remove(gone);
                }
                if(detail!=null && detail.startsWith("repo:") && apps.stream().noneMatch(a->a.id.equals(detail)))detail=null;
                Map<String,List<App>> extra=new LinkedHashMap<>();
                // Prioritise the visible project and installed packages. Others load on demand.
                apps.stream().filter(a->a.discovered() && a.packageId!=null && !a.checking)
                    .sorted(Comparator.comparingInt(a->a.id.equals(detail)?0:a.installed()?1:2)).limit(8)
                    .forEach(a->{a.checking=true;extra.put(a.repo,Collections.singletonList(a));});
                refreshGroups(extra,force);
                refreshing=apps.stream().anyMatch(a->a.checking);
                draw(false);
            });
        });
        refreshGroups(groups,force);
    }

    private void refreshGroups(Map<String,List<App>> groups,boolean force) {
        for(Map.Entry<String,List<App>> entry:groups.entrySet())worker.submit(()->{
            Map<App,Release> results=new HashMap<>();
            String issue=null;
            try {
                String raw=Catalog.releases(getApplicationContext(),entry.getKey(),force);
                for(App a:entry.getValue())results.put(a,Catalog.choose(a,raw));
            }catch(SocketTimeoutException e){issue="GitHub не ответил вовремя.";}
            catch(UnknownHostException e){issue="Нет соединения с GitHub.";}
            catch(IOException e){issue=e.getMessage()!=null && e.getMessage().startsWith("GitHub")?e.getMessage():"Не удалось связаться с GitHub.";}
            catch(JSONException|RuntimeException e){issue="Не удалось прочитать список выпусков.";}
            String error=issue;
            runOnUiThread(()->{
                if(isDestroyed())return;
                for(App a:entry.getValue()){
                    a.error=error;a.checking=false;
                    if(error==null)a.release=results.get(a);
                    if(ready.containsKey(a) && (a.release==null || !ready.get(a).sha.equals(a.release.sha)))ready.remove(a);
                }
                boolean pending=discovering;
                for(App a:apps)pending|=a.checking;
                refreshing=pending;
                if(!pending || (detail!=null && ("orbit".equals(detail) ? "orbit-launcher".equals(entry.getKey()) : byId(detail).repo.equals(entry.getKey()))))
                    draw(false);
            });
        });
    }

    private int dp(float n){return Math.round(n*getResources().getDisplayMetrics().density);}
    private LinearLayout column(){LinearLayout lay=new LinearLayout(this);lay.setOrientation(LinearLayout.VERTICAL);return lay;}
    private LinearLayout row(){LinearLayout lay=new LinearLayout(this);lay.setGravity(Gravity.CENTER_VERTICAL);return lay;}
    private LinearLayout.LayoutParams fit(int margin){
        LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(MATCH,WRAP);lp.topMargin=dp(margin);return lp;
    }
    private LinearLayout.LayoutParams flex(){return new LinearLayout.LayoutParams(0,WRAP,1);}
    private void gap(LinearLayout parent,int n){parent.addView(new Space(this),new LinearLayout.LayoutParams(dp(n),dp(n)));}
    private TextView text(String value,float size,int ink,boolean bold){
        TextView t=new TextView(this);t.setText(value);t.setTextSize(TypedValue.COMPLEX_UNIT_SP,size);
        t.setTextColor(ink);t.setIncludeFontPadding(false);
        t.setTypeface(Typeface.create(bold?"sans-serif-medium":"sans-serif",Typeface.NORMAL));
        t.setLineSpacing(dp(2),1);return t;
    }
    private GradientDrawable shape(int color,float radius){
        GradientDrawable shape=new GradientDrawable();shape.setColor(color);shape.setCornerRadius(dp(radius));return shape;
    }
    private void action(View view,int color,int r,Runnable task) {
        if(task==null){view.setBackground(shape(color,r));return;}
        view.setBackground(new RippleDrawable(android.content.res.ColorStateList.valueOf(0x33FFFFFF),
                shape(color,r),shape(0xffffffff,r)));
        view.setFocusable(true);view.setOnClickListener(v->task.run());view.setClickable(true);
    }
    private TextView button(String title,int bg,int ink,Runnable task) {
        TextView t=text(title,14,ink,true);t.setGravity(Gravity.CENTER);t.setMinHeight(dp(46));t.setPadding(dp(13),dp(10),dp(13),dp(10));
        action(t,bg,16,task);return t;
    }
    private TextView label(String caption,int ink,int bg) {
        TextView t=text(caption,11,ink,true);t.setBackground(shape(bg,10));t.setPadding(dp(9),dp(4),dp(9),dp(4));return t;
    }
    private ImageView logo(int size) {
        ImageView logo=new ImageView(this);
        logo.setImageResource(getResources().getIdentifier("bulba","drawable",getPackageName()));
        logo.setLayoutParams(new LinearLayout.LayoutParams(dp(size),dp(size)));
        return logo;
    }
    private View appIcon(App a,int size){
        ImageView icon=new ImageView(this);
        icon.setLayoutParams(new LinearLayout.LayoutParams(dp(size),dp(size)));
        icon.setScaleType(ImageView.ScaleType.FIT_CENTER);
        icon.setBackground(shape(Color.TRANSPARENT,size*.22f));
        icon.setClipToOutline(true);
        Drawable installed=null;
        if(a.installed()){
            try{installed=getPackageManager().getApplicationIcon(a.packageId);}
            catch(PackageManager.NameNotFoundException|RuntimeException ignored){
                // Package removal or replacement can race the current screen.
            }
        }
        if(installed!=null)icon.setImageDrawable(installed);
        else if(a.artwork!=null)icon.setImageBitmap(a.artwork);
        else if(a.discovered()){
            TextView initial=text(a.name.substring(0,a.name.offsetByCodePoints(0,1)).toUpperCase(Locale.ROOT),size*.5f,HONEY,true);
            initial.setGravity(Gravity.CENTER);initial.setBackground(shape(0xFF464031,size*.24f));
            initial.setLayoutParams(new LinearLayout.LayoutParams(dp(size),dp(size)));
            initial.setContentDescription("Проект "+a.repo);
            return initial;
        }else{
            // The tagged stable and complete Orbit icons are byte-for-byte identical.
            String resource="app_"+("stable".equals(a.id)?"complete":a.id);
            icon.setImageResource(getResources().getIdentifier(resource,"drawable",getPackageName()));
        }
        icon.setContentDescription("Значок "+a.name+(installed!=null?" с устройства":" из каталога"));
        return icon;
    }

    private TextView symbol(String icon,String name,Runnable task){
        TextView t=text(icon,23,INK,false);t.setContentDescription(name);t.setGravity(Gravity.CENTER);action(t,CARD,18,task);
        t.setLayoutParams(new LinearLayout.LayoutParams(dp(46),dp(46)));return t;
    }
    private void rounded(View v,int radius){v.setBackground(shape(CARD,radius));v.setClipToOutline(true);}
    private FrameLayout cover(String kind,int radius,boolean banner) {
        FrameLayout panel=new FrameLayout(this);rounded(panel,radius);
        panel.addView(new Art(this,kind,banner),new FrameLayout.LayoutParams(MATCH,MATCH));
        if("bulba".equals(kind)){
            if(friends==null){
                BitmapFactory.Options options=new BitmapFactory.Options();
                options.inSampleSize=getResources().getDisplayMetrics().density>3f?1:2;
                friends=BitmapFactory.decodeResource(getResources(),getResources().getIdentifier("friends","drawable",getPackageName()),options);
            }
            panel.addView(new FriendsCover(this,friends,"bulba".equals(detail)),new FrameLayout.LayoutParams(MATCH,MATCH,Gravity.CENTER));
        }
        return panel;
    }

    private void draw(boolean animate){
        if(body==null)return;
        int pass=++generation, y=animate?0:scroll.getScrollY();
        revealKitten=animate;
        width=getResources().getConfiguration().screenWidthDp;
        int edge=(width>=880?(width-844)/2:width<360?13:19);
        body.removeAllViews();top.removeAllViews();bottom.removeAllViews();progressButtons.clear();
        body.setPadding(dp(edge),dp(5),dp(edge),dp(24));
        top.setPadding(dp(edge),dp(9),dp(edge),dp(12));
        if(detail==null){
            ImageView icon=logo(57);icon.setScaleX(1.16f);icon.setScaleY(1.16f);icon.setContentDescription("О Бульбе");icon.setOnClickListener(v->show("bulba"));
            top.addView(icon);
            TextView word=text("Бульба",27,INK,true);word.setLetterSpacing(-.035f);
            top.addView(word,flex());
        }else{
            top.addView(symbol("←","Назад",this::back));gap(top,12);
            TextView word=text("orbit".equals(detail)?"Orbit":byId(detail).name,21,INK,true);
            top.addView(word,flex());
        }
        int queued=jobs.size()+ready.size();
        if(queued>0){
            TextView queue=button("↓ "+queued,0xFF3B3B20,HONEY,()->navigate(3));
            queue.setContentDescription("Загрузки");
            top.addView(queue);gap(top,8);
        }
        TextView refresh=symbol("↻","Проверить обновления",()->refresh(true));
        refresh.setEnabled(!refreshing);refresh.setTextColor(refreshing?SUB:HONEY);top.addView(refresh);
        if(refreshing){
            refresh.animate().rotationBy(360).setDuration(700).start();
        }
        bottom.setVisibility(detail==null?View.VISIBLE:View.GONE);
        if(detail!=null){
            if("orbit".equals(detail))editions();
            else detail(byId(detail));
        }else{
            int updates=0,errors=0;
            for(App a:apps){if(a.hasUpdate())updates++;if(a.error!=null)errors++;}
            if(page==0)home();
            else if(page==3)downloads();
            else library(updates,errors);
            if(errors>0){
                TextView retry=button("Часть данных недоступна   ·   Повторить",CARD,HONEY,()->refresh(true));
                body.addView(retry,fit(15));
            }
            bottom.setPadding(dp(edge),dp(8),dp(edge),dp(10));bottom.setBackgroundColor(0xFF191E16);
            tab(0,"Каталог");tab(1,"Установлено");tab(2,"Обновления"+(updates==0?"":" · "+updates));
        }
        scroll.post(()->{if(generation==pass)scroll.scrollTo(0,y);});
        if(animate && ValueAnimator.areAnimatorsEnabled()){
            body.setAlpha(.46f);body.setTranslationY(dp(6));
            body.animate().translationY(0).alpha(1).setDuration(185).start();
        }
    }

    private void tab(int index,String caption){
        LinearLayout item=column();
        item.setGravity(Gravity.CENTER);item.setPadding(0,dp(8),0,dp(8));
        int tint=page==index?HONEY:SUB;
        View glyph=new View(this){
            @Override protected void onDraw(Canvas c) {
                Paint pen=new Paint(Paint.ANTI_ALIAS_FLAG);
                pen.setStyle(Paint.Style.STROKE);pen.setColor(tint);pen.setStrokeWidth(1.9f);pen.setStrokeCap(Paint.Cap.ROUND);
                c.scale(getWidth()/24f,getHeight()/24f);
                if(index==0){
                    for(int i=0;i<4;i++){float x=2+(i%2)*11,y=2+(i/2)*11;c.drawRoundRect(x,y,x+8,y+8,2,2,pen);}
                }else if(index==1){
                    c.drawRoundRect(2,2,21,21,5,5,pen);
                    c.drawLine(7,12,10,15,pen);c.drawLine(10,15,17,8,pen);
                }else{
                    c.drawArc(2,2,22,22,-90,300,false,pen);
                    c.drawLine(12,5,12,16,pen);c.drawLine(8,12,12,16,pen);c.drawLine(16,12,12,16,pen);
                }
            }
        };
        item.addView(glyph,new LinearLayout.LayoutParams(dp(21),dp(21)));gap(item,5);
        TextView title=text(caption,width<360?10.5f:11.5f,tint,true);
        title.setGravity(Gravity.CENTER);
        item.addView(title);
        action(item,page==index?0xFF353626:Color.TRANSPARENT,18,()->navigate(index));
        item.setSelected(page==index);bottom.addView(item,flex());
    }

    private void home() {
        FrameLayout hero=cover("complete",26,true);
        LinearLayout caption=column();caption.setPadding(dp(20),dp(19),dp(14),dp(19));
        caption.addView(label("НАБОР ПРИЛОЖЕНИЙ",0xFFE6DBFF,0x52241A46),new LinearLayout.LayoutParams(WRAP,WRAP));
        TextView title=text("Orbit",36,Color.WHITE,true);title.setLetterSpacing(-.04f);
        LinearLayout brand=row();
        brand.addView(appIcon(byId("complete"),44));gap(brand,9);brand.addView(title);
        caption.addView(brand,fit(10));
        TextView line=text("Связь с ПК и друзьями",14,0xFFF4EDFF,false);
        LinearLayout.LayoutParams subtitle=new LinearLayout.LayoutParams(dp(Math.min(width-96,200)),WRAP);
        subtitle.topMargin=dp(4);caption.addView(line,subtitle);
        TextView action=button("Выбрать версию   →",0xFFF7F2FF,0xFF2D2043,()->show("orbit"));
        LinearLayout.LayoutParams buttonLP=new LinearLayout.LayoutParams(WRAP,WRAP);buttonLP.topMargin=dp(17);
        caption.addView(action,buttonLP);
        hero.addView(caption,new FrameLayout.LayoutParams(MATCH,WRAP));
        hero.setOnClickListener(v->show("orbit"));hero.setFocusable(true);
        body.addView(hero,fit(0));
        TextView heading=text("Приложения",20,INK,true);heading.setLetterSpacing(-.018f);body.addView(heading,fit(22));
        List<App> others=new ArrayList<>(),desktop=new ArrayList<>(),projects=new ArrayList<>();
        List<App> featured=new ArrayList<>();
        for(App app:apps){
            if(app.discovered())projects.add(app);
            else if(app.windowsOnly())desktop.add(app);
            else if("im".equals(app.id) || "noxis".equals(app.id))featured.add(app);
            else if(!orbit(app))others.add(app);
        }
        int columns=width>=740?4:width>=340?2:1;
        if(getResources().getConfiguration().fontScale>=1.35f && width<520)columns=1;
        for(int start=0;start<others.size();start+=columns){
            LinearLayout shelf=row();shelf.setGravity(Gravity.TOP);body.addView(shelf,fit(12));
            for(int i=0;i<columns;i++){
                if(i>0)gap(shelf,12);
                if(start+i<others.size())shelf.addView(tile(others.get(start+i)),flex());
                else shelf.addView(new Space(this),flex());
            }
        }
        for(App a:featured)body.addView(featuredBanner(a),fit(12));
        if(!projects.isEmpty()){
            LinearLayout row=row();row.addView(text("Ещё на GitHub",20,INK,true),flex());
            row.addView(label(String.valueOf(projects.size()),HONEY,SURFACE));body.addView(row,fit(22));
            body.addView(text("Новые проекты "+Release.OWNER,13,SUB,false),fit(5));
            for(App a:projects.subList(0,Math.min(projectLimit,projects.size())))body.addView(appRow(a,true),fit(11));
            if(projects.size()>projectLimit)body.addView(button("Показать ещё",SURFACE,HONEY,()->{
                projectLimit+=8;draw(false);
            }),fit(12));
        }
        if(!desktop.isEmpty()){
            body.addView(text("Для Windows",20,INK,true),fit(24));
            body.addView(text("Эти приложения устанавливаются на компьютер.",14,SUB,false),fit(4));
            for(App a:desktop)body.addView(windowsProject(a),fit(12));
        }
        if(directoryNotice!=null)body.addView(text(directoryNotice,13,SUB,false),fit(15));
    }

    private FrameLayout featuredBanner(App a){
        boolean im="im".equals(a.id);
        FrameLayout panel=cover(a.id,21,true);
        panel.setOnClickListener(v->show(a.id));panel.setFocusable(true);
        LinearLayout caption=row();caption.setPadding(dp(13),dp(17),dp(15),dp(17));
        caption.addView(appIcon(a,50));gap(caption,12);
        LinearLayout words=column();
        LinearLayout heading=row();heading.addView(text(a.name,18,Color.WHITE,true));gap(heading,9);
        heading.addView(im?label("Beta",0xFFAFFFD2,0xFF185241):label("ARM64",0xFFE6DBFF,0xC7483E78));
        words.addView(heading);
        String note=a.hasUpdate()?"Обновить":a.installed()?status(a):im?"Лаунчер для Minecraft":"Файлы и переписка";
        words.addView(text(note,13,a.hasUpdate()?HONEY:a.installed()?LEAF:im?0xFFD8F6E8:0xFFE5E0F7,false),fit(5));
        caption.addView(words,flex());
        caption.addView(text("›",24,Color.WHITE,false));
        panel.addView(caption,new FrameLayout.LayoutParams(MATCH,WRAP));
        return panel;
    }

    private LinearLayout windowsProject(App a){
        LinearLayout panel=column();
        panel.setBackground(shape(CARD,20));panel.setPadding(dp(16),dp(15),dp(16),dp(14));
        LinearLayout info=row();info.addView(appIcon(a,45));gap(info,13);
        LinearLayout words=column();words.addView(text(a.name,17,INK,true));
        words.addView(text(a.about,13.5f,SUB,false),fit(4));
        info.addView(words,flex());panel.addView(info);
        TextView project=button("Проект на GitHub  ↗",SURFACE,HONEY,
            ()->open(new Intent(Intent.ACTION_VIEW,Uri.parse(a.site()))));
        project.setContentDescription("Открыть "+a.name+" на GitHub");
        panel.addView(project,fit(13));
        return panel;
    }

    private LinearLayout tile(App a){
        LinearLayout tile=column();action(tile,CARD,21,()->show(a.id));tile.setClipToOutline(true);
        FrameLayout cover=cover(a.id,0,false);
        if(a.hasUpdate() || a.installed()){
            TextView mark=label(a.hasUpdate()?"Обновить":"✓",a.hasUpdate()?HONEY:LEAF,0xDD151C13);
            mark.setContentDescription(a.hasUpdate()?"Доступно обновление":"Уже установлено");
            mark.setMinWidth(dp(25));mark.setGravity(Gravity.CENTER);
            FrameLayout.LayoutParams lp=new FrameLayout.LayoutParams(WRAP,WRAP,Gravity.TOP|Gravity.END);
            lp.setMargins(0,dp(8),dp(8),0);cover.addView(mark,lp);
        }
        tile.addView(cover,new LinearLayout.LayoutParams(MATCH,dp(100)));
        LinearLayout caption=row();caption.setPadding(dp(11),dp(11),dp(11),dp(13));
        if(!"bulba".equals(a.id)){
            caption.addView(appIcon(a,width<380?34:39));gap(caption,width<380?7:9);
        }
        LinearLayout words=column();
        words.addView(text(a.name,17,INK,true));
        String category="aura".equals(a.id)?"Музыка":"sigil".equals(a.id)?"Узоры и коды":"boxes".equals(a.id)?"Учёт вещей":"Каталог";
        if("bulba".equals(a.id) && a.installed())category+="  ·  "+a.installed;
        words.addView(text(category,12.5f,SUB,false),fit(3));caption.addView(words,flex());
        caption.addView(text("›",18,SUB,false));tile.addView(caption);
        return tile;
    }

    private void downloads(){
        body.addView(text("Загрузки",25,INK,true),fit(2));
        if(jobs.isEmpty() && ready.isEmpty() && downloadErrors.isEmpty()){
            body.addView(new KittenScene(this,revealKitten),new LinearLayout.LayoutParams(MATCH,dp(145)));
            TextView done=text("Все загрузки завершены",18,INK,true);
            done.setGravity(Gravity.CENTER);body.addView(done,fit(14));
            body.addView(button("В каталог",SURFACE,HONEY,()->navigate(0)),fit(16));
            return;
        }
        for(App a:apps)if(jobs.containsKey(a) || ready.containsKey(a) || downloadErrors.containsKey(a)){
            LinearLayout panel=appRow(a,false);
            if(jobs.containsKey(a)){
                TextView cancel=button(progressText(a),SURFACE,HONEY,()->cancel(a));
                progressButtons.put(a,cancel);panel.addView(cancel,fit(10));
            }else if(ready.containsKey(a)){
                panel.addView(button("Установить",HONEY,BASE,()->install(a)),fit(10));
            }else panel.addView(text(downloadErrors.get(a),13,RED,false),fit(8));
            body.addView(panel,fit(12));
        }
    }

    private void editions(){
        body.addView(cover("complete",23,false),new LinearLayout.LayoutParams(MATCH,dp(width<500?108:146)));
        body.addView(text("Выберите версию",23,INK,true),fit(14));
        body.addView(text("Можно установить несколько приложений рядом. У каждого будет свой профиль.",14,SUB,false),fit(5));
        String[] channels={"complete","assistant","messenger","stable"};
        for(String id:channels){
            App a=byId(id);
            body.addView(appRow(a,true),fit(10));
        }
    }
    private void library(int updates,int errors){
        body.addView(text(page==1?"На устройстве":"Обновления",25,INK,true),fit(2));
        int count=0;
        for(App a:apps)if(page==1?a.installed():a.hasUpdate()){
            count++;body.addView(appRow(a,false),fit(12));
        }
        if(count==0){
            LinearLayout panel=column();panel.setGravity(Gravity.CENTER_HORIZONTAL);
            panel.setPadding(dp(18),dp(17),dp(18),dp(26));panel.setBackground(shape(CARD,25));
            panel.addView(new KittenScene(this,revealKitten),new LinearLayout.LayoutParams(MATCH,dp(134)));
            gap(panel,13);
            String title=page==1?"Нет приложений":refreshing?"Проверяем выпуски…":errors!=0?"Проверка не завершена":"Обновлений нет";
            TextView row=text(title,19,INK,true);row.setGravity(Gravity.CENTER);panel.addView(row);
            TextView detail=text(page==1?"Здесь появятся приложения из каталога.":refreshing?"Запрашиваем выпуски на GitHub.":errors!=0?
                "Откройте каталог или повторите проверку позже.":"Вы используете последние доступные версии.",14,SUB,false);
            detail.setGravity(Gravity.CENTER);
            panel.addView(detail,fit(9));
            if(!refreshing)panel.addView(button("Проверить ещё раз",SURFACE,HONEY,()->refresh(true)),fit(19));
            body.addView(panel,fit(16));
        }
    }

    private String status(App a){
        if(a.discovered() && a.packageId==null)return "Проект на GitHub  ↗";
        if(a.hasUpdate())return a.installed+"  →  "+a.release.version;
        if(a.installed())return "Установлено  ·  "+a.installed;
        if(a.checking)return "Проверка выпусков…";
        if(a.error!=null)return "Нет данных о версии";
        if(a.release==null)return "Пока нет доступного APK";
        return a.release.version+"  ·  "+size(a.release.bytes);
    }
    private static String size(long n){return String.format(Locale.forLanguageTag("ru"),n<1048576?"%.0f КБ":"%.1f МБ",n<1048576?n/1024d:n/1048576d);}

    private LinearLayout appRow(App a,boolean details){
        LinearLayout card=column();action(card,CARD,19,()->show(a.id));
        card.setPadding(dp(15),dp(details?10:13),dp(14),dp(details?11:14));
        LinearLayout title=row();
        if("bulba".equals(a.id))title.addView(cover(a.id,14,false),new LinearLayout.LayoutParams(dp(54),dp(54)));
        else title.addView(appIcon(a,details?48:54));
        gap(title,11);
        LinearLayout words=column();
        LinearLayout heading=row();TextView name=text(a.name,17,INK,true);
        heading.addView(name,flex());
        if(a.previewLabel())heading.addView(label("Preview",0xFFE4CCFF,0xFF423355));
        else if("im".equals(a.id))heading.addView(label("Beta",0xFFAFFFD2,0xFF185241));
        else if("stable".equals(a.id))heading.addView(label("Прежний профиль",LEAF,0xFF363F2C));
        words.addView(heading,fit(0));
        if(details)words.addView(text(a.about,13.5f,SUB,false),fit(5));
        TextView state=text(status(a),12.5f,a.hasUpdate()?HONEY:a.installed()?LEAF:SUB,true);
        words.addView(state,fit(7));title.addView(words,flex());
        gap(title,6);title.addView(text("›",25,SUB,false));
        card.addView(title);return card;
    }

    private void detail(App a) {
        if(!a.discovered())body.addView(cover(a.id,25,false),new LinearLayout.LayoutParams(MATCH,dp("bulba".equals(a.id)?207:169)));
        LinearLayout title=row();
        if(!"bulba".equals(a.id)){title.addView(appIcon(a,50));gap(title,11);}
        title.addView(text(a.name,25,INK,true),flex());
        if(a.previewLabel())title.addView(label("Preview",0xFFE4CCFF,0xFF423355));
        else if("im".equals(a.id))title.addView(label("Beta",0xFFAFFFD2,0xFF185241));
        body.addView(title,fit(20));
        body.addView(text(a.about,15,SUB,false),fit(6));
        if(a.discovered()){
            body.addView(text(Release.OWNER+"/"+a.repo,13,LEAF,true),fit(12));
            if(a.packageId==null){
                body.addView(text("Установка на Android пока недоступна.",14,SUB,false),fit(21));
                body.addView(button("Проект на GitHub  ↗",SURFACE,HONEY,()->open(new Intent(Intent.ACTION_VIEW,Uri.parse(a.site())))),fit(16));
                body.addView(button("Все выпуски на GitHub  ↗",CARD,INK,()->open(new Intent(Intent.ACTION_VIEW,Uri.parse(a.site()+"/releases")))),fit(10));
                return;
            }
            body.addView(text("Пакет Android · "+a.packageId,13,SUB,false),fit(4));
        }
        if(a.previewLabel())body.addView(text("Предварительная версия. Устанавливается отдельно от прежнего Orbit Mobile.",13,HONEY,false),fit(9));
        if("im".equals(a.id))body.addView(text("Бета-версия для Android 8 и новее",13,HONEY,true),fit(10));
        if("noxis".equals(a.id))body.addView(text("Тестовая сборка для Android · ARM64",13,HONEY,true),fit(10));
        if(jobs.containsKey(a)){
            TextView cancel=button(progressText(a),SURFACE,HONEY,()->cancel(a));
            progressButtons.put(a,cancel);body.addView(cancel,fit(21));
        }else if(ready.containsKey(a)){
            body.addView(button("Продолжить установку",HONEY,BASE,()->install(a)),fit(21));
        }else if(!a.supported()){
            String notice="noxis".equals(a.id)?"Ваше устройство не поддерживает приложения ARM64.":"Для установки требуется Android 9 или новее.";
            body.addView(text(notice,15,HONEY,true),fit(20));
        }else if(a.canInstall()){
            String caption=(a.hasUpdate()?"Обновить":"Скачать")+"   ·   "+size(a.release.bytes);
            body.addView(button(caption,HONEY,BASE,()->download(a)),fit(21));
        }else if(!a.installed()){
            TextView caption=button(a.checking?"Проверяем выпуски…":"Проверить ещё раз",SURFACE,HONEY,a.checking?null:()->refresh(true));
            body.addView(caption,fit(21));
        }
        if(a.installed() && !a.discovered() && !"bulba".equals(a.id)){
            body.addView(button("Открыть",a.hasUpdate()?SURFACE:LEAF,a.hasUpdate()?INK:BASE,()->launch(a)),fit(11));
        }
        if(downloadErrors.containsKey(a))body.addView(text(downloadErrors.get(a),14,RED,true),fit(9));
        if(a.error!=null)body.addView(text(a.error,14,RED,true),fit(9));
        LinearLayout info=column();info.setBackground(shape(CARD,18));info.setPadding(dp(14),dp(12),dp(14),dp(15));
        if(a.installed())info.addView(pair("Установлено",a.installed));
        info.addView(pair("На GitHub",a.release!=null?a.release.version:a.checking?"Проверка…":a.error==null?"Пока нет APK":"Нет данных"));
        info.addView(pair("Источник",a.repo));
        if(a.release!=null){
            TextView verify=text("SHA-256  ·  "+a.release.sha.substring(0,12)+"…",12,LEAF,true);
            verify.setOnClickListener(v->new AlertDialog.Builder(this).setTitle("SHA-256 на GitHub").setMessage(a.release.sha)
                .setPositiveButton("Закрыть",null).show());
            info.addView(verify,fit(9));
        }
        body.addView(info,fit(16));
        body.addView(button("Все выпуски на GitHub  ↗",SURFACE,INK,()->open(new Intent(Intent.ACTION_VIEW,Uri.parse(a.site()+"/releases")))),fit(13));
        if(orbit(a))body.addView(button("Другие версии Orbit",CARD,INK,()->show("orbit")),fit(10));
        if(a.canInstall() || ready.containsKey(a)){
            body.addView(text("Перед установкой Бульба сверит размер, контрольную сумму, имя пакета и версию. Установку нужно подтвердить в Android.",13,SUB,false),fit(14));
        }
    }

    private LinearLayout pair(String name,String value){
        LinearLayout line=row();line.setPadding(0,dp(4),0,dp(4));
        line.addView(text(name,13,SUB,false),flex());
        TextView content=text(value,13.5f,INK,true);content.setMaxWidth(dp(Math.max(125,(int)(width*.48f))));
        content.setGravity(Gravity.END);line.addView(content);return line;
    }

    private String progressText(App a){
        int value=progress.getOrDefault(a,0);
        long elapsed=android.os.SystemClock.elapsedRealtime()-started.getOrDefault(a,0L);
        String speed=elapsed>=1000 && value>0 && a.release!=null ?
            "  ·  "+size(a.release.bytes*value*10/elapsed)+"/с" : "";
        return (value==100?"Проверяем APK":value+" %"+speed)+"   ·   Отмена";
    }
    private void cancel(App a){stopJob(a);draw(false);}
    private void stopJob(App a){
        Future<?> task=jobs.remove(a);
        if(task!=null)task.cancel(true);
        progress.remove(a);started.remove(a);
    }
    private final Map<App,Integer> attempts=new HashMap<>();
    private boolean current(App a,int attempt){
        return !isDestroyed() && jobs.containsKey(a) && attempts.get(a)==attempt;
    }
    private void download(App a){
        if(!a.canInstall() || jobs.containsKey(a))return;
        downloadErrors.remove(a);
        Release release=a.release;
        int attempt=attempts.getOrDefault(a,0)+1;
        attempts.put(a,attempt);started.put(a,android.os.SystemClock.elapsedRealtime());
        jobs.put(a,worker.submit(()->{
            String reason=null;
            try {
                Catalog.download(getApplicationContext(),a,release,pct->runOnUiThread(()->{
                    if(!current(a,attempt))return;
                    progress.put(a,pct);
                    TextView button=progressButtons.get(a);
                    if(button!=null)button.setText(progressText(a));
                }));
            } catch(SocketTimeoutException|UnknownHostException e){reason="Соединение с GitHub прервалось. Повторите загрузку.";}
              catch(IOException e){reason=e.getMessage()!=null && e.getMessage().matches("^[А-ЯЁ].*")?e.getMessage():"Не удалось загрузить APK. Проверьте соединение и место на устройстве.";}
              catch(RuntimeException e){reason="Не удалось проверить APK.";}
            String result=reason;
            runOnUiThread(()->{
                if(!current(a,attempt))return;
                jobs.remove(a);progress.remove(a);started.remove(a);
                if(result!=null)downloadErrors.put(a,result);
                else if(a.release==null || !release.sha.equals(a.release.sha))downloadErrors.put(a,"Появилась новая версия. Повторите загрузку.");
                else ready.put(a,release);
                draw(false);
                if(ready.containsKey(a) && a.id.equals(detail) && hasWindowFocus())install(a);
                else toast(a.name+" · "+(ready.containsKey(a)?"APK готов к установке":"загрузка не завершена"));
            });
        }));
        draw(false);
    }

    private void install(App a){
        Release release=ready.get(a);
        if(release==null)return;
        if(!getPackageManager().canRequestPackageInstalls()){
            new AlertDialog.Builder(this).setTitle("Установка приложений")
                .setMessage("Разрешите установку из Бульбы в настройках Android. Каждую установку вы подтверждаете отдельно.")
                .setNegativeButton("Позже",null)
                .setPositiveButton("Открыть настройки",(dialog,which)->{
                    awaitingPermission=a;
                    if(!open(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,Uri.parse("package:"+getPackageName()))))
                        awaitingPermission=null;
                }).show();
            return;
        }
        try {
            Catalog.verifyPackage(this,a,release);
            Uri uri=ApkProvider.uri(release);
            Intent request=new Intent(Intent.ACTION_VIEW).setDataAndType(uri,ApkProvider.MIME)
                .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
            request.setClipData(ClipData.newRawUri("APK",uri));
            open(request);
        } catch(IOException|RuntimeException e) {
            ready.remove(a);downloadErrors.put(a,"Файл недоступен. Проверьте обновления и попробуйте ещё раз.");
            draw(false);
        }
    }
    private void launch(App a){
        Intent intent=getPackageManager().getLaunchIntentForPackage(a.packageId);
        if(intent==null)toast("Не удалось открыть приложение.");else open(intent);
    }
    private boolean open(Intent intent) {
        try {startActivity(intent);return true;}
        catch(ActivityNotFoundException|SecurityException e){toast("На устройстве нет доступного приложения для этого действия.");return false;}
    }
}
