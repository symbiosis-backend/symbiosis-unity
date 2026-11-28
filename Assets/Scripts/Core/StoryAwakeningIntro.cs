using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame
{
    [DisallowMultipleComponent]
    public sealed class StoryAwakeningIntro : MonoBehaviour
    {
        public enum OpeningAnswer
        {
            None,
            WhatIsHappening,
            WhereAmI,
            WhoAmI,
            AmIInDanger
        }

        private const string SeenKey = "symbiosis_story_awakening_intro_v1_seen";
        private const string ArrivalArtworkResourcePath = "IntroStory/awakening_arrival_v1";
        private const string DetectedArtworkResourcePath = "IntroStory/awakening_detected_v1";
        private const string VitalsArtworkResourcePath = "IntroStory/awakening_vitals_v1";
        private const string UnknownIdentityArtworkResourcePath = "IntroStory/awakening_identity_unknown_v1";
        private const string AiLinkArtworkResourcePath = "IntroStory/awakening_ai_link_v1";
        private const string ProtocolArtworkResourcePath = "IntroStory/awakening_protocol_v2";
        private const string ExpansionArtworkResourcePath = "IntroStory/lore_expansion_v1";
        private const string CorrosionArtworkResourcePath = "IntroStory/lore_corrosion_v1";
        private const string FallExodusArtworkResourcePath = "IntroStory/lore_fall_exodus_v1";
        private const string EmpireFoundationArtworkResourcePath = "IntroStory/lore_empire_foundation_v1";
        private const string IgnoredWarningsArtworkResourcePath = "IntroStory/lore_ignored_warnings_v1";
        private const string PresentWarArtworkResourcePath = "IntroStory/lore_present_war_v1";
        private const string ExpansionPressureArtworkResourcePath = "IntroStory/lore_expansion_pressure_v1";
        private const string CorrosionRewriteArtworkResourcePath = "IntroStory/lore_corrosion_rewrite_v1";
        private const string IsolatedColoniesArtworkResourcePath = "IntroStory/lore_isolated_colonies_v1";
        private const string ExodusSurvivorsArtworkResourcePath = "IntroStory/lore_exodus_survivors_v1";
        private const string FirstRefugeArtworkResourcePath = "IntroStory/lore_first_refuge_v1";
        private const string NeutralCapsuleArtworkResourcePath = "IntroStory/lore_neutral_capsule_v1";
        private const string LumenContactArtworkResourcePath = "IntroStory/awakening_lumen_contact_v1";
        private const string ChannelRestoredArtworkResourcePath = "IntroStory/awakening_channel_restored_v1";
        private const string OuterContactArtworkResourcePath = "IntroStory/awakening_outer_contact_v1";
        private const string RegistryAbsentArtworkResourcePath = "IntroStory/awakening_registry_absent_v1";
        private const string QuarantineClassificationArtworkResourcePath = "IntroStory/awakening_quarantine_classification_v1";
        private const string ThreatUnknownArtworkResourcePath = "IntroStory/awakening_threat_unknown_v1";
        private const string QuarantineEscortAssignedArtworkResourcePath = "IntroStory/awakening_quarantine_escort_assigned_v1";
        private const string PatrolArrivalArtworkResourcePath = "IntroStory/awakening_patrol_arrival_v1";
        private const string TowLockArtworkResourcePath = "IntroStory/awakening_tow_lock_v1";
        private const string GateApproachArtworkResourcePath = "IntroStory/awakening_gate_approach_v1";
        private const string LumenReassuranceArtworkResourcePath = "IntroStory/awakening_lumen_reassurance_v1";
        private const string MemoryAlarmArtworkResourcePath = "IntroStory/awakening_memory_alarm_v1";
        private const string MemoryFragmentArtworkResourcePath = "IntroStory/awakening_memory_fragment_v1";
        private const string FutureIntentArtworkResourcePath = "IntroStory/awakening_future_intent_v1";
        private const string NeuralStabilizedArtworkResourcePath = "IntroStory/awakening_neural_stabilized_v1";
        private const string FragmentPreservedArtworkResourcePath = "IntroStory/awakening_fragment_preserved_v1";
        private const string BreathFocusArtworkResourcePath = "IntroStory/awakening_breath_focus_v1";
        private const string LifeSupportReadyArtworkResourcePath = "IntroStory/awakening_life_support_ready_v1";
        private const string BetweenPowersArtworkResourcePath = "IntroStory/awakening_unregistered_between_powers_v1";
        private const string BriefingCompleteArtworkResourcePath = "IntroStory/completion_briefing_v1";
        private const string IdentityVerifiedArtworkResourcePath = "IntroStory/completion_identity_verified_v1";
        private const string UnregisteredStatusArtworkResourcePath = "IntroStory/completion_unregistered_status_v1";
        private const string CapsuleOpenArtworkResourcePath = "IntroStory/completion_capsule_open_v1";

        [Header("Playback")]
        [SerializeField] private bool playOnceInBuild = true;
        [SerializeField] private bool replayInEditor = true;
        [SerializeField, Min(0.005f)] private float characterDelay = 0.032f;
        [SerializeField, Min(0f)] private float openingFadeDuration = 0.75f;
        [SerializeField, Min(0f)] private float closingFadeDuration = 0.45f;
        [SerializeField] private bool showSkipButton = true;

        private CanvasGroup rootGroup;
        private RectTransform safeRoot;
        private RawImage artwork;
        private Texture2D arrivalArtworkTexture;
        private readonly Texture2D[] awakeningArtworkTextures = new Texture2D[6];
        private readonly Texture2D[] loreArtworkTextures = new Texture2D[6];
        private readonly Texture2D[] loreDetailArtworkTextures = new Texture2D[6];
        private readonly Texture2D[] detectionArtworkTextures = new Texture2D[5];
        private readonly Texture2D[] escortSequenceArtworkTextures = new Texture2D[3];
        private readonly Texture2D[] diagnosticQuestionArtworkTextures = new Texture2D[3];
        private readonly Texture2D[] diagnosticResponseArtworkTextures = new Texture2D[3];
        private readonly Texture2D[] completionArtworkTextures = new Texture2D[4];
        private Texture2D lumenContactArtworkTexture;
        private Texture2D channelRestoredArtworkTexture;
        private Texture2D lumenReassuranceArtworkTexture;
        private Texture2D lifeSupportReadyArtworkTexture;
        private Texture2D betweenPowersArtworkTexture;
        private TextMeshProUGUI statusLabel;
        private TextMeshProUGUI promptLabel;
        private GameObject answersRoot;
        private readonly TextMeshProUGUI[] answerLabels = new TextMeshProUGUI[4];
        private Button nextButton;
        private Button skipButton;
        private TextMeshProUGUI nextButtonLabel;
        private TextMeshProUGUI skipButtonLabel;
        private SolidRuntimeGraphic russianLanguageGraphic;
        private SolidRuntimeGraphic turkishLanguageGraphic;
        private ImperialIdentityCreationPanel identityPanel;
        private Coroutine routine;
        private bool built;
        private bool finished;
        private bool answerChosen;
        private bool awaitingDiagnosticChoice;
        private bool diagnosticChoiceChosen;
        private int diagnosticChoiceIndex;
        private bool revealLineImmediately;
        private bool lineTyping;
        private bool advanceRequested;
        private bool previewPlayback;
        private bool useTurkish;
        private string pendingAdvanceRussian;
        private string pendingAdvanceTurkish;
        private Rect lastSafeArea = new Rect(-1f, -1f, -1f, -1f);
        private Vector2Int lastScreenSize = new Vector2Int(-1, -1);

        public bool IsFinished => finished;
        public OpeningAnswer SelectedAnswer { get; private set; }
        public int InquiryScore { get; private set; }
        public int SurvivalScore { get; private set; }
        public int EmpathyScore { get; private set; }
        public int ResolveScore { get; private set; }
        public ImperialGeneratedIdentity GeneratedIdentity => identityPanel != null ? identityPanel.Identity : null;

        private void Update()
        {
            if (built)
                ApplySafeArea();
        }

        private void OnDisable()
        {
            StopPlayback();
        }

        private void OnDestroy()
        {
            StopPlayback();
            DestroyRuntimeCanvas();
        }

        public bool ShouldPlay()
        {
#if UNITY_EDITOR
            if (replayInEditor)
                return true;
#endif
            return !playOnceInBuild || PlayerPrefs.GetInt(SeenKey, 0) == 0;
        }

        public IEnumerator Play()
        {
            yield return PlayInternal(false);
        }

        public IEnumerator PlayPreview()
        {
            yield return PlayInternal(true);
        }

        private IEnumerator PlayInternal(bool forceReplay)
        {
            if (!forceReplay && !ShouldPlay())
            {
                finished = true;
                yield break;
            }

            Build();
            if (!built || rootGroup == null)
            {
                finished = true;
                yield break;
            }

            finished = false;
            answerChosen = false;
            awaitingDiagnosticChoice = false;
            diagnosticChoiceChosen = false;
            diagnosticChoiceIndex = -1;
            revealLineImmediately = false;
            lineTyping = false;
            advanceRequested = false;
            previewPlayback = forceReplay;
            SelectedAnswer = OpeningAnswer.None;
            InquiryScore = 0;
            SurvivalScore = 0;
            EmpathyScore = 0;
            ResolveScore = 0;
            artwork.texture = arrivalArtworkTexture;
            artwork.color = Color.white;
            artwork.uvRect = new Rect(0f, 0f, 1f, 1f);
            ResetCaptionForProtocol();
            if (identityPanel != null)
                identityPanel.gameObject.SetActive(false);
            if (skipButton != null)
                skipButton.gameObject.SetActive(showSkipButton);
            rootGroup.alpha = 0f;
            rootGroup.gameObject.SetActive(true);
            rootGroup.blocksRaycasts = true;
            rootGroup.interactable = true;
            rootGroup.transform.SetAsLastSibling();

            if (routine != null)
                StopCoroutine(routine);

            routine = StartCoroutine(PlaybackRoutine());
            while (!finished)
                yield return null;
        }

        public void Skip()
        {
            if (finished)
                return;

            Complete();
        }

        public void AdvanceOrReveal()
        {
            if (lineTyping)
                revealLineImmediately = true;
            else
                advanceRequested = true;
        }

        private IEnumerator PlaybackRoutine()
        {
            yield return Fade(0f, 1f, openingFadeDuration);

            for (int i = 0; i < 6; i++)
            {
                yield return SwitchArtwork(awakeningArtworkTextures[i]);
                bool finalLine = i == 5;
                statusLabel.color = finalLine
                    ? new Color(0.2f, 0.9f, 1f, 1f)
                    : new Color(0.88f, 0.93f, 0.98f, 1f);
                yield return TypeLine(GetSystemLines()[i]);
                yield return WaitForAdvance();
            }

            yield return SwitchArtwork(lumenContactArtworkTexture);
            yield return ShowQuestion();
            while (!answerChosen && !finished)
                yield return null;

            if (!finished)
            {
                ApplyOpeningDisposition(SelectedAnswer);
                yield return SwitchArtwork(channelRestoredArtworkTexture);
                statusLabel.color = new Color(0.25f, 0.86f, 1f, 1f);
                promptLabel.text = string.Empty;
                answersRoot.SetActive(false);
                yield return TypeLine(GetResponse(SelectedAnswer));
                yield return WaitForAdvance();

                for (int i = 0; i < 5; i++)
                {
                    yield return SwitchArtwork(GetDetectionArtwork(i));
                    bool warningLine = i < 4;
                    statusLabel.color = warningLine
                        ? new Color(1f, 0.64f, 0.2f, 1f)
                        : new Color(1f, 0.3f, 0.22f, 1f);
                    yield return TypeLine(GetImperialDetectionLines()[i]);
                    yield return WaitForAdvance();
                }

                for (int i = 0; i < 3; i++)
                {
                    yield return SwitchArtwork(GetEscortArtwork(i));
                    statusLabel.color = new Color(0.38f, 0.82f, 1f, 1f);
                    yield return TypeLine(GetImperialEscortLines()[i]);
                    yield return WaitForAdvance();
                }

                yield return SwitchArtwork(lumenReassuranceArtworkTexture);
                statusLabel.color = new Color(0.25f, 0.86f, 1f, 1f);
                yield return TypeLine(GetLumenEscortLine());
                yield return WaitForAdvance();

                for (int i = 0; i < 3 && !finished; i++)
                {
                    yield return SwitchArtwork(GetDiagnosticArtwork(i, false));
                    yield return ShowDiagnosticQuestion(i, GetDiagnosticQuestions()[i], GetDiagnosticChoices()[i]);
                }

                if (!finished)
                {
                    yield return SwitchArtwork(lifeSupportReadyArtworkTexture);
                    statusLabel.color = new Color(0.25f, 0.86f, 1f, 1f);
                    yield return TypeLine(GetDiagnosticClosingLine());
                    yield return WaitForAdvance();
                }

                if (!finished && identityPanel != null)
                {
                    if (skipButton != null)
                        skipButton.gameObject.SetActive(false);

                    identityPanel.SetLanguage(useTurkish);
                    yield return identityPanel.Show(InquiryScore, SurvivalScore, EmpathyScore, ResolveScore);
                    if (identityPanel.Confirmed && !previewPlayback)
                        ApplyGeneratedIdentity(identityPanel.Identity);

                    if (identityPanel.Confirmed)
                    {
                        yield return identityPanel.Hide();
                        if (skipButton != null)
                        {
                            skipButton.gameObject.SetActive(showSkipButton);
                            skipButton.transform.SetAsLastSibling();
                        }
                    }
                }

                if (!finished)
                    yield return PlayImperialHistoryBriefing();

                Complete();
            }
        }

        private IEnumerator PlayImperialHistoryBriefing()
        {
            answersRoot.SetActive(false);
            nextButton.gameObject.SetActive(false);
            promptLabel.fontStyle = FontStyles.Bold;
            promptLabel.fontSize = 24f;
            promptLabel.alignment = TextAlignmentOptions.TopLeft;
            SetRect(promptLabel.rectTransform, new Vector2(0.03f, 0.61f), new Vector2(0.68f, 0.92f));
            statusLabel.fontSize = 25f;
            statusLabel.alignment = TextAlignmentOptions.TopLeft;
            statusLabel.characterSpacing = 0.6f;
            SetRect(statusLabel.rectTransform, new Vector2(0.03f, 0.08f), new Vector2(0.68f, 0.63f));

            for (int i = 0; i < loreArtworkTextures.Length && !finished; i++)
            {
                promptLabel.text = GetHistoryTitle(i);
                for (int beat = 0; beat < 2 && !finished; beat++)
                {
                    yield return SwitchArtwork(beat == 0 ? loreArtworkTextures[i] : loreDetailArtworkTextures[i]);
                    statusLabel.color = i == 1
                        ? new Color(1f, 0.56f, 0.25f, 1f)
                        : new Color(0.88f, 0.93f, 0.98f, 1f);
                    yield return TypeLine(GetHistoryNarrative(i, beat));
                    yield return WaitForAdvance(
                        GetHistoryQuestion(i, beat, false),
                        GetHistoryQuestion(i, beat, true));
                }
            }

            if (finished)
                yield break;

            yield return SwitchArtwork(betweenPowersArtworkTexture);
            promptLabel.text = T("ОТВЕТ ЛЮМЕН", "LUMEN'İN YANITI");
            statusLabel.color = new Color(0.25f, 0.86f, 1f, 1f);
            yield return TypeLine(T(
                "ЛЮМЕН: Пока — никем. Ваше происхождение неизвестно, а лояльность не подтверждена. Для Империи вы неучтённый объект. Тени ещё не знают о вашем пробуждении.",
                "LUMEN: Şimdilik hiç kimse olarak. Kökeniniz bilinmiyor, bağlılığınız doğrulanmadı. İmparatorluk için kayıtsız bir nesnesiniz. Gölgeler ise uyandığınızı henüz bilmiyor."));
            yield return WaitForAdvance("ПРОДОЛЖИТЬ ИДЕНТИФИКАЦИЮ", "KİMLİK DOĞRULAMAYA DEVAM ET");

            promptLabel.text = T("ТЕКУЩАЯ ЗАПИСЬ", "GÜNCEL KAYIT");
            for (int i = 0; i < 4 && !finished; i++)
            {
                yield return SwitchArtwork(GetCompletionArtwork(i));
                statusLabel.color = i == 3
                    ? new Color(0.25f, 0.95f, 0.68f, 1f)
                    : new Color(0.38f, 0.82f, 1f, 1f);
                yield return TypeLine(GetHistoryCompletionLines()[i]);
                yield return WaitForAdvance();
            }
        }

        private void ResetCaptionForProtocol()
        {
            if (answersRoot != null)
                answersRoot.SetActive(false);
            if (nextButton != null)
                nextButton.gameObject.SetActive(false);

            promptLabel.text = T("ПРОТОКОЛ ПРОБУЖДЕНИЯ", "UYANIŞ PROTOKOLÜ");
            promptLabel.fontStyle = FontStyles.Bold;
            promptLabel.fontSize = 25f;
            promptLabel.alignment = TextAlignmentOptions.TopLeft;
            SetRect(promptLabel.rectTransform, new Vector2(0.03f, 0.5f), new Vector2(0.68f, 0.92f));

            statusLabel.text = string.Empty;
            statusLabel.fontSize = 30f;
            statusLabel.alignment = TextAlignmentOptions.MidlineLeft;
            statusLabel.characterSpacing = 2.2f;
            SetRect(statusLabel.rectTransform, new Vector2(0.03f, 0.08f), new Vector2(0.68f, 0.52f));
        }

        private Texture2D GetDetectionArtwork(int line)
        {
            return detectionArtworkTextures[Mathf.Clamp(line, 0, detectionArtworkTextures.Length - 1)];
        }

        private Texture2D GetEscortArtwork(int line)
        {
            return escortSequenceArtworkTextures[Mathf.Clamp(line, 0, escortSequenceArtworkTextures.Length - 1)];
        }

        private Texture2D GetDiagnosticArtwork(int question, bool response)
        {
            Texture2D[] source = response ? diagnosticResponseArtworkTextures : diagnosticQuestionArtworkTextures;
            return source[Mathf.Clamp(question, 0, source.Length - 1)];
        }

        private Texture2D GetCompletionArtwork(int line)
        {
            return completionArtworkTextures[Mathf.Clamp(line, 0, completionArtworkTextures.Length - 1)];
        }

        private IEnumerator ShowQuestion()
        {
            statusLabel.color = new Color(0.75f, 0.84f, 0.93f, 1f);
            statusLabel.text = GetLumenLine();
            promptLabel.text = GetPrompt();
            SetAnswerLabels(GetAnswers());
            answersRoot.SetActive(true);
            yield return null;
        }

        private IEnumerator ShowDiagnosticQuestion(int questionIndex, string question, string[] choices)
        {
            awaitingDiagnosticChoice = true;
            diagnosticChoiceChosen = false;
            diagnosticChoiceIndex = -1;

            statusLabel.color = new Color(0.68f, 0.82f, 0.94f, 1f);
            statusLabel.text = GetDiagnosticLeadLine(questionIndex);
            promptLabel.text = question;
            SetAnswerLabels(choices);
            answersRoot.SetActive(true);

            while (!diagnosticChoiceChosen && !finished)
                yield return null;

            answersRoot.SetActive(false);
            promptLabel.text = string.Empty;
            awaitingDiagnosticChoice = false;

            if (finished)
                yield break;

            ApplyDiagnosticDisposition(diagnosticChoiceIndex);
            yield return SwitchArtwork(GetDiagnosticArtwork(questionIndex, true));
            statusLabel.color = new Color(0.25f, 0.86f, 1f, 1f);
            yield return TypeLine(GetDiagnosticResponse(questionIndex));
            yield return WaitForAdvance();
        }

        private IEnumerator TypeLine(string line)
        {
            revealLineImmediately = false;
            lineTyping = true;
            statusLabel.text = string.Empty;

            for (int i = 0; i < line.Length; i++)
            {
                if (revealLineImmediately)
                {
                    statusLabel.text = line;
                    lineTyping = false;
                    yield break;
                }

                statusLabel.text += line[i];
                yield return new WaitForSecondsRealtime(characterDelay);
            }

            lineTyping = false;
        }

        private IEnumerator WaitForAdvance(string russianButtonText = null, string turkishButtonText = null)
        {
            advanceRequested = false;
            pendingAdvanceRussian = string.IsNullOrWhiteSpace(russianButtonText) ? "ДАЛЕЕ" : russianButtonText;
            pendingAdvanceTurkish = string.IsNullOrWhiteSpace(turkishButtonText) ? "DEVAM" : turkishButtonText;
            if (nextButtonLabel != null)
                nextButtonLabel.text = T(pendingAdvanceRussian, pendingAdvanceTurkish);
            if (nextButton != null)
                nextButton.gameObject.SetActive(true);

            while (!advanceRequested && !finished)
                yield return null;

            if (nextButton != null)
                nextButton.gameObject.SetActive(false);
            pendingAdvanceRussian = null;
            pendingAdvanceTurkish = null;
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            if (rootGroup == null)
                yield break;

            if (duration <= 0f)
            {
                rootGroup.alpha = to;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration && rootGroup != null)
            {
                elapsed += Time.unscaledDeltaTime;
                rootGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            if (rootGroup != null)
                rootGroup.alpha = to;
        }

        private IEnumerator SwitchArtwork(Texture2D nextTexture)
        {
            if (artwork == null || nextTexture == null)
                yield break;

            const float halfDuration = 0.22f;
            float elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                artwork.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(elapsed / halfDuration));
                yield return null;
            }

            artwork.texture = nextTexture;
            AspectRatioFitter fitter = artwork.GetComponent<AspectRatioFitter>();
            if (fitter != null)
                fitter.aspectRatio = (float)nextTexture.width / nextTexture.height;

            elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                artwork.color = new Color(1f, 1f, 1f, Mathf.Clamp01(elapsed / halfDuration));
                yield return null;
            }

            artwork.color = Color.white;
        }

        private void ChooseAnswer(int answer)
        {
            if (finished)
                return;

            if (awaitingDiagnosticChoice)
            {
                if (diagnosticChoiceChosen)
                    return;

                diagnosticChoiceIndex = Mathf.Clamp(answer - 1, 0, 3);
                diagnosticChoiceChosen = true;
                return;
            }

            if (answerChosen)
                return;

            SelectedAnswer = (OpeningAnswer)answer;
            answerChosen = true;
        }

        private void SetAnswerLabels(string[] labels)
        {
            for (int i = 0; i < answerLabels.Length; i++)
            {
                if (answerLabels[i] != null)
                    answerLabels[i].text = labels != null && i < labels.Length ? labels[i] : string.Empty;
            }
        }

        private void ApplyOpeningDisposition(OpeningAnswer answer)
        {
            switch (answer)
            {
                case OpeningAnswer.WhatIsHappening:
                    InquiryScore++;
                    break;
                case OpeningAnswer.WhereAmI:
                    SurvivalScore++;
                    break;
                case OpeningAnswer.WhoAmI:
                    EmpathyScore++;
                    break;
                case OpeningAnswer.AmIInDanger:
                    ResolveScore++;
                    break;
            }
        }

        private void ApplyDiagnosticDisposition(int choiceIndex)
        {
            switch (choiceIndex)
            {
                case 0:
                    InquiryScore++;
                    break;
                case 1:
                    SurvivalScore++;
                    break;
                case 2:
                    EmpathyScore++;
                    break;
                case 3:
                    ResolveScore++;
                    break;
            }
        }

        private void Complete()
        {
            if (finished)
                return;

            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }

            StartCoroutine(CompleteRoutine());
        }

        private IEnumerator CompleteRoutine()
        {
            yield return Fade(rootGroup != null ? rootGroup.alpha : 0f, 0f, closingFadeDuration);
            if (!previewPlayback)
            {
                PlayerPrefs.SetInt(SeenKey, 1);
                PlayerPrefs.Save();
            }

            if (rootGroup != null)
            {
                rootGroup.blocksRaycasts = false;
                rootGroup.interactable = false;
                rootGroup.gameObject.SetActive(false);
            }

            finished = true;
        }

        private void Build()
        {
            if (built)
                return;

            EnsureEventSystem();

            GameObject canvasObject = new GameObject("StoryAwakeningIntroCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            canvasObject.hideFlags = HideFlags.DontSave;

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = short.MaxValue;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            rootGroup = canvasObject.GetComponent<CanvasGroup>();
            CreateSolid(canvasObject.transform, "Backdrop", Color.black, Vector2.zero, Vector2.one);

            safeRoot = CreateRect(canvasObject.transform, "LandscapeSafeRoot", Vector2.zero, Vector2.one);
            ApplySafeArea(true);

            GameObject artObject = new GameObject("ComicArtwork", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(AspectRatioFitter), typeof(Button));
            artObject.transform.SetParent(safeRoot, false);
            RectTransform artRect = artObject.GetComponent<RectTransform>();
            artRect.anchorMin = Vector2.zero;
            artRect.anchorMax = Vector2.one;
            artRect.offsetMin = Vector2.zero;
            artRect.offsetMax = Vector2.zero;

            artwork = artObject.GetComponent<RawImage>();
            arrivalArtworkTexture = LoadArtworkTexture(ArrivalArtworkResourcePath);
            awakeningArtworkTextures[0] = arrivalArtworkTexture;
            awakeningArtworkTextures[1] = LoadArtworkTexture(DetectedArtworkResourcePath);
            awakeningArtworkTextures[2] = LoadArtworkTexture(VitalsArtworkResourcePath);
            awakeningArtworkTextures[3] = LoadArtworkTexture(UnknownIdentityArtworkResourcePath);
            awakeningArtworkTextures[4] = LoadArtworkTexture(AiLinkArtworkResourcePath);
            awakeningArtworkTextures[5] = LoadArtworkTexture(ProtocolArtworkResourcePath);
            loreArtworkTextures[0] = LoadArtworkTexture(ExpansionArtworkResourcePath);
            loreArtworkTextures[1] = LoadArtworkTexture(CorrosionArtworkResourcePath);
            loreArtworkTextures[2] = LoadArtworkTexture(IgnoredWarningsArtworkResourcePath);
            loreArtworkTextures[3] = LoadArtworkTexture(FallExodusArtworkResourcePath);
            loreArtworkTextures[4] = LoadArtworkTexture(EmpireFoundationArtworkResourcePath);
            loreArtworkTextures[5] = LoadArtworkTexture(PresentWarArtworkResourcePath);
            loreDetailArtworkTextures[0] = LoadArtworkTexture(ExpansionPressureArtworkResourcePath);
            loreDetailArtworkTextures[1] = LoadArtworkTexture(CorrosionRewriteArtworkResourcePath);
            loreDetailArtworkTextures[2] = LoadArtworkTexture(IsolatedColoniesArtworkResourcePath);
            loreDetailArtworkTextures[3] = LoadArtworkTexture(ExodusSurvivorsArtworkResourcePath);
            loreDetailArtworkTextures[4] = LoadArtworkTexture(FirstRefugeArtworkResourcePath);
            loreDetailArtworkTextures[5] = LoadArtworkTexture(NeutralCapsuleArtworkResourcePath);
            lumenContactArtworkTexture = LoadArtworkTexture(LumenContactArtworkResourcePath);
            channelRestoredArtworkTexture = LoadArtworkTexture(ChannelRestoredArtworkResourcePath);
            lumenReassuranceArtworkTexture = LoadArtworkTexture(LumenReassuranceArtworkResourcePath);
            lifeSupportReadyArtworkTexture = LoadArtworkTexture(LifeSupportReadyArtworkResourcePath);
            betweenPowersArtworkTexture = LoadArtworkTexture(BetweenPowersArtworkResourcePath);
            detectionArtworkTextures[0] = LoadArtworkTexture(OuterContactArtworkResourcePath);
            detectionArtworkTextures[1] = LoadArtworkTexture(RegistryAbsentArtworkResourcePath);
            detectionArtworkTextures[2] = LoadArtworkTexture(QuarantineClassificationArtworkResourcePath);
            detectionArtworkTextures[3] = LoadArtworkTexture(ThreatUnknownArtworkResourcePath);
            detectionArtworkTextures[4] = LoadArtworkTexture(QuarantineEscortAssignedArtworkResourcePath);
            escortSequenceArtworkTextures[0] = LoadArtworkTexture(PatrolArrivalArtworkResourcePath);
            escortSequenceArtworkTextures[1] = LoadArtworkTexture(TowLockArtworkResourcePath);
            escortSequenceArtworkTextures[2] = LoadArtworkTexture(GateApproachArtworkResourcePath);
            diagnosticQuestionArtworkTextures[0] = LoadArtworkTexture(MemoryAlarmArtworkResourcePath);
            diagnosticQuestionArtworkTextures[1] = LoadArtworkTexture(MemoryFragmentArtworkResourcePath);
            diagnosticQuestionArtworkTextures[2] = LoadArtworkTexture(FutureIntentArtworkResourcePath);
            diagnosticResponseArtworkTextures[0] = LoadArtworkTexture(NeuralStabilizedArtworkResourcePath);
            diagnosticResponseArtworkTextures[1] = LoadArtworkTexture(FragmentPreservedArtworkResourcePath);
            diagnosticResponseArtworkTextures[2] = LoadArtworkTexture(BreathFocusArtworkResourcePath);
            completionArtworkTextures[0] = LoadArtworkTexture(BriefingCompleteArtworkResourcePath);
            completionArtworkTextures[1] = LoadArtworkTexture(IdentityVerifiedArtworkResourcePath);
            completionArtworkTextures[2] = LoadArtworkTexture(UnregisteredStatusArtworkResourcePath);
            completionArtworkTextures[3] = LoadArtworkTexture(CapsuleOpenArtworkResourcePath);
            artwork.texture = arrivalArtworkTexture;
            artwork.color = Color.white;
            artwork.raycastTarget = true;
            AspectRatioFitter artworkFitter = artObject.GetComponent<AspectRatioFitter>();
            artworkFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            artworkFitter.aspectRatio = artwork.texture != null
                ? (float)artwork.texture.width / artwork.texture.height
                : 16f / 9f;
            artObject.GetComponent<Button>().onClick.AddListener(AdvanceOrReveal);

            SolidRuntimeGraphic captionBackground = CreateSolid(safeRoot, "CaptionBackground", new Color(0.018f, 0.035f, 0.055f, 0.94f), new Vector2(0.025f, 0.025f), new Vector2(0.975f, 0.205f));
            captionBackground.raycastTarget = true;
            Button captionButton = captionBackground.gameObject.AddComponent<Button>();
            captionButton.targetGraphic = captionBackground;
            captionButton.onClick.AddListener(AdvanceOrReveal);

            statusLabel = CreateText(captionBackground.transform, "SystemText", 30f, TextAlignmentOptions.MidlineLeft, new Color(0.88f, 0.93f, 0.98f, 1f));
            SetRect(statusLabel.rectTransform, new Vector2(0.03f, 0.08f), new Vector2(0.68f, 0.92f));
            statusLabel.fontStyle = FontStyles.Bold;
            statusLabel.characterSpacing = 2.2f;

            promptLabel = CreateText(captionBackground.transform, "LumenPrompt", 25f, TextAlignmentOptions.TopLeft, new Color(1f, 0.72f, 0.26f, 1f));
            SetRect(promptLabel.rectTransform, new Vector2(0.03f, 0.5f), new Vector2(0.68f, 0.92f));

            answersRoot = new GameObject("OpeningAnswers", typeof(RectTransform), typeof(GridLayoutGroup));
            answersRoot.transform.SetParent(captionBackground.transform, false);
            RectTransform answersRect = answersRoot.GetComponent<RectTransform>();
            SetRect(answersRect, new Vector2(0.7f, 0.08f), new Vector2(0.98f, 0.92f));
            GridLayoutGroup grid = answersRoot.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(250f, 61f);
            grid.spacing = new Vector2(12f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.MiddleCenter;

            string[] answers = GetAnswers();
            for (int i = 0; i < answers.Length; i++)
            {
                Button answerButton = CreateAnswerButton(answersRoot.transform, answers[i], i + 1);
                answerLabels[i] = answerButton.GetComponentInChildren<TextMeshProUGUI>();
            }
            answersRoot.SetActive(false);

            nextButton = CreateNextButton(captionBackground.transform);
            nextButton.gameObject.SetActive(false);

            if (showSkipButton)
                skipButton = CreateSkipButton(safeRoot);

            identityPanel = ImperialIdentityCreationPanel.Create(safeRoot);
            CreateLanguageButton(safeRoot, "RU", new Vector2(28f, -28f), false);
            CreateLanguageButton(safeRoot, "TR", new Vector2(110f, -28f), true);
            SetLanguage(false);

            built = arrivalArtworkTexture != null
                && awakeningArtworkTextures[1] != null
                && awakeningArtworkTextures[2] != null
                && awakeningArtworkTextures[3] != null
                && awakeningArtworkTextures[4] != null
                && awakeningArtworkTextures[5] != null
                && loreArtworkTextures[0] != null
                && loreArtworkTextures[1] != null
                && loreArtworkTextures[2] != null
                && loreArtworkTextures[3] != null
                && loreArtworkTextures[4] != null
                && loreArtworkTextures[5] != null
                && loreDetailArtworkTextures[0] != null
                && loreDetailArtworkTextures[1] != null
                && loreDetailArtworkTextures[2] != null
                && loreDetailArtworkTextures[3] != null
                && loreDetailArtworkTextures[4] != null
                && loreDetailArtworkTextures[5] != null
                && lumenContactArtworkTexture != null
                && channelRestoredArtworkTexture != null
                && lumenReassuranceArtworkTexture != null
                && lifeSupportReadyArtworkTexture != null
                && betweenPowersArtworkTexture != null
                && AllLoaded(detectionArtworkTextures)
                && AllLoaded(escortSequenceArtworkTextures)
                && AllLoaded(diagnosticQuestionArtworkTextures)
                && AllLoaded(diagnosticResponseArtworkTextures)
                && AllLoaded(completionArtworkTextures);
            if (!built)
            {
                Debug.LogError("[StoryAwakeningIntro] One or more intro comic Resources are missing.");
                rootGroup.blocksRaycasts = false;
                rootGroup.interactable = false;
                rootGroup.gameObject.SetActive(false);
            }
            else
            {
                Debug.Log("[StoryAwakeningIntro] Preview canvas is ready. Artwork=" + artwork.texture.name);
            }
        }

        private static Texture2D LoadArtworkTexture(string resourcePath)
        {
            Texture2D texture = global::DownloadedResources.Load<Texture2D>(resourcePath);
            if (texture != null)
                return texture;

            Sprite[] sprites = global::DownloadedResources.LoadAll<Sprite>(resourcePath);
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] != null && sprites[i].texture != null)
                    return sprites[i].texture;
            }

            return null;
        }

        private static bool AllLoaded(Texture2D[] textures)
        {
            if (textures == null || textures.Length == 0)
                return false;

            for (int i = 0; i < textures.Length; i++)
            {
                if (textures[i] == null)
                    return false;
            }

            return true;
        }

        private void ApplySafeArea(bool force = false)
        {
            if (safeRoot == null || Screen.width <= 0 || Screen.height <= 0)
                return;

            Rect safeArea = Screen.safeArea;
            Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
            if (!force && safeArea == lastSafeArea && screenSize == lastScreenSize)
                return;

            lastSafeArea = safeArea;
            lastScreenSize = screenSize;
            LandscapeUiFrame.Apply(safeRoot, safeArea);
        }

        private Button CreateAnswerButton(Transform parent, string label, int answer)
        {
            GameObject buttonObject = new GameObject("Answer" + answer, typeof(RectTransform), typeof(CanvasRenderer), typeof(SolidRuntimeGraphic), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            SolidRuntimeGraphic graphic = buttonObject.GetComponent<SolidRuntimeGraphic>();
            graphic.color = new Color(0.035f, 0.16f, 0.2f, 1f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = graphic;
            button.onClick.AddListener(() => ChooseAnswer(answer));
            TextMeshProUGUI text = CreateText(buttonObject.transform, "Label", 20f, TextAlignmentOptions.Center, Color.white);
            SetRect(text.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));
            text.text = label;
            text.fontStyle = FontStyles.Bold;
            return button;
        }

        private Button CreateSkipButton(Transform parent)
        {
            GameObject buttonObject = new GameObject("SkipStoryIntro", typeof(RectTransform), typeof(CanvasRenderer), typeof(SolidRuntimeGraphic), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-38f, -28f);
            rect.sizeDelta = new Vector2(180f, 52f);
            SolidRuntimeGraphic graphic = buttonObject.GetComponent<SolidRuntimeGraphic>();
            graphic.color = new Color(0f, 0f, 0f, 0.58f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = graphic;
            button.onClick.AddListener(Skip);
            TextMeshProUGUI label = CreateText(buttonObject.transform, "Label", 20f, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.78f));
            SetRect(label.rectTransform, Vector2.zero, Vector2.one);
            label.text = GetSkipText();
            skipButtonLabel = label;
            return button;
        }

        private Button CreateNextButton(Transform parent)
        {
            GameObject buttonObject = new GameObject("NextLineButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(SolidRuntimeGraphic), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-34f, 0f);
            rect.sizeDelta = new Vector2(470f, 78f);
            SolidRuntimeGraphic graphic = buttonObject.GetComponent<SolidRuntimeGraphic>();
            graphic.color = new Color(0.04f, 0.35f, 0.43f, 0.98f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = graphic;
            button.onClick.AddListener(AdvanceOrReveal);
            TextMeshProUGUI label = CreateText(buttonObject.transform, "Label", 24f, TextAlignmentOptions.Center, Color.white);
            SetRect(label.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));
            label.text = T("ДАЛЕЕ", "DEVAM");
            label.fontStyle = FontStyles.Bold;
            nextButtonLabel = label;
            return button;
        }

        private Button CreateLanguageButton(Transform parent, string labelText, Vector2 position, bool turkish)
        {
            GameObject buttonObject = new GameObject("Language" + labelText, typeof(RectTransform), typeof(CanvasRenderer), typeof(SolidRuntimeGraphic), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(72f, 46f);

            SolidRuntimeGraphic graphic = buttonObject.GetComponent<SolidRuntimeGraphic>();
            graphic.color = new Color(0.02f, 0.16f, 0.21f, 0.94f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = graphic;
            button.onClick.AddListener(() => SetLanguage(turkish));

            TextMeshProUGUI label = CreateText(buttonObject.transform, "Label", 19f, TextAlignmentOptions.Center, Color.white);
            SetRect(label.rectTransform, Vector2.zero, Vector2.one);
            label.text = labelText;
            label.fontStyle = FontStyles.Bold;

            if (turkish)
                turkishLanguageGraphic = graphic;
            else
                russianLanguageGraphic = graphic;
            return button;
        }

        private void SetLanguage(bool turkish)
        {
            useTurkish = turkish;
            Color selected = new Color(0.05f, 0.48f, 0.4f, 0.98f);
            Color normal = new Color(0.02f, 0.16f, 0.21f, 0.94f);
            if (russianLanguageGraphic != null)
                russianLanguageGraphic.color = turkish ? normal : selected;
            if (turkishLanguageGraphic != null)
                turkishLanguageGraphic.color = turkish ? selected : normal;
            if (skipButtonLabel != null)
                skipButtonLabel.text = GetSkipText();
            if (nextButtonLabel != null && nextButton != null && nextButton.gameObject.activeSelf)
                nextButtonLabel.text = T(
                    string.IsNullOrWhiteSpace(pendingAdvanceRussian) ? "ДАЛЕЕ" : pendingAdvanceRussian,
                    string.IsNullOrWhiteSpace(pendingAdvanceTurkish) ? "DEVAM" : pendingAdvanceTurkish);
            if (identityPanel != null)
                identityPanel.SetLanguage(turkish);
        }

        private string T(string russian, string turkish)
        {
            return useTurkish ? turkish : russian;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            SetRect(rect, anchorMin, anchorMax);
            return rect;
        }

        private static SolidRuntimeGraphic CreateSolid(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(SolidRuntimeGraphic));
            go.transform.SetParent(parent, false);
            SolidRuntimeGraphic graphic = go.GetComponent<SolidRuntimeGraphic>();
            graphic.color = color;
            SetRect(graphic.rectTransform, anchorMin, anchorMax);
            return graphic;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, float size, TextAlignmentOptions alignment, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            text.text = string.Empty;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = 14f;
            text.fontSizeMax = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
                return;

            GameObject eventSystem = new GameObject("StoryIntroEventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            eventSystem.AddComponent<StandaloneInputModule>();
#endif
        }

        private void StopPlayback()
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }
        }

        private void DestroyRuntimeCanvas()
        {
            if (rootGroup == null)
                return;

            Destroy(rootGroup.gameObject);
            rootGroup = null;
            built = false;
        }

        private string[] GetSystemLines()
        {
            return useTurkish
                ? new[]
                {
                    "NESNE İMPARATORLUĞUN DIŞ KUŞAĞINI GEÇTİ",
                    "KRIYOJENİK KAPSÜL TESPİT EDİLDİ",
                    "YAŞAMSAL DEĞERLER: KRİTİK DERECEDE DÜŞÜK",
                    "KİMLİK: BELİRLENEMEDİ",
                    "YERLEŞİK YAPAY ZEKÂYA BAĞLANILIYOR…",
                    "UYANIŞ PROTOKOLÜ BAŞLATILDI"
                }
                : new[]
                {
                    "ОБЪЕКТ ПЕРЕСЁК ВНЕШНИЙ ПОЯС ИМПЕРИИ СОЛАРИС",
                    "ОБНАРУЖЕНА КРИОГЕННАЯ КАПСУЛА",
                    "ЖИЗНЕННЫЕ ПОКАЗАТЕЛИ: КРИТИЧЕСКИ НИЗКИЕ",
                    "ЛИЧНОСТЬ: НЕ УСТАНОВЛЕНА",
                    "ПОДКЛЮЧЕНИЕ БОРТОВОГО ИНТЕЛЛЕКТА…",
                    "ПРОТОКОЛ ПРОБУЖДЕНИЯ ЗАПУЩЕН"
                };
        }

        private string GetLumenLine()
        {
            return T("ЛЮМЕН: Сознание нестабильно. Устанавливаю первичный контакт.", "LUMEN: Bilinciniz kararsız. İlk teması kuruyorum.");
        }

        private string GetPrompt()
        {
            return T("Какую мысль вы пытаетесь удержать первой?", "İlk olarak hangi düşünceye tutunmaya çalışıyorsunuz?");
        }

        private string[] GetAnswers()
        {
            return useTurkish
                ? new[] { "Neler oluyor?", "Neredeyim?", "Ben kimim?", "Tehlikede miyim?" }
                : new[] { "Что происходит?", "Где я?", "Кто я?", "Мне угрожает опасность?" };
        }

        private string GetResponse(OpeningAnswer answer)
        {
            return T("ЛЮМЕН: Я слышу вас. Сохраняйте спокойствие. Восстанавливаю канал связи.", "LUMEN: Sizi duyuyorum. Sakin kalın. İletişim kanalını yeniden kuruyorum.");
        }

        private string[] GetImperialDetectionLines()
        {
            return useTurkish
                ? new[]
                {
                    "İMPARATORLUK DIŞ AĞI TEMAS KURDU",
                    "KAYIT İMZASI: YOK",
                    "SINIFLANDIRMA: KAYITSIZ KRIYO KAPSÜLÜ",
                    "TEHDİT SEVİYESİ: BELİRLENEMEDİ",
                    "KARANTİNA EŞLİĞİ ATANDI"
                }
                : new[]
                {
                    "ВНЕШНИЙ КОНТУР ИМПЕРИИ СОЛАРИС УСТАНОВИЛ КОНТАКТ",
                    "РЕЕСТРОВАЯ СИГНАТУРА: ОТСУТСТВУЕТ",
                    "КЛАССИФИКАЦИЯ: НЕУЧТЁННАЯ КРИОКАПСУЛА",
                    "УРОВЕНЬ УГРОЗЫ: НЕ ОПРЕДЕЛЁН",
                    "НАЗНАЧЕНО КАРАНТИННОЕ СОПРОВОЖДЕНИЕ"
                };
        }

        private string GetLumenEscortLine()
        {
            return T("ЛЮМЕН: Не сопротивляйтесь. Имперская система уже ведёт капсулу к приёмному шлюзу.", "LUMEN: Direnmeyin. İmparatorluk sistemi kapsülü kabul geçidine yönlendiriyor.");
        }

        private string[] GetDiagnosticQuestions()
        {
            return useTurkish
                ? new[]
                {
                    "Belleğinizde bir alarm parlıyor. İlk dürtünüz ne?",
                    "Karanlıktan geçmişe ait tek bir parça dönüyor. Neye tutunuyorsunuz?",
                    "Kapsül geçide yaklaşıyor. Uyandıktan sonra ne yapacaksınız?"
                }
                : new[]
                {
                    "В памяти вспыхивает сигнал тревоги. Каков ваш первый импульс?",
                    "Из темноты возвращается один обрывок прошлого. За что вы цепляетесь?",
                    "Капсула приближается к шлюзу. Что вы намерены сделать после пробуждения?"
                };
        }

        private string[][] GetDiagnosticChoices()
        {
            return useTurkish
                ? new[]
                {
                    new[] { "Sinyalin kaynağını bul", "Kaçış yolunu kontrol et", "Birine seslen", "Savunmaya hazırlan" },
                    new[] { "Kaybolmuş bilgi", "Eve benzeyen bir yer", "Yakın birinin yüzü", "Yerine getirilmesi gereken emir" },
                    new[] { "Yanıtları bul", "Güvenliği sağla", "Müttefikler bul", "Gücünü geri kazan" }
                }
                : new[]
                {
                    new[] { "Найти источник сигнала", "Проверить путь отхода", "Позвать кого-нибудь", "Приготовиться защищаться" },
                    new[] { "Утраченное знание", "Место, похожее на дом", "Лицо близкого человека", "Приказ, который нужно исполнить" },
                    new[] { "Найти ответы", "Обеспечить безопасность", "Найти союзников", "Вернуть себе силу" }
                };
        }

        private string GetDiagnosticLeadLine(int questionIndex)
        {
            return questionIndex == 0
                ? T("ЛЮМЕН: Нейронные контуры возвращаются неравномерно. Не пытайтесь вспоминать намеренно.", "LUMEN: Sinir ağlarınız düzensiz biçimde geri dönüyor. Hatırlamak için kendinizi zorlamayın.")
                : T("ЛЮМЕН: Зафиксирован устойчивый фрагмент сознания.", "LUMEN: Kararlı bir bilinç parçası kaydedildi.");
        }

        private string GetDiagnosticResponse(int questionIndex)
        {
            switch (questionIndex)
            {
                case 0:
                    return T("ЛЮМЕН: Реакция принята. Продолжаю мягкую синхронизацию.", "LUMEN: Tepki kaydedildi. Yumuşak eşzamanlamaya devam ediyorum.");
                case 1:
                    return T("ЛЮМЕН: Фрагмент сохранён. Его происхождение пока установить невозможно.", "LUMEN: Parça korundu. Kaynağını henüz belirleyemiyorum.");
                default:
                    return T("ЛЮМЕН: Шлюз близко. Сосредоточьтесь на дыхании.", "LUMEN: Geçit yakın. Nefesinize odaklanın.");
            }
        }

        private string GetDiagnosticClosingLine()
        {
            return T("ЛЮМЕН: Сознание стабилизировано. Подготавливаю систему жизнеобеспечения к открытию капсулы.", "LUMEN: Bilinciniz dengelendi. Yaşam destek sistemini kapsülün açılmasına hazırlıyorum.");
        }

        private string[] GetImperialEscortLines()
        {
            return useTurkish
                ? new[]
                {
                    "İMPARATORLUK DEVRİYESİ EŞLİK BÖLGESİNE GİRDİ",
                    "ÇEKİCİ ALANI KİLİDİ DOĞRULANDI",
                    "ROTA: KARANTİNA KABUL GEÇİDİ"
                }
                : new[]
                {
                    "ИМПЕРСКИЙ ПАТРУЛЬ ВОШЁЛ В ЗОНУ СОПРОВОЖДЕНИЯ",
                    "ЗАХВАТ БУКСИРОВОЧНЫМ ПОЛЕМ ПОДТВЕРЖДЁН",
                    "КУРС: КАРАНТИННЫЙ ПРИЁМНЫЙ ШЛЮЗ"
                };
        }

        private string GetHistoryTitle(int index)
        {
            string[] russian =
            {
                "ИМПЕРСКИЙ АРХИВ • ЭПОХА ЭКСПАНСИИ",
                "ИМПЕРСКИЙ АРХИВ • ПЕРВЫЕ СЛЕДЫ КОРРОЗИИ",
                "ИМПЕРСКИЙ АРХИВ • УТРАЧЕННОЕ ВРЕМЯ",
                "ИМПЕРСКИЙ АРХИВ • ВЕЛИКИЙ ИСХОД",
                "ИМПЕРСКИЙ АРХИВ • ОСНОВАНИЕ ИМПЕРИИ СОЛАРИС",
                "ИМПЕРСКИЙ АРХИВ • НАСТОЯЩЕЕ"
            };
            string[] turkish =
            {
                "İMPARATORLUK ARŞİVİ • YAYILMA ÇAĞI",
                "İMPARATORLUK ARŞİVİ • KOROZYONUN İLK İZLERİ",
                "İMPARATORLUK ARŞİVİ • KAYBEDİLEN ZAMAN",
                "İMPARATORLUK ARŞİVİ • BÜYÜK GÖÇ",
                "İMPARATORLUK ARŞİVİ • SOLARİS İMPARATORLUĞUNUN KURULUŞU",
                "İMPARATORLUK ARŞİVİ • BUGÜN"
            };
            return (useTurkish ? turkish : russian)[Mathf.Clamp(index, 0, russian.Length - 1)];
        }

        private string GetHistoryNarrative(int index, int beat)
        {
            string[,] russian =
            {
                { "3724 ГОД СТАРОЙ ЭРЫ. Человечество заселило десятки миров и возвело города в орбитах чужих солнц.", "Старые планеты задыхались от перенаселения. Ресурсы стали причиной войн, а новые колонии — одновременно домами, крепостями и оружейными заводами." },
                { "3741 ГОД СТАРОЙ ЭРЫ. На закрытом объекте обнаружили неизвестную структуру. Она одинаково легко проникала в живую ткань, металл и машинные сети.", "Структура не уничтожала материю — она переписывала её. Так появилось название «Коррозия». Запись о её первичном источнике из Имперского архива исчезла." },
                { "Учёные потребовали общего карантина. Государства скрыли образцы, корпорации начали спорить о правах, а военные продолжили борьбу за врата.", "Вместо данных и лекарств системы отправляли друг другу обвинения. Когда опасность признали, создать единую линию обороны уже было невозможно." },
                { "3763 ГОД СТАРОЙ ЭРЫ. Коррозия поглотила транспортные сети, орбитальные города и целые биосферы. Миры начали гаснуть.", "Начался Великий исход. Миллионы кораблей ушли в неизвестность, но до дальних рубежей добралась лишь малая часть. Остальные исчезли вместе со своими именами." },
                { "3812 ГОД СТАРОЙ ЭРЫ. Среди уцелевших появился Беркин. Он не обещал вернуть погибшие миры — только пережить следующий день вместе.", "Разрозненные группы приняли единый знак и соединили свои ресурсы. Убежище стало колонией, колония — системой секторов, а затем возникла Империя Соларис." },
                { "Сегодня Империя Соларис удерживает безопасные сектора, врата и остатки человеческих архивов. Для миллионов людей её порядок означает жизнь.", "Тени действуют из Муравейника и скрытых маршрутов. Империя зовёт их диверсантами; они называют Империю клеткой. Их война продолжается, а Коррозия ждёт за внешним поясом." }
            };
            string[,] turkish =
            {
                { "ESKİ ÇAĞ 3724. İnsanlık onlarca dünyaya yerleşmiş, yabancı güneşlerin yörüngelerine kentler kurmuştu.", "Eski gezegenler aşırı nüfus altında boğuluyordu. Kaynaklar savaş nedeni oldu; yeni koloniler aynı anda eve, kaleye ve silah fabrikasına dönüştü." },
                { "ESKİ ÇAĞ 3741. Gizli bir tesiste bilinmeyen bir yapı bulundu. Canlı dokuya, metale ve makine ağlarına aynı kolaylıkla sızabiliyordu.", "Bu yapı maddeyi yok etmiyor, yeniden yazıyordu. Ona Korozyon adı verildi. İlk kaynağına ilişkin kayıt İmparatorluk Arşivi'nden kayboldu." },
                { "Bilim insanları ortak karantina istedi. Devletler örnekleri sakladı, şirketler hak iddia etti, ordular geçitler için savaşmayı sürdürdü.", "Sistemler veri ve ilaç yerine suçlama gönderdi. Tehlike kabul edildiğinde ortak bir savunma hattı kurmak artık mümkün değildi." },
                { "ESKİ ÇAĞ 3763. Korozyon ulaşım ağlarını, yörünge kentlerini ve bütün biyosferleri yuttu. Dünyalar sönmeye başladı.", "Büyük Göç başladı. Milyonlarca gemi bilinmeyene açıldı; uzak sınırlara yalnızca küçük bir bölümü ulaştı. Diğerleri isimleriyle birlikte kayboldu." },
                { "ESKİ ÇAĞ 3812. Hayatta kalanların arasında Berkin ortaya çıktı. Ölü dünyaları geri getirmeyi değil, ertesi güne birlikte ulaşmayı önerdi.", "Dağınık topluluklar tek bir simge altında kaynaklarını birleştirdi. Sığınak koloniye, koloni sektörler ağına, ardından Solaris İmparatorluğuna dönüştü." },
                { "Bugün Solaris İmparatorluğu güvenli sektörleri, geçitleri ve insanlığın kalan arşivlerini koruyor. Milyonlar için onun düzeni yaşam demek.", "Gölgeler Karınca Yuvası'ndan ve gizli rotalardan hareket ediyor. İmparatorluk onlara sabotajcı; onlar İmparatorluğa kafes diyor. Savaş sürerken Korozyon dış kuşağın ötesinde bekliyor." }
            };
            int safeIndex = Mathf.Clamp(index, 0, 5);
            int safeBeat = Mathf.Clamp(beat, 0, 1);
            return useTurkish ? turkish[safeIndex, safeBeat] : russian[safeIndex, safeBeat];
        }

        private string GetHistoryQuestion(int index, int beat, bool turkishLanguage)
        {
            string[,] russian =
            {
                { "ПОЧЕМУ ЭТО СТАЛО ОПАСНЫМ?", "ЧТО ОСТАНОВИЛО ЭКСПАНСИЮ?" },
                { "ЧТО КОРРОЗИЯ ДЕЛАЛА С МАТЕРИЕЙ?", "ПОЧЕМУ ЕЁ НЕ ОСТАНОВИЛИ?" },
                { "ПОЧЕМУ ОНИ НЕ ОБЪЕДИНИЛИСЬ?", "ЧЕМ ЭТО ЗАКОНЧИЛОСЬ?" },
                { "СКОЛЬКО КОРАБЛЕЙ СПАСЛОСЬ?", "КТО СОБРАЛ ВЫЖИВШИХ?" },
                { "КАК УБЕЖИЩЕ СТАЛО ИМПЕРИЕЙ?", "ЧТО ПРОИСХОДИТ СЕЙЧАС?" },
                { "КТО ТАКИЕ ТЕНИ?", "А КЕМ ОНИ СЧИТАЮТ МЕНЯ?" }
            };
            string[,] turkish =
            {
                { "BU NEDEN TEHLİKELİ OLDU?", "YAYILMAYI NE DURDURDU?" },
                { "KOROZYON MADDEYE NE YAPIYORDU?", "NEDEN DURDURULAMADI?" },
                { "NEDEN BİRLEŞMEDİLER?", "BUNUN SONUCU NE OLDU?" },
                { "KAÇ GEMİ KURTULDU?", "HAYATTA KALANLARI KİM TOPLADI?" },
                { "SIĞINAK NASIL İMPARATORLUK OLDU?", "ŞİMDİ NE OLUYOR?" },
                { "GÖLGELER KİM?", "PEKİ BENİ KİM OLARAK GÖRÜYORLAR?" }
            };
            int safeIndex = Mathf.Clamp(index, 0, 5);
            int safeBeat = Mathf.Clamp(beat, 0, 1);
            return turkishLanguage ? turkish[safeIndex, safeBeat] : russian[safeIndex, safeBeat];
        }

        private string[] GetHistoryCompletionLines()
        {
            return useTurkish
                ? new[]
                {
                    "İMPARATORLUK TANITIM PROTOKOLÜ TAMAMLANDI",
                    "KİMLİK DOĞRULANDI",
                    "SİVİL STATÜ: KAYITSIZ",
                    "KRIYO KAPSÜLÜ AÇILIŞA HAZIRLANIYOR"
                }
                : new[]
                {
                    "ИМПЕРСКИЙ ВВОДНЫЙ ПРОТОКОЛ ЗАВЕРШЁН",
                    "ЛИЧНОСТЬ ИДЕНТИФИЦИРОВАНА",
                    "ГРАЖДАНСКИЙ СТАТУС: НЕУЧТЁННЫЙ",
                    "ПОДГОТОВКА КРИОКАПСУЛЫ К ОТКРЫТИЮ"
                };
        }

        private string GetSkipText()
        {
            return T("ПРОПУСТИТЬ", "ATLA");
        }

        private static void ApplyGeneratedIdentity(ImperialGeneratedIdentity generated)
        {
            if (generated == null)
                return;

            GameCharacterProfileStore.SaveIdentity(generated);
        }
    }
}
