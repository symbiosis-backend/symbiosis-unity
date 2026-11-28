package com.ozkullar.symbiosis.content;

import android.app.Activity;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.app.Service;
import android.content.Context;
import android.content.Intent;
import android.content.pm.ServiceInfo;
import android.os.Build;
import android.os.Handler;
import android.os.IBinder;
import android.os.Looper;
import android.os.PowerManager;
import android.util.Log;

import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.nio.file.AtomicMoveNotSupportedException;
import java.nio.file.Files;
import java.nio.file.StandardCopyOption;
import java.security.MessageDigest;
import java.util.ArrayDeque;
import java.util.ArrayList;
import java.util.Collections;
import java.util.Comparator;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.ExecutorCompletionService;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.Future;
import java.util.concurrent.ThreadFactory;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.atomic.AtomicInteger;
import java.util.concurrent.atomic.AtomicLong;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

public final class FullGameDownloadService extends Service {
    private static final String TAG = "DLWDownload";
    private static final String CHANNEL_ID = "dlw_full_game_download";
    private static final String ACTION_START = "com.ozkullar.symbiosis.content.START";
    private static final String ACTION_PAUSE = "com.ozkullar.symbiosis.content.PAUSE";
    private static final String EXTRA_CONFIG_PATH = "configPath";
    private static final String EXTRA_IDENTITY = "identity";
    private static final String EXTRA_LANGUAGE = "language";
    private static final String ALLOWED_URL_PREFIX =
        "https://dlsymbiosis.com/downloads/content/full-game-v1/Android/";
    private static final int NOTIFICATION_ID = 34034;
    private static final int CONNECT_TIMEOUT_MS = 20000;
    private static final int READ_TIMEOUT_MS = 45000;
    private static final long WAKE_LOCK_MS = 6L * 60L * 60L * 1000L;
    private static final Pattern SHA_PATTERN = Pattern.compile("^[0-9a-fA-F]{64}$");
    private static final Pattern CONTENT_RANGE_PATTERN =
        Pattern.compile("^bytes\\s+(\\d+)-(\\d+)/(\\d+)$", Pattern.CASE_INSENSITIVE);
    private static final Object HASH_MUTEX = new Object();

    private static volatile BatchState currentState = BatchState.paused();
    private static volatile PreparedConfig pendingConfig;
    private static volatile String activeIdentity;
    private static volatile BatchState rejectedState;

    private final Set<HttpURLConnection> activeConnections =
        Collections.newSetFromMap(new ConcurrentHashMap<HttpURLConnection, Boolean>());
    private final AtomicInteger activeRequests = new AtomicInteger();
    private volatile boolean cancelRequested;
    private volatile String requestedTerminal = "paused";
    private volatile boolean coordinatorRunning;
    private volatile boolean terminalPublished;
    private volatile boolean serviceDestroyed;
    private volatile int latestStartId;
    private volatile String pendingTerminalStatus;
    private volatile String pendingTerminalError;
    private ExecutorService coordinator;
    private ExecutorService workers;
    private PowerManager.WakeLock wakeLock;
    private Handler mainHandler;
    private BatchState state;
    private PreparedConfig config;
    private FullGameHttpTransport transport;

