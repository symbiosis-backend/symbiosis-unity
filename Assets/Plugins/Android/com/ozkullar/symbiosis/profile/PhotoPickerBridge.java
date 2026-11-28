package com.ozkullar.symbiosis.profile;

import android.app.Activity;
import android.content.Intent;

public final class PhotoPickerBridge {
    public interface Callback {
        void onSuccess(String path);
        void onCancelled();
        void onError(String code, String message);
    }

    private static Callback pendingCallback;

    private PhotoPickerBridge() {}

    public static void pickImage(Activity activity, Callback callback) {
        if (activity == null || callback == null) {
            if (callback != null) callback.onError("invalid_context", "Photo picker context is unavailable.");
            return;
        }
        activity.runOnUiThread(() -> {
            if (pendingCallback != null) {
                callback.onError("picker_busy", "Another photo picker is already open.");
                return;
            }
            try {
                pendingCallback = callback;
                Intent intent = new Intent(activity, PhotoPickerActivity.class);
                activity.startActivity(intent);
            } catch (Exception error) {
                pendingCallback = null;
                callback.onError("picker_start_failed", safeMessage(error));
            }
        });
    }

    static void deliverSuccess(String path) {
        Callback callback = pendingCallback;
        pendingCallback = null;
        if (callback != null) callback.onSuccess(path == null ? "" : path);
    }

    static void deliverCancelled() {
        Callback callback = pendingCallback;
        pendingCallback = null;
        if (callback != null) callback.onCancelled();
    }

    static void deliverError(String code, Throwable error) {
        Callback callback = pendingCallback;
        pendingCallback = null;
        if (callback != null) callback.onError(code, safeMessage(error));
    }

    private static String safeMessage(Throwable error) {
        if (error == null) return "Photo picker failed.";
        String message = error.getMessage();
        return message == null || message.trim().isEmpty() ? error.getClass().getSimpleName() : message;
    }
}
