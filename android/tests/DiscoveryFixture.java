package dev.bylbyshik.bulba;

import android.graphics.*;
import java.io.*;
import java.nio.charset.StandardCharsets;
import org.json.*;

/** Compiled into a separate test-only APK without INTERNET permission. */
final class DiscoveryFixture implements Discovery.Source {
    private static byte[] text(String s){return s.getBytes(StandardCharsets.UTF_8);}
    private static JSONObject repo(String name) throws JSONException{
        return new JSONObject().put("name",name).put("owner",new JSONObject().put("login",Release.OWNER))
            .put("full_name",Release.OWNER+"/"+name).put("private",false).put("visibility","public")
            .put("fork",false).put("default_branch","production").put("pushed_at","2026-10-12");
    }
    private static byte[] sampleIcon(){
        Bitmap logo=Bitmap.createBitmap(96,96,Bitmap.Config.ARGB_8888);
        Canvas canvas=new Canvas(logo);canvas.drawColor(0xff125342);
        Paint paint=new Paint(Paint.ANTI_ALIAS_FLAG);
        paint.setColor(0xffcef48c);
        canvas.drawCircle(48,48,30,paint);
        paint.setColor(0xff125342);
        canvas.drawCircle(62,34,25,paint);
        paint.setColor(0xffffd78d);canvas.drawCircle(64,29,9,paint);
        ByteArrayOutputStream out=new ByteArrayOutputStream();
        logo.compress(Bitmap.CompressFormat.PNG,100,out);return out.toByteArray();
    }
    @Override public byte[] get(String url,int limit) throws IOException{
        try{
            if(url.equals(Discovery.API+1)){
                if(Discovery.path("../icon.png")||Discovery.path("/www")||Discovery.path("https://a.org/x")
                        ||Discovery.path("%2E%2E/config")||Discovery.packageName("android.random")
                        ||Discovery.thumbnail(new byte[50])!=null)throw new AssertionError("Validation");
                JSONArray list=new JSONArray();
                list.put(repo("aura")).put(repo("ImLauncher")).put(repo("Other").put("owner",new JSONObject().put("login","another")))
                    .put(repo("Private").put("private",true)).put(repo("bad/name"));
                while(list.length()<100)list.put(repo("Skipped"+list.length()).put("fork",true));
                return text(list.toString());
            }
            if(url.equals(Discovery.API+2))return text(new JSONArray().put(repo("Moon.Tools")).put(repo("moon.tools"))
                .put(repo("Samples")).put(repo("Handbook")).toString());
            String root=Discovery.RAW+"Moon.Tools/refs/heads/production/";
            if(url.equals(root+"bulba.json"))return text(new JSONObject().put("name","Луна")
                .put("description","Тестовый проект для проверки каталога.").put("icon","pictures/night.png")
                .put("android",new JSONObject().put("packageId","dev.example.moon").put("asset","Moon-*.apk")).toString());
            if(url.equals(root+"pictures/night.png") || url.equals(Discovery.RAW+"Samples/refs/heads/production/assets/logo.png"))
                return sampleIcon();
            if(url.equals(Discovery.RAW+"Samples/refs/heads/production/bulba.json"))return null;
            if(url.equals(Discovery.RAW+"Handbook/refs/heads/production/bulba.json"))return text(new JSONObject()
                .put("name","Справочник").put("icon","../secret.png")
                .put("android",new JSONObject().put("asset","https://example.com/a.apk").put("packageId","android.fake"))
                .toString());
            if(url.startsWith(Discovery.RAW+"Samples/refs/heads/production/")||
                    url.startsWith(Discovery.RAW+"Handbook/refs/heads/production/")){
                if(!url.matches(".*production/(assets/)?(icon|logo)\\.png"))throw new AssertionError("Path");
                return null;
            }
            throw new AssertionError("Unexpected URL");
        }catch(JSONException ex){throw new AssertionError(ex);}
    }
    private static JSONObject asset(String repo,String tag,String file,boolean preview) throws JSONException{
        return new JSONObject().put("name",file).put("tag",tag).put("preview",preview)
            .put("digest","sha256:0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef")
            .put("size",1234567).put("url",Release.HOME+repo+"/releases/download/"+tag+"/"+file);
    }
    static String releases(android.content.Context context,String repo,boolean force) throws JSONException,IOException{
        JSONArray list=new JSONArray();
        if("Moon.Tools".equals(repo))list.put(asset(repo,"v1.2.3","Moon-1.2.3.apk",false));
        if("ImLauncher".equals(repo)){
            list.put(asset(repo,"v1.0.0","ImLauncher-Android-1.0.0-beta.apk",false));
            list.put(asset(repo,"android-v0.3.2","ImLauncher-Android-0.3.2-beta.apk",false));
            list.put(asset(repo,"android-v0.3.0","ImLauncher-Android-0.3.0-beta.apk",true));
            list.put(asset(repo,"android-v0.3.1","ImLauncher-Android-0.3.1-beta.apk",true));
            list.put(asset(repo,"android-v0.2.9","ImLauncher-Android-0.2.9-beta.apk",true));
            for(Catalog.App app:Catalog.read(context))if(repo.equals(app.repo)){
                if(!"ru.imcraft.imlauncher".equals(app.packageId))throw new AssertionError("ImLauncher package");
                app.release=Catalog.choose(app,list.toString());
                if(app.release==null || !app.release.version.equals("0.3.1"))throw new AssertionError("ImLauncher selection");
                app.installed="0.3.0";
                if(!app.hasUpdate() || !app.canInstall())throw new AssertionError("Missing ImLauncher update");
                app.installed="0.3.1";
                if(app.hasUpdate() || app.canInstall())throw new AssertionError("ImLauncher already current");
            }
        }
        if("orbit-launcher".equals(repo)){
            list.put(asset(repo,"android-3.0.14-preview.3","Orbit-Mobile-3.0.14-Preview.3.apk",true));
            for(String edition:new String[]{"Classic","Complete","Messenger","Assistant"})
                list.put(asset(repo,"android-3.0.15","Orbit-"+edition+".apk",false));
            list.put(asset(repo,"v3.0.14","Orbit-Mobile.apk",false));
            for(Catalog.App app:Catalog.read(context))if(repo.equals(app.repo)){
                Release selected=Catalog.choose(app,list.toString());
                if(selected==null || !selected.version.equals("3.0.15"))throw new AssertionError("Stable upgrade "+app.id);
                if(app.preview){
                    String name=app.glob.replace("*","3.0.16-Preview.1");
                    String previews=new JSONArray().put(asset(repo,"android-3.0.16-preview.1",name,true)).toString();
                    app.installed="3.0.15";
                    if(Catalog.choose(app,previews)!=null)throw new AssertionError("Unexpected Preview fallback");
                    app.installed="3.0.14-preview.1";
                    if(Catalog.choose(app,previews)==null)throw new AssertionError("Preview migration lost");
                }
            }
        }
        return list.toString();
    }
}
