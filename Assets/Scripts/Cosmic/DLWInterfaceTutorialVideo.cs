using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.Video;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWInterfaceTutorialVideo : MonoBehaviour
    {
        private const string Path = "/dynasty/world/characters/interface-tutorial";
        private const string ResourceRoot = "DynastyLegacy/InterfaceTutorial/";

        [Serializable]
        private sealed class TutorialRequest
        {
            public string characterId;
            public string action;
        }

        [Serializable]
        private sealed class TutorialResponse
        {
            public bool success;
            public string characterId;
            public string status;
            public int rewardSolars;
            public int offeredRewardSolars;
            public DLWOnlineImperialWalletSnapshot wallet;
        }

        private Canvas canvas;
        private DLWGameplayModalGuard modal;
        private GraphicRaycaster raycaster;
        private VideoPlayer video;
        private RawImage videoImage;
        private RectTransform playerWindow;
        private TMP_Text rewardOffer;
        private Button skipButton;
        private bool skipped, ended, failed, paused, playing;
        private bool slumsStyle;
        private string session, pendingKey;

        internal static DLWInterfaceTutorialVideo Open(RectTransform parent, string playerId,
            DLWOnlineCharacterRecord character)
        {
            var root = new GameObject("InterfaceTutorialVideo", typeof(RectTransform), typeof(Canvas),
                typeof(GraphicRaycaster), typeof(Image));
            root.transform.SetParent(parent, false);
            root.transform.SetAsLastSibling();
            var runtime = root.AddComponent<DLWInterfaceTutorialVideo>();
            runtime.canvas = root.GetComponent<Canvas>();
            runtime.canvas.overrideSorting = true;
            runtime.canvas.sortingOrder = 32761;
            runtime.raycaster = root.GetComponent<GraphicRaycaster>();
            DLWGameplayModalGuard.Attach(root);
            runtime.modal = root.GetComponent<DLWGameplayModalGuard>();
            root.GetComponent<Image>().color = new Color(.008f, .015f, .025f, .82f);
            DLWMarketUi.SetAnchors((RectTransform)root.transform, Vector2.zero, Vector2.one);
            runtime.slumsStyle=root.scene.name=="DLW_ShadowsQuarter";
            if(runtime.slumsStyle)
            {
                root.GetComponent<Image>().color=new Color(.075f,.10f,.11f,1f);
                root.AddComponent<DLWSector34InformationFullscreen>();
            }
            runtime.session = ProfileService.GetCurrentSessionToken();
            runtime.pendingKey = PendingKey(playerId, character.characterId);
            runtime.StartCoroutine(runtime.Run(character));
            return runtime;
        }

        private static string PendingKey(string playerId, string characterId) =>
            "DynastyLegacy.InterfaceTutorialPending." + playerId + "." + characterId;

        internal static void ClearPendingResult(string playerId, string characterId)
        {
            string key = PendingKey(playerId, characterId);
            if (!PlayerPrefs.HasKey(key)) return;
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        private bool IsCurrentCharacter(string characterId) =>
            string.Equals(session, ProfileService.GetCurrentSessionToken(), StringComparison.Ordinal) &&
            string.Equals(characterId, DLWOnlineCharacterRosterService.ActiveCharacterId, StringComparison.Ordinal);

        private IEnumerator Run(DLWOnlineCharacterRecord character)
        {
            string characterId = character.characterId;
            string action = PlayerPrefs.GetString(pendingKey);
            TutorialResponse response = null;
            if (action != "complete" && action != "skip")
            {
                string language = (AppSettings.I?.Language ?? GameLanguage.Turkish) switch
                {
                    GameLanguage.Russian => "RU",
                    GameLanguage.English => "EN",
                    GameLanguage.German => "DE",
                    _ => "TR",
                };
                string voice = character.interfaceTutorialGuide == 2 ? "White" : "Black";
                VideoClip clip = global::DownloadedResources.Load<VideoClip>(ResourceRoot + language + "-" + voice);
                if (clip == null)
                {
                    Debug.LogWarning("[InterfaceTutorial] Missing clip for " + language + "-" + voice);
                    Destroy(gameObject);
                    yield break;
                }

                BuildPlayer(clip);
                yield return Send(characterId, "start", result => response = result);
                if ((!skipped && response?.status != "pending") || !IsCurrentCharacter(characterId))
                {
                    if (response != null && response.status != "pending")
                        character.interfaceTutorialGuide = 0;
                    Destroy(gameObject);
                    yield break;
                }

                if (!skipped)
                {
                    if (response.offeredRewardSolars > 0)
                        rewardOffer.text = string.Format(GameLocalization.Text("dlw.hud.interface_video.offer"),
                            response.offeredRewardSolars);
                    yield return Play();
                }
                if (!IsCurrentCharacter(characterId) || (!skipped && (!ended || failed)))
                {
                    Destroy(gameObject);
                    yield break;
                }

                action = skipped ? "skip" : "complete";
                SavePendingResult(action);
            }

            StopVideo();
            SetOverlayVisible(false);
            response = null;
            yield return Send(characterId, action, result => response = result);
            if (response == null || response.status == "pending" || !IsCurrentCharacter(characterId))
            {
                Destroy(gameObject);
                yield break;
            }

            PlayerPrefs.DeleteKey(pendingKey);
            PlayerPrefs.Save();
            character.interfaceTutorialGuide = 0;
            if (DLWOnlineCharacterRosterService.TryGetActive(out var active))
                active.interfaceTutorialGuide = 0;
            DLWImperialCurrencyService.ApplyServer(response.wallet);
            if (action == "complete" && response.status == "watched" && response.rewardSolars > 0)
            {
                ShowReward(response.rewardSolars);
                yield break;
            }
            Destroy(gameObject);
        }

        private void BuildPlayer(VideoClip clip)
        {
            var bounds = new GameObject("TutorialWindowBounds", typeof(RectTransform)).GetComponent<RectTransform>();
            bounds.SetParent(transform, false);
            DLWMarketUi.SetAnchors(bounds,slumsStyle?Vector2.zero:new Vector2(.05f,.04f),slumsStyle?Vector2.one:new Vector2(.95f,.96f));
            playerWindow = DLWObjectWindowUi.Frame(bounds, "TutorialWindow",
                GameLocalization.Text("dlw.hud.interface_video.title"), null);
            if(slumsStyle){DLWMarketUi.SetAnchors(playerWindow,Vector2.zero,Vector2.one);CopperSurface(playerWindow.GetComponent<Image>(),true);}
            else
            {
                var windowFitter = playerWindow.gameObject.AddComponent<AspectRatioFitter>();
                windowFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;windowFitter.aspectRatio = 1.43f;
            }
            var title = playerWindow.Find("Title").GetComponent<TMP_Text>();
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(.05f, .89f), new Vector2(.95f, .98f));
            title.alignment = TextAlignmentOptions.Center;
            if(slumsStyle){Readable(title,48f);title.color=new Color(.89f,.85f,.78f);}

            var viewport = new GameObject("VideoViewport", typeof(RectTransform)).GetComponent<RectTransform>();
            viewport.SetParent(playerWindow, false);
            DLWMarketUi.SetAnchors(viewport, new Vector2(.04f, .255f), new Vector2(.96f, .875f));
            var screen = new GameObject("VideoFrame", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            screen.transform.SetParent(viewport, false);
            var backdrop = screen.GetComponent<Image>();
            backdrop.color = new Color(.008f, .016f, .027f);
            backdrop.raycastTarget = false;
            var fitter = screen.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = (float)clip.width / clip.height;
            var picture = new GameObject("Picture", typeof(RectTransform), typeof(RawImage));
            picture.transform.SetParent(screen.transform, false);
            videoImage = picture.GetComponent<RawImage>();
            DLWMarketUi.SetAnchors(videoImage.rectTransform, Vector2.zero, Vector2.one);
            videoImage.raycastTarget = false;
            videoImage.enabled = false;

            var audio = screen.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0;
            audio.mute = AppSettings.I != null && !AppSettings.I.SoundEnabled;
            video = screen.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.waitForFirstFrame = true;
            video.isLooping = false;
            video.renderMode = VideoRenderMode.APIOnly;
            video.source = VideoSource.VideoClip;
            video.clip = clip;
            video.audioOutputMode = VideoAudioOutputMode.AudioSource;
            video.controlledAudioTrackCount = 1;
            video.SetTargetAudioSource(0, audio);
            video.errorReceived += (_, message) =>
            {
                Debug.LogWarning("[InterfaceTutorial] " + message);
                failed = true;
            };
            video.loopPointReached += _ =>
            {
                if (!playing || skipped || failed) return;
                ended = true;
                skipButton.interactable = false;
            };

            rewardOffer = DLWObjectWindowUi.Label(playerWindow, "RewardOffer", "", 22f,
                new Vector2(.05f, .145f), new Vector2(.95f, .245f));
            rewardOffer.alignment = TextAlignmentOptions.Center;
            rewardOffer.color = new Color(.96f, .81f, .50f);
            rewardOffer.raycastTarget = false;
            if(slumsStyle){Readable(rewardOffer,36f);rewardOffer.color=new Color(.80f,.66f,.46f);}
            skipButton = DLWObjectWindowUi.Button(playerWindow, "Skip", GameLocalization.Text("dlw.hud.interface_video.skip"),
                () =>
                {
                    if (ended || skipped) return;
                    skipped = true;
                    SavePendingResult("skip");
                    StopVideo();
                    SetOverlayVisible(false);
                }, new Vector2(.32f, .028f), new Vector2(.68f, .128f));
            if(slumsStyle){CopperSurface(skipButton.image);Readable(skipButton.GetComponentInChildren<TMP_Text>(true),38f);}
        }

        private IEnumerator Play()
        {
            video.Prepare();
            float preparationDeadline = Time.realtimeSinceStartup + 12f;
            while (!video.isPrepared && !skipped && !failed && Time.realtimeSinceStartup < preparationDeadline)
                yield return null;
            if (!video.isPrepared || skipped || failed) yield break;

            playing = true;
            if (!paused) video.Play();
            long lastFrame = -1;
            float lastProgress = Time.realtimeSinceStartup;
            while (!ended && !skipped && !failed)
            {
                if (paused || lastFrame != video.frame)
                {
                    lastFrame = video.frame;
                    lastProgress = Time.realtimeSinceStartup;
                }
                if (!videoImage.enabled && video.texture != null && lastFrame >= 0)
                {
                    videoImage.texture = video.texture;
                    videoImage.enabled = true;
                }
                if (Time.realtimeSinceStartup - lastProgress > 15f)
                    break;
                yield return null;
            }
        }

        private void OnApplicationPause(bool value)
        {
            paused = value;
            if (!playing || video == null || ended || skipped || failed) return;
            if (paused) video.Pause();
            else video.Play();
        }

        private void StopVideo()
        {
            playing = false;
            if (video != null) video.Stop();
        }

        private void SetOverlayVisible(bool value)
        {
            if (!value && playerWindow != null)
                playerWindow.gameObject.SetActive(false);
            canvas.enabled = value;
            modal.enabled = value;
            raycaster.enabled = value;
        }

        private void ShowReward(int amount)
        {
            var root = (RectTransform)transform;
            var frame = DLWObjectWindowUi.Frame(root, "VideoReward", "", null);
            DLWMarketUi.SetAnchors(frame, new Vector2(.19f, .26f), new Vector2(.81f, .72f));
            TMP_Text label = DLWObjectWindowUi.Label(frame, "Reward", string.Format(
                GameLocalization.Text("dlw.hud.interface_video.reward"), amount), 32f,
                new Vector2(.05f, .49f), new Vector2(.95f, .90f));
            label.alignment = TextAlignmentOptions.Center;
            if(slumsStyle)
            {
                DLWMarketUi.SetAnchors(frame,Vector2.zero,Vector2.one);
                CopperSurface(frame.GetComponent<Image>(),true);Readable(label,54f);
                DLWMarketUi.SetAnchors(label.rectTransform,new Vector2(.08f,.36f),new Vector2(.92f,.63f));
                var icon=DLWPhoneHudStyle.Icon(frame,"achievements",new Color(.80f,.66f,.46f),128f,0f,"TutorialRewardIcon");
                DLWMarketUi.SetAnchors(icon.rectTransform,new Vector2(.44f,.66f),new Vector2(.56f,.87f));
            }
            var continueButton=DLWObjectWindowUi.Button(frame, "Continue", GameLocalization.Text("dlw.hud.guide_next"),
                () => Destroy(gameObject), new Vector2(.26f, .08f), new Vector2(.74f, .41f));
            if(slumsStyle)
            {
                CopperSurface(continueButton.image);Readable(continueButton.GetComponentInChildren<TMP_Text>(true),40f);
                DLWMarketUi.SetAnchors(continueButton.image.rectTransform,new Vector2(.32f,.15f),new Vector2(.68f,.28f));
            }
            SetOverlayVisible(true);
        }

        private static void CopperSurface(Image image,bool panel=false)
        {
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);image.overrideSprite=null;
            image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/"+(panel?"panel":"button"));image.type=Image.Type.Sliced;image.color=Color.white;
            foreach(Shadow edge in image.GetComponents<Shadow>())edge.enabled=false;
        }
        private static void Readable(TMP_Text text,float size)
        {
            DLWCharacterSelectionMenuSkin.ApplyFont(text);text.fontSize=text.fontSizeMax=size;text.fontSizeMin=size-6;text.enableAutoSizing=true;text.textWrappingMode=TextWrappingModes.Normal;text.raycastTarget=false;text.color=new Color(.89f,.85f,.78f);
        }

        private void SavePendingResult(string action)
        {
            PlayerPrefs.SetString(pendingKey, action);
            PlayerPrefs.Save();
        }

        private IEnumerator Send(string characterId, string action, Action<TutorialResponse> completed)
        {
            for (int attempt = 0; attempt < 3 && IsCurrentCharacter(characterId); attempt++)
            {
                string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, Path);
                using var request = new UnityWebRequest(url, "POST");
                var payload = new TutorialRequest { characterId = characterId, action = action };
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request, session);
                request.timeout = 6;
                yield return request.SendWebRequest();
                if (!IsCurrentCharacter(characterId)) yield break;
                if (!BackendEndpoints.RequestFailed(request))
                {
                    TutorialResponse result;
                    try { result = JsonUtility.FromJson<TutorialResponse>(request.downloadHandler.text); }
                    catch (ArgumentException) { yield break; }
                    if (result != null && result.success && result.characterId == characterId)
                        completed(result);
                    yield break;
                }
                if (request.result != UnityWebRequest.Result.ConnectionError && request.responseCode < 500)
                    yield break;
                if (attempt < 2) yield return new WaitForSecondsRealtime(1 << attempt);
            }
        }

        private void OnDisable() => StopVideo();
    }
}
