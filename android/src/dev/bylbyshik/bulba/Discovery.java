package dev.bylbyshik.bulba;

import android.content.Context;
import android.content.SharedPreferences;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.util.Base64;
import org.json.*;
import javax.net.ssl.HttpsURLConnection;
import java.io.*;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.*;
import dev.bylbyshik.bulba.Catalog.App;

/** Fetch only public listings from the publisher. No remote URLs enter the installer. */
final class Discovery {
    static final String API="https://api.github.com/users/"+Release.OWNER+"/repos?type=owner&per_page=100&page=";
    static final String RAW="https://raw.githubusercontent.com/"+Release.OWNER+"/";
    private static final String[] ICONS={"icon.png","assets/icon.png","logo.png","assets/logo.png"};
    private static final int PNG_LIMIT=1_048_576, MANIFEST_LIMIT=32768, MAX_PAGES=5, RAW_LIMIT=42;
    private static final long TTL=3600000L;
    interface Source { byte[] get(String url,int limit) throws IOException; }
    private final Source source;
    private final SharedPreferences cache;
    private final Set<String> builtIn=new HashSet<>(),packages=new HashSet<>();
    private int requests,iconSpace=1_800_000;
    private boolean interrupted;
    String notice;

    Discovery(Context context,List<App> entries,Source source) {
        this.source=source;
        cache=context.getSharedPreferences("project_index",Context.MODE_PRIVATE);
        for(App a:entries)if(!a.discovered()){
            builtIn.add(key(a.repo));
            if(a.packageId!=null)packages.add(key(a.packageId));
        }
    }

    static byte[] read(String address,int limit) throws IOException {
        boolean api=address.startsWith(API);
        if(!api && !address.startsWith(RAW))throw new IOException();
        HttpsURLConnection c=Catalog.connect(new URL(address));
        c.setConnectTimeout(5000);c.setReadTimeout(7000);
        if(api)c.setRequestProperty("Accept","application/vnd.github+json");
        try{
            int status=c.getResponseCode();
            if(status==404 && !api)return null;
            if(status==403 || status==429)throw new IOException("GitHub ограничил запросы. Повторите позже.");
            if(status!=200 || c.getContentLengthLong()>limit)throw new IOException();
            try(InputStream in=c.getInputStream()){
                ByteArrayOutputStream out=new ByteArrayOutputStream();
                byte[] buffer=new byte[16384];
                for(int n;(n=in.read(buffer))!=-1;){
                    if(Thread.currentThread().isInterrupted() || out.size()+n>limit)throw new IOException();
                    out.write(buffer,0,n);
                }
                return out.toByteArray();
            }
        }finally{c.disconnect();}
    }
    private static String key(String s){return s.toLowerCase(Locale.ROOT);}
    private static String field(JSONObject obj,String k){
        Object value=obj==null?null:obj.opt(k);
        return value instanceof String?(String)value:"";
    }
    private static String caption(String s,String fallback,int limit){
        String clean=s.replaceAll("[\\p{Cc}\\p{Cf}\\p{Zl}\\p{Zp}]"," ").replaceAll("\\s+"," ").trim();
        if(clean.isEmpty())return fallback;
        return clean.codePointCount(0,clean.length())>limit?clean.substring(0,clean.offsetByCodePoints(0,limit-1))+"…":clean;
    }
    static boolean path(String s){
        if(s.isEmpty() || s.length()>200)return false;
        for(String part:s.split("/",-1))if(!part.matches("[a-zA-Z0-9._-]+") || part.matches("\\.+"))return false;
        return true;
    }
    static boolean packageName(String pkg){
        return pkg.length()<=150 && pkg.matches("[A-Za-z][A-Za-z0-9_]*(\\.[A-Za-z][A-Za-z0-9_]*)+")
            && !key(pkg).startsWith("android.") && !key(pkg).startsWith("com.android.")
            && !key(pkg).startsWith("com.google.android.");
    }
    private static String json(byte[] bytes) throws JSONException{
        String text=new String(bytes,StandardCharsets.UTF_8);
        // Keep the platform JSON parser out of deeply nested untrusted input.
        int depth=0;boolean quoted=false;
        for(int i=0;i<text.length();i++){
            char ch=text.charAt(i);
            if(quoted && ch=='\\'){i++;continue;}
            if(ch=='"')quoted=!quoted;
            if(!quoted && (ch==39 || ch=='/' || ch=='#'))throw new JSONException("Invalid JSON");
            if(!quoted && (ch=='['||ch=='{') && ++depth>32)throw new JSONException("depth");
            if(!quoted && (ch==']'||ch=='}') && --depth<0)throw new JSONException("depth");
        }
        if(depth!=0 || quoted)throw new JSONException("unclosed");
        return text;
    }