    public static synchronized void start(Activity activity, String configJson) {
        if (activity == null || configJson == null) {
            rejectedState = BatchState.failed("Download configuration is unavailable.");
            return;
        }
        try {
            PreparedConfig prepared = PreparedConfig.parse(activity, configJson);
            if (activeIdentity != null && currentState != null && !currentState.isTerminal()) {
                if (activeIdentity.equals(prepared.identity)) {
                    rejectedState = null;
                    return;
                }
                rejectedState = BatchState.failed(
                    "A different full-content download is already active.");
                return;
            }

            File configFile = new File(new File(activity.getFilesDir(), "DownloadedContent"),
                "full-game-download-job.json");
            writeAtomic(configFile, configJson.getBytes(StandardCharsets.UTF_8));
            BatchState initial = new BatchState("starting", "", prepared.totalBytes,
                prepared.packs.size());
            currentState = initial;
            rejectedState = null;
            pendingConfig = prepared;
            activeIdentity = prepared.identity;

            Intent intent = new Intent(activity, FullGameDownloadService.class);
            intent.setAction(ACTION_START);
            intent.putExtra(EXTRA_CONFIG_PATH, configFile.getAbsolutePath());
            intent.putExtra(EXTRA_IDENTITY, prepared.identity);
            intent.putExtra(EXTRA_LANGUAGE, prepared.language);
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) activity.startForegroundService(intent);
            else activity.startService(intent);
        } catch (Throwable error) {
            BatchState failed = BatchState.failed(safeMessage(error));
            currentState = failed;
            rejectedState = failed;
            pendingConfig = null;
            activeIdentity = null;
        }
    }

    public static String snapshot() {
        BatchState rejected = rejectedState;
        return (rejected != null ? rejected : currentState).toJson();
    }

    @Override
    public void onCreate() {
        super.onCreate();
        mainHandler = new Handler(Looper.getMainLooper());
        createNotificationChannel();
    }

    @Override
    public int onStartCommand(Intent intent, int flags, int startId) {
        latestStartId = startId;
        String action = intent == null ? "" : intent.getAction();
        if (ACTION_PAUSE.equals(action)) {
            requestPause();
            if (!coordinatorRunning) stopSelfResult(startId);
            return START_NOT_STICKY;
        }
        String language = normalizeLanguage(intent == null ? null :
            intent.getStringExtra(EXTRA_LANGUAGE));
        try {
            startForegroundSafely(buildNotification(language, "starting", 0L, 0L, 0, 0));
        } catch (Throwable error) {
            scheduleTerminal("failed", safeMessage(error));
            return START_NOT_STICKY;
        }
        if (coordinatorRunning) return START_NOT_STICKY;

        try {
            String identity = intent == null ? null : intent.getStringExtra(EXTRA_IDENTITY);
            PreparedConfig prepared = pendingConfig;
            if (prepared == null || identity == null || !identity.equals(prepared.identity)) {
                String path = intent == null ? null : intent.getStringExtra(EXTRA_CONFIG_PATH);
                if (path == null) throw new IOException("Saved download job is unavailable.");
                prepared = PreparedConfig.parse(this,
                    readUtf8(new File(path), 2 * 1024 * 1024));
                if (identity != null && !identity.equals(prepared.identity))
                    throw new IOException("Saved download job identity does not match.");
            }
            config = prepared;
            synchronized (FullGameDownloadService.class) {
                if (currentState == null || currentState.isTerminal() || activeIdentity == null ||
                    !activeIdentity.equals(prepared.identity)) {
                    currentState = new BatchState("starting", "", prepared.totalBytes,
                        prepared.packs.size());
                    activeIdentity = prepared.identity;
                }
                state = currentState;
            }
            state.status = "starting";
            state.error = "";
            state.limit.set(4);
            cancelRequested = false;
            terminalPublished = false;
            serviceDestroyed = false;
            pendingTerminalStatus = null;
            pendingTerminalError = null;
            requestedTerminal = "paused";
            coordinatorRunning = true;
            acquireWakeLock();
            coordinator = Executors.newSingleThreadExecutor(namedThreadFactory("DLWCoordinator"));
            final PreparedConfig runConfig = prepared;
            coordinator.execute(() -> runBatch(runConfig));
        } catch (Throwable error) {
            scheduleTerminal("failed", safeMessage(error));
        }
        return START_NOT_STICKY;
    }

    @Override public IBinder onBind(Intent intent) { return null; }

    @Override
    public void onTimeout(int startId, int fgsType) {
        requestPause();
        BatchState target = state == null ? currentState : state;
        try {
            NotificationManager manager =
                (NotificationManager) getSystemService(Context.NOTIFICATION_SERVICE);
            if (manager != null && target != null) {
                manager.notify(NOTIFICATION_ID, buildNotification(
                    config == null ? "en" : config.language, "paused",
                    target.downloadedBytes.get(), target.totalBytes,
                    target.completedPackages.get(), target.totalPackages));
            }
        } catch (SecurityException ignored) { }
        try { stopForeground(false); }
        catch (Throwable ignored) { }
        stopSelfResult(latestStartId);
    }

    @Override
    public void onDestroy() {
        serviceDestroyed = true;
        if (pendingTerminalStatus != null) commitTerminalOnDestroy();
        else requestPause();
        releaseWakeLock();
        super.onDestroy();
    }

    private void runBatch(PreparedConfig prepared) {
        String terminalStatus = null;
        String terminalError = "";
        try {
            state.status = "running";
            ArrayDeque<Pack> queue = prepareQueue(prepared);
            state.limit.set(4);
            updateNotification();
            if (!queue.isEmpty()) {
                transport = FullGameHttpTransport.create(this);
                Log.i(TAG, "[DLWDownload] transport=" + transport.label());
            }
            terminalStatus = queue.isEmpty() ? "complete" : coordinate(queue);
            if ("failed".equals(terminalStatus)) terminalError = state.error;
        } catch (Throwable error) {
            terminalStatus = cancelRequested ? requestedTerminal : "failed";
            terminalError = cancelRequested ? "" : safeMessage(error);
        } finally {
            if (terminalStatus == null)
                terminalStatus = cancelRequested ? requestedTerminal : "failed";
            if (!"complete".equals(terminalStatus)) {
                if ("failed".equals(terminalStatus)) state.error = terminalError;
                cancelRequested = true;
                disconnectActive();
            }
            cancelAndDrain();
            if (transport != null) {
                try { transport.close(); }
                catch (RuntimeException | LinkageError error) {
                    Log.w(TAG, "Download transport cleanup failed: " + error.getClass().getSimpleName());
                }
                transport = null;
            }
            releaseWakeLock();
            coordinatorRunning = false;
            ExecutorService ownCoordinator = coordinator;
            if (ownCoordinator != null) ownCoordinator.shutdown();
            scheduleTerminal(terminalStatus, terminalError);
        }
    }

    private ArrayDeque<Pack> prepareQueue(PreparedConfig prepared) throws IOException {
        ArrayDeque<Pack> queue = new ArrayDeque<>();
        long retained = 0L;
        int completed = 0;
        for (Pack pack : prepared.packs) {
            File finalFile = finalFile(pack);
            File partFile = partFile(pack);
            File markerFile = markerFile(pack);
            if (isVerifiedCache(pack, finalFile, markerFile)) {
                retained = safeAdd(retained, pack.bytes);
                completed++;
                continue;
            }
            deleteFile(markerFile);
            if (finalFile.exists()) {
                if (finalFile.length() == pack.bytes && !partFile.exists())
                    moveAtomic(finalFile, partFile);
                else deleteFile(finalFile);
            }
            if (partFile.exists() && partFile.length() > pack.bytes) deleteFile(partFile);
            if (partFile.exists()) retained = safeAdd(retained, partFile.length());
            queue.add(pack);
        }
        state.downloadedBytes.set(retained);
        state.completedPackages.set(completed);
        Log.i(TAG, "[DLWDownload] cache completed=" + completed + "/" +
            prepared.packs.size() + " retained=" + retained);
        return queue;
    }

    private String coordinate(ArrayDeque<Pack> queue) throws Exception {
        workers = Executors.newFixedThreadPool(8, namedThreadFactory("DLWDownload"));
        ExecutorCompletionService<JobResult> completion = new ExecutorCompletionService<>(workers);
        Map<Future<JobResult>, Pack> inFlight = new HashMap<>();
        AdaptiveAdmission admission = new AdaptiveAdmission(state);
        long nextNotificationAt = 0L;

        while (!cancelRequested) {
            Future<JobResult> finished;
            while ((finished = completion.poll()) != null) {
                Pack pack = inFlight.remove(finished);
                JobResult result;
                try { result = finished.get(); }
                catch (Throwable error) { result = JobResult.failed(pack, safeMessage(error)); }
                if (result.cancelled) continue;
                if (!result.success) {
                    state.error = result.error;
                    return "failed";
                }
                state.completedPackages.incrementAndGet();
            }

            fillSlots(queue, completion, inFlight, admission.limit());
            long now = System.nanoTime();
            admission.observe(state.wireBytes.get(), now,
                inFlight.size() == admission.limit(), !queue.isEmpty(), activeRequests.get());
            fillSlots(queue, completion, inFlight, admission.limit());
            state.active.set(activeRequests.get());
            state.limit.set(admission.limit());
            if (queue.isEmpty() && inFlight.isEmpty()) return "complete";
            if (now >= nextNotificationAt) {
                updateNotification();
                nextNotificationAt = now + TimeUnit.SECONDS.toNanos(1);
            }
            Thread.sleep(50L);
        }
        return requestedTerminal;
    }

    private void fillSlots(ArrayDeque<Pack> queue,
                           ExecutorCompletionService<JobResult> completion,
                           Map<Future<JobResult>, Pack> inFlight, int limit) {
        while (!cancelRequested && inFlight.size() < limit && !queue.isEmpty()) {
            Pack pack = queue.removeFirst();
            Future<JobResult> future = completion.submit(() -> downloadPack(pack));
            inFlight.put(future, pack);
        }
    }

    private JobResult downloadPack(Pack pack) {
        boolean ignoredRangeRestarted = false;
        for (int attempt = 1; attempt <= 3 && !cancelRequested; attempt++) {
            try {
                if (recoverOrVerify(pack)) return JobResult.success(pack);
                ignoredRangeRestarted = downloadOnce(pack, ignoredRangeRestarted);
                if (recoverOrVerify(pack)) return JobResult.success(pack);
                throw new RetryableException("Downloaded file length is incomplete.", true);
            } catch (CancelledException cancelled) {
                return JobResult.cancelled(pack);
            } catch (PermanentException permanent) {
                return JobResult.failed(pack, permanent.getMessage());
            } catch (RetryableException retryable) {
                if (retryable.networkFailure) AdaptiveAdmission.reportNetworkFailure();
                if (attempt == 3) return JobResult.failed(pack, retryable.getMessage());
                if (!sleepBackoff(attempt)) return JobResult.cancelled(pack);
            } catch (Throwable error) {
                AdaptiveAdmission.reportNetworkFailure();
                if (attempt == 3) return JobResult.failed(pack, safeMessage(error));
                if (!sleepBackoff(attempt)) return JobResult.cancelled(pack);
            }
        }
        return cancelRequested ? JobResult.cancelled(pack) :
            JobResult.failed(pack, "Download stopped unexpectedly: " + pack.name);
    }

    private boolean downloadOnce(Pack pack, boolean ignoredRangeRestarted)
        throws RetryableException, PermanentException, CancelledException {
        File part = partFile(pack);
        while (true) {
            checkCancelled();
            long offset = part.exists() ? part.length() : 0L;
            if (offset > pack.bytes) {
                subtractDownloaded(offset);
                try { deleteFile(part); }
                catch (IOException error) { throw new PermanentException(safeMessage(error)); }
                offset = 0L;
            }
            if (offset == pack.bytes) return ignoredRangeRestarted;

            HttpURLConnection connection = null;
            boolean counted = false;
            long requestStarted = System.nanoTime();
            long headersAt = 0L;
            long bodyAt = 0L;
            long syncNanos = 0L;
            try {
                connection = transport.open(new URL(pack.url));
                connection.setInstanceFollowRedirects(false);
                connection.setConnectTimeout(CONNECT_TIMEOUT_MS);
                connection.setReadTimeout(READ_TIMEOUT_MS);
                connection.setRequestProperty("Accept-Encoding", "identity");
                if (offset > 0L) connection.setRequestProperty("Range", "bytes=" + offset + "-");
                activeConnections.add(connection);
                activeRequests.incrementAndGet();
                counted = true;
                connection.connect();
                int code = connection.getResponseCode();
                headersAt = System.nanoTime();

                if (offset > 0L && code == HttpURLConnection.HTTP_OK) {
                    closeQuietly(connection.getInputStream());
                    connection.disconnect();
                    activeConnections.remove(connection);
                    activeRequests.decrementAndGet();
                    counted = false;
                    connection = null;
                    subtractDownloaded(offset);
                    try { deleteFile(part); }
                    catch (IOException error) { throw new PermanentException(safeMessage(error)); }
                    if (ignoredRangeRestarted)
                        throw new PermanentException("Server ignored the resume range twice: " + pack.name);
                    ignoredRangeRestarted = true;
                    continue;
                }
                if (code == 429 || code == 408 || code >= 500)
                    throw new RetryableException("Server returned HTTP " + code + ": " + pack.name, true);
                if (code >= 300 && code < 400)
                    throw new PermanentException("Download redirect is not allowed: " + pack.name);
                if ((offset == 0L && code != HttpURLConnection.HTTP_OK) ||
                    (offset > 0L && code != HttpURLConnection.HTTP_PARTIAL))
                    throw new PermanentException("Server returned HTTP " + code + ": " + pack.name);

                long expectedBody = pack.bytes - offset;
                long contentLength = connection.getContentLengthLong();
                if (contentLength >= 0L && contentLength != expectedBody)
                    throw new RetryableException("Unexpected response length: " + pack.name, true);
                if (offset > 0L) validateContentRange(connection, offset, pack.bytes);

                try (InputStream input = connection.getInputStream();
                     FileOutputStream output = new FileOutputStream(part, offset > 0L)) {
                    byte[] buffer = new byte[64 * 1024];
                    long position = offset;
                    while (true) {
                        checkCancelled();
                        int read = input.read(buffer);
                        if (read < 0) break;
                        if (read == 0) continue;
                        if (position + read > pack.bytes) {
                            long retained = part.exists() ? part.length() : position;
                            subtractDownloaded(retained);
                            deleteFile(part);
                            throw new RetryableException(
                                "Response exceeds declared pack length: " + pack.name, true);
                        }
                        output.write(buffer, 0, read);
                        position += read;
                        state.downloadedBytes.addAndGet(read);
                        state.wireBytes.addAndGet(read);
                    }
                    bodyAt = System.nanoTime();
                    output.getFD().sync();
                    syncNanos = System.nanoTime() - bodyAt;
                    if (position != pack.bytes)
                        throw new RetryableException(
                            "Response ended before pack was complete: " + pack.name, true);
                }
                transport.reportConnectionSuccess();
                return ignoredRangeRestarted;
            } catch (CancelledException | RetryableException | PermanentException known) {
                throw known;
            } catch (IOException error) {
                if (cancelRequested) throw new CancelledException();
                if (transport.reportConnectionFailure(error))
                    Log.w(TAG, "[DLWDownload] transport=" + transport.label());
                throw new RetryableException(safeMessage(error), true);
            } finally {
                if (bodyAt != 0L) Log.i(TAG, "[DLWDownloadTiming] bytes=" + (pack.bytes - offset) +
                    " headersMs=" + TimeUnit.NANOSECONDS.toMillis(headersAt - requestStarted) +
                    " bodyMs=" + TimeUnit.NANOSECONDS.toMillis(bodyAt - headersAt) +
                    " syncMs=" + TimeUnit.NANOSECONDS.toMillis(syncNanos) +
                    " networkActive=" + activeRequests.get());
                if (connection != null) {
                    activeConnections.remove(connection);
                    if (counted) activeRequests.decrementAndGet();
                    connection.disconnect();
                }
            }
        }
    }

    private boolean recoverOrVerify(Pack pack)
        throws IOException, RetryableException, CancelledException {
        File finalFile = finalFile(pack);
        File partFile = partFile(pack);
        File markerFile = markerFile(pack);
        long hashQueuedAt = System.nanoTime();
        synchronized (HASH_MUTEX) {
            long hashEnteredAt = System.nanoTime();
            checkCancelled();
            if (isVerifiedCache(pack, finalFile, markerFile)) return true;
            deleteFile(markerFile);
            File candidate = null;
            boolean candidateIsFinal = false;
            if (partFile.exists() && partFile.length() == pack.bytes) candidate = partFile;
            else if (finalFile.exists() && finalFile.length() == pack.bytes) {
                candidate = finalFile;
                candidateIsFinal = true;
            }
            if (candidate == null) return false;

            String actual = sha256File(candidate);
            Log.i(TAG, "[DLWDownloadTiming] verifyBytes=" + pack.bytes +
                " hashWaitMs=" + TimeUnit.NANOSECONDS.toMillis(hashEnteredAt - hashQueuedAt) +
                " hashMs=" + TimeUnit.NANOSECONDS.toMillis(System.nanoTime() - hashEnteredAt) +
                " networkActive=" + activeRequests.get());
            if (!pack.sha256.equals(actual)) {
                long length = candidate.length();
                deleteFile(candidate);
                subtractDownloaded(length);
                throw new RetryableException("SHA-256 mismatch: " + pack.name, false);
            }
            if (!candidateIsFinal) moveAtomic(partFile, finalFile);
            writeAtomic(markerFile, pack.sha256.getBytes(StandardCharsets.US_ASCII));
            return true;
        }
    }

    private void validateContentRange(HttpURLConnection connection, long offset, long total)
        throws RetryableException {
        String value = connection.getHeaderField("Content-Range");
        Matcher match = value == null ? null : CONTENT_RANGE_PATTERN.matcher(value.trim());
        if (match == null || !match.matches())
            throw new RetryableException("Missing or invalid Content-Range.", true);
        try {
            long start = Long.parseLong(match.group(1));
            long end = Long.parseLong(match.group(2));
            long declaredTotal = Long.parseLong(match.group(3));
            if (start != offset || end != total - 1L || declaredTotal != total)
                throw new RetryableException(
                    "Content-Range does not match the resume offset.", true);
        } catch (NumberFormatException error) {
            throw new RetryableException("Content-Range contains an invalid number.", true);
        }
    }

    private void requestPause() {
        if (terminalPublished) return;
        requestedTerminal = "paused";
        cancelRequested = true;
        disconnectActive();
    }

    private void cancelAndDrain() {
        if (workers == null) return;
        if (cancelRequested || (state != null && !state.error.isEmpty())) {
            cancelRequested = true;
            disconnectActive();
            workers.shutdownNow();
        } else workers.shutdown();
        boolean interrupted = false;
        while (!workers.isTerminated()) {
            try { workers.awaitTermination(1L, TimeUnit.SECONDS); }
            catch (InterruptedException error) {
                interrupted = true;
                disconnectActive();
                workers.shutdownNow();
            }
        }
        state.active.set(0);
        if (interrupted) Thread.currentThread().interrupt();
    }

    private void disconnectActive() {
        for (HttpURLConnection connection : activeConnections.toArray(new HttpURLConnection[0])) {
            try { connection.disconnect(); }
            catch (Throwable ignored) { }
        }
    }

    private void scheduleTerminal(String status, String error) {
        Handler handler = mainHandler;
        if (handler == null) return;
        final String finalStatus = status == null ? "failed" : status;
        final String finalError = error == null ? "" : error;
        handler.post(() -> {
            if (terminalPublished || pendingTerminalStatus != null) return;
            pendingTerminalStatus = finalStatus;
            pendingTerminalError = finalError;
            if (serviceDestroyed) {
                commitTerminalOnDestroy();
                return;
            }
            BatchState target = state == null ? currentState : state;
            long downloaded = target == null ? 0L : target.downloadedBytes.get();
            long total = target == null ? 0L : target.totalBytes;
            int completed = target == null ? 0 : target.completedPackages.get();
            int packageCount = target == null ? 0 : target.totalPackages;
            Notification terminal = buildNotification(config == null ? "en" : config.language,
                finalStatus, downloaded, total, completed, packageCount);
            try {
                NotificationManager manager =
                    (NotificationManager) getSystemService(Context.NOTIFICATION_SERVICE);
                if (manager != null) manager.notify(NOTIFICATION_ID, terminal);
            } catch (SecurityException ignored) { }
            try { stopForeground(false); }
            catch (Throwable ignored) { }
            stopSelfResult(latestStartId);
        });
    }

    private void commitTerminalOnDestroy() {
        synchronized (FullGameDownloadService.class) {
            if (terminalPublished) return;
            terminalPublished = true;
            BatchState target = state == null ? currentState : state;
            if (target == null) target = BatchState.failed(pendingTerminalError);
            target.active.set(0);
            target.status = pendingTerminalStatus == null ? "failed" : pendingTerminalStatus;
            target.error = pendingTerminalError == null ? "" : pendingTerminalError;
            currentState = target;
            activeIdentity = null;
            pendingConfig = null;
        }
    }

    private void acquireWakeLock() {
        try {
            PowerManager manager = (PowerManager) getSystemService(Context.POWER_SERVICE);
            if (manager == null) return;
            wakeLock = manager.newWakeLock(PowerManager.PARTIAL_WAKE_LOCK,
                getPackageName() + ":fullGameDownload");
            wakeLock.setReferenceCounted(false);
            wakeLock.acquire(WAKE_LOCK_MS);
        } catch (Throwable error) {
            Log.w(TAG, "WakeLock unavailable: " + safeMessage(error));
        }
    }

    private void releaseWakeLock() {
        PowerManager.WakeLock lock = wakeLock;
        wakeLock = null;
        if (lock == null) return;
        try { if (lock.isHeld()) lock.release(); }
        catch (Throwable ignored) { }
    }

    private void createNotificationChannel() {
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.O) return;
        NotificationManager manager =
            (NotificationManager) getSystemService(Context.NOTIFICATION_SERVICE);
        if (manager == null) return;
        PreparedConfig prepared = pendingConfig;
        String language = prepared == null ? Locale.getDefault().getLanguage() : prepared.language;
        Strings text = Strings.forLanguage(language);
        NotificationChannel channel = new NotificationChannel(CHANNEL_ID,
            text.running, NotificationManager.IMPORTANCE_LOW);
        channel.setDescription("Dynasty: Legacy — " + text.running);
        channel.setShowBadge(false);
        manager.createNotificationChannel(channel);
    }

    private void startForegroundSafely(Notification notification) {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q)
            startForeground(NOTIFICATION_ID, notification,
                ServiceInfo.FOREGROUND_SERVICE_TYPE_DATA_SYNC);
        else startForeground(NOTIFICATION_ID, notification);
    }

    private void updateNotification() {
        BatchState target = state == null ? currentState : state;
        if (target == null) return;
        Notification notification = buildNotification(config == null ? "en" : config.language,
            target.status, target.downloadedBytes.get(), target.totalBytes,
            target.completedPackages.get(), target.totalPackages);
        try {
            NotificationManager manager =
                (NotificationManager) getSystemService(Context.NOTIFICATION_SERVICE);
            if (manager != null) manager.notify(NOTIFICATION_ID, notification);
        } catch (SecurityException ignored) {
            // Foreground work remains valid when the user denies notification display.
        }
    }

    private Notification buildNotification(String language, String status, long downloaded,
                                               long total, int completed, int packageCount) {
        Strings text = Strings.forLanguage(language);
        boolean complete = "complete".equals(status);
        boolean paused = "paused".equals(status);
        boolean failed = "failed".equals(status);
        String title = complete ? text.complete : paused ? text.paused :
            failed ? text.failed : text.running;
        int percent = total <= 0L ? 0 : (int) Math.min(100L, (downloaded * 100L) / total);
        String detail = percent + "%  •  " + completed + "/" + packageCount;

        Intent launch = getPackageManager().getLaunchIntentForPackage(getPackageName());
        if (launch == null) launch = new Intent();
        launch.addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP | Intent.FLAG_ACTIVITY_SINGLE_TOP);
        int pendingFlags = PendingIntent.FLAG_UPDATE_CURRENT;
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.M)
            pendingFlags |= PendingIntent.FLAG_IMMUTABLE;
        PendingIntent contentIntent = PendingIntent.getActivity(this, 1, launch, pendingFlags);
        Notification.Builder builder = Build.VERSION.SDK_INT >= Build.VERSION_CODES.O
            ? new Notification.Builder(this, CHANNEL_ID) : new Notification.Builder(this);
        builder.setSmallIcon(android.R.drawable.stat_sys_download)
            .setContentTitle(title).setContentText(detail).setContentIntent(contentIntent)
            .setOnlyAlertOnce(true).setOngoing(!complete && !paused && !failed)
            .setCategory(Notification.CATEGORY_PROGRESS)
            .setProgress(100, percent, total <= 0L);

        if (!complete && !paused && !failed) {
            Intent pauseIntent = new Intent(this, FullGameDownloadService.class);
            pauseIntent.setAction(ACTION_PAUSE);
            PendingIntent pause = PendingIntent.getService(this, 2, pauseIntent, pendingFlags);
            builder.addAction(new Notification.Action.Builder(
                android.R.drawable.ic_media_pause, text.pause, pause).build());
        } else if (complete) {
            builder.setProgress(0, 0, false);
            builder.addAction(new Notification.Action.Builder(
                android.R.drawable.ic_menu_view, text.open, contentIntent).build());
        }
        return builder.build();
    }

    private File finalFile(Pack pack) {
        return new File(config.cacheDirectory, pack.sha256 + ".bundle");
    }
    private File partFile(Pack pack) {
        return new File(config.cacheDirectory, pack.sha256 + ".bundle.part");
    }
    private File markerFile(Pack pack) {
        return new File(config.cacheDirectory, pack.sha256 + ".bundle.ok");
    }

    private static boolean isVerifiedCache(Pack pack, File finalFile, File markerFile) {
        if (!finalFile.isFile() || finalFile.length() != pack.bytes || !markerFile.isFile() ||
            markerFile.length() != 64L) return false;
        try {
            return pack.sha256.equals(new String(Files.readAllBytes(markerFile.toPath()),
                StandardCharsets.US_ASCII));
        } catch (IOException error) { return false; }
    }

    private static void writeAtomic(File target, byte[] bytes) throws IOException {
        File parent = target.getParentFile();
        if (parent == null) throw new IOException("Target directory is unavailable.");
        if (!parent.isDirectory() && !parent.mkdirs() && !parent.isDirectory())
            throw new IOException("Could not create target directory.");
        File temporary = new File(parent, target.getName() + ".tmp");
        try (FileOutputStream output = new FileOutputStream(temporary, false)) {
            output.write(bytes);
            output.getFD().sync();
        }
        moveAtomic(temporary, target);
    }

    private static void moveAtomic(File source, File target) throws IOException {
        try {
            Files.move(source.toPath(), target.toPath(), StandardCopyOption.ATOMIC_MOVE,
                StandardCopyOption.REPLACE_EXISTING);
        } catch (AtomicMoveNotSupportedException error) {
            if (!source.renameTo(target))
                throw new IOException("Atomic file promotion failed: " + source.getName(), error);
        }
    }

    private String sha256File(File file) throws IOException, CancelledException {
        try {
            MessageDigest digest = MessageDigest.getInstance("SHA-256");
            try (FileInputStream input = new FileInputStream(file)) {
                byte[] buffer = new byte[128 * 1024];
                int read;
                while ((read = input.read(buffer)) >= 0) {
                    checkCancelled();
                    if (read > 0) digest.update(buffer, 0, read);
                }
            }
            return hex(digest.digest());
        } catch (CancelledException cancelled) { throw cancelled; }
        catch (Exception error) {
            if (error instanceof IOException) throw (IOException) error;
            throw new IOException("SHA-256 is unavailable.", error);
        }
    }

    private void checkCancelled() throws CancelledException {
        if (cancelRequested || Thread.currentThread().isInterrupted())
            throw new CancelledException();
    }

    private boolean sleepBackoff(int attempt) {
        try {
            Thread.sleep(attempt * 1000L);
            return !cancelRequested;
        } catch (InterruptedException error) {
            Thread.currentThread().interrupt();
            return false;
        }
    }

    private void subtractDownloaded(long amount) {
        AtomicLong value = state.downloadedBytes;
        while (true) {
            long current = value.get();
            long next = Math.max(0L, current - Math.max(0L, amount));
            if (value.compareAndSet(current, next)) return;
        }
    }

    private static void deleteFile(File file) throws IOException {
        if (file.exists() && !file.delete() && file.exists())
            throw new IOException("Could not delete " + file.getName());
    }

    private static void closeQuietly(InputStream input) {
        if (input == null) return;
        try { input.close(); }
        catch (IOException ignored) { }
    }

    private static String readUtf8(File file, int maximumBytes) throws IOException {
        if (!file.isFile() || file.length() < 1L || file.length() > maximumBytes)
            throw new IOException("Saved download job has an invalid size.");
        try (FileInputStream input = new FileInputStream(file);
             ByteArrayOutputStream output = new ByteArrayOutputStream((int) file.length())) {
            byte[] buffer = new byte[8192];
            int read;
            while ((read = input.read(buffer)) >= 0) {
                if (read > 0) output.write(buffer, 0, read);
                if (output.size() > maximumBytes)
                    throw new IOException("Saved download job is too large.");
            }
            return output.toString(StandardCharsets.UTF_8.name());
        }
    }

    private static String normalizeLanguage(String language) {
        String value = language == null ? "en" : language.toLowerCase(Locale.ROOT);
        return value.equals("ru") || value.equals("tr") || value.equals("de") ? value : "en";
    }

    private static long safeAdd(long left, long right) throws IOException {
        if (right < 0L || left > Long.MAX_VALUE - right)
            throw new IOException("Content size overflow.");
        return left + right;
    }

    private static String safeMessage(Throwable error) {
        if (error == null) return "Unknown download failure.";
        String message = error.getMessage();
        return message == null || message.trim().isEmpty() ?
            error.getClass().getSimpleName() : message;
    }

    private static String hex(byte[] bytes) {
        StringBuilder builder = new StringBuilder(bytes.length * 2);
        for (byte value : bytes)
            builder.append(String.format(Locale.ROOT, "%02x", value & 0xff));
        return builder.toString();
    }

    private static ThreadFactory namedThreadFactory(String prefix) {
        AtomicInteger sequence = new AtomicInteger();
        return task -> {
            Thread thread = new Thread(task, prefix + "-" + sequence.incrementAndGet());
            thread.setDaemon(false);
            return thread;
        };
    }

    private static final class PreparedConfig {
        final File cacheDirectory;
        final String language;
        final List<Pack> packs;
        final long totalBytes;
        final String identity;

        PreparedConfig(File cacheDirectory, String language, List<Pack> packs,
                       long totalBytes, String identity) {
            this.cacheDirectory = cacheDirectory;
            this.language = language;
            this.packs = packs;
            this.totalBytes = totalBytes;
            this.identity = identity;
        }

        static PreparedConfig parse(Context context, String json) throws Exception {
            JSONObject root = new JSONObject(json);
            String language = normalizeLanguage(root.optString("language", "en"));
            File cache = validateCacheDirectory(context, root.getString("cacheDirectory"));
            JSONArray array = root.getJSONArray("packs");
            if (array.length() < 1) throw new JSONException("No content packs were supplied.");
            List<Pack> packs = new ArrayList<>(array.length());
            Set<String> hashes = new HashSet<>();
            long total = 0L;
            for (int i = 0; i < array.length(); i++) {
                JSONObject item = array.getJSONObject(i);
                String name = item.optString("name", "").trim();
                String url = item.getString("url").trim();
                String sha = item.getString("sha256").toLowerCase(Locale.ROOT);
                long bytes = item.getLong("bytes");
                if (name.isEmpty()) throw new JSONException("A pack name is empty.");
                if (!SHA_PATTERN.matcher(sha).matches() || !hashes.add(sha))
                    throw new JSONException("A pack SHA-256 is invalid or duplicated.");
                if (bytes <= 0L) throw new JSONException("A pack size is invalid.");
                validateUrl(url);
                total = safeAdd(total, bytes);
                packs.add(new Pack(name, url, sha, bytes));
            }
            return new PreparedConfig(cache, language, Collections.unmodifiableList(packs),
                total, configIdentity(cache, packs));
        }

        private static File validateCacheDirectory(Context context, String path) throws IOException {
            File candidate = new File(path).getCanonicalFile();
            File internal = new File(context.getFilesDir(),
                "DownloadedContent/packs/Android").getCanonicalFile();
            File externalRoot = context.getExternalFilesDir(null);
            File external = externalRoot == null ? null : new File(externalRoot,
                "DownloadedContent/packs/Android").getCanonicalFile();
            if (!candidate.equals(internal) && (external == null || !candidate.equals(external)))
                throw new IOException("Content cache directory is outside the application sandbox.");
            if (!candidate.isDirectory() && !candidate.mkdirs() && !candidate.isDirectory())
                throw new IOException("Could not create content cache directory.");
            return candidate;
        }

        private static void validateUrl(String value) throws Exception {
            if (!value.startsWith(ALLOWED_URL_PREFIX))
                throw new IOException("Pack URL is not allowed.");
            URL url = new URL(value);
            if (!"https".equalsIgnoreCase(url.getProtocol()) ||
                !"dlsymbiosis.com".equalsIgnoreCase(url.getHost()) ||
                (url.getPort() != -1 && url.getPort() != 443) || url.getUserInfo() != null ||
                url.getQuery() != null || url.getRef() != null || url.getPath().contains(".."))
                throw new IOException("Pack URL is not allowed.");
        }

        private static String configIdentity(File cache, List<Pack> packs) throws Exception {
            List<Pack> sorted = new ArrayList<>(packs);
            sorted.sort(Comparator.comparing(item -> item.sha256));
            MessageDigest digest = MessageDigest.getInstance("SHA-256");
            digest.update(cache.getCanonicalPath().getBytes(StandardCharsets.UTF_8));
            for (Pack pack : sorted) {
                digest.update((byte) 0);
                digest.update(pack.sha256.getBytes(StandardCharsets.US_ASCII));
                digest.update((byte) 0);
                digest.update(pack.url.getBytes(StandardCharsets.UTF_8));
                digest.update((byte) 0);
                digest.update(Long.toString(pack.bytes).getBytes(StandardCharsets.US_ASCII));
            }
            return hex(digest.digest());
        }
    }

    private static final class Pack {
        final String name;
        final String url;
        final String sha256;
        final long bytes;
        Pack(String name, String url, String sha256, long bytes) {
            this.name = name; this.url = url; this.sha256 = sha256; this.bytes = bytes;
        }
    }

    private static final class BatchState {
        volatile String status;
        volatile String error;
        final AtomicLong downloadedBytes = new AtomicLong();
        final long totalBytes;
        final AtomicLong wireBytes = new AtomicLong();
        final AtomicInteger completedPackages = new AtomicInteger();
        final int totalPackages;
        final AtomicInteger active = new AtomicInteger();
        final AtomicInteger limit = new AtomicInteger(4);

        BatchState(String status, String error, long totalBytes, int totalPackages) {
            this.status = status; this.error = error;
            this.totalBytes = totalBytes; this.totalPackages = totalPackages;
        }
        static BatchState paused() { return new BatchState("paused", "", 0L, 0); }
        static BatchState failed(String error) {
            return new BatchState("failed", error == null ? "" : error, 0L, 0);
        }
        boolean isTerminal() {
            return "complete".equals(status) || "paused".equals(status) || "failed".equals(status);
        }
        String toJson() {
            try {
                JSONObject json = new JSONObject();
                json.put("status", status);
                json.put("error", error == null ? "" : error);
                json.put("downloadedBytes", downloadedBytes.get());
                json.put("totalBytes", totalBytes);
                json.put("wireBytes", wireBytes.get());
                json.put("completedPackages", completedPackages.get());
                json.put("totalPackages", totalPackages);
                json.put("active", active.get());
                json.put("limit", limit.get());
                return json.toString();
            } catch (JSONException error) {
                return "{\"status\":\"failed\",\"error\":\"snapshot_failed\",\"downloadedBytes\":0," +
                    "\"totalBytes\":0,\"wireBytes\":0,\"completedPackages\":0," +
                    "\"totalPackages\":0,\"active\":0,\"limit\":1}";
            }
        }
    }

    private static final class JobResult {
        final boolean success;
        final boolean cancelled;
        final String error;
        JobResult(boolean success, boolean cancelled, String error) {
            this.success = success; this.cancelled = cancelled; this.error = error;
        }
        static JobResult success(Pack pack) { return new JobResult(true, false, ""); }
        static JobResult cancelled(Pack pack) { return new JobResult(false, true, ""); }
        static JobResult failed(Pack pack, String error) {
            return new JobResult(false, false, error == null ? "" : error);
        }
    }

    private static final class AdaptiveAdmission {
        private static final long COOLDOWN_NANOS = TimeUnit.SECONDS.toNanos(20);
        private static final long REPROBE_NANOS = TimeUnit.SECONDS.toNanos(30);
        private static volatile AdaptiveAdmission active;
        private final BatchState state;
        private int limit = 4;
        private int bestLimit = 4;
        private double bestRate;
        private double steadyRateTotal;
        private double probeBaseRate;
        private double probeRateTotal;
        private int steadyWindows;
        private int degradedWindows;
        private int probeLimit;
        private int probeWindows;
        private boolean probeAllGains;
        private boolean probeUpNext = true;
        private int phase;
        private long sampleBytes;
        private long sampleAt;
        private long cooldownUntil;
        private long nextProbeAt;

        AdaptiveAdmission(BatchState state) { this.state = state; active = this; }
        synchronized int limit() { return limit; }

        synchronized void observe(long wireBytes, long now, boolean saturated,
                                  boolean backlog, int activeCount) {
            if (phase == 4) {
                if (now < cooldownUntil) return;
                limit = bestLimit;
                phase = 3;
                sampleAt = now;
                sampleBytes = wireBytes;
                steadyRateTotal = 0.0;
                steadyWindows = 0;
                degradedWindows = 0;
                state.limit.set(limit);
                return;
            }
            if (!saturated || !backlog) {
                sampleAt = now;
                sampleBytes = wireBytes;
                if (phase == 3) {
                    steadyRateTotal = 0.0;
                    steadyWindows = 0;
                    degradedWindows = 0;
                } else if (phase == 5) {
                    probeRateTotal = 0.0;
                    probeWindows = 0;
                    probeAllGains = true;
                }
                return;
            }
            if (sampleAt == 0L || wireBytes < sampleBytes) {
                sampleAt = now;
                sampleBytes = wireBytes;
                return;
            }
            long required = phase == 2 || phase == 3 || phase == 5 ?
                TimeUnit.SECONDS.toNanos(8) : TimeUnit.SECONDS.toNanos(6);
            long elapsed = now - sampleAt;
            if (elapsed < required) return;
            long delta = wireBytes - sampleBytes;
            double rate = elapsed <= 0L ? 0.0 : delta / (elapsed / 1_000_000_000.0);
            Log.i(TAG, "[DLWDownload] limit=" + limit + " active=" + activeCount +
                " aggregateBytes=" + delta + " rate=" + (long) rate);
            sampleAt = now;
            sampleBytes = wireBytes;

            if (phase == 0) {
                bestLimit = limit; bestRate = rate; limit = 6; phase = 1;
            } else if (phase == 1) {
                if (rate >= bestRate * 1.05) {
                    bestRate = rate; bestLimit = 6;
                }
                limit = 8; phase = 2;
            } else if (phase == 2) {
                if (rate >= bestRate * 1.05) {
                    bestRate = rate; bestLimit = 8;
                }
                beginCooldown(now, false);
            } else if (phase == 3) {
                if (bestRate > 0.0 && rate < bestRate * 0.65) degradedWindows++;
                else degradedWindows = 0;
                steadyRateTotal += rate;
                steadyWindows++;
                if (steadyWindows >= 2 &&
                    (degradedWindows >= 2 || now >= nextProbeAt)) {
                    boolean sustainedDrop = degradedWindows >= 2;
                    probeBaseRate = steadyRateTotal / steadyWindows;
                    probeLimit = neighboringLimit(bestLimit, sustainedDrop);
                    limit = probeLimit;
                    phase = 5;
                    probeRateTotal = 0.0;
                    probeWindows = 0;
                    probeAllGains = true;
                    steadyRateTotal = 0.0;
                    steadyWindows = 0;
                    degradedWindows = 0;
                } else if (steadyWindows >= 2) {
                    double stableRate = steadyRateTotal / steadyWindows;
                    bestRate = bestRate <= 0.0 ? stableRate :
                        bestRate * 0.8 + stableRate * 0.2;
                    steadyRateTotal = 0.0;
                    steadyWindows = 0;
                }
            } else if (phase == 5) {
                probeRateTotal += rate;
                probeWindows++;
                if (rate <= 0.0 || rate < probeBaseRate * 1.05) probeAllGains = false;
                if (probeWindows < 2) {
                    state.limit.set(limit);
                    return;
                }
                if (probeAllGains) {
                    bestLimit = probeLimit;
                    bestRate = probeRateTotal / probeWindows;
                    probeUpNext = true;
                } else {
                    bestRate = probeBaseRate;
                }
                beginCooldown(now, false);
            }
            state.limit.set(limit);
        }

        private void beginCooldown(long now, boolean recoverSoon) {
            limit = bestLimit;
            phase = 4;
            cooldownUntil = now + COOLDOWN_NANOS;
            nextProbeAt = cooldownUntil + (recoverSoon ? 0L : REPROBE_NANOS);
            sampleAt = 0L;
            steadyRateTotal = 0.0;
            steadyWindows = 0;
            degradedWindows = 0;
            probeRateTotal = 0.0;
            probeWindows = 0;
            probeAllGains = true;
        }

        private int neighboringLimit(int current, boolean sustainedDrop) {
            if (current <= 1) return 2;
            if (sustainedDrop) {
                probeUpNext = true;
                if (current >= 8) return 6;
                if (current >= 6) return 4;
                if (current >= 4) return 2;
                return 1;
            }
            if (current >= 8) return 6;
            if (probeUpNext) {
                probeUpNext = false;
                if (current >= 6) return 8;
                if (current >= 4) return 6;
                return 4;
            }
            probeUpNext = true;
            if (current >= 6) return 4;
            if (current >= 4) return 2;
            return 1;
        }

        static void reportNetworkFailure() {
            AdaptiveAdmission target = active;
            if (target == null) return;
            synchronized (target) {
                target.limit = Math.max(1, (target.limit + 1) / 2);
                target.bestLimit = target.limit;
                target.bestRate = 0.0;
                target.beginCooldown(System.nanoTime(), true);
                target.state.limit.set(target.limit);
            }
        }
    }

    private static final class Strings {
        final String running, complete, paused, failed, pause, open;
        Strings(String running, String complete, String paused, String failed,
                String pause, String open) {
            this.running = running; this.complete = complete; this.paused = paused;
            this.failed = failed; this.pause = pause; this.open = open;
        }
        static Strings forLanguage(String language) {
            switch (normalizeLanguage(language)) {
                case "ru": return new Strings("Загрузка полного контента", "Контент загружен",
                    "Загрузка приостановлена", "Ошибка загрузки", "Пауза", "Открыть игру");
                case "tr": return new Strings("Tam içerik indiriliyor", "İçerik indirildi",
                    "İndirme duraklatıldı", "İndirme hatası", "Duraklat", "Oyunu aç");
                case "de": return new Strings("Vollständige Inhalte werden geladen", "Inhalte geladen",
                    "Download pausiert", "Downloadfehler", "Pausieren", "Spiel öffnen");
                default: return new Strings("Downloading full content", "Content downloaded",
                    "Download paused", "Download failed", "Pause", "Open game");
            }
        }
    }

    private static final class RetryableException extends Exception {
        final boolean networkFailure;
        RetryableException(String message, boolean networkFailure) {
            super(message); this.networkFailure = networkFailure;
        }
    }
    private static final class PermanentException extends Exception {
        PermanentException(String message) { super(message); }
    }
    private static final class CancelledException extends Exception { }
}
