package dev.bylbyshik.bulba;

import android.content.Context;
import android.content.SharedPreferences;
import android.content.pm.PackageInfo;
import android.content.pm.PackageManager;
import android.os.Build;
import org.json.*;

import java.io.*;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.List;
import java.util.function.IntConsumer;
import javax.net.ssl.HttpsURLConnection;

final class Catalog {
    static final class App {
        final String id, repo, name, about, packageId, glob;
        final boolean preview;
        android.graphics.Bitmap artwork;
        boolean discovered(){return id.startsWith("repo:");}
        boolean onStable(){
            return Release.validVersion(installed) && !installed.toLowerCase(java.util.Locale.ROOT).contains("-preview.");
        }
        boolean previewLabel(){return preview && !onStable() && (release==null || release.version.contains("-preview."));}
        String stableAsset(){
            switch(id){
                case "complete":return "Orbit-Complete.apk";
                case "assistant":return "Orbit-Assistant.apk";
                case "messenger":return "Orbit-Messenger.apk";
                case "stable":return "Orbit-Classic.apk";
                default:return null;
            }
        }
        Release release;
        String error, installed;
        long installedAt;
        boolean checking;
        App(String id,String repo,String name,String about,String packageId,String glob,boolean preview) {
            this.id=id;this.repo=repo;this.name=name;this.about=about;this.packageId=packageId;this.glob=glob;this.preview=preview;
        }
        boolean windowsOnly(){return packageId==null && !discovered();}
        boolean supported(){
            if(packageId==null)return false;
            if("boxes".equals(id))return Build.VERSION.SDK_INT>=28;
            if("noxis".equals(id))return java.util.Arrays.asList(Build.SUPPORTED_ABIS).contains("arm64-v8a");
            return true;
        }
        boolean installed(){return installed!=null;}
        boolean hasUpdate(){return supported() && release!=null && Release.validVersion(installed) && Release.compare(release.version,installed)>0;}
        boolean canInstall(){return supported() && release!=null && (!installed() || hasUpdate());}
        void inspect(PackageManager pm) {
            if(packageId==null)return;
            try {
                PackageInfo info=pm.getPackageInfo(packageId,0);
                installed=info.versionName==null?"":info.versionName;
                installedAt=info.lastUpdateTime;
            } catch(PackageManager.NameNotFoundException e){installed=null;installedAt=0;}
        }
        String site(){return Release.HOME+repo;}
    }
    static List<App> read(Context context) throws IOException,JSONException {
        List<App> apps=new ArrayList<>();
        JSONArray data;
        try(InputStream asset=context.getAssets().open("catalog.json")){
            data=new JSONObject(readText(asset)).getJSONArray("apps");
        }
        for(int i=0;i<data.length();i++) {
            JSONObject item=data.getJSONObject(i);
            String glob=item.optString("android","");
            String id=item.getString("id"), name=item.getString("name"), description=item.getString("description"), repo=item.getString("repo");
            if (!repo.matches("[a-zA-Z0-9_-]+")) throw new IOException("Недопустимый адрес проекта.");
            if(glob.isEmpty() || item.isNull("android")){
                if(!item.isNull("windows") && !item.optString("windows","").isEmpty())
                    apps.add(new App(id,repo,name,description,null,null,false));
                continue;
            }
            String pkg;
            switch(id){
                case "orbit":
                    pkg="dev.orbit.launcher.mobile";
                    apps.add(new App("complete",repo,"Orbit Complete","Управление компьютером, чаты, звонки и сеть в одном приложении.",pkg+".preview",glob,true));
                    apps.add(new App("assistant",repo,"Orbit Mobile","Пульт для вашего ПК. Приложения, музыка и показатели системы.",pkg+".assistant.preview","Orbit-Assistant-*.apk",true));
                    apps.add(new App("messenger",repo,"Orbit Messenger","Чаты, звонки и показ экрана без привязки к ПК.",pkg+".messenger.preview","Orbit-Messenger-*.apk",true));
                    apps.add(new App("stable",repo,"Orbit Classic","Обновление прежнего Orbit Mobile без переноса профиля.",pkg,"Orbit-Mobile.apk",false));
                    continue;
                case "aura":pkg="app.aura.music";break;
                case "im":pkg="ru.imcraft.imlauncher";break;
                case "noxis":pkg="com.kgstudio.noxis";break;
                case "sigil":pkg="dev.sigil.android";break;
                case "boxes":pkg="inventory.boxes";break;
                case "bulba":pkg=context.getPackageName();break;
                default:continue;
            }
            apps.add(new App(id,repo,name,description,pkg,glob,false));
        }
        for(App app:apps)app.inspect(context.getPackageManager());
        return apps;
    }