    static Bitmap thumbnail(byte[] bytes){
        if(bytes==null || bytes.length<33 || bytes.length>PNG_LIMIT)return null;
        byte[] sig={(byte)137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82};
        for(int i=0;i<sig.length;i++)if(bytes[i]!=sig[i])return null;
        try{
            BitmapFactory.Options opts=new BitmapFactory.Options();
            opts.inJustDecodeBounds=true;
            BitmapFactory.decodeByteArray(bytes,0,bytes.length,opts);
            int w=opts.outWidth,h=opts.outHeight;
            if(!"image/png".equals(opts.outMimeType)||w<1||h<1||w>2048||h>2048)return null;
            opts.inJustDecodeBounds=false;
            opts.inSampleSize=1;
            while(Math.max(w,h)/opts.inSampleSize>190)opts.inSampleSize*=2;
            Bitmap b=BitmapFactory.decodeByteArray(bytes,0,bytes.length,opts);
            if(b==null || b.getWidth()>192 || b.getHeight()>192)return null;
            float ratio=96f/Math.max(b.getWidth(),b.getHeight());
            return ratio>=1?b:Bitmap.createScaledBitmap(b,Math.max(1,Math.round(b.getWidth()*ratio)),
                Math.max(1,Math.round(b.getHeight()*ratio)),true);
        }catch(RuntimeException invalid){return null;}
    }
    private static String storeIcon(Bitmap icon){
        ByteArrayOutputStream out=new ByteArrayOutputStream();
        if(!icon.compress(Bitmap.CompressFormat.PNG,100,out) || out.size()>49152)return "";
        return Base64.encodeToString(out.toByteArray(),Base64.NO_WRAP);
    }
    private byte[] raw(String base,String relative,int limit) throws IOException{
        if(requests>=RAW_LIMIT || interrupted || Thread.currentThread().isInterrupted())throw new IOException();
        requests++;
        try{return source.get(base+relative,limit);}
        catch(IOException e){interrupted=true;throw e;}
    }
    private JSONObject metadata(JSONObject entry,JSONObject old,boolean force) throws JSONException,IOException{
        String repo=entry.getString("repo"),branch=field(entry,"branch");
        if(!path(branch))return entry;
        if(!force && old!=null && old.optBoolean("loaded") &&
                field(old,"branch").equals(branch) && !field(entry,"push").isEmpty() && field(entry,"push").equals(field(old,"push"))){
            return old;
        }
        String base=RAW+repo+"/refs/heads/"+branch+"/";
        byte[] data=raw(base,"bulba.json",MANIFEST_LIMIT);
        JSONObject manifest=data==null?null:new JSONObject(json(data));
        JSONObject android=manifest==null?null:manifest.optJSONObject("android");
        String asset=field(android,"asset"),pkg=field(android,"packageId");
        JSONObject enriched=new JSONObject(entry.toString());
        enriched.put("name",caption(field(manifest,"name"),repo,64));
        enriched.put("about",caption(field(manifest,"description"),field(entry,"about"),215));
        if(packageName(pkg) && Release.apkPattern(asset)){
            enriched.put("pkg",pkg).put("asset",asset);
        }
        LinkedHashSet<String> icons=new LinkedHashSet<>();
        String preferred=field(manifest,"icon");
        if(path(preferred) && key(preferred).endsWith(".png"))icons.add(preferred);
        Collections.addAll(icons,ICONS);
        for(String file:icons){
            Bitmap icon=thumbnail(raw(base,file,PNG_LIMIT));
            if(icon!=null){enriched.put("image",storeIcon(icon));break;}
        }
        return enriched.put("loaded",true);
    }

