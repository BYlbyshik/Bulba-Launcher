package dev.bylbyshik.bulba;
import java.io.*;
import java.net.URL;

public final class ReleaseChecks {
    static final String HASH="sha256:ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
    static void check(boolean valid){if(!valid)throw new AssertionError();}
    static Release get(String repo,String glob,String asset,String tag,boolean preview) {
        return get(repo,glob,asset,tag,preview,preview);
    }
    static Release get(String repo,String glob,String asset,String tag,boolean preview,boolean prerelease) {
        return Release.parse(repo,glob,preview,tag,prerelease,asset,Release.HOME+repo+"/releases/download/"+tag+"/"+asset,HASH,3);
    }
    public static void main(String[] args) throws Exception {
        check(get("AURA","AURA-*-Android.apk","AURA-0.3.11-Android.apk","v0.3.11",false)!=null);
        check(get("AURA","AURA-*-Android.apk","AURA-0.3.11-Android.apk","v0.3.11",false,true)==null);
        String glob="ImLauncher-Android-*-beta.apk",apk="ImLauncher-Android-0.3.1-beta.apk",tag="android-v0.3.1";
        Release beta=get("ImLauncher",glob,apk,tag,false,true);
        check(beta!=null && beta.version.equals("0.3.1"));
        check(Release.compare(beta.version,"0.3.0")>0 && Release.compare(beta.version,"0.3.2")<0);
        check(get("ImLauncher",glob,apk,tag,false,false)==null);
        check(get("ImLauncher",glob,apk,"v0.3.1",false,true)==null);
        check(get("ImLauncher",glob,apk,"android-v0.3.2",false,true)==null);
        check(get("ImLauncher",glob,"ImLauncher-Android-0.3.1.apk",tag,false,true)==null);
        check(get("ImLauncher",glob,"ImLauncher-Android-0.3.1-preview.1-beta.apk",tag+"-preview.1",false,true)==null);
        check(get("Some.Project",glob,apk,tag,false,true)==null);
        check(get("SIGIL","SIGIL-*.apk","SIGIL-1.0.1.apk","v1.0.1",false)!=null);
        check(get("NOXIS","NOXIS-*-android-arm64-debug.apk","NOXIS-0.11.5-android-arm64-debug.apk","v0.11.5",false)!=null);
        check(get("NOXIS","NOXIS-*-android-arm64-debug.apk","NOXIS-0.11.5-android-x86-debug.apk","v0.11.5",false)==null);
        Release next=get("Bulba-Launcher","Bulba-Launcher.apk","Bulba-Launcher.apk","v1.2.0",false);
        check(next!=null && Release.compare(next.version,"1.1.0")>0);
        check(Release.compare(next.version,"1.2.0")==0);
        check(get("orbit-launcher","Orbit-Mobile.apk","Orbit-Mobile.apk","v3.0.14",false)!=null);
        for(String edition:new String[]{"Classic","Complete","Assistant","Messenger"}){
            String asset="Orbit-"+edition+".apk";
            check(get("orbit-launcher",asset,asset,"android-3.0.15",false)!=null);
            check(get("orbit-launcher",asset,asset,"android-3.0.15",true)==null);
        }
        check(get("New.Project","Sketch-*.apk","Sketch-1.0.0.apk","v1.0.0",false)!=null);
        check(get("New.Project","Sketch-*.apk","Sketch-1.0.0.apk","android-1.0.0",false)==null);
        check(!Release.repository("..") && !Release.repository("a/b") && !Release.repository("%2F"));
        check(!Release.apkPattern("../path.apk") && !Release.apkPattern("https://a.b/app.apk"));
        check(!Release.apkPattern("app-**.apk") && !Release.apkPattern("app-*.exe"));
        for(String p:new String[]{"Mobile","Assistant","Messenger"})
            check(get("orbit-launcher","Orbit-"+p+"-*.apk","Orbit-"+p+"-3.0.14-Preview.1.apk","android-3.0.14-preview.1",true)!=null);
        check(get("orbit-launcher","Orbit-Mobile-*.apk","Orbit-Messenger-3.0.14-Preview.1.apk","android-3.0.14-preview.1",true)==null);
        check(get("AURA","AURA-*-Android.apk","AURA-fake-Android.apk","v0.3.11",false)==null);
        check(get("a/b","Test.apk","Test.apk","v0.0.0",false)==null);
        check(Release.parse("AURA","AURA.apk",false,"v0.3.11",false,"AURA.apk","https://github.com/other/AURA/releases/download/v0.3.11/AURA.apk",HASH,3)==null);
        check(!Release.allowedRedirect(new URL("http://release-assets.githubusercontent.com/asset")));
        check(!Release.allowedRedirect(new URL("https://release-assets.githubusercontent.com.other.org/asset")));
        check(!Release.allowedRedirect(new URL("https://user@release-assets.githubusercontent.com/asset")));
        check(Release.allowedRedirect(new URL("https://release-assets.githubusercontent.com/asset")));
        check(Release.compare("3.0.11-preview.1","3.0.8-preview.1")>0);
        check(Release.compare("3.0.11-preview.1","3.0.11-preview.2")<0);
        check(Release.compare("3.0.11","3.0.11-preview.1")>0);
        check(Release.compare("3.0.11","3.0.11")==0);
        Release release=get("box-inventory","BoxInventory.apk","BoxInventory.apk","v1.4.0",false);
        for(String value:new String[]{"abc","ab","ABC","abcd"}) {
            boolean valid;
            try {release.transfer(new ByteArrayInputStream(value.getBytes("UTF-8")),new ByteArrayOutputStream(),p->check(p<=100));valid=true;}
            catch(IOException expected){valid=false;}
            check(valid==value.equals("abc"));
        }
        System.out.println("PASS catalog assets, editions, release order, redirects, owner, size and digest");
    }
}