    private static String readText(InputStream source) throws IOException {
        byte[] buffer=new byte[16384];
        ByteArrayOutputStream body=new ByteArrayOutputStream();
        for(int n;(n=source.read(buffer))!=-1;) {
            if(body.size()+n>6291456)throw new IOException("Слишком большой список выпусков.");
            body.write(buffer,0,n);
        }
        return new String(body.toByteArray(),StandardCharsets.UTF_8);
    }

    static HttpsURLConnection connect(URL url) throws IOException {
        HttpsURLConnection c=(HttpsURLConnection)url.openConnection();
        c.setInstanceFollowRedirects(false);
        c.setRequestProperty("User-Agent","Bulba-Launcher/1.2.0 Android");
        c.setRequestProperty("Accept-Encoding","identity");
        c.setConnectTimeout(12000);
        c.setReadTimeout(25000);
        return c;
    }

    // A conservative local budget for public API calls. APK downloads and raw files are separate.
    static synchronized void apiRequest(SharedPreferences prefs) throws IOException{
        long now=System.currentTimeMillis(),start=prefs.getLong("limit:time",0);
        int count=prefs.getInt("limit:requests",0);
        if(now<start || now-start>=3600000){start=now;count=0;}
        if(count>=48)throw new IOException("GitHub · достигнут лимит проверок. Повторите позже.");
        prefs.edit().putLong("limit:time",start).putInt("limit:requests",count+1).apply();
    }

    static String releases(Context context,String repo,boolean force) throws IOException,JSONException {
        SharedPreferences cache=context.getSharedPreferences("public_releases",Context.MODE_PRIVATE);
        if(!Release.repository(repo))throw new IOException("Недопустимый адрес проекта.");
        long age=System.currentTimeMillis()-cache.getLong("time:"+repo,0);
        String previous=cache.getString("assets:"+repo,null);
        if(!force && age>=0 && age<3600000 && previous!=null)return previous;
        apiRequest(context.getSharedPreferences("project_index",Context.MODE_PRIVATE));
        URL url=new URL("https://api.github.com/repos/"+Release.OWNER+"/"+repo+"/releases?per_page=100");
        HttpsURLConnection connection=connect(url);
        try {
            connection.setRequestProperty("Accept","application/vnd.github+json");
            int status=connection.getResponseCode();
            if(status==404){
                cache.edit().putString("assets:"+repo,"[]").putLong("time:"+repo,System.currentTimeMillis()).apply();
                return "[]";
            }
            if(status==403 || status==429)throw new IOException("GitHub ограничил запросы. Проверьте позже.");
            if(status!=200)throw new IOException("GitHub недоступен ("+status+").");
            String body;
            try(InputStream source=connection.getInputStream()){body=readText(source);}
            // Cache only the public fields needed by the picker, never auth or redirect data.
            JSONArray data=new JSONArray(body), result=new JSONArray();
            for(int i=0;i<data.length();i++){
                JSONObject release=data.getJSONObject(i);
                if(release.optBoolean("draft",true))continue;
                JSONArray assets=release.getJSONArray("assets");
                for(int j=0;j<assets.length();j++) {
                    JSONObject a=assets.getJSONObject(j);
                    if(!"uploaded".equals(a.optString("state")) || !a.optString("name").endsWith(".apk"))continue;
                    result.put(new JSONObject().put("tag",release.getString("tag_name")).put("preview",release.getBoolean("prerelease"))
                        .put("name",a.getString("name")).put("url",a.getString("browser_download_url"))
                        .put("size",a.getLong("size")).put("digest",a.optString("digest","")));
                }
            }
            String text=result.toString();
            if(text.length()>262144)throw new IOException("Слишком большой список выпусков.");
            cache.edit().putString("assets:"+repo,text).putLong("time:"+repo,System.currentTimeMillis()).apply();
            return text;
        } finally { connection.disconnect(); }
    }

