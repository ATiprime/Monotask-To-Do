package com.monotask.shell;

import android.content.Context;
import android.content.SharedPreferences;

import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

import java.util.UUID;

/** Shared storage helpers. Both apps keep their list state as JSON in SharedPreferences. */
public final class StoreUtil {
    private static final Object LOCK = new Object();
    private static final String PREFS = "monotask_store";

    private StoreUtil() {}

    public static String read(Context context, String key) {
        synchronized (LOCK) {
            return prefs(context).getString(key, "");
        }
    }

    public static void write(Context context, String key, String value) {
        synchronized (LOCK) {
            prefs(context).edit().putString(key, value == null ? "" : value).commit();
        }
    }

    public static int activeCount(Context context, String key) {
        synchronized (LOCK) {
            JSONObject state = parse(read(context, key));
            JSONArray items = state.optJSONArray("items");
            if (items == null) return 0;
            int count = 0;
            for (int i = 0; i < items.length(); i++) {
                JSONObject item = items.optJSONObject(i);
                if (item == null) continue;
                if (item.isNull("deletedAt")) count += 1;
            }
            return count;
        }
    }

    /**
     * Appends one todo to the stored list.
     *
     * @return the new item id, or null when the list is full / input is empty.
     */
    public static String append(Context context, String key, String listId, String text,
                                long createdAt, boolean done, int maxItems) {
        String clean = text == null ? "" : text.trim();
        if (clean.isEmpty()) return null;
        if (clean.length() > 500) clean = clean.substring(0, 500);

        synchronized (LOCK) {
            String raw = read(context, key);
            JSONObject state = parse(raw);
            JSONArray items = state.optJSONArray("items");
            if (items == null) items = new JSONArray();

            int active = 0;
            int maxOrder = -1;
            for (int i = 0; i < items.length(); i++) {
                JSONObject item = items.optJSONObject(i);
                if (item == null) continue;
                if (item.isNull("deletedAt")) active += 1;
                maxOrder = Math.max(maxOrder, item.optInt("order", 0));
            }
            if (maxItems > 0 && active >= maxItems) return null;

            long now = System.currentTimeMillis();
            long created = createdAt > 0L ? createdAt : now;
            String id = UUID.randomUUID().toString();
            try {
                JSONObject item = new JSONObject();
                item.put("id", id);
                item.put("text", clean);
                item.put("done", done);
                item.put("order", maxOrder + 1);
                item.put("createdAt", created);
                item.put("updatedAt", now);
                item.put("deletedAt", JSONObject.NULL);
                item.put("updatedBy", "provider");
                items.put(item);

                state.put("schema", 1);
                state.put("listId", listId);
                state.put("updatedAt", now);
                state.put("items", items);
            } catch (JSONException error) {
                return null;
            }

            prefs(context).edit().putString(key, state.toString()).commit();
            return id;
        }
    }

    private static SharedPreferences prefs(Context context) {
        return context.getSharedPreferences(PREFS, Context.MODE_PRIVATE);
    }

    private static JSONObject parse(String raw) {
        if (raw != null && !raw.isEmpty()) {
            try {
                JSONObject parsed = new JSONObject(raw);
                if (parsed.optJSONArray("items") != null) return parsed;
            } catch (JSONException ignored) {
            }
        }
        JSONObject empty = new JSONObject();
        try {
            empty.put("schema", 1);
            empty.put("updatedAt", 0);
            empty.put("items", new JSONArray());
        } catch (JSONException ignored) {
        }
        return empty;
    }
}
