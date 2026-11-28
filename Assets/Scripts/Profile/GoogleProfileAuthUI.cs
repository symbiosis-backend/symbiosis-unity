using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame
{
    [DisallowMultipleComponent]
    public sealed class GoogleProfileAuthUI : MonoBehaviour
    {
        private const string RootName = "GoogleProfileAuthUI";

        private RectTransform uiRoot;
        private Button googleButton;
        private ProfileSetupUI profileSetup;
        private string nonce = string.Empty;
        private bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachToProfileSetup();
        }

        private static void OnSceneLoaded(Scene _, LoadSceneMode __)
        {
            AttachToProfileSetup();
        }

        private static void AttachToProfileSetup()
        {
            ProfileSetupUI setup = FindAnyObjectByType<ProfileSetupUI>(FindObjectsInactive.Include);
            if (setup != null && setup.GetComponent<GoogleProfileAuthUI>() == null)
                setup.gameObject.AddComponent<GoogleProfileAuthUI>();
        }

        private IEnumerator Start()
        {
            if (!GoogleIdentityService.IsPlatformSupported)
            {
                enabled = false;
                yield break;
            }

            profileSetup = GetComponent<ProfileSetupUI>();
            for (int i = 0; i < 30 && ResolveProfileRoot() == null; i++)
                yield return null;
            BuildUi();
        }

        private void OnDestroy()
        {
            if (uiRoot != null)
                Destroy(uiRoot.gameObject);
        }

        private void LateUpdate()
        {
            if (googleButton == null)
                return;
            profileSetup ??= GetComponent<ProfileSetupUI>();
            bool shouldShow = profileSetup != null && profileSetup.CanShowGoogleSignInButton;
            if (shouldShow && !busy) SetButtonLabel(googleButton, GoogleButtonText());
            if (googleButton.gameObject.activeSelf != shouldShow)
                googleButton.gameObject.SetActive(shouldShow);
        }

        private void BuildUi()
        {
            if (uiRoot != null)
                return;

            Transform profileRoot = ResolveProfileRoot();
            if (profileRoot == null)
            {
                Debug.LogError("[GoogleProfileAuthUI] ProfileSetupLandscapeRoot was not found.", this);
                return;
            }

            GameObject rootObject = new GameObject(RootName, typeof(RectTransform));
            rootObject.transform.SetParent(profileRoot, false);
            rootObject.transform.SetAsLastSibling();
            uiRoot = rootObject.GetComponent<RectTransform>();
            Stretch(uiRoot);

            googleButton = CreateButton(uiRoot, "GoogleSignInButton", GoogleButtonText());
            RectTransform buttonRect = googleButton.transform as RectTransform;
            buttonRect.anchorMin = new Vector2(.76f, .86f);
            buttonRect.anchorMax = new Vector2(.965f, .95f);
            buttonRect.offsetMin = buttonRect.offsetMax = Vector2.zero;
            googleButton.onClick.AddListener(OnGoogleClicked);
        }

        private Transform ResolveProfileRoot() => profileSetup != null ? profileSetup.GoogleSignInHost : null;

        private void OnGoogleClicked()
        {
            if (busy)
                return;

            profileSetup ??= GetComponent<ProfileSetupUI>();
            bool hasAcceptedTerms = profileSetup != null
                ? profileSetup.TryAcceptVisibleLegalConsent()
                : LegalConsent.HasAcceptedCurrentVersion;
            if (!hasAcceptedTerms)
            {
                ShowStatus(AcceptTermsText());
                return;
            }

            busy = true;
            SetButtonBusy(true);
            ShowStatus(ConnectingText());
            StartCoroutine(BeginGoogleFlow());
        }

        private IEnumerator BeginGoogleFlow()
        {
            if (ProfileService.I == null)
            {
                FinishWithError(ServiceMissingText());
                yield break;
            }

            bool challengeOk = false;
            string challengeError = string.Empty;
            yield return ProfileService.I.RequestGoogleAuthChallenge((ok, error, value) =>
            {
                challengeOk = ok;
                challengeError = error;
                nonce = value;
            });
            if (!challengeOk)
            {
                FinishWithError(challengeError);
                yield break;
            }

            bool platformFinished = false;
            bool platformOk = false;
            string idToken = string.Empty;
            string platformError = string.Empty;
            GoogleIdentityService.SignIn(nonce, (ok, token, error) =>
            {
                platformOk = ok;
                idToken = token;
                platformError = error;
                platformFinished = true;
            });

            float deadline = Time.realtimeSinceStartup + 90f;
            while (!platformFinished && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!platformFinished || !platformOk)
            {
                FinishWithError(platformFinished ? platformError : TimeoutText());
                yield break;
            }

            ProfileService.GoogleProfileAuthResult exchange = ProfileService.GoogleProfileAuthResult.Failed(string.Empty);
            yield return ProfileService.I.ExchangeGoogleIdToken(idToken, nonce, result => exchange = result);
            idToken = string.Empty;
            nonce = string.Empty;

            if (!exchange.Success || string.IsNullOrWhiteSpace(exchange.AuthFlowToken))
            {
                FinishWithError(exchange.Error);
                yield break;
            }

            profileSetup ??= GetComponent<ProfileSetupUI>();
            if (profileSetup == null)
            {
                FinishWithError(ServiceMissingText());
                yield break;
            }

            busy = false;
            SetButtonBusy(false);
            if (exchange.NeedsRegistration)
            {
                profileSetup.BeginGoogleRegistration(exchange.GoogleEmail, exchange.AuthFlowToken);
                yield break;
            }

            if (exchange.NeedsProfileSelection)
            {
                profileSetup.BeginGoogleSlotSelection(
                    exchange.GoogleEmail,
                    exchange.DynastyName,
                    exchange.AuthFlowToken,
                    exchange.Slots);
                yield break;
            }

            FinishWithError(exchange.Error);
        }

        private void FinishWithError(string error)
        {
            busy = false;
            SetButtonBusy(false);
            ShowStatus(LocalizeServerError(error));
        }

        private void ShowStatus(string status)
        {
            profileSetup ??= GetComponent<ProfileSetupUI>();
            profileSetup?.SetExternalStatus(status ?? string.Empty);
        }

        private void SetButtonBusy(bool value)
        {
            if (googleButton == null)
                return;
            googleButton.interactable = !value;
            SetButtonLabel(googleButton, value ? ConnectingShortText() : GoogleButtonText());
        }

        private static void SetButtonLabel(Button button, string value)
        {
            TextMeshProUGUI label = button != null ? button.GetComponentInChildren<TextMeshProUGUI>(true) : null;
            if (label != null)
                label.text = value;
        }

        private static Button CreateButton(Transform parent, string name, string label)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            Image image = buttonObject.GetComponent<Image>();
            image.color = Color.white;
            image.preserveAspect = true;
            image.type = Image.Type.Simple;
            Texture2D officialButtonTexture = global::DownloadedResources.Load<Texture2D>("Profile/GoogleSignInDarkPill");
            if (officialButtonTexture != null)
            {
                image.sprite = Sprite.Create(
                    officialButtonTexture,
                    new Rect(0f, 0f, officialButtonTexture.width, officialButtonTexture.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
            }
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static string Pick(string ru, string en, string tr, string de)
        {
            GameLanguage language = AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Turkish;
            return language switch
            {
                GameLanguage.Russian => ru,
                GameLanguage.English => en,
                GameLanguage.German => de,
                _ => tr
            };
        }

        private static string LocalizeServerError(string error)
        {
            if (!string.IsNullOrWhiteSpace(error) && error.IndexOf("No game account is registered", StringComparison.OrdinalIgnoreCase) >= 0)
                return Pick("Для этой Google-почты игровой аккаунт ещё не зарегистрирован.", "No game account is registered for this Google email.", "Bu Google e-postasi icin oyun hesabi kayitli degil.", "Fur diese Google-E-Mail ist kein Spielkonto registriert.");
            return string.IsNullOrWhiteSpace(error) ? GenericErrorText() : error;
        }

        private static string GoogleButtonText() => Pick("Войти через Google", "Sign in with Google", "Google ile giriş yap", "Mit Google anmelden");
        private static string ConnectingText() => Pick("Проверяем Google-почту…", "Verifying Google email…", "Google e-postasi dogrulaniyor…", "Google-E-Mail wird gepruft…");
        private static string ConnectingShortText() => Pick("Подключение…", "Connecting…", "Baglaniyor…", "Verbindung…");
        private static string AcceptTermsText() => Pick("Сначала примите условия и политику конфиденциальности.", "Accept the Terms and Privacy Policy first.", "Once Sartlari ve Gizlilik Politikasini kabul edin.", "Akzeptiere zuerst Bedingungen und Datenschutz.");
        private static string ServiceMissingText() => Pick("Сервис профиля недоступен.", "Profile service is unavailable.", "Profil servisi kullanilamiyor.", "Profildienst ist nicht verfugbar.");
        private static string TimeoutText() => Pick("Google не ответил. Попробуйте ещё раз.", "Google did not respond. Try again.", "Google yanit vermedi. Tekrar dene.", "Google hat nicht geantwortet. Versuche es erneut.");
        private static string GenericErrorText() => Pick("Не удалось войти через Google.", "Could not sign in with Google.", "Google ile giriş yapılamadı.", "Google-Anmeldung fehlgeschlagen.");
    }
}
