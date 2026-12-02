package com.monotask.shell;

import android.content.res.AssetManager;

import java.io.BufferedInputStream;
import java.io.BufferedOutputStream;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.InetAddress;
import java.net.InetSocketAddress;
import java.net.ServerSocket;
import java.net.Socket;
import java.net.URLDecoder;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/**
 * Serves the packaged web assets on 127.0.0.1 so the WebView keeps the same origin
 * as previous versions (localStorage survives upgrades).
 */
public final class LocalServer {
    private final AssetManager assets;
    private final int port;
    private final ExecutorService workers = Executors.newFixedThreadPool(3);
    private ServerSocket serverSocket;
    private volatile boolean running;

    private LocalServer(AssetManager assets, int port) {
        this.assets = assets;
        this.port = port;
    }

    public static LocalServer start(AssetManager assets, int port) {
        LocalServer server = new LocalServer(assets, port);
        return server.start() ? server : null;
    }

    private boolean start() {
        try {
            serverSocket = new ServerSocket();
            serverSocket.setReuseAddress(true);
            serverSocket.bind(new InetSocketAddress(InetAddress.getByName("127.0.0.1"), port), 40);
            running = true;
            Thread accept = new Thread(new Runnable() {
                @Override
                public void run() {
                    while (running) {
                        try {
                            final Socket client = serverSocket.accept();
                            workers.execute(new Runnable() {
                                @Override
                                public void run() {
                                    handle(client);
                                }
                            });
                        } catch (IOException error) {
                            if (!running) return;
                            try {
                                Thread.sleep(80);
                            } catch (InterruptedException ignored) {
                                return;
                            }
                        }
                    }
                }
            }, "monotask-assets");
            accept.setDaemon(true);
            accept.start();
            return true;
        } catch (Exception error) {
            stop();
            return false;
        }
    }

    public void stop() {
        running = false;
        try {
            if (serverSocket != null) serverSocket.close();
        } catch (IOException ignored) {
        }
        serverSocket = null;
        workers.shutdownNow();
    }

    private void handle(Socket client) {
        try {
            client.setSoTimeout(5000);
            InputStream input = new BufferedInputStream(client.getInputStream());
            String requestLine = readLine(input);
            if (requestLine == null || requestLine.isEmpty()) return;

            String[] parts = requestLine.split(" ");
            if (parts.length < 2 || !"GET".equalsIgnoreCase(parts[0])) {
                respond(client, 405, "text/plain", "Method Not Allowed".getBytes("UTF-8"));
                return;
            }

            String path = parts[1];
            int query = path.indexOf('?');
            if (query >= 0) path = path.substring(0, query);
            int hash = path.indexOf('#');
            if (hash >= 0) path = path.substring(0, hash);
            path = URLDecoder.decode(path, "UTF-8");
            if (!path.startsWith("/")) path = "/" + path;
            if (path.endsWith("/")) path = path + "index.html";
            if (path.contains("..")) {
                respond(client, 404, "text/plain", "Not Found".getBytes("UTF-8"));
                return;
            }

            String assetName = "mt__" + path.substring(1).replace("/", "__");
            byte[] body;
            try {
                InputStream asset = assets.open(assetName);
                body = readAll(asset);
                asset.close();
            } catch (IOException missing) {
                respond(client, 404, "text/plain", "Not Found".getBytes("UTF-8"));
                return;
            }
            respond(client, 200, mimeFor(path), body);
        } catch (Exception ignored) {
        } finally {
            try {
                client.close();
            } catch (IOException ignored) {
            }
        }
    }

    private static void respond(Socket client, int status, String mime, byte[] body) throws IOException {
        OutputStream raw = client.getOutputStream();
        BufferedOutputStream out = new BufferedOutputStream(raw);
        String head = "HTTP/1.1 " + status + (status == 200 ? " OK" : status == 404 ? " Not Found" : " Error") + "\r\n"
                + "Content-Type: " + mime + "\r\n"
                + "Content-Length: " + body.length + "\r\n"
                + "Cache-Control: no-store\r\n"
                + "Connection: close\r\n\r\n";
        out.write(head.getBytes("UTF-8"));
        out.write(body);
        out.flush();
    }

    private static String mimeFor(String path) {
        String lower = path.toLowerCase();
        if (lower.endsWith(".html")) return "text/html; charset=utf-8";
        if (lower.endsWith(".css")) return "text/css; charset=utf-8";
        if (lower.endsWith(".js")) return "application/javascript; charset=utf-8";
        if (lower.endsWith(".json") || lower.endsWith(".webmanifest")) return "application/manifest+json; charset=utf-8";
        if (lower.endsWith(".png")) return "image/png";
        if (lower.endsWith(".svg")) return "image/svg+xml";
        if (lower.endsWith(".ico")) return "image/x-icon";
        return "application/octet-stream";
    }

    private static byte[] readAll(InputStream input) throws IOException {
        ByteArrayOutputStream buffer = new ByteArrayOutputStream();
        byte[] chunk = new byte[8192];
        int read;
        while ((read = input.read(chunk)) != -1) {
            buffer.write(chunk, 0, read);
        }
        return buffer.toByteArray();
    }

    private static String readLine(InputStream input) throws IOException {
        StringBuilder line = new StringBuilder();
        int value;
        while ((value = input.read()) != -1) {
            if (value == '\n') break;
            if (value != '\r') line.append((char) value);
            if (line.length() > 2048) break;
        }
        return line.length() == 0 ? null : line.toString();
    }
}
