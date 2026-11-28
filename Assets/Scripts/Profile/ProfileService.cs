using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame
{
    public enum ProfileRenameTarget
    {
        ProfileName = 0,
        DynastyName = 1
    }

    [DisallowMultipleComponent]
    public sealed class ProfileService : MonoBehaviour
    {
        public static ProfileService I { get; private set; }

        public static event Action ProfileChanged;

        private LocalProfileStorage storage;
        private PlayerProfile currentProfile;
        private string lastServerError = string.Empty;
        private bool lastServerProfileLoadSucceeded;
        private bool lastServerProfileLoadTemporarilyUnavailable;
        private string runtimeSessionToken = string.Empty;
        private bool sessionRecoveryInProgress;
        private bool lastSessionRecoverySucceeded;
        private string lastSessionRecoveryError = string.Empty;
        private float sessionRecoveryBlockedUntilRealtime;
        private int authenticationGeneration;
        private int sessionRecoveryGeneration = -1;
        private bool automaticSessionRecoveryDisabled;
        private int sessionRecoveryFailureCount;
        private bool explicitAuthenticationInProgress;

        private const int MaxAutomaticSessionRecoveryFailures = 3;

        private const string ProfileResetId = "profiles_reset_20260422_onboarding_v1";
        private const string KeyAppliedProfileResetId = "symbiosis_applied_profile_reset_id";
        private const string KeyDeviceId = "symbiosis_server_device_id";
        private const string KeySessionToken = "symbiosis_server_session_token";
        private const string KeySessionTokenClearPending = "symbiosis_server_session_token_clear_pending";
        private const string AndroidSecureSessionStoreClass = "com.ozkullar.symbiosis.auth.SecureSessionTokenStore";
        private const string KeyRememberProfile = "symbiosis_remember_profile";
        private const string KeyRememberedAccountEmail = "symbiosis_remembered_account_email";
        private const string KeyRememberedAccountPassword = "symbiosis_remembered_account_password";
        private const string OzkullarDeveloperAccountEmail = "ozkullar@developer.symbiosis.local";

        public PlayerProfile Current => currentProfile;
        public string LastServerError => lastServerError;
        public bool LastServerProfileLoadSucceeded => lastServerProfileLoadSucceeded;
        public bool LastServerProfileLoadTemporarilyUnavailable => lastServerProfileLoadTemporarilyUnavailable;
        public bool RequiresInteractiveLogin { get; private set; }
        public string CurrentSessionToken => GetSessionToken();

        public static string GetCurrentSessionToken()
        {
            return GetSessionToken();
        }

        public static void ApplySessionAuthorization(UnityWebRequest request)
        {
            ApplySessionAuthorization(request, GetSessionToken());
        }

        public static void ApplySessionAuthorization(UnityWebRequest request, string token)
        {
            if (request == null)
                return;

            if (!string.IsNullOrWhiteSpace(token))
                request.SetRequestHeader("Authorization", "Bearer " + token);
        }
        public bool RememberProfile => ShouldRememberProfile();
        public bool HasRememberedAccount => ShouldRememberProfile() && HasRememberedAccountCredentials();
        public bool HasVerifiedOzkullarDeveloperSession =>
            currentProfile != null &&
            currentProfile.IsDeveloper &&
            !string.IsNullOrWhiteSpace(GetSessionToken()) &&
            string.Equals(
                CurrentAccountEmail,
                OzkullarDeveloperAccountEmail,
                StringComparison.OrdinalIgnoreCase);
        public string CurrentAccountEmail
        {
            get
            {
                if (currentProfile != null && !string.IsNullOrWhiteSpace(currentProfile.AccountEmail))
                    return currentProfile.AccountEmail.Trim().ToLowerInvariant();

                return GetRememberedAccountEmail();
            }
        }
        public bool CanAutoLoadProfile => ShouldRememberProfile() && (!string.IsNullOrWhiteSpace(GetSessionToken()) || HasProfile());
        public bool LastAccountAllowsMultipleProfiles { get; private set; }

        private static bool AllowsMultipleProfiles(ServerAccountDto account) =>
            account != null && (account.isDeveloper ||
                string.Equals(account.dynastyId, "DY-OZKULLAR-DEV", StringComparison.Ordinal));

        public AccountSlotInfo[] LastAccountSlots { get; private set; } = Array.Empty<AccountSlotInfo>();
        public string LastAccountDynastyName { get; private set; } = string.Empty;

        private static string ScopedKey(string key)
        {
            return ClientProfileScope.AppendToKey(key);
        }

        private void Awake()
        {
            RuntimeFileLogger.Write("[Startup] ProfileService Awake begin");

            if (I != null && I != this)
            {
                RuntimeFileLogger.Write("[Startup] Duplicate ProfileService destroyed");
                Destroy(gameObject);
                return;
            }

            I = this;
            PersistentObjectUtility.DontDestroyOnLoad(gameObject);
            RuntimeFileLogger.Write("[Startup] ProfileService persistent");

            storage = new LocalProfileStorage();
            RuntimeFileLogger.Write("[Startup] ProfileService storage ready");
            ClearLegacyDeveloperCredentials();
            ApplyProfileResetIfNeeded();

            // Автоматическая инициализация профиля при старте.
            RuntimeFileLogger.Write("[Startup] ProfileService Awake done. HasCurrent=" + (currentProfile != null));
        }

        public bool HasProfile()
        {
            ApplyProfileResetIfNeeded();
            return storage != null && storage.Exists();
        }

        public void LoadProfile()
        {
            if (storage == null)
                storage = new LocalProfileStorage();

            ApplyProfileResetIfNeeded();
            currentProfile = storage.Load();

            if (currentProfile != null)
            {
                currentProfile.EnsureData();
                if (currentProfile.Energy != null)
                    currentProfile.Energy.Refill(DateTime.UtcNow.Ticks);
                currentProfile.TouchLoginTime();
                Save();
                NotifyProfileChanged();
                Debug.Log("[ProfileService] Profile loaded");
            }
            else
            {
                Debug.LogWarning("[ProfileService] No profile found");
            }
        }

        public void CreateNewProfile()
        {
            ResetProfileScopedCharacterSelection();

            currentProfile = new PlayerProfile();
            currentProfile.EnsureData();
            Save();
            NotifyProfileChanged();

            Debug.Log("[ProfileService] New profile created");
        }

        public void CompleteProfile(string name, int avatarId)
        {
            CompleteProfile(name, avatarId, 0, PlayerGender.NotSpecified, string.Empty);
        }

        public void CompleteProfile(string name, int avatarId, int age, PlayerGender gender, string publicPlayerId)
        {
            if (currentProfile == null)
            {
                Debug.LogError("[ProfileService] Cannot complete profile: profile is null");
                return;
            }

            currentProfile.CompleteProfile(name, avatarId, age, gender, publicPlayerId);
            currentProfile.EnsureData();
            Save();
            NotifyProfileChanged();

            Debug.Log("[ProfileService] Profile completed");
        }

        public IEnumerator LoadOrCreateServerProfile(GameLanguage language)
        {
            int requestAuthenticationGeneration = authenticationGeneration;
            lastServerError = string.Empty;
            lastServerProfileLoadSucceeded = false;
            lastServerProfileLoadTemporarilyUnavailable = false;

            ServerBootstrapRequest payload = new ServerBootstrapRequest
            {
                deviceId = GetOrCreateDeviceId(),
                language = ToServerLanguage(language),
                token = GetSessionToken()
            };

            bool loaded = false;
            string error = string.Empty;

            yield return SendProfileRequest(
                "/profiles/bootstrap",
                JsonUtility.ToJson(payload),
                response =>
                {
                    if (authenticationGeneration != requestAuthenticationGeneration)
                        return;

                    ApplyServerUser(response.user);
                    StoreSessionToken(response.token);
                    loaded = true;
                    lastServerProfileLoadSucceeded = true;
                    Debug.Log("[ProfileService] Server profile loaded");
                },
                requestError =>
                {
                    error = requestError;
                },
                logErrors: false,
                onTransportFailure: transient => lastServerProfileLoadTemporarilyUnavailable = transient
            );

            if (authenticationGeneration != requestAuthenticationGeneration)
                yield break;

            if (loaded)
                yield break;

            if (IsSessionAuthenticationError(error))
            {
                // Keep the local profile as an offline reserve, but never let a stale
                // token make Entry treat that cache as a freshly authenticated user.
                ClearSessionToken();
                yield break;
            }

            if (!IsProfileNotFoundError(error))
                yield break;

            ClearServerIdentityPrefs();
            lastServerError = string.Empty;

            ServerBootstrapRequest freshPayload = new ServerBootstrapRequest
            {
                deviceId = GetOrCreateDeviceId(),
                language = ToServerLanguage(language),
                token = string.Empty
            };

            yield return SendProfileRequest(
                "/profiles/bootstrap",
                JsonUtility.ToJson(freshPayload),
                response =>
                {
                    if (authenticationGeneration != requestAuthenticationGeneration)
                        return;

                    ApplyServerUser(response.user);
                    StoreSessionToken(response.token);
                    lastServerProfileLoadSucceeded = true;
                    Debug.Log("[ProfileService] Server profile recreated after stale session");
                }
            );
        }

        public IEnumerator CompleteProfileOnServer(
            string dynastyName,
            string email,
            string password,
            string name,
            int slotIndex,
            int avatarId,
            int age,
            PlayerGender gender,
            GameLanguage language,
            bool rememberProfile,
            Action<bool, string> completed
        )
        {
            int registrationAuthenticationGeneration = BeginExplicitAuthentication(clearSessionToken: false);
            try
            {
                lastServerError = string.Empty;
                SetRememberProfile(rememberProfile);

            ServerCompleteProfileRequest payload = new ServerCompleteProfileRequest
            {
                deviceId = GetOrCreateDeviceId(),
                token = GetSessionToken(),
                dynastyName = string.IsNullOrWhiteSpace(dynastyName) ? string.Empty : dynastyName.Trim(),
                slotIndex = Mathf.Clamp(slotIndex, 1, 3),
                autoAssignSlot = true,
                email = string.IsNullOrWhiteSpace(email) ? string.Empty : email.Trim().ToLowerInvariant(),
                password = password ?? string.Empty,
                nickname = string.IsNullOrWhiteSpace(name) ? "Player" : name.Trim(),
                age = Mathf.Clamp(age, 0, 120),
                gender = ToServerGender(gender),
                avatarId = Mathf.Max(0, avatarId),
                isProfilePublic = currentProfile == null || currentProfile.IsProfilePublic,
                language = ToServerLanguage(language)
            };

            bool ok = false;
            string error = string.Empty;
            string registerPath = "/profiles/register";

            yield return SendProfileRequest(
                registerPath,
                JsonUtility.ToJson(payload),
                response =>
                {
                    if (authenticationGeneration != registrationAuthenticationGeneration)
                        return;

                    ApplyServerUser(response.user);
                    StoreSessionToken(response.token);
                    ok = true;
                },
                requestError =>
                {
                    error = requestError;
                },
                logErrors: false
            );

            if (authenticationGeneration != registrationAuthenticationGeneration)
            {
                completed?.Invoke(false, GameLocalization.Text("network.session_expired"));
                yield break;
            }

            if (!ok && IsEndpointNotFoundError(error))
            {
                registerPath = "/register";
                error = string.Empty;
                lastServerError = string.Empty;

                yield return SendProfileRequest(
                    registerPath,
                    JsonUtility.ToJson(payload),
                    response =>
                    {
                        if (authenticationGeneration != registrationAuthenticationGeneration)
                            return;

                        ApplyServerUser(response.user);
                        StoreSessionToken(response.token);
                        ok = true;
                    },
                    requestError =>
                    {
                        error = requestError;
                    },
                    logErrors: false
                );

                if (authenticationGeneration != registrationAuthenticationGeneration)
                {
                    completed?.Invoke(false, GameLocalization.Text("network.session_expired"));
                    yield break;
                }
            }

            if (!ok && IsProfileNotFoundError(error))
            {
                ClearServerIdentityPrefs();
                lastServerError = string.Empty;

                yield return LoadOrCreateServerProfile(language);

                if (authenticationGeneration != registrationAuthenticationGeneration)
                {
                    completed?.Invoke(false, GameLocalization.Text("network.session_expired"));
                    yield break;
                }

                if (currentProfile != null)
                {
                    payload.deviceId = GetOrCreateDeviceId();
                    payload.token = GetSessionToken();
                    error = string.Empty;

                    yield return SendProfileRequest(
                        registerPath,
                        JsonUtility.ToJson(payload),
                        response =>
                        {
                            if (authenticationGeneration != registrationAuthenticationGeneration)
                                return;

                            ApplyServerUser(response.user);
                            StoreSessionToken(response.token);
                            ok = true;
                        },
                        requestError =>
                        {
                            error = requestError;
                        }
                    );

                    if (authenticationGeneration != registrationAuthenticationGeneration)
                    {
                        completed?.Invoke(false, GameLocalization.Text("network.session_expired"));
                        yield break;
                    }
                }
            }

            if (ok)
                StoreRememberedAccount(payload.email, payload.password);

                completed?.Invoke(ok, string.IsNullOrWhiteSpace(error) ? lastServerError : error);
            }
            finally
            {
                EndExplicitAuthentication(registrationAuthenticationGeneration);
            }
        }

        public IEnumerator LoginOnServer(
            string email,
            string password,
            int slotIndex,
            bool rememberProfile,
            Action<bool, string> completed
        )
        {
            int loginGeneration = BeginExplicitAuthentication();
            try
            {
                yield return LoginOnServerInternal(
                    email,
                    password,
                    slotIndex,
                    rememberProfile,
                    loginGeneration,
                    completed
                );
            }
            finally
            {
                EndExplicitAuthentication(loginGeneration);
            }
        }

        public IEnumerator RequestGoogleAuthChallenge(Action<bool, string, string> completed)
        {
            lastServerError = string.Empty;
            ServerGoogleChallengeRequest payload = new ServerGoogleChallengeRequest
            {
                deviceId = GetOrCreateDeviceId()
            };

            bool ok = false;
            string nonce = string.Empty;
            string error = string.Empty;
            yield return SendProfileRequest(
                "/auth/google/challenge",
                JsonUtility.ToJson(payload),
                response =>
                {
                    nonce = response.nonce ?? string.Empty;
                    ok = !string.IsNullOrWhiteSpace(nonce);
                },
                requestError => error = requestError,
                requireUser: false
            );

            completed?.Invoke(ok, string.IsNullOrWhiteSpace(error) ? lastServerError : error, nonce);
        }

        public IEnumerator ExchangeGoogleIdToken(
            string idToken,
            string nonce,
            Action<GoogleProfileAuthResult> completed)
        {
            lastServerError = string.Empty;
            ServerGoogleExchangeRequest payload = new ServerGoogleExchangeRequest
            {
                deviceId = GetOrCreateDeviceId(),
                idToken = idToken ?? string.Empty,
                nonce = nonce ?? string.Empty
            };

            GoogleProfileAuthResult result = GoogleProfileAuthResult.Failed(string.Empty);
            yield return SendProfileRequest(
                "/auth/google/exchange",
                JsonUtility.ToJson(payload),
                response =>
                {
                    LastAccountDynastyName = response.account != null
                        ? response.account.dynastyName ?? string.Empty
                        : string.Empty;
                    LastAccountAllowsMultipleProfiles = AllowsMultipleProfiles(response.account);
                    LastAccountSlots = ToAccountSlotInfo(response.profiles);

                    result = new GoogleProfileAuthResult
                    {
                        Success = true,
                        NeedsRegistration = response.needsRegistration,
                        NeedsProfileSelection = response.needsProfileSelection,
                        Error = string.Empty,
                        AuthFlowToken = response.authFlowToken ?? string.Empty,
                        GoogleEmail = response.googleEmail ?? string.Empty,
                        DynastyName = LastAccountDynastyName,
                        Slots = LastAccountSlots
                    };
                },
                requestError => result = GoogleProfileAuthResult.Failed(requestError),
                requireUser: false
            );

            completed?.Invoke(result);
        }

        public IEnumerator SelectGoogleProfile(
            string authFlowToken,
            int slotIndex,
            Action<bool, string> completed)
        {
            lastServerError = string.Empty;
            ServerGoogleSelectRequest payload = new ServerGoogleSelectRequest
            {
                deviceId = GetOrCreateDeviceId(),
                authFlowToken = authFlowToken ?? string.Empty,
                slotIndex = Mathf.Clamp(slotIndex, 1, 3)
            };

            bool ok = false;
            string error = string.Empty;
            yield return SendProfileRequest(
                "/auth/google/select-profile",
                JsonUtility.ToJson(payload),
                response =>
                {
                    ApplyServerUser(response.user);
                    SetRememberProfile(true);
                    StoreSessionToken(response.token);
                    LastAccountDynastyName = response.account != null
                        ? response.account.dynastyName ?? string.Empty
                        : LastAccountDynastyName;
                    LastAccountAllowsMultipleProfiles = AllowsMultipleProfiles(response.account);
                    LastAccountSlots = ToAccountSlotInfo(response.profiles);
                    ok = true;
                },
                requestError => error = requestError
            );

            completed?.Invoke(ok, string.IsNullOrWhiteSpace(error) ? lastServerError : error);
        }

        public IEnumerator CompleteGoogleProfile(
            string authFlowToken,
            string dynastyName,
            string nickname,
            int slotIndex,
            int avatarId,
            int age,
            PlayerGender gender,
            GameLanguage language,
            Action<bool, string> completed)
        {
            lastServerError = string.Empty;
            ServerGoogleCompleteProfileRequest payload = new ServerGoogleCompleteProfileRequest
            {
                deviceId = GetOrCreateDeviceId(),
                authFlowToken = authFlowToken ?? string.Empty,
                dynastyName = string.IsNullOrWhiteSpace(dynastyName) ? string.Empty : dynastyName.Trim(),
                nickname = string.IsNullOrWhiteSpace(nickname) ? "Player" : nickname.Trim(),
                slotIndex = Mathf.Clamp(slotIndex, 1, 3),
                avatarId = Mathf.Max(0, avatarId),
                age = Mathf.Clamp(age, 0, 120),
                gender = ToServerGender(gender),
                language = ToServerLanguage(language),
                isProfilePublic = currentProfile == null || currentProfile.IsProfilePublic
            };

            bool ok = false;
            string error = string.Empty;
            yield return SendProfileRequest(
                "/auth/google/complete-profile",
                JsonUtility.ToJson(payload),
                response =>
                {
                    ApplyServerUser(response.user);
                    SetRememberProfile(true);
                    StoreSessionToken(response.token);
                    LastAccountDynastyName = response.account != null
                        ? response.account.dynastyName ?? string.Empty
                        : LastAccountDynastyName;
                    LastAccountAllowsMultipleProfiles = AllowsMultipleProfiles(response.account);
                    LastAccountSlots = ToAccountSlotInfo(response.profiles);
                    ok = true;
                },
                requestError => error = requestError,
                requireUser: false
            );

            completed?.Invoke(ok, string.IsNullOrWhiteSpace(error) ? lastServerError : error);
        }

        private IEnumerator LoginOnServerInternal(
            string email,
            string password,
            int slotIndex,
            bool rememberProfile,
            int expectedAuthenticationGeneration,
            Action<bool, string> completed
        )
        {
            lastServerError = string.Empty;
            SetRememberProfile(rememberProfile);

            ServerLoginRequest payload = new ServerLoginRequest
            {
                deviceId = GetOrCreateDeviceId(),
                email = string.IsNullOrWhiteSpace(email) ? string.Empty : email.Trim().ToLowerInvariant(),
                password = password ?? string.Empty,
                slotIndex = Mathf.Clamp(slotIndex, 1, 3)
            };

            bool ok = false;
            string error = string.Empty;

            yield return SendProfileRequest(
                "/login",
                JsonUtility.ToJson(payload),
                response =>
                {
                    if (authenticationGeneration != expectedAuthenticationGeneration)
                        return;

                    ApplyServerUser(response.user);
                    StoreSessionToken(response.token);
                    ok = true;
                },
                requestError =>
                {
                    error = requestError;
                }
            );

            if (authenticationGeneration != expectedAuthenticationGeneration)
            {
                completed?.Invoke(false, GameLocalization.Text("network.session_expired"));
                yield break;
            }

            if (!ok && IsInvalidCredentialsError(error))
                ClearRememberedLogin();

            if (ok)
                StoreRememberedAccount(payload.email, payload.password);

            completed?.Invoke(ok, string.IsNullOrWhiteSpace(error) ? lastServerError : error);
        }

        public IEnumerator RecoverServerSession(string failedToken, Action<bool, string> completed = null)
        {
            string currentToken = GetSessionToken();
            if (!string.IsNullOrWhiteSpace(currentToken) &&
                (string.IsNullOrWhiteSpace(failedToken) ||
                 !string.Equals(currentToken, failedToken, StringComparison.Ordinal)))
            {
                completed?.Invoke(true, string.Empty);
                yield break;
            }

            if (automaticSessionRecoveryDisabled)
            {
                completed?.Invoke(false, string.IsNullOrWhiteSpace(lastSessionRecoveryError)
                    ? GameLocalization.Text("network.session_expired")
                    : lastSessionRecoveryError);
                yield break;
            }

            if (explicitAuthenticationInProgress)
            {
                completed?.Invoke(false, GameLocalization.Text("network.session_recovery_wait"));
                yield break;
            }

            if (sessionRecoveryInProgress)
            {
                int awaitedGeneration = sessionRecoveryGeneration;
                while (sessionRecoveryInProgress && sessionRecoveryGeneration == awaitedGeneration)
                    yield return null;

                currentToken = GetSessionToken();
                bool tokenWasRenewed = !string.IsNullOrWhiteSpace(currentToken) &&
                                       !string.Equals(currentToken, failedToken, StringComparison.Ordinal);
                completed?.Invoke(tokenWasRenewed || lastSessionRecoverySucceeded, tokenWasRenewed ? string.Empty : lastSessionRecoveryError);
                yield break;
            }

            if (Time.unscaledTime < sessionRecoveryBlockedUntilRealtime)
            {
                completed?.Invoke(false, string.IsNullOrWhiteSpace(lastSessionRecoveryError)
                    ? GameLocalization.Text("network.session_recovery_wait")
                    : lastSessionRecoveryError);
                yield break;
            }

            sessionRecoveryInProgress = true;
            sessionRecoveryGeneration = authenticationGeneration;
            lastSessionRecoverySucceeded = false;
            lastSessionRecoveryError = string.Empty;

            if (!TryGetRememberedAccountCredentials(out string email, out string password))
            {
                lastSessionRecoveryError = GameLocalization.Text("network.session_expired");
                sessionRecoveryBlockedUntilRealtime = Time.unscaledTime + 15f;
                automaticSessionRecoveryDisabled = true;
                sessionRecoveryFailureCount = MaxAutomaticSessionRecoveryFailures;
                sessionRecoveryInProgress = false;
                sessionRecoveryGeneration = -1;
                completed?.Invoke(false, lastSessionRecoveryError);
                yield break;
            }

            if (currentProfile == null)
            {
                lastSessionRecoveryError = GameLocalization.Text("network.session_expired");
                sessionRecoveryBlockedUntilRealtime = Time.unscaledTime + 15f;
                automaticSessionRecoveryDisabled = true;
                sessionRecoveryFailureCount = MaxAutomaticSessionRecoveryFailures;
                sessionRecoveryInProgress = false;
                sessionRecoveryGeneration = -1;
                completed?.Invoke(false, lastSessionRecoveryError);
                yield break;
            }

            int recoveryGeneration = authenticationGeneration;
            int slotIndex = Mathf.Clamp(currentProfile.ProfileSlotIndex <= 0 ? 1 : currentProfile.ProfileSlotIndex, 1, 3);

            bool recovered = false;
            string recoveryError = string.Empty;
            try
            {
                yield return LoginOnServerInternal(
                    email,
                    password,
                    slotIndex,
                    true,
                    recoveryGeneration,
                    (success, error) =>
                    {
                        recovered = success;
                        recoveryError = error ?? string.Empty;
                    }
                );
            }
            finally
            {
                if (sessionRecoveryGeneration == recoveryGeneration)
                {
                    sessionRecoveryInProgress = false;
                    sessionRecoveryGeneration = -1;
                }
            }

            if (authenticationGeneration != recoveryGeneration)
            {
                bool anotherAuthenticationSucceeded = !string.IsNullOrWhiteSpace(GetSessionToken());
                completed?.Invoke(
                    anotherAuthenticationSucceeded,
                    anotherAuthenticationSucceeded ? string.Empty : GameLocalization.Text("network.session_expired")
                );
                if (!anotherAuthenticationSucceeded)
                {
                    automaticSessionRecoveryDisabled = true;
                    sessionRecoveryFailureCount = MaxAutomaticSessionRecoveryFailures;
                }
                yield break;
            }

            lastSessionRecoverySucceeded = recovered;
            lastSessionRecoveryError = recovered
                ? string.Empty
                : GameLocalization.Text("network.session_expired");
            if (recovered)
            {
                sessionRecoveryFailureCount = 0;
                sessionRecoveryBlockedUntilRealtime = 0f;
                automaticSessionRecoveryDisabled = false;
            }
            else if (IsInvalidCredentialsError(recoveryError))
            {
                sessionRecoveryFailureCount = MaxAutomaticSessionRecoveryFailures;
                sessionRecoveryBlockedUntilRealtime = Time.unscaledTime + 15f;
                automaticSessionRecoveryDisabled = true;
            }
            else
            {
                sessionRecoveryFailureCount++;
                float retryDelay = 15f * Mathf.Pow(2f, Mathf.Clamp(sessionRecoveryFailureCount - 1, 0, 4));
                sessionRecoveryBlockedUntilRealtime = Time.unscaledTime + retryDelay;
                automaticSessionRecoveryDisabled = sessionRecoveryFailureCount >= MaxAutomaticSessionRecoveryFailures;
            }
            completed?.Invoke(lastSessionRecoverySucceeded, lastSessionRecoveryError);
        }

        public static bool IsSessionAuthenticationError(string error)
        {
            if (string.IsNullOrWhiteSpace(error))
                return false;

            return error.IndexOf("invalid session", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   error.IndexOf("invalid-session", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   error.IndexOf("session expired", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   error.IndexOf("unauthorized", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   error.Equals("Account authentication required", StringComparison.OrdinalIgnoreCase) ||
                   error.IndexOf("401", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public IEnumerator RequestPasswordRecovery(
            string email,
            GameLanguage language,
            Action<bool, string> completed
        )
        {
            lastServerError = string.Empty;

            ServerPasswordRecoveryRequest payload = new ServerPasswordRecoveryRequest
            {
                email = string.IsNullOrWhiteSpace(email) ? string.Empty : email.Trim().ToLowerInvariant(),
                language = ToServerLanguage(language)
            };

            bool ok = false;
            string error = string.Empty;

            yield return SendProfileRequest(
                "/account/recover-password",
                JsonUtility.ToJson(payload),
                response =>
                {
                    ok = true;
                },
                requestError =>
                {
                    error = requestError;
                },
                logErrors: false,
                requireUser: false
            );

            if (!ok && IsEndpointNotFoundError(error))
                error = "Password recovery endpoint is not configured.";

            completed?.Invoke(ok, string.IsNullOrWhiteSpace(error) ? lastServerError : error);
        }

        public bool TryGetRememberedAccountCredentials(out string email, out string password)
        {
            email = GetRememberedAccountEmail();
            password = GetRememberedAccountPassword();

            return ShouldRememberProfile() &&
                   !string.IsNullOrWhiteSpace(email) &&
                   !string.IsNullOrWhiteSpace(password);
        }

        public IEnumerator LoadAccountSlotsOnServer(
            string email,
            string password,
            Action<bool, string, AccountSlotInfo[], string> completed
        )
        {
            lastServerError = string.Empty;
            LastAccountSlots = Array.Empty<AccountSlotInfo>();
            LastAccountDynastyName = string.Empty;

            ServerLoginRequest payload = new ServerLoginRequest
            {
                deviceId = GetOrCreateDeviceId(),
                email = string.IsNullOrWhiteSpace(email) ? string.Empty : email.Trim().ToLowerInvariant(),
                password = password ?? string.Empty,
                slotIndex = 1
            };

            bool ok = false;
            string error = string.Empty;
            ServerProfileResponse slotResponse = null;

            yield return SendProfileRequest(
                "/account/slots",
                JsonUtility.ToJson(payload),
                response =>
                {
                    slotResponse = response;
                    ok = true;
                },
                requestError =>
                {
                    error = requestError;
                },
                requireUser: false
            );

            if (!ok && IsInvalidCredentialsError(error))
                ClearRememberedLogin();

            if (ok && slotResponse != null)
            {
                LastAccountDynastyName = slotResponse.account != null ? slotResponse.account.dynastyName ?? string.Empty : string.Empty;
                LastAccountAllowsMultipleProfiles = AllowsMultipleProfiles(slotResponse.account);
                    LastAccountSlots = ToAccountSlotInfo(slotResponse.profiles);
            }

            completed?.Invoke(ok, string.IsNullOrWhiteSpace(error) ? lastServerError : error, LastAccountSlots, LastAccountDynastyName);
        }

        public IEnumerator DeleteProfileSlotOnServer(
            string email,
            string password,
            int slotIndex,
            Action<bool, string, AccountSlotInfo[], string> completed
        )
        {
            lastServerError = string.Empty;

            ServerLoginRequest payload = new ServerLoginRequest
            {
                deviceId = GetOrCreateDeviceId(),
                email = string.IsNullOrWhiteSpace(email) ? string.Empty : email.Trim().ToLowerInvariant(),
                password = password ?? string.Empty,
                slotIndex = Mathf.Clamp(slotIndex, 1, 3)
            };

            bool ok = false;
            string error = string.Empty;
            ServerProfileResponse slotResponse = null;

            yield return SendProfileRequest(
                "/account/delete-slot",
                JsonUtility.ToJson(payload),
                response =>
                {
                    slotResponse = response;
                    ok = true;
                },
                requestError =>
                {
                    error = requestError;
                },
                requireUser: false
            );

            if (ok && slotResponse != null)
            {
                LastAccountDynastyName = slotResponse.account != null ? slotResponse.account.dynastyName ?? string.Empty : LastAccountDynastyName;
                LastAccountAllowsMultipleProfiles = AllowsMultipleProfiles(slotResponse.account);
                    LastAccountSlots = ToAccountSlotInfo(slotResponse.profiles);

                if (currentProfile != null && currentProfile.ProfileSlotIndex == payload.slotIndex)
                {
                    CancelPendingAuthentication();

                    if (storage == null)
                        storage = new LocalProfileStorage();

                    storage.Delete();
                    ClearSessionToken();
                    ResetProfileScopedCharacterSelection();
                    currentProfile = null;
                    PlayerPrefs.Save();
                    NotifyProfileChanged();
                }
            }

            completed?.Invoke(ok, string.IsNullOrWhiteSpace(error) ? lastServerError : error, LastAccountSlots, LastAccountDynastyName);
        }

        public void Save()
        {
            if (currentProfile == null)
            {
                Debug.LogError("[ProfileService] Save failed: profile is null");
                return;
            }

            if (storage == null)
                storage = new LocalProfileStorage();

            currentProfile.EnsureData();
            storage.Save(currentProfile);
        }

        public void SetDisplayName(string name)
        {
            if (currentProfile == null)
                return;

            currentProfile.DisplayName = string.IsNullOrWhiteSpace(name) ? "Player" : name.Trim();
            Save();
            NotifyProfileChanged();
        }

        public void SetAvatar(int avatarId)
        {
            if (currentProfile == null)
                return;

            currentProfile.AvatarId = Mathf.Max(0, avatarId);
            Save();
            NotifyProfileChanged();
        }

        public void SetPublicPlayerId(string publicPlayerId)
        {
            if (currentProfile == null)
                return;

            string normalized = PlayerProfile.NormalizePublicPlayerId(publicPlayerId);
            currentProfile.PublicPlayerId = string.IsNullOrWhiteSpace(normalized)
                ? PlayerProfile.GeneratePublicPlayerId()
                : normalized;
            Save();
            NotifyProfileChanged();
        }

        public void SetAge(int age)
        {
            if (currentProfile == null)
                return;

            currentProfile.Age = Mathf.Clamp(age, 0, 120);
            Save();
            NotifyProfileChanged();
        }

        public void SetGender(PlayerGender gender)
        {
            if (currentProfile == null)
                return;

            currentProfile.Gender = Enum.IsDefined(typeof(PlayerGender), gender)
                ? gender
                : PlayerGender.NotSpecified;
            Save();
            NotifyProfileChanged();
        }

        public void SetProfilePublic(bool isPublic)
        {
            if (currentProfile == null)
                return;

            currentProfile.EnsureData();
            if (currentProfile.IsProfilePublic == isPublic)
                return;

            currentProfile.IsProfilePublic = isPublic;
            Save();
            NotifyProfileChanged();

            string token = GetSessionToken();
            if (!string.IsNullOrWhiteSpace(token))
                StartCoroutine(UpdateProfilePrivacyOnServer(token, isPublic));
        }

        public IEnumerator RenameIdentityOnServer(
            ProfileRenameTarget target,
            string newName,
            Action<bool, string, int> completed)
        {
            if (currentProfile == null)
            {
                completed?.Invoke(false, "profile.rename.profile_unavailable", 0);
                yield break;
            }

            string token = GetSessionToken();
            if (string.IsNullOrWhiteSpace(token))
            {
                completed?.Invoke(false, "profile.rename.invalid_session", 0);
                yield break;
            }

            ProfileRenameRequest payload = new ProfileRenameRequest
            {
                token = token,
                target = target == ProfileRenameTarget.DynastyName ? "dynasty" : "profile",
                newName = string.IsNullOrWhiteSpace(newName) ? string.Empty : newName.Trim()
            };

            bool ok = false;
            string error = string.Empty;
            int spentAmethyst = 0;
            yield return SendProfileRequest(
                "/profiles/rename",
                JsonUtility.ToJson(payload),
                response =>
                {
                    spentAmethyst = Mathf.Max(0, response.spentAmethyst);
                    ApplyServerUser(response.user);
                    ok = true;
                },
                requestError => error = requestError,
                logErrors: false
            );

            completed?.Invoke(ok, string.IsNullOrWhiteSpace(error) ? lastServerError : error, spentAmethyst);
        }

        public void SyncSelectedProfileTitle(string titleId)
        {
            if (currentProfile == null || !currentProfile.HasServerProfileTitle(titleId))
                return;

            string token = GetSessionToken();
            if (string.IsNullOrWhiteSpace(token))
                return;

            StartCoroutine(UpdateSelectedProfileTitleOnServer(token, titleId.Trim()));
        }

        public void SyncBattleRankToServer()
        {
            if (currentProfile == null)
                return;

            currentProfile.EnsureData();
            MahjongBattleData battle = currentProfile.Mahjong != null
                ? currentProfile.Mahjong.Battle
                : null;
            if (battle == null)
                return;

            string token = GetSessionToken();
            if (string.IsNullOrWhiteSpace(token))
                return;

            int rankPoints = Mathf.Max(0, battle.RankPoints);
            StartCoroutine(UpdateBattleRankOnServer(token, rankPoints));
        }

        private IEnumerator UpdateProfilePrivacyOnServer(string token, bool isPublic)
        {
            ProfilePrivacyRequest payload = new ProfilePrivacyRequest
            {
                token = token,
                isProfilePublic = isPublic
            };

            yield return SendProfileRequest(
                "/profiles/privacy",
                JsonUtility.ToJson(payload),
                response => ApplyServerUser(response.user),
                requestError => Debug.LogWarning("[ProfileService] Profile privacy update failed: " + requestError),
                logErrors: false
            );
        }

        private IEnumerator UpdateSelectedProfileTitleOnServer(string token, string titleId)
        {
            ProfileTitleRequest payload = new ProfileTitleRequest
            {
                token = token,
                selectedProfileTitle = titleId
            };

            yield return SendProfileRequest(
                "/profiles/title",
                JsonUtility.ToJson(payload),
                response => ApplyServerUser(response.user),
                requestError => Debug.LogWarning("[ProfileService] Profile title update failed: " + requestError),
                logErrors: false
            );
        }

        private IEnumerator UpdateBattleRankOnServer(string token, int rankPoints)
        {
            BattleRankRequest payload = new BattleRankRequest
            {
                token = token,
                rankPoints = Mathf.Max(0, rankPoints)
            };

            yield return SendProfileRequest(
                "/profiles/battle-rank",
                JsonUtility.ToJson(payload),
                _ => { },
                requestError => Debug.LogWarning("[ProfileService] Battle rank sync failed: " + requestError),
                logErrors: false,
                requireUser: false
            );
        }

        public bool TryAddFriendByPublicId(string publicPlayerId)
        {
            if (currentProfile == null)
                return false;

            bool added = currentProfile.TryAddFriend(publicPlayerId);
            if (!added)
                return false;

            Save();
            NotifyProfileChanged();
            return true;
        }

        public bool RemoveFriendByPublicId(string publicPlayerId)
        {
            if (currentProfile == null)
                return false;

            bool removed = currentProfile.RemoveFriend(publicPlayerId);
            if (!removed)
                return false;

            Save();
            NotifyProfileChanged();
            return true;
        }

        public void DeleteProfile()
        {
            CancelPendingAuthentication();

            if (storage == null)
                storage = new LocalProfileStorage();

            storage.Delete();
            ClearServerIdentityPrefs();
            ResetProfileScopedCharacterSelection();
            currentProfile = null;
            NotifyProfileChanged();

            Debug.Log("[ProfileService] Profile deleted");
        }

        public IEnumerator DeleteAccountOnServer(string password, Action<bool, string> completed)
        {
            lastServerError = string.Empty;
            string token = GetSessionToken();
            if (string.IsNullOrWhiteSpace(token))
            {
                lastServerError = "Invalid session";
                completed?.Invoke(false, lastServerError);
                yield break;
            }

            ServerDeleteAccountRequest payload = new ServerDeleteAccountRequest
            {
                token = token,
                password = password ?? string.Empty,
                confirmation = "DELETE"
            };

            bool ok = false;
            string error = string.Empty;
            yield return SendProfileRequest(
                "/account/delete",
                JsonUtility.ToJson(payload),
                _ => ok = true,
                requestError => error = requestError,
                requireUser: false
            );

            if (ok)
            {
                DeleteProfile();
                SetRememberProfile(false);
                LastAccountSlots = Array.Empty<AccountSlotInfo>();
                LastAccountDynastyName = string.Empty;
            }

            completed?.Invoke(ok, string.IsNullOrWhiteSpace(error) ? lastServerError : error);
        }

        public void Logout()
        {
            DeleteProfile();
            SetRememberProfile(false);
        }

        public void ClearRememberedLogin()
        {
            CancelPendingAuthentication();
            ClearSessionToken();
            PlayerPrefs.DeleteKey(ScopedKey(KeyDeviceId));
            ClearRememberedAccount();
            PlayerPrefs.SetInt(ScopedKey(KeyRememberProfile), 0);
            PlayerPrefs.Save();
        }

        public void PrepareForInteractiveLogin()
        {
            CancelPendingAuthentication();
            ClearSessionToken();
            RequiresInteractiveLogin = true;
        }

        public void ChangeProfile()
        {
            CancelPendingAuthentication();

            if (storage == null)
                storage = new LocalProfileStorage();

            storage.Delete();
            ClearSessionToken();
            ResetProfileScopedCharacterSelection();
            currentProfile = null;
            PlayerPrefs.Save();
            NotifyProfileChanged();
        }

        public void SetRememberProfile(bool remember)
        {
            PlayerPrefs.SetInt(ScopedKey(KeyRememberProfile), remember ? 1 : 0);

            if (!remember)
            {
                ClearSessionToken();
                ClearRememberedAccount();

                if (storage == null)
                    storage = new LocalProfileStorage();

                storage.Delete();
            }

            PlayerPrefs.Save();
        }

        private IEnumerator SendProfileRequest(
            string path,
            string json,
            Action<ServerProfileResponse> onSuccess,
            Action<string> onError = null,
            bool logErrors = true,
            bool requireUser = true,
            Action<bool> onTransportFailure = null
        )
        {
            string responseText = string.Empty;
            string requestError = string.Empty;
            bool failed = true;
            bool transient = false;

            for (int i = 0; i < BackendEndpoints.BaseUrls.Length; i++)
            {
                using UnityWebRequest request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.BaseUrls[i], path), "POST");
                byte[] body = Encoding.UTF8.GetBytes(json);
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                string sessionToken = GetSessionToken();
                if (!string.IsNullOrWhiteSpace(sessionToken))
                    request.SetRequestHeader("Authorization", "Bearer " + sessionToken);
                BackendEndpoints.ApplyClientVersionHeaders(request);
                request.timeout = 12;

                long requestStarted = path == "/profiles/bootstrap" || path == "/account/slots" || path == "/login"
                    ? global::Dynasty.Legacy.DLWRequestTimingDiagnostics.Begin() : 0;
                yield return request.SendWebRequest();
                global::Dynasty.Legacy.DLWRequestTimingDiagnostics.End(path, requestStarted, request);

                responseText = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
                requestError = request.error;
                failed = BackendEndpoints.RequestFailed(request);
                transient = request.result == UnityWebRequest.Result.ConnectionError || request.responseCode >= 500;
                if (!failed || !BackendEndpoints.CanRetryWithFallback(request) || i == BackendEndpoints.BaseUrls.Length - 1)
                    break;
            }

            if (failed)
            {
                onTransportFailure?.Invoke(transient);
                lastServerError = string.IsNullOrWhiteSpace(responseText)
                    ? requestError
                    : ExtractError(responseText, requestError);
                if (logErrors)
                    Debug.LogError("[ProfileService] Server profile request failed: " + lastServerError);
                onError?.Invoke(lastServerError);
                yield break;
            }

            ServerProfileResponse response = null;
            try
            {
                response = JsonUtility.FromJson<ServerProfileResponse>(responseText);
            }
            catch (Exception ex)
            {
                lastServerError = "Invalid server response: " + ex.Message;
                if (logErrors)
                    Debug.LogError("[ProfileService] " + lastServerError);
                onError?.Invoke(lastServerError);
                yield break;
            }

            if (response == null || !response.success || (requireUser && response.user == null))
            {
                lastServerError = response != null && !string.IsNullOrWhiteSpace(response.error)
                    ? response.error
                    : "Server profile response was empty.";
                if (logErrors)
                    Debug.LogError("[ProfileService] " + lastServerError);
                onError?.Invoke(lastServerError);
                yield break;
            }

            onSuccess?.Invoke(response);
        }

        private static AccountSlotInfo[] ToAccountSlotInfo(ServerProfileSlotDto[] profiles)
        {
            AccountSlotInfo[] slots =
            {
                AccountSlotInfo.Empty(1),
                AccountSlotInfo.Empty(2),
                AccountSlotInfo.Empty(3)
            };

            if (profiles == null)
                return slots;

            for (int i = 0; i < profiles.Length; i++)
            {
                ServerProfileSlotDto profile = profiles[i];
                if (profile == null)
                    continue;

                int index = Mathf.Clamp(profile.slotIndex <= 0 ? i + 1 : profile.slotIndex, 1, 3) - 1;
                slots[index] = new AccountSlotInfo
                {
                    SlotIndex = index + 1,
                    Nickname = profile.nickname ?? string.Empty,
                    PublicPlayerId = profile.publicPlayerId ?? string.Empty,
                    Age = Mathf.Clamp(profile.age, 0, 120),
                    Gender = FromServerGender(profile.gender),
                    AvatarId = Mathf.Max(0, profile.avatarId),
                    Occupied = profile.occupied || profile.profileCompleted || profile.id > 0,
                    InUseByOtherDevice = profile.inUseByOtherDevice,
                    LastActiveAt = profile.lastActiveAt ?? string.Empty,
                    CreatedAt = profile.createdAt ?? string.Empty
                };
            }

            return slots;
        }

        private void ApplyServerUser(ServerUserDto user)
        {
            if (user == null)
                return;

            EnsureLocalProfileForServerUser(user);

            currentProfile.EnsureData();
            currentProfile.SetOnlinePlayerId(user.id.ToString());
            currentProfile.SetGuestState(user.isGuest);
            currentProfile.AccountEmail = string.IsNullOrWhiteSpace(user.email) ? currentProfile.AccountEmail : user.email.Trim().ToLowerInvariant();
            currentProfile.DynastyName = user.dynastyName ?? string.Empty;
            currentProfile.DynastyId = user.dynastyId ?? string.Empty;
            currentProfile.AllianceTag = user.allianceTag ?? string.Empty;
            currentProfile.AllianceName = user.allianceName ?? string.Empty;
            currentProfile.AllianceLevel = Mathf.Max(0, user.allianceLevel);
            currentProfile.ProfileSlotIndex = Mathf.Clamp(user.slotIndex <= 0 ? 1 : user.slotIndex, 1, 3);
            currentProfile.HasUsedFreeProfileRename = user.hasUsedFreeProfileRename;
            currentProfile.IsProfilePublic = user.isProfilePublic;
            currentProfile.IsDeveloper = user.isDeveloper;
            currentProfile.HasInfiniteCurrency = user.hasInfiniteCurrency;

            string displayName = string.IsNullOrWhiteSpace(user.nickname) ? "Player" : user.nickname.Trim();
            string publicId = string.IsNullOrWhiteSpace(user.publicPlayerId)
                ? currentProfile.PublicPlayerId
                : user.publicPlayerId;

            currentProfile.CompleteProfile(
                displayName,
                Mathf.Max(0, user.avatarId),
                Mathf.Clamp(user.age, 0, 120),
                FromServerGender(user.gender),
                publicId
            );

            currentProfile.IsProfileCompleted = user.profileCompleted;
            currentProfile.CreatedAtUtc = string.IsNullOrWhiteSpace(user.createdAt)
                ? currentProfile.CreatedAtUtc
                : user.createdAt;
            currentProfile.LastLoginUtc = DateTime.UtcNow.ToString("O");
            currentProfile.EnsureData();
            ApplyServerBattleRank(user);
            ApplyServerProfileTitles(user.profileTitleIds, user.selectedProfileTitle);

            if (CurrencyService.I != null)
            {
                CurrencyService.I.SetOzAltin(user.goldBalance);
                CurrencyService.I.SetOzAmetist(user.amethystBalance);
                CurrencyService.I.SetOzTile(user.ozTileBalance);
            }
            else
            {
                currentProfile.Currencies.SetAltin(user.goldBalance);
                currentProfile.Currencies.SetAmetist(user.amethystBalance);
                currentProfile.Currencies.SetTile(user.ozTileBalance);
            }

            Monetization.NoAdsService.ApplyServerNoAdsUntil(user.noAdsUntil);

            SaveIfRemembered();
            NotifyProfileChanged();
        }

        private void ApplyServerBattleRank(ServerUserDto user)
        {
            if (currentProfile == null || user == null || !user.hasBattleRank)
                return;

            currentProfile.EnsureData();
            MahjongBattleData battle = currentProfile.Mahjong != null
                ? currentProfile.Mahjong.Battle
                : null;
            if (battle == null)
                return;

            int localRankPoints = Mathf.Max(0, battle.RankPoints);
            int serverRankPoints = Mathf.Max(0, user.battleRankPoints);
            int mergedRankPoints = Mathf.Max(localRankPoints, serverRankPoints);
            string mergedRankTier = RankedBattleService.GetCurrentTier(mergedRankPoints);
            bool shouldRestoreServerRank = localRankPoints > serverRankPoints;

            battle.SetRank(mergedRankTier, mergedRankPoints);
            currentProfile.GlobalRankTier = mergedRankTier;
            currentProfile.GlobalRankPoints = mergedRankPoints;

            if (shouldRestoreServerRank)
                StartCoroutine(SyncRestoredBattleRankToServer());
        }

        private IEnumerator SyncRestoredBattleRankToServer()
        {
            // During login the session token is stored immediately after ApplyServerUser.
            // Waiting one frame lets an older local rank repair a stale server snapshot.
            yield return null;
            SyncBattleRankToServer();
        }

        private void ApplyServerProfileTitles(string[] profileTitleIds, string selectedProfileTitle)
        {
            if (currentProfile == null || currentProfile.Mahjong == null)
                return;

            MahjongProfileData mahjong = currentProfile.Mahjong;
            var serverTitleIds = new System.Collections.Generic.List<string>();
            string selectedTitleId = string.IsNullOrWhiteSpace(selectedProfileTitle)
                ? string.Empty
                : selectedProfileTitle.Trim();
            bool selectedTitleWasGranted = false;

            for (int i = 0; profileTitleIds != null && i < profileTitleIds.Length; i++)
            {
                string titleId = string.IsNullOrWhiteSpace(profileTitleIds[i])
                    ? string.Empty
                    : profileTitleIds[i].Trim();

                if (!MahjongTitleService.IsServerProfileTitle(titleId))
                    continue;

                if (!serverTitleIds.Contains(titleId))
                    serverTitleIds.Add(titleId);
                if (string.Equals(titleId, selectedTitleId, StringComparison.Ordinal))
                    selectedTitleWasGranted = true;
            }

            currentProfile.SetServerProfileTitles(serverTitleIds);

            if (!selectedTitleWasGranted)
                return;

            mahjong.SetSelectedTitle(selectedTitleId);
            currentProfile.SetGlobalTitle(selectedTitleId);
        }

        private void EnsureLocalProfileForServerUser(ServerUserDto user)
        {
            if (currentProfile == null)
            {
                if (storage == null)
                    storage = new LocalProfileStorage();

                currentProfile = storage.Load();
                if (currentProfile == null)
                    currentProfile = new PlayerProfile();
            }

            currentProfile.EnsureData();

            string serverOnlineId = user.id.ToString();
            bool hasLocalOnlineId = !string.IsNullOrWhiteSpace(currentProfile.OnlinePlayerId);
            bool isDifferentServerProfile = hasLocalOnlineId &&
                                            !string.Equals(currentProfile.OnlinePlayerId, serverOnlineId, StringComparison.Ordinal);

            if (!isDifferentServerProfile)
                return;

            Debug.Log("[ProfileService] Server profile changed. Starting clean local profile state.");
            ResetProfileScopedCharacterSelection();
            currentProfile = new PlayerProfile();
            currentProfile.EnsureData();
        }

        public void NotifyProfileChanged()
        {
            ProfileChanged?.Invoke();
        }

        private void ResetProfileScopedCharacterSelection()
        {
            if (BattleCharacterSelectionService.HasInstance)
            {
                BattleCharacterSelectionService.Instance.ResetForNewProfile();
                return;
            }

            BattleCharacterSelectionService.ClearPrefs();
        }

        private void ApplyProfileResetIfNeeded()
        {
            string appliedResetId = PlayerPrefs.GetString(ScopedKey(KeyAppliedProfileResetId), string.Empty);
            if (appliedResetId == ProfileResetId)
                return;

            if (storage == null)
                storage = new LocalProfileStorage();

            storage.Delete();
            ClearServerIdentityPrefs();
            ResetProfileScopedCharacterSelection();
            currentProfile = null;

            if (AppSettings.I != null)
                AppSettings.I.ClearLanguagePreference();

            PlayerPrefs.SetString(ScopedKey(KeyAppliedProfileResetId), ProfileResetId);
            PlayerPrefs.Save();

            Debug.Log("[ProfileService] Applied profile reset: " + ProfileResetId);
            RuntimeFileLogger.Write("[Startup] Applied profile reset: " + ProfileResetId);
        }

        private static void ClearServerIdentityPrefs()
        {
            ClearSessionToken();
            PlayerPrefs.DeleteKey(ScopedKey(KeyDeviceId));
            ClearRememberedAccount();
        }

        private void SaveIfRemembered()
        {
            if (ShouldRememberProfile())
            {
                Save();
                return;
            }

            if (storage == null)
                storage = new LocalProfileStorage();

            storage.Delete();
        }

        private static bool ShouldRememberProfile()
        {
            bool hasStoredIdentity =
                !string.IsNullOrWhiteSpace(GetSessionToken()) ||
                HasRememberedAccountCredentials();

            int defaultValue = hasStoredIdentity ? 1 : 0;
            return PlayerPrefs.GetInt(ScopedKey(KeyRememberProfile), defaultValue) == 1;
        }

        private static bool HasRememberedAccountCredentials()
        {
            return !string.IsNullOrWhiteSpace(GetRememberedAccountEmail()) &&
                   !string.IsNullOrWhiteSpace(GetRememberedAccountPassword());
        }

        private static string GetRememberedAccountEmail()
        {
            return PlayerPrefs.GetString(ScopedKey(KeyRememberedAccountEmail), string.Empty);
        }

        private static string GetRememberedAccountPassword()
        {
            // Passwords are intentionally never persisted. This method remains so
            // older callers keep their existing control flow and fall back to the
            // normal login UI when a server session can no longer be renewed.
            return string.Empty;
        }

        private static void StoreRememberedAccount(string email, string password)
        {
            if (!ShouldRememberProfile() || string.IsNullOrWhiteSpace(email))
                return;

            string normalizedEmail = email.Trim().ToLowerInvariant();
            if (normalizedEmail == "ozkullar" || normalizedEmail == "ozkullar@developer.symbiosis.local")
            {
                ClearRememberedAccount();
                PlayerPrefs.Save();
                return;
            }

            PlayerPrefs.SetString(ScopedKey(KeyRememberedAccountEmail), normalizedEmail);
            PlayerPrefs.DeleteKey(ScopedKey(KeyRememberedAccountPassword));
            PlayerPrefs.Save();
        }

        private static void ClearLegacyDeveloperCredentials()
        {
            bool changed = false;
            string passwordKey = ScopedKey(KeyRememberedAccountPassword);
            if (PlayerPrefs.HasKey(passwordKey))
            {
                PlayerPrefs.DeleteKey(passwordKey);
                changed = true;
            }

            string identifier = GetRememberedAccountEmail().Trim().ToLowerInvariant();
            if (identifier == "ozkullar" || identifier == "ozkullar@developer.symbiosis.local")
            {
                PlayerPrefs.DeleteKey(ScopedKey(KeyRememberedAccountEmail));
                changed = true;
            }

            if (changed)
                PlayerPrefs.Save();
        }

        private static void ClearRememberedAccount()
        {
            PlayerPrefs.DeleteKey(ScopedKey(KeyRememberedAccountEmail));
            PlayerPrefs.DeleteKey(ScopedKey(KeyRememberedAccountPassword));
        }

        private static bool IsProfileNotFoundError(string error)
        {
            return !string.IsNullOrWhiteSpace(error) &&
                   error.IndexOf("profile not found", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsEndpointNotFoundError(string error)
        {
            return !string.IsNullOrWhiteSpace(error) &&
                   (error.IndexOf("404", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    error.IndexOf("Cannot POST", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static bool IsInvalidCredentialsError(string error)
        {
            return !string.IsNullOrWhiteSpace(error) &&
                   error.IndexOf("Invalid credentials", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string GetOrCreateDeviceId()
        {
            string value = PlayerPrefs.GetString(ScopedKey(KeyDeviceId), string.Empty);
            if (!string.IsNullOrWhiteSpace(value))
                return value;

            string rawDeviceId = SystemInfo.deviceUniqueIdentifier;
            if (string.IsNullOrWhiteSpace(rawDeviceId) || rawDeviceId == SystemInfo.unsupportedIdentifier)
                rawDeviceId = Guid.NewGuid().ToString("N");

            value = rawDeviceId + ":" + ProfileResetId;

            PlayerPrefs.SetString(ScopedKey(KeyDeviceId), value);
            PlayerPrefs.Save();
            return value;
        }

        private static string GetSessionToken()
        {
            if (I != null && !string.IsNullOrWhiteSpace(I.runtimeSessionToken))
                return I.runtimeSessionToken;

            string tokenKey = ScopedKey(KeySessionToken);
            string clearPendingKey = ScopedKey(KeySessionTokenClearPending);
            if (UsesSecureSessionStore() && PlayerPrefs.GetInt(clearPendingKey, 0) == 1)
            {
                PlayerPrefs.DeleteKey(tokenKey);
                if (TryClearSecureSessionToken(tokenKey))
                    PlayerPrefs.DeleteKey(clearPendingKey);
                PlayerPrefs.Save();

                return string.Empty;
            }

            string storedToken = string.Empty;
            bool secureStoreAvailable = TryLoadSecureSessionToken(tokenKey, out storedToken);
            if (secureStoreAvailable && string.IsNullOrWhiteSpace(storedToken))
            {
                string legacyToken = PlayerPrefs.GetString(tokenKey, string.Empty);
                if (!string.IsNullOrWhiteSpace(legacyToken))
                {
                    if (Application.platform == RuntimePlatform.IPhonePlayer)
                    {
                        if (TryStoreSecureSessionToken(tokenKey, legacyToken))
                        {
                            storedToken = legacyToken;
                            PlayerPrefs.DeleteKey(tokenKey);
                            PlayerPrefs.Save();
                        }
                        else
                        {
                            // A native failure must never retain a plaintext iOS session.
                            PlayerPrefs.DeleteKey(tokenKey);
                            PlayerPrefs.SetInt(clearPendingKey, 1);
                            PlayerPrefs.Save();
                        }
                    }
                    else
                    {
                        // Preserve Android's established migration behavior: the current
                        // session remains usable even if its secure rewrite must retry.
                        storedToken = legacyToken;
                        if (TryStoreSecureSessionToken(tokenKey, legacyToken))
                        {
                            PlayerPrefs.DeleteKey(tokenKey);
                            PlayerPrefs.Save();
                        }
                    }
                }
            }
            else if (!secureStoreAvailable && Application.platform == RuntimePlatform.IPhonePlayer)
            {
                // Do not let an unavailable native Keychain leave an old plaintext token
                // available for a later launch. The tombstone also clears any stale item
                // if the native store recovers.
                PlayerPrefs.DeleteKey(tokenKey);
                PlayerPrefs.SetInt(clearPendingKey, 1);
                PlayerPrefs.Save();
            }
            else if (!secureStoreAvailable)
            {
                storedToken = PlayerPrefs.GetString(tokenKey, string.Empty);
            }

            if (I != null)
                I.runtimeSessionToken = storedToken;
            return storedToken;
        }

        private static void StoreSessionToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return;

            if (I != null)
            {
                I.runtimeSessionToken = token;
                I.RequiresInteractiveLogin = false;
                I.sessionRecoveryBlockedUntilRealtime = 0f;
                I.lastSessionRecoverySucceeded = true;
                I.lastSessionRecoveryError = string.Empty;
                I.automaticSessionRecoveryDisabled = false;
                I.sessionRecoveryFailureCount = 0;
            }

            if (!ShouldRememberProfile())
                return;

            string tokenKey = ScopedKey(KeySessionToken);
            if (UsesSecureSessionStore())
            {
                string clearPendingKey = ScopedKey(KeySessionTokenClearPending);
                bool storedSecurely = TryStoreSecureSessionToken(tokenKey, token);
                PlayerPrefs.DeleteKey(tokenKey);
                if (storedSecurely)
                    PlayerPrefs.DeleteKey(clearPendingKey);
                else
                    PlayerPrefs.SetInt(clearPendingKey, 1);
                PlayerPrefs.Save();
                return;
            }

            PlayerPrefs.SetString(tokenKey, token);
            PlayerPrefs.Save();
        }

        private static void ClearSessionToken()
        {
            if (I != null)
            {
                I.runtimeSessionToken = string.Empty;
                I.lastSessionRecoverySucceeded = false;
                I.lastSessionRecoveryError = string.Empty;
                I.sessionRecoveryBlockedUntilRealtime = 0f;
            }

            string tokenKey = ScopedKey(KeySessionToken);
            string clearPendingKey = ScopedKey(KeySessionTokenClearPending);
            if (UsesSecureSessionStore())
                PlayerPrefs.SetInt(clearPendingKey, 1);
            PlayerPrefs.DeleteKey(tokenKey);
            PlayerPrefs.Save();

            if (TryClearSecureSessionToken(tokenKey))
            {
                PlayerPrefs.DeleteKey(clearPendingKey);
                PlayerPrefs.Save();
            }
        }

        private static bool TryLoadAndroidSecureSessionToken(string tokenKey, out string token)
        {
            token = string.Empty;
            if (Application.platform != RuntimePlatform.Android)
                return false;

            try
            {
                using AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using AndroidJavaClass secureStore = new AndroidJavaClass(AndroidSecureSessionStoreClass);
                token = secureStore.CallStatic<string>("load", activity, tokenKey) ?? string.Empty;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("[ProfileService] Android secure session load unavailable: " + error.GetType().Name);
                return false;
            }
        }

        private static bool TryStoreAndroidSecureSessionToken(string tokenKey, string token)
        {
            if (Application.platform != RuntimePlatform.Android || string.IsNullOrWhiteSpace(token))
                return false;

            try
            {
                using AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using AndroidJavaClass secureStore = new AndroidJavaClass(AndroidSecureSessionStoreClass);
                bool stored = secureStore.CallStatic<bool>("save", activity, tokenKey, token);
                if (!stored)
                    Debug.LogWarning("[ProfileService] Android secure session store rejected the token.");
                return stored;
            }
            catch (Exception error)
            {
                Debug.LogWarning("[ProfileService] Android secure session save unavailable: " + error.GetType().Name);
                return false;
            }
        }

        private static bool TryClearAndroidSecureSessionToken(string tokenKey)
        {
            if (Application.platform != RuntimePlatform.Android)
                return false;

            try
            {
                using AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using AndroidJavaClass secureStore = new AndroidJavaClass(AndroidSecureSessionStoreClass);
                return secureStore.CallStatic<bool>("clear", activity, tokenKey);
            }
            catch (Exception error)
            {
                Debug.LogWarning("[ProfileService] Android secure session clear unavailable: " + error.GetType().Name);
                return false;
            }
        }

        private static bool UsesSecureSessionStore()
        {
            return Application.platform == RuntimePlatform.Android ||
                   Application.platform == RuntimePlatform.IPhonePlayer;
        }

        private static bool TryLoadSecureSessionToken(string tokenKey, out string token)
        {
            if (Application.platform == RuntimePlatform.IPhonePlayer)
                return IosSecureSessionTokenStore.TryLoad(tokenKey, out token);
            return TryLoadAndroidSecureSessionToken(tokenKey, out token);
        }

        private static bool TryStoreSecureSessionToken(string tokenKey, string token)
        {
            if (Application.platform == RuntimePlatform.IPhonePlayer)
                return IosSecureSessionTokenStore.TryStore(tokenKey, token);
            return TryStoreAndroidSecureSessionToken(tokenKey, token);
        }

        private static bool TryClearSecureSessionToken(string tokenKey)
        {
            if (Application.platform == RuntimePlatform.IPhonePlayer)
                return IosSecureSessionTokenStore.TryClear(tokenKey);
            return TryClearAndroidSecureSessionToken(tokenKey);
        }

        private int BeginExplicitAuthentication(bool clearSessionToken = true)
        {
            CancelPendingAuthentication();
            if (clearSessionToken)
                ClearSessionToken();
            automaticSessionRecoveryDisabled = false;
            sessionRecoveryFailureCount = 0;
            explicitAuthenticationInProgress = true;
            return authenticationGeneration;
        }

        private void EndExplicitAuthentication(int completedGeneration)
        {
            if (authenticationGeneration == completedGeneration)
                explicitAuthenticationInProgress = false;
        }

        private void CancelPendingAuthentication()
        {
            authenticationGeneration++;
            sessionRecoveryInProgress = false;
            sessionRecoveryGeneration = -1;
            explicitAuthenticationInProgress = false;
            lastSessionRecoverySucceeded = false;
            lastSessionRecoveryError = string.Empty;
            sessionRecoveryBlockedUntilRealtime = 0f;
        }

        private static string ToServerLanguage(GameLanguage language)
        {
            return language switch
            {
                GameLanguage.Russian => "russian",
                GameLanguage.English => "english",
                GameLanguage.German => "german",
                _ => "turkish"
            };
        }

        private static string ToServerGender(PlayerGender gender)
        {
            return gender switch
            {
                PlayerGender.Male => "male",
                PlayerGender.Female => "female",
                PlayerGender.Other => "other",
                _ => "not_specified"
            };
        }

        private static PlayerGender FromServerGender(string value)
        {
            return value switch
            {
                "male" => PlayerGender.Male,
                "female" => PlayerGender.Female,
                "other" => PlayerGender.Other,
                _ => PlayerGender.NotSpecified
            };
        }

        private static string ExtractError(string responseText, string fallback)
        {
            try
            {
                ServerProfileResponse response = JsonUtility.FromJson<ServerProfileResponse>(responseText);
                if (response != null && !string.IsNullOrWhiteSpace(response.error))
                    return response.error;
            }
            catch
            {
            }

            return string.IsNullOrWhiteSpace(fallback) ? responseText : fallback;
        }

        [Serializable]
        private sealed class ServerBootstrapRequest
        {
            public string deviceId;
            public string language;
            public string token;
        }

        [Serializable]
        private sealed class ServerCompleteProfileRequest
        {
            public string deviceId;
            public string token;
            public string dynastyName;
            public int slotIndex;
            public bool autoAssignSlot;
            public string email;
            public string password;
            public string nickname;
            public int age;
            public string gender;
            public int avatarId;
            public bool isProfilePublic;
            public string language;
        }

        [Serializable]
        private sealed class ProfilePrivacyRequest
        {
            public string token;
            public bool isProfilePublic;
        }

        [Serializable]
        private sealed class ProfileRenameRequest
        {
            public string token;
            public string target;
            public string newName;
        }

        [Serializable]
        private sealed class ProfileTitleRequest
        {
            public string token;
            public string selectedProfileTitle;
        }

        [Serializable]
        private sealed class BattleRankRequest
        {
            public string token;
            public int rankPoints;
        }

        [Serializable]
        private sealed class ServerLoginRequest
        {
            public string deviceId;
            public string email;
            public string password;
            public int slotIndex;
        }

        [Serializable]
        private sealed class ServerGoogleChallengeRequest
        {
            public string deviceId;
        }

        [Serializable]
        private sealed class ServerGoogleExchangeRequest
        {
            public string deviceId;
            public string idToken;
            public string nonce;
        }

        [Serializable]
        private sealed class ServerGoogleSelectRequest
        {
            public string deviceId;
            public string authFlowToken;
            public int slotIndex;
        }

        [Serializable]
        private sealed class ServerGoogleCompleteProfileRequest
        {
            public string deviceId;
            public string authFlowToken;
            public string dynastyName;
            public string nickname;
            public int slotIndex;
            public int avatarId;
            public int age;
            public string gender;
            public string language;
            public bool isProfilePublic;
        }

        [Serializable]
        private sealed class ServerDeleteAccountRequest
        {
            public string token;
            public string password;
            public string confirmation;
        }

        [Serializable]
        private sealed class ServerPasswordRecoveryRequest
        {
            public string email;
            public string language;
        }

        [Serializable]
        private sealed class ServerProfileResponse
        {
            public bool success;
            public string error;
            public string token;
            public int spentAmethyst;
            public ServerUserDto user;
            public ServerAccountDto account;
            public ServerProfileSlotDto[] profiles;
            public string nonce;
            public bool needsProfileSelection;
            public bool needsRegistration;
            public string authFlowToken;
            public string googleEmail;
        }

        [Serializable]
        private sealed class ServerUserDto
        {
            public int id;
            public string email;
            public string nickname;
            public bool hasUsedFreeProfileRename;
            public string publicPlayerId;
            public string deviceId;
            public int accountId;
            public string dynastyName;
            public string dynastyId;
            public string allianceTag;
            public string allianceName;
            public int allianceLevel;
            public int goldBalance;
            public int amethystBalance;
            public string noAdsUntil;
            public int ozTileBalance;
            public bool isDeveloper;
            public bool hasInfiniteCurrency;
            public int slotIndex;
            public string language;
            public int age;
            public string gender;
            public int avatarId;
            public bool isProfilePublic = true;
            public bool profileCompleted;
            public bool isGuest;
            public bool hasBattleRank;
            public string battleRankTier;
            public int battleRankPoints;
            public string[] profileTitleIds;
            public string selectedProfileTitle;
            public string createdAt;
            public string updatedAt;
        }

        [Serializable]
        private sealed class ServerAccountDto
        {
            public bool isDeveloper;
            public int id;
            public string dynastyName;
            public string dynastyId;
            public string email;
        }

        [Serializable]
        private sealed class ServerProfileSlotDto
        {
            public int id;
            public int slotIndex;
            public string nickname;
            public string publicPlayerId;
            public int age;
            public string gender;
            public int avatarId;
            public bool profileCompleted;
            public bool occupied;
            public bool inUseByOtherDevice;
            public string lastActiveAt;
            public string createdAt;
        }

        public struct AccountSlotInfo
        {
            public int SlotIndex;
            public string Nickname;
            public string PublicPlayerId;
            public int Age;
            public PlayerGender Gender;
            public int AvatarId;
            public bool Occupied;
            public bool InUseByOtherDevice;
            public string LastActiveAt;
            public string CreatedAt;

            public static AccountSlotInfo Empty(int slotIndex)
            {
                return new AccountSlotInfo
                {
                    SlotIndex = Mathf.Clamp(slotIndex, 1, 3),
                    Nickname = string.Empty,
                    PublicPlayerId = string.Empty,
                    Age = 0,
                    Gender = PlayerGender.NotSpecified,
                    AvatarId = 0,
                    Occupied = false,
                    InUseByOtherDevice = false,
                    LastActiveAt = string.Empty,
                    CreatedAt = string.Empty
                };
            }
        }

        public struct GoogleProfileAuthResult
        {
            public bool Success;
            public bool NeedsRegistration;
            public bool NeedsProfileSelection;
            public string Error;
            public string AuthFlowToken;
            public string GoogleEmail;
            public string DynastyName;
            public AccountSlotInfo[] Slots;

            public static GoogleProfileAuthResult Failed(string error)
            {
                return new GoogleProfileAuthResult
                {
                    Success = false,
                    NeedsRegistration = false,
                    NeedsProfileSelection = false,
                    Error = error ?? string.Empty,
                    AuthFlowToken = string.Empty,
                    GoogleEmail = string.Empty,
                    DynastyName = string.Empty,
                    Slots = Array.Empty<AccountSlotInfo>()
                };
            }
        }
    }
}
