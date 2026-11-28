package com.ozkullar.symbiosis.auth;

public interface GoogleIdentityCallback {
    void onSuccess(String idToken);
    void onError(String code, String message);
}
