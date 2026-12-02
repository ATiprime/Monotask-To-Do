package com.monotask.shell;

import android.content.ContentValues;
import android.net.Uri;
import android.webkit.JavascriptInterface;
import android.widget.Toast;

/** JS bridge exposed to both WebViews as window.AndroidShell. */
public final class Bridge {
    private final MainActivity activity;

    Bridge(MainActivity activity) {
        this.activity = activity;
    }

    @JavascriptInterface
    public String readStore(String key) {
        return StoreUtil.read(activity, key);
    }

    @JavascriptInterface
    public void writeStore(String key, String value) {
        StoreUtil.write(activity, key, value);
    }

    @JavascriptInterface
    public String sendToQuick(String text, double createdAt, boolean done) {
        return insert("content://com.monotask.quick.provider/items", text, (long) createdAt, done);
    }

    @JavascriptInterface
    public String sendToWeeder(String text, double createdAt, boolean done) {
        return insert("content://com.monotask.weeder.provider/items", text, (long) createdAt, done);
    }

    @JavascriptInterface
    public String getDayMark() {
        return StoreUtil.read(activity, "monotask.daymark");
    }

    @JavascriptInterface
    public void setDayMark(String value) {
        StoreUtil.write(activity, "monotask.daymark", value);
    }

    @JavascriptInterface
    public void showToast(final String message) {
        if (message == null || message.isEmpty()) return;
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                Toast.makeText(activity, message, Toast.LENGTH_SHORT).show();
            }
        });
    }

    private String insert(String uri, String text, long createdAt, boolean done) {
        String clean = text == null ? "" : text.trim();
        if (clean.isEmpty()) return "empty";
        try {
            ContentValues values = new ContentValues();
            values.put("text", clean);
            values.put("createdAt", createdAt);
            values.put("done", done);
            Uri result = activity.getContentResolver().insert(Uri.parse(uri), values);
            return result == null ? "full" : "ok";
        } catch (Exception error) {
            return "missing";
        }
    }
}
