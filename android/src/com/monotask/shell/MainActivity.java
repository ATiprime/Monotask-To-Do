package com.monotask.shell;

import android.app.Activity;
import android.content.pm.ActivityInfo;
import android.content.pm.PackageManager;
import android.graphics.Color;
import android.os.Bundle;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.TextView;

import java.lang.ref.WeakReference;

public class MainActivity extends Activity {
    private static WeakReference<MainActivity> current = new WeakReference<MainActivity>(null);

    private WebView webView;
    private LocalServer server;
    private String root = "weeder";
    private int port = 48766;
    private int background = Color.rgb(18, 23, 19);

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        current = new WeakReference<MainActivity>(this);

        readShellConfig();

        getWindow().setStatusBarColor(background);
        getWindow().setNavigationBarColor(background);
        int flags = getWindow().getDecorView().getSystemUiVisibility();
        flags &= ~View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR;
        getWindow().getDecorView().setSystemUiVisibility(flags);

        server = LocalServer.start(getAssets(), port);
        if (server == null) {
            TextView error = new TextView(this);
            error.setText("本地页面服务启动失败，请完全关闭应用后重试。");
            error.setTextColor(Color.WHITE);
            error.setTextSize(16f);
            error.setGravity(Gravity.CENTER);
            error.setBackgroundColor(background);
            setContentView(error);
            return;
        }

        webView = new WebView(this);
        webView.setBackgroundColor(background);
        webView.setOverScrollMode(View.OVER_SCROLL_NEVER);

        WebSettings settings = webView.getSettings();
        settings.setJavaScriptEnabled(true);
        settings.setDomStorageEnabled(true);
        settings.setDatabaseEnabled(true);
        settings.setAllowFileAccess(false);
        settings.setAllowContentAccess(false);
        settings.setSupportZoom(false);
        settings.setBuiltInZoomControls(false);
        settings.setDisplayZoomControls(false);
        settings.setSupportMultipleWindows(false);
        settings.setMediaPlaybackRequiresUserGesture(true);
        settings.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);

        webView.addJavascriptInterface(new Bridge(this), "AndroidShell");
        webView.setWebViewClient(new WebViewClient());
        setContentView(webView, new ViewGroup.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
        webView.loadUrl("http://127.0.0.1:" + port + "/" + root + "/?native=1");
    }

    private void readShellConfig() {
        try {
            ActivityInfo info = getPackageManager().getActivityInfo(
                    getComponentName(), PackageManager.GET_META_DATA);
            Bundle meta = info.metaData;
            if (meta != null) {
                root = meta.getString("monotask.path", root);
                Object value = meta.get("monotask.port");
                if (value instanceof Number) {
                    port = ((Number) value).intValue();
                } else if (value != null) {
                    try {
                        port = Integer.parseInt(String.valueOf(value));
                    } catch (NumberFormatException ignored) {
                    }
                }
            }
        } catch (Exception ignored) {
        }
        if ("quick".equals(root)) {
            background = Color.rgb(21, 22, 26);
        }
    }

    /** Called by the local ContentProvider after another app appended an item. */
    public static void notifyStoreChanged() {
        final MainActivity activity = current.get();
        if (activity == null) return;
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                if (activity.webView == null) return;
                activity.webView.evaluateJavascript(
                        "window.__reloadStore&&window.__reloadStore()", null);
            }
        });
    }

    @Override
    protected void onResume() {
        super.onResume();
        if (webView == null) return;
        webView.onResume();
        webView.evaluateJavascript("window.__onResume&&window.__onResume()", null);
    }

    @Override
    protected void onPause() {
        if (webView != null) webView.onPause();
        super.onPause();
    }

    @Override
    public void onBackPressed() {
        if (webView != null && webView.canGoBack()) {
            webView.goBack();
            return;
        }
        super.onBackPressed();
    }

    @Override
    protected void onDestroy() {
        current = new WeakReference<MainActivity>(null);
        if (webView != null) {
            webView.destroy();
            webView = null;
        }
        if (server != null) {
            server.stop();
            server = null;
        }
        super.onDestroy();
    }
}
