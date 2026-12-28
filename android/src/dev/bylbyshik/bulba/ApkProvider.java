package dev.bylbyshik.bulba;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Context;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;

import java.io.File;
import java.io.FileNotFoundException;

public final class ApkProvider extends ContentProvider {
    static final String MIME="application/vnd.android.package-archive";
    private static final String BASE="content://dev.bylbyshik.bulba.packages/";
    static Uri uri(Release release) { return Uri.parse(BASE+release.sha+".apk"); }
    static File file(Context app, Release release) { return new File(app.getCacheDir(),release.sha+".apk"); }
    private File resolve(Uri uri) {
        String name=uri.getLastPathSegment();
        if (name==null || !name.matches("[0-9a-f]{64}\\.apk") || !uri.toString().equals(BASE+name)) return null;
        File file=new File(getContext().getCacheDir(),name);
        return file.isFile()?file:null;
    }

    @Override public boolean onCreate(){return true;}
    @Override public String getType(Uri uri){return resolve(uri)==null ? null : MIME;}
    @Override public ParcelFileDescriptor openFile(Uri uri,String mode) throws FileNotFoundException {
        File file=resolve(uri);
        if (file==null || !"r".equals(mode)) throw new FileNotFoundException();
        return ParcelFileDescriptor.open(file,ParcelFileDescriptor.MODE_READ_ONLY);
    }
    @Override public Cursor query(Uri uri,String[] fields,String filter,String[] args,String sort) {
        File file=resolve(uri);
        String[] cols=fields==null?new String[]{OpenableColumns.DISPLAY_NAME,OpenableColumns.SIZE}:fields;
        MatrixCursor cursor=new MatrixCursor(cols);
        if (file!=null) {
            Object[] row=new Object[cols.length];
            for (int i=0;i<cols.length;i++) {
                if (OpenableColumns.DISPLAY_NAME.equals(cols[i])) row[i]="Bulba-Package.apk";
                if (OpenableColumns.SIZE.equals(cols[i])) row[i]=file.length();
            }
            cursor.addRow(row);
        }
        return cursor;
    }
    @Override public Uri insert(Uri uri, ContentValues values){throw new UnsupportedOperationException();}
    @Override public int delete(Uri uri,String where,String[] args){throw new UnsupportedOperationException();}
    @Override public int update(Uri uri, ContentValues v,String where,String[] args){throw new UnsupportedOperationException();}
}