    static Release choose(App app,String text) throws JSONException {
        JSONArray releases=new JSONArray(text);
        Release latest=null,stable=null;
        for(int i=0;i<releases.length();i++){
            JSONObject row=releases.getJSONObject(i);
            Release candidate=Release.parse(app.repo,app.glob,app.preview,row.getString("tag"),row.getBoolean("preview"),
                    row.getString("name"),row.getString("url"),row.getString("digest"),row.getLong("size"));
            if(candidate!=null && (latest==null || Release.compare(candidate.version,latest.version)>0))latest=candidate;
            if(app.stableAsset()!=null){
                Release promoted=Release.parse(app.repo,app.stableAsset(),false,row.getString("tag"),row.getBoolean("preview"),
                    row.getString("name"),row.getString("url"),row.getString("digest"),row.getLong("size"));
                if(promoted!=null && (stable==null || Release.compare(promoted.version,stable.version)>0))stable=promoted;
            }
        }
        // A missing stable APK must not switch an existing stable profile back to Preview.
        if(stable!=null)return stable;
        return app.preview && app.onStable()?null:latest;
    }

    static void clean(Context context) {
        File[] paths=context.getCacheDir().listFiles();
        if(paths==null)return;
        long before=System.currentTimeMillis()-24L*60*60*1000;
        for(File path:paths)if(path.getName().matches("[0-9a-f]{64}\\.apk|bulba-[0-9]+\\.part") &&
                path.lastModified()<before) path.delete();
    }
    static void download(Context context,App app,Release release,IntConsumer progress) throws IOException {
        if(context.getCacheDir().getUsableSpace()<release.bytes+8L*1024*1024)throw new IOException("Недостаточно места для загрузки APK.");
        File temporary=File.createTempFile("bulba-",".part",context.getCacheDir());
        try {
            fetch(release,temporary,progress);
            File destination=ApkProvider.file(context,release);
            if(!temporary.renameTo(destination))throw new IOException("Не удалось сохранить APK.");
            verifyPackage(context,app,release);
        } finally {temporary.delete();}
    }
    static void verifyPackage(Context context,App app,Release release) throws IOException {
        File file=ApkProvider.file(context,release);
        PackageManager pm=context.getPackageManager();
        PackageInfo archive=pm.getPackageArchiveInfo(file.getAbsolutePath(),0);
        if(archive==null || !app.packageId.equals(archive.packageName) ||
                !release.version.equalsIgnoreCase(archive.versionName) || file.length()!=release.bytes) {
            file.delete();
            throw new IOException("Имя или версия файла не совпадают с выпуском. Установка отменена.");
        }
        try {
            PackageInfo installed=pm.getPackageInfo(app.packageId,0);
            if (installed.versionCode>=archive.versionCode)
                throw new IOException("Уже установлена эта или более новая версия.");
        }catch(PackageManager.NameNotFoundException ignored){}
    }

    private static void fetch(Release release,File to,IntConsumer progress) throws IOException {
        URL url=new URL(release.url);
        for(int i=0;i<4;i++){
            HttpsURLConnection connection=connect(url);
            try {
                int status=connection.getResponseCode();
                if(status==301 || status==302 || status==303 || status==307 || status==308) {
                    String destination=connection.getHeaderField("Location");
                    if(destination==null || !Release.allowedRedirect(url=new URL(url,destination)))
                        throw new IOException("Неизвестный адрес загрузки. Установка отменена.");
                    continue;
                }
                if(status!=200)throw new IOException("Не удалось скачать APK с GitHub ("+status+").");
                try(InputStream source=connection.getInputStream();FileOutputStream stream=new FileOutputStream(to)){
                    release.transfer(source,stream,progress);
                }
                return;
            } finally {connection.disconnect();}
        }
        throw new IOException("Слишком много перенаправлений.");
    }
}
