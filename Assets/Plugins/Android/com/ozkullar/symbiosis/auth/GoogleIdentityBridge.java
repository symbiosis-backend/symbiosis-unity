package com.ozkullar.symbiosis.auth;

import android.app.Activity;
import android.content.MutableContextWrapper;
import android.os.CancellationSignal;
import android.util.Log;

import androidx.credentials.Credential;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.ClearCredentialStateRequest;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.GetCredentialException;
import androidx.credentials.exceptions.ClearCredentialException;
import androidx.core.content.ContextCompat;

import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;

public final class GoogleIdentityBridge {
    private GoogleIdentityBridge() {}

    public static void signIn(
        Activity activity,
        String webClientId,
        String nonce,
        GoogleIdentityCallback callback
    ) {
        if (activity == null || callback == null) {
            if (callback != null) callback.onError("invalid_context", "Google sign-in context is unavailable.");
            return;
        }
        if (webClientId == null || webClientId.trim().isEmpty()) {
            callback.onError("missing_client_id", "Google Web client ID is not configured.");
            return;
        }

        activity.runOnUiThread(() -> requestCredential(activity, webClientId.trim(), nonce, callback));
    }

    public static void signOut(Activity activity, GoogleIdentityCallback callback) {
        if (activity == null || callback == null) {
            if (callback != null) callback.onError("invalid_context", "Google sign-out context is unavailable.");
            return;
        }

        activity.runOnUiThread(() -> {
            try {
                CredentialManager credentialManager = CredentialManager.create(activity);
                credentialManager.clearCredentialStateAsync(
                    new ClearCredentialStateRequest(),
                    new CancellationSignal(),
                    ContextCompat.getMainExecutor(activity),
                    new CredentialManagerCallback<Void, ClearCredentialException>() {
                        @Override
                        public void onResult(Void result) {
                            callback.onSuccess("");
                        }

                        @Override
                        public void onError(ClearCredentialException error) {
                            callback.onError(error.getType(), safeMessage(error));
                        }
                    }
                );
            } catch (Exception error) {
                callback.onError("google_sign_out_failed", safeMessage(error));
            }
        });
    }

    private static void requestCredential(
        Activity activity,
        String webClientId,
        String nonce,
        GoogleIdentityCallback callback
    ) {
        try {
            CredentialManager credentialManager = CredentialManager.create(activity);
            // This method is invoked by the explicit Google button, not an automatic
            // bottom sheet. The button flow can handle reauthentication/account selection.
            GetSignInWithGoogleOption.Builder optionBuilder = new GetSignInWithGoogleOption.Builder(webClientId);
            Log.i("DLWGoogleAuth", "Starting explicit Google button credential flow");
            if (nonce != null && !nonce.isEmpty()) optionBuilder.setNonce(nonce);

            GetCredentialRequest request = new GetCredentialRequest.Builder()
                .addCredentialOption(optionBuilder.build())
                .build();

            credentialManager.getCredentialAsync(
                new MutableContextWrapper(activity),
                request,
                new CancellationSignal(),
                ContextCompat.getMainExecutor(activity),
                new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                    @Override
                    public void onResult(GetCredentialResponse result) {
                        handleCredential(result, callback);
                    }

                    @Override
                    public void onError(GetCredentialException error) {
                        // Log only the error type: never an account, nonce or ID token.
                        Log.w("DLWGoogleAuth", "Credential request failed: " + error.getType());
                        callback.onError(error.getType(), safeMessage(error));
                    }
                }
            );
        } catch (Exception error) {
            callback.onError("google_sign_in_start_failed", safeMessage(error));
        }
    }

    private static void handleCredential(GetCredentialResponse response, GoogleIdentityCallback callback) {
        try {
            Credential credential = response.getCredential();
            if (!(credential instanceof CustomCredential) ||
                !GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL.equals(credential.getType())) {
                callback.onError("unexpected_credential", "Google returned an unsupported credential.");
                return;
            }

            GoogleIdTokenCredential googleCredential = GoogleIdTokenCredential.createFrom(
                ((CustomCredential) credential).getData()
            );
            String idToken = googleCredential.getIdToken();
            if (idToken == null || idToken.isEmpty()) {
                callback.onError("empty_id_token", "Google did not return an identity token.");
                return;
            }
            Log.i("DLWGoogleAuth", "Google credential received; handing token to server verification");
            callback.onSuccess(idToken);
        } catch (Exception error) {
            callback.onError("invalid_google_credential", safeMessage(error));
        }
    }

    private static String safeMessage(Throwable error) {
        if (error == null) return "Google sign-in failed.";
        String message = error.getMessage();
        return message == null || message.trim().isEmpty() ? error.getClass().getSimpleName() : message;
    }
}
