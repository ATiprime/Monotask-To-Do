package com.monotask.quick;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;

import com.monotask.shell.MainActivity;
import com.monotask.shell.StoreUtil;

/** Receives todos sent from the weeder; refuses when the five slots are full. */
public class QuickProvider extends ContentProvider {
    public static final String AUTHORITY = "com.monotask.quick.provider";
    public static final Uri CONTENT_URI = Uri.parse("content://" + AUTHORITY + "/items");
    private static final String STORE_KEY = "monotask.quick.v1";
    private static final int MAX_ITEMS = 5;

    @Override
    public boolean onCreate() {
        return true;
    }

    @Override
    public Cursor query(Uri uri, String[] projection, String selection,
                        String[] selectionArgs, String sortOrder) {
        MatrixCursor cursor = new MatrixCursor(new String[]{"count"});
        cursor.addRow(new Object[]{StoreUtil.activeCount(getContext(), STORE_KEY)});
        return cursor;
    }

    @Override
    public Uri insert(Uri uri, ContentValues values) {
        if (values == null) return null;
        String text = values.getAsString("text");
        if (text == null || text.trim().isEmpty()) return null;
        Long created = values.getAsLong("createdAt");
        Boolean done = values.getAsBoolean("done");
        String id = StoreUtil.append(getContext(), STORE_KEY, "quick", text,
                created == null ? 0L : created, done != null && done, MAX_ITEMS);
        if (id == null) return null;
        MainActivity.notifyStoreChanged();
        return Uri.withAppendedPath(CONTENT_URI, id);
    }

    @Override
    public int delete(Uri uri, String selection, String[] selectionArgs) {
        return 0;
    }

    @Override
    public int update(Uri uri, ContentValues values, String selection, String[] selectionArgs) {
        return 0;
    }

    @Override
    public String getType(Uri uri) {
        return "vnd.android.cursor.item/vnd.monotask.quick.item";
    }
}
