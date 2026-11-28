package com.ozkullar.symbiosis.content;

import android.content.Context;
import android.os.Build;

import java.io.IOException;
import java.net.HttpURLConnection;
import java.net.ConnectException;
import java.net.SocketTimeoutException;
import java.net.URL;
import java.net.URLConnection;

/**
 * Per-service download transport selection. This never installs a global URL
 * factory: only callers that hold this object use its HttpEngine connection.
 */
public final class FullGameHttpTransport implements AutoCloseable {
    private static final String CONTENT_URL_PREFIX = "https://dlsymbiosis.com/downloads/content/";

    private interface Handle extends AutoCloseable {
        HttpURLConnection open(URL url) throws IOException;
        @Override void close();
    }

    private final Handle handle;
    private final String label;
    private volatile boolean legacyFallback;
    private int transientFailures;

    private FullGameHttpTransport(Handle handle, String label) {
        this.handle = handle;
        this.label = label;
    }

    public static FullGameHttpTransport create(Context context) {
        return new FullGameHttpTransport(null, "legacy HttpURLConnection (restored after device speed test)");
    }

    // Experimental entry point retained for a future explicit controlled test.
    // The game uses create(), which stays on the restored legacy transport.
    public static FullGameHttpTransport createPlatformForTest(Context context) {
        if (context == null || Build.VERSION.SDK_INT < 34) {
            return new FullGameHttpTransport(null, "legacy HttpURLConnection (API < 34)");
        }
        try {
            return Api34.create(context.getApplicationContext());
        } catch (RuntimeException | LinkageError ignored) {
            // Devices may expose API 34 while the platform HTTP provider is not usable.
            return new FullGameHttpTransport(null, "legacy HttpURLConnection (HttpEngine unavailable)");
        }
    }

    /** Opens a connection only for the full-content HTTPS origin/prefix. */
    public HttpURLConnection open(URL url) throws IOException {
        if (url == null || !url.toString().startsWith(CONTENT_URL_PREFIX)) {
            throw new IOException("Full-content transport refuses non-content URL");
        }
        if (handle == null || legacyFallback) {
            URLConnection connection = url.openConnection();
            if (!(connection instanceof HttpURLConnection)) {
                throw new IOException("Content URL did not create an HTTP connection");
            }
            return (HttpURLConnection) connection;
        }
        return handle.open(url);
    }

    /** Diagnostic label only; it is not proof of a negotiated transport protocol. */
    public String label() {
        return legacyFallback ? "legacy HttpURLConnection (repeated connection timeout/failure)" : label;
    }

    // Retry the same checked Range with the old transport after repeated connection
    // failures. Keep the engine alive until existing workers have drained.
    public synchronized boolean reportConnectionFailure(IOException failure) {
        if (handle == null || legacyFallback) return false;
        boolean transientConnection = false;
        Throwable cause = failure;
        for (int depth = 0; cause != null && depth < 8; depth++, cause = cause.getCause()) {
            if (cause instanceof javax.net.ssl.SSLException || cause instanceof java.security.GeneralSecurityException)
                return false;
            if (cause instanceof SocketTimeoutException || cause instanceof ConnectException)
                transientConnection = true;
        }
        if (!transientConnection || ++transientFailures < 2) return false;
        legacyFallback = true;
        return true;
    }

    public synchronized void reportConnectionSuccess() { transientFailures = 0; }

    /** Call only after owning download workers have cancelled and drained. */
    @Override public void close() {
        if (handle != null) handle.close();
    }

    /** Isolated so pre-34 ART never verifies HttpEngine references. */
    private static final class Api34 implements Handle {
        private final android.net.http.HttpEngine engine;
        private final String label;

        private Api34(android.net.http.HttpEngine engine) {
            this.engine = engine;
            this.label = "HttpEngine " + engine.getVersionString() + " (H2/QUIC enabled; protocol not yet observed)";
        }

        static FullGameHttpTransport create(Context context) {
            android.net.http.HttpEngine engine = new android.net.http.HttpEngine.Builder(context)
                    .setEnableHttp2(true)
                    .setEnableQuic(true)
                    .addQuicHint("dlsymbiosis.com", 443, 443)
                    .build();
            Api34 api34 = new Api34(engine);
            return new FullGameHttpTransport(api34, api34.label);
        }

        @Override public HttpURLConnection open(URL url) throws IOException {
            URLConnection connection = engine.openConnection(url);
            if (!(connection instanceof HttpURLConnection)) {
                throw new IOException("HttpEngine did not create an HTTP connection");
            }
            return (HttpURLConnection) connection;
        }

        @Override public void close() {
            engine.shutdown();
        }
    }
}
