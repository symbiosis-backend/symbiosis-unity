package com.ozkullar.symbiosis.auth;

import android.app.Activity;
import android.content.Context;
import android.content.SharedPreferences;
import android.security.keystore.KeyPermanentlyInvalidatedException;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.Base64;

import java.nio.charset.StandardCharsets;
import java.security.KeyStore;
import java.security.UnrecoverableKeyException;

import javax.crypto.AEADBadTagException;
import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;

public final class SecureSessionTokenStore {
    private static final String ANDROID_KEY_STORE = "AndroidKeyStore";
    private static final String KEY_ALIAS = "symbiosis.session.token.v1";
    private static final String PREFERENCES_NAME = "symbiosis_secure_auth";
    private static final String CIPHER_TRANSFORMATION = "AES/GCM/NoPadding";
    private static final String VALUE_PREFIX = "session.";

    private SecureSessionTokenStore() {}

    public static synchronized boolean save(Activity activity, String scopeKey, String token) {
        if (activity == null || isBlank(scopeKey) || isBlank(token)) return false;

        try {
            return encryptAndSave(activity, scopeKey, token);
        } catch (KeyPermanentlyInvalidatedException invalidKey) {
            try {
                deleteKey();
                return encryptAndSave(activity, scopeKey, token);
            } catch (Exception ignored) {
                return false;
            }
        } catch (Exception ignored) {
            return false;
        }
    }

    public static synchronized String load(Activity activity, String scopeKey) {
        if (activity == null || isBlank(scopeKey)) return "";

        SharedPreferences preferences = preferences(activity);
        String key = preferenceKey(scopeKey);
        String value = preferences.getString(key, "");
        if (isBlank(value)) return "";

        try {
            String[] parts = value.split(":", 2);
            if (parts.length != 2) throw new IllegalArgumentException("Invalid encrypted token format");

            byte[] iv = Base64.decode(parts[0], Base64.NO_WRAP);
            byte[] encrypted = Base64.decode(parts[1], Base64.NO_WRAP);
            Cipher cipher = Cipher.getInstance(CIPHER_TRANSFORMATION);
            cipher.init(Cipher.DECRYPT_MODE, getOrCreateKey(), new GCMParameterSpec(128, iv));
            cipher.updateAAD(scopeKey.getBytes(StandardCharsets.UTF_8));
            return new String(cipher.doFinal(encrypted), StandardCharsets.UTF_8);
        } catch (AEADBadTagException | IllegalArgumentException | KeyPermanentlyInvalidatedException invalidData) {
            if (invalidData instanceof KeyPermanentlyInvalidatedException) {
                try {
                    deleteKey();
                } catch (Exception ignored) {}
            }
            preferences.edit().remove(key).commit();
            return "";
        } catch (Exception transientFailure) {
            return "";
        }
    }

    public static synchronized boolean clear(Activity activity, String scopeKey) {
        if (activity == null || isBlank(scopeKey)) return false;
        return preferences(activity).edit().remove(preferenceKey(scopeKey)).commit();
    }

    private static SecretKey getOrCreateKey() throws Exception {
        KeyStore keyStore = KeyStore.getInstance(ANDROID_KEY_STORE);
        keyStore.load(null);

        java.security.Key existingKey;
        try {
            existingKey = keyStore.getKey(KEY_ALIAS, null);
        } catch (UnrecoverableKeyException invalidKey) {
            keyStore.deleteEntry(KEY_ALIAS);
            existingKey = null;
        }
        if (existingKey instanceof SecretKey) return (SecretKey) existingKey;
        if (keyStore.containsAlias(KEY_ALIAS)) keyStore.deleteEntry(KEY_ALIAS);

        KeyGenerator generator = KeyGenerator.getInstance(
            KeyProperties.KEY_ALGORITHM_AES,
            ANDROID_KEY_STORE
        );
        generator.init(new KeyGenParameterSpec.Builder(
            KEY_ALIAS,
            KeyProperties.PURPOSE_ENCRYPT | KeyProperties.PURPOSE_DECRYPT
        )
            .setBlockModes(KeyProperties.BLOCK_MODE_GCM)
            .setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE)
            .setRandomizedEncryptionRequired(true)
            .build());
        return generator.generateKey();
    }

    private static boolean encryptAndSave(Activity activity, String scopeKey, String token) throws Exception {
        Cipher cipher = Cipher.getInstance(CIPHER_TRANSFORMATION);
        cipher.init(Cipher.ENCRYPT_MODE, getOrCreateKey());
        cipher.updateAAD(scopeKey.getBytes(StandardCharsets.UTF_8));
        byte[] encrypted = cipher.doFinal(token.getBytes(StandardCharsets.UTF_8));
        String value = Base64.encodeToString(cipher.getIV(), Base64.NO_WRAP)
            + ":"
            + Base64.encodeToString(encrypted, Base64.NO_WRAP);
        return preferences(activity).edit().putString(preferenceKey(scopeKey), value).commit();
    }

    private static void deleteKey() throws Exception {
        KeyStore keyStore = KeyStore.getInstance(ANDROID_KEY_STORE);
        keyStore.load(null);
        if (keyStore.containsAlias(KEY_ALIAS)) keyStore.deleteEntry(KEY_ALIAS);
    }

    private static SharedPreferences preferences(Context context) {
        return context.getSharedPreferences(PREFERENCES_NAME, Context.MODE_PRIVATE);
    }

    private static String preferenceKey(String scopeKey) {
        return VALUE_PREFIX + scopeKey;
    }

    private static boolean isBlank(String value) {
        return value == null || value.trim().isEmpty();
    }
}
