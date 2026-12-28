package dev.bylbyshik.bulba;

import java.io.IOException;
import java.io.InterruptedIOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.URL;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.Locale;
import java.util.function.IntConsumer;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/** Only public releases from a repository named in the bundled catalog may supply a package. */
final class Release {
    static final String OWNER = "BYlbyshik";
    static final String HOME = "https://github.com/" + OWNER + "/";
    private static final String NUMBER = "(0|[1-9][0-9]{0,5})";
    private static final Pattern VERSION = Pattern.compile(NUMBER+"\\."+NUMBER+"\\."+NUMBER+"(?:-preview\\."+NUMBER+")?");
    final String version, url, sha;
    final long bytes;

    private Release(String version, String url, String digest, long bytes) {
        this.version=version;
        this.url=url;
        this.sha=digest.substring(7).toLowerCase(Locale.ROOT);
        this.bytes=bytes;
    }

    static boolean validVersion(String version) {
        return version!=null && VERSION.matcher(version.toLowerCase(Locale.ROOT)).matches();
    }

    static int compare(String a, String b) {
        Matcher left=VERSION.matcher(a.toLowerCase(Locale.ROOT));
        Matcher right=VERSION.matcher(b.toLowerCase(Locale.ROOT));
        if (!left.matches() || !right.matches()) throw new IllegalArgumentException("Invalid version");
        for (int i=1;i<=4;i++) {
            int l=left.group(i)==null?Integer.MAX_VALUE:Integer.parseInt(left.group(i));
            int r=right.group(i)==null?Integer.MAX_VALUE:Integer.parseInt(right.group(i));
            if (l!=r) return Integer.compare(l,r);
        }
        return 0;
    }

    static boolean repository(String repo) {
        return repo!=null && repo.matches("[A-Za-z0-9._-]{1,100}") && !repo.matches("\\.+");
    }
    static boolean apkPattern(String glob) {
        return glob!=null && glob.length()<=128 && glob.matches("[A-Za-z0-9_-][A-Za-z0-9_.-]*(?:\\*[A-Za-z0-9_.-]*)?\\.apk");
    }

    static Release parse(String repo, String glob, boolean preview, String tag, boolean prerelease,
                         String asset, String download, String hash, long size) {
        if (!repository(repo) || !apkPattern(glob) ||
            tag==null || asset==null || hash==null ||
            !hash.matches("sha256:[0-9a-fA-F]{64}") || size<=0 || size>1024L*1024*1024) return null;
        String prefix;
        if ("ImLauncher".equals(repo)) {
            // Its Android beta APK uses a numeric versionName. Only the filename carries "-beta".
            if (preview || !prerelease) return null;
            prefix="android-v";
        } else {
            if (preview!=prerelease) return null;
            prefix=preview || ("orbit-launcher".equals(repo) && tag.startsWith("android-"))?"android-":"v";
        }
        if (!tag.startsWith(prefix)) return null;
        String version=tag.substring(prefix.length()).toLowerCase(Locale.ROOT);
        if (!validVersion(version) || version.contains("-preview.")!=preview) return null;
        String expected=glob.replace("*", version.replace("-preview.","-Preview."));
        if (!expected.equals(asset) || !(HOME+repo+"/releases/download/"+tag+"/"+asset).equals(download)) return null;
        return new Release(version,download,hash,size);
    }

    static boolean allowedRedirect(URL url) {
        String host=url.getHost();
        return "https".equals(url.getProtocol()) && url.getUserInfo()==null &&
            (url.getPort()==-1 || url.getPort()==443) &&
            ("release-assets.githubusercontent.com".equals(host) || "objects.githubusercontent.com".equals(host) ||
             "github-releases.githubusercontent.com".equals(host));
    }

    void transfer(InputStream source, OutputStream target, IntConsumer changed) throws IOException {
        MessageDigest hash;
        try { hash=MessageDigest.getInstance("SHA-256"); }
        catch (NoSuchAlgorithmException impossible) { throw new AssertionError(impossible); }
        byte[] buffer = new byte[65536];
        long read=0;
        int previous=-1;
        for (int n;(n=source.read(buffer))!=-1;) {
            if (Thread.currentThread().isInterrupted()) throw new InterruptedIOException();
            if ((read+=n)>bytes) throw new IOException("Размер загрузки отличается от указанного в релизе.");
            hash.update(buffer,0,n);
            target.write(buffer,0,n);
            int progress=(int)(read*100L/bytes);
            if (previous!=progress) { previous=progress; changed.accept(progress); }
        }
        if (read!=bytes) throw new IOException("Загрузка прервалась. Попробуйте ещё раз.");
        byte[] expected=new byte[32];
        for (int i=0;i<32;i++) expected[i]=(byte)Integer.parseInt(sha.substring(i*2,i*2+2),16);
        if (!MessageDigest.isEqual(expected,hash.digest())) throw new IOException("Контрольная сумма APK не совпала. Установка отменена.");
    }
}