    private Map<String,JSONObject> repos() throws IOException,JSONException {
        Map<String,JSONObject> list=new LinkedHashMap<>();
        for(int p=1;p<=MAX_PAGES;p++){
            Catalog.apiRequest(cache);
            byte[] data=source.get(API+p,3_145_728);
            if(data==null)throw new IOException();
            JSONArray rows=new JSONArray(json(data));
            if(rows.length()>100)throw new IOException();
            for(int i=0;i<rows.length();i++){
                JSONObject row=rows.getJSONObject(i);
                String repo=field(row,"name"),owner=field(row.optJSONObject("owner"),"login");
                if(!Release.repository(repo) || !Release.OWNER.equalsIgnoreCase(owner)
                        || !(owner+"/"+repo).equalsIgnoreCase(field(row,"full_name"))
                        || !Boolean.FALSE.equals(row.opt("private")) || !Boolean.FALSE.equals(row.opt("fork"))
                        || !"public".equals(field(row,"visibility")) || row.optBoolean("disabled")
                        || builtIn.contains(key(repo)) || list.containsKey(key(repo)))continue;
                list.put(key(repo),new JSONObject().put("repo",repo).put("branch",field(row,"default_branch"))
                        .put("push",field(row,"pushed_at")).put("about",caption(field(row,"description"),"",215)));
            }
            if(rows.length()<100)break;
            if(p==MAX_PAGES)notice="Показаны первые 500 репозиториев GitHub.";
        }
        return list;
    }
    private Map<String,JSONObject> cached(){
        Map<String,JSONObject> rows=new LinkedHashMap<>();
        try{
            JSONArray list=new JSONArray(cache.getString("rows","[]"));
            for(int i=0;i<Math.min(500,list.length());i++){
                JSONObject row=list.getJSONObject(i);
                String repo=field(row,"repo");
                if(Release.repository(repo) && !builtIn.contains(key(repo)))rows.put(key(repo),row);
            }
        }catch(JSONException|RuntimeException invalid){rows.clear();}
        return rows;
    }
    private List<App> toApps(Collection<JSONObject> entries){
        List<App> apps=new ArrayList<>();
        Set<String> used=new HashSet<>(packages);
        for(JSONObject entry:entries){
            String repo=field(entry,"repo"),name=caption(field(entry,"name"),repo,64);
            String pkg=field(entry,"pkg"),asset=field(entry,"asset");
            if(!packageName(pkg) || !Release.apkPattern(asset) || !used.add(key(pkg))){pkg=null;asset=null;}
            App a=new App("repo:"+key(repo),repo,name,caption(field(entry,"about"),"Публичный проект "+Release.OWNER,215),pkg,asset,false);
            String image=field(entry,"image");
            if(!image.isEmpty() && image.length()<=65536){
                try{a.artwork=thumbnail(Base64.decode(image,Base64.NO_WRAP));}
                catch(IllegalArgumentException ignored){}
            }
            apps.add(a);
        }
        return apps;
    }
    List<App> sync(boolean force){
        Map<String,JSONObject> old=cached();
        long age=System.currentTimeMillis()-cache.getLong("success",0);
        if(!force && age>=0 && age<TTL)return toApps(old.values());
        try{
            Map<String,JSONObject> entries=repos();
            JSONArray result=new JSONArray();
            List<String> keys=new ArrayList<>(entries.keySet());
            // Rotate the starting point so new or changed projects beyond the budget get a turn.
            if(!keys.isEmpty())Collections.rotate(keys,-Math.floorMod(cache.getInt("cursor",0),keys.size()));
            int next=0;
            long deadline=android.os.SystemClock.elapsedRealtime()+24000;
            for(String key:keys){
                if(Thread.currentThread().isInterrupted())throw new IOException();
                JSONObject previous=old.get(key),row=entries.get(key);
                try{
                    if(android.os.SystemClock.elapsedRealtime()>deadline)throw new IOException();
                    row=metadata(row,previous,force);next++;
                }catch(IOException unavailable){
                    if(previous!=null && field(previous,"repo").equals(field(row,"repo")))row=previous;
                    notice="Часть сведений о проектах не удалось обновить.";
                }catch(JSONException badManifest){
                    notice="Часть описаний проектов недоступна.";
                }
                if(field(row,"image").length()>iconSpace)row.remove("image");
                iconSpace-=field(row,"image").length();
                entries.put(key,row);
            }
            for(JSONObject row:entries.values())result.put(row);
            SharedPreferences.Editor edit=cache.edit().putString("rows",result.toString());
            if(notice==null)edit.putLong("success",System.currentTimeMillis()).putInt("cursor",0);
            else edit.putLong("success",0).putInt("cursor",cache.getInt("cursor",0)+Math.max(next,1));
            edit.apply();
            return toApps(entries.values());
        }catch(IOException|JSONException|RuntimeException e){
            notice=e.getMessage()!=null && e.getMessage().startsWith("GitHub")?e.getMessage():
                old.isEmpty()?"Не удалось проверить новые проекты.":"Показаны сохранённые проекты. GitHub недоступен.";
            return toApps(old.values());
        }
    }
}
