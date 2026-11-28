using System;
using System.Collections;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWRadioPlayback : MonoBehaviour
    {
        internal static readonly string[] Names = { "Radio Solaris", "Radio Turkiye" };
        private static readonly string[] Files = { "solaris.wav", "turkiye.ogg" };
        private const string PlaylistPath = "/downloads/radio/turkiye-playlist/";
        [Serializable] private sealed class Track { public string file, title; }
        [Serializable] private sealed class Playlist { public Track[] tracks; }
        private static DLWRadioPlayback instance;

        internal static DLWRadioPlayback Instance
        {
            get
            {
                if (instance != null) return instance;
                var host = new GameObject("DLW Radio Receiver");
                DontDestroyOnLoad(host);
                return instance = host.AddComponent<DLWRadioPlayback>();
            }
        }

        internal int Channel { get; private set; } = -1;
        internal string Status { get; private set; } = "Выберите волну";
        internal event Action Changed;
        private AudioSource source;
        private Coroutine loading;
        private UnityWebRequest request;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.volume = .55f;
            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        internal void Tune(int channel)
        {
            Stop();
            Channel = channel;
            Status = "Подключение к эфиру…";
            Changed?.Invoke();
            loading = StartCoroutine(Load(channel));
        }

        internal void Stop()
        {
            CancelRequest();
            source.Stop();
            SceneMusicController.SetRadioPlaying(false);
            if (source.clip != null) Destroy(source.clip);
            source.clip = null;
            Channel = -1;
            Status = "Радио выключено";
            Changed?.Invoke();
        }

        private IEnumerator Load(int channel)
        {
            string endpoint = BackendEndpoints.PrimaryBaseUrl;
#if UNITY_EDITOR
            if (BackendEndpoints.UseLocalDynastyBackendInPlayMode)
                endpoint = BackendEndpoints.DynastyLocalBaseUrl;
#endif
            if (channel == 1)
            {
                request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(endpoint, PlaylistPath + "tracks.json"));
                request.timeout = 15;
                yield return request.SendWebRequest();
                Playlist playlist = null;
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try { playlist = JsonUtility.FromJson<Playlist>(request.downloadHandler.text); }
                    catch (ArgumentException) { }
                }
                request.Dispose();
                request = null;
                if (playlist?.tracks != null && playlist.tracks.Length > 0)
                {
                    yield return PlayPlaylist(endpoint, playlist.tracks);
                    loading = null;
                    Changed?.Invoke();
                    yield break;
                }
            }
            source.loop = true;
            request = UnityWebRequestMultimedia.GetAudioClip(
                BackendEndpoints.BuildUrl(endpoint, "/downloads/radio/" + Files[channel]), channel == 0 ? AudioType.WAV : AudioType.OGGVORBIS);
            request.timeout = 90;
            yield return request.SendWebRequest();
            AudioClip clip = request.result == UnityWebRequest.Result.Success
                ? DownloadHandlerAudioClip.GetContent(request) : null;
            request.Dispose();
            request = null;

            if (clip != null && clip.samples > 0 && clip.length > 0)
            {
                source.clip = clip;
                double seconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000d;
                source.timeSamples = (int)(seconds * clip.frequency % clip.samples);
                source.Play();
                yield return null;
                if (source.isPlaying)
                {
                    SceneMusicController.SetRadioPlaying(true);
                    Status = "В эфире";
                }
                else
                {
                    source.clip = null;
                    Destroy(clip);
                    Status = "Не удалось запустить звук · нажмите на волну для повтора";
                }
            }
            else
            {
                if (clip != null) Destroy(clip);
                Status = "Эфир недоступен · нажмите на волну для повтора";
            }
            loading = null;
            Changed?.Invoke();
        }

        private IEnumerator PlayPlaylist(string endpoint, Track[] tracks)
        {
            source.loop = false;
            int index = 0;
            while (true)
            {
                Track track = tracks[index];
                if (track == null || string.IsNullOrEmpty(track.file) ||
                    !System.Text.RegularExpressions.Regex.IsMatch(track.file, @"\A[0-9]{2}\.ogg\z"))
                {
                    Status = "Некорректный плейлист";
                    yield break;
                }
                request = UnityWebRequestMultimedia.GetAudioClip(
                    BackendEndpoints.BuildUrl(endpoint, PlaylistPath + track.file), AudioType.OGGVORBIS);
                request.timeout = 90;
                yield return request.SendWebRequest();
                AudioClip clip = request.result == UnityWebRequest.Result.Success
                    ? DownloadHandlerAudioClip.GetContent(request) : null;
                request.Dispose();
                request = null;
                if (clip == null)
                {
                    Status = "Трек недоступен · нажмите на волну для повтора";
                    yield break;
                }
                source.clip = clip;
                source.Play();
                yield return null;
                if (!source.isPlaying)
                {
                    source.clip = null;
                    Destroy(clip);
                    Status = "Не удалось запустить звук";
                    yield break;
                }
                SceneMusicController.SetRadioPlaying(true);
                Status = track.title;
                Changed?.Invoke();
                yield return new WaitWhile(() => source.isPlaying || AudioListener.pause);
                SceneMusicController.SetRadioPlaying(false);
                source.clip = null;
                Destroy(clip);
                index = (index + 1) % tracks.Length;
            }
        }
        private void CancelRequest()
        {
            if (loading != null) StopCoroutine(loading);
            loading = null;
            if (request == null) return;
            request.Abort();
            request.Dispose();
            request = null;
        }

        private void OnSceneChanged(Scene previous, Scene next)
        {
            if (!next.name.StartsWith("DLW_", StringComparison.Ordinal) &&
                !DynastyDistrictCatalog.TryGet(next.name, out _)) Stop();
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            if (source != null && source.clip != null) SceneMusicController.SetRadioPlaying(false);
            CancelRequest();
            if (source != null && source.clip != null) Destroy(source.clip);
        }
    }

    internal sealed class DLWRadioWindow : MonoBehaviour
    {
        private const string PlaylistPathForCredits = "/downloads/radio/turkiye-playlist/";
        private static DLWRadioWindow current;
        private readonly TMP_Text[] channels = new TMP_Text[DLWRadioPlayback.Names.Length];
        private TMP_Text status;
        private Button stop, credits;
        private TMP_Text heading, waveHeading;
        private bool sector34;
        private readonly Button[] channelButtons=new Button[DLWRadioPlayback.Names.Length];
        private DLWRadioPlayback receiver;

        internal static void Open()
        {
            if (current == null || DLWGameplayModalGuard.HasVisibleModalExcept(current.gameObject)) return;
            current.transform.SetAsLastSibling();
            current.gameObject.SetActive(true);
        }

        internal static void Create(RectTransform safeArea)
        {
            Canvas owner=safeArea.GetComponentInParent<Canvas>();
            RectTransform host=owner!=null?owner.rootCanvas.transform as RectTransform:safeArea;
            RectTransform panel = DLWObjectWindowUi.Frame(host, "DLWRadioReceiverWindow", "",
                () => current.gameObject.SetActive(false));
            panel.gameObject.SetActive(false);
            var layer = panel.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = 150;
            panel.gameObject.AddComponent<GraphicRaycaster>();
            current = panel.gameObject.AddComponent<DLWRadioWindow>();
            panel.gameObject.AddComponent<DLWSector34InformationFullscreen>();
            current.Build(panel);
        }

        private void Build(RectTransform panel)
        {
            sector34=panel.gameObject.scene.name=="DLW_ShadowsQuarter";
            panel.Find("GlassSurface")?.gameObject.SetActive(false);
            var background=panel.GetComponent<Image>();background.overrideSprite=null;background.sprite=null;background.color=sector34?new Color(.125f,.153f,.161f,1):new Color(.025f,.065f,.085f,1);background.raycastTarget=true;
            foreach(Shadow edge in background.GetComponents<Shadow>())edge.enabled=false;
            heading=panel.Find("Title").GetComponent<TMP_Text>();Readable(heading,50);
            DLWMarketUi.SetAnchors(heading.rectTransform,new Vector2(.04f,.875f),new Vector2(.84f,.97f));
            waveHeading=DLWObjectWindowUi.Label(panel,"WaveListTitle","",29,new Vector2(.043f,.78f),new Vector2(.90f,.855f));Readable(waveHeading,29);
            if(panel.Find("CloseBounds") is RectTransform closeBounds)
            {
                DLWMarketUi.SetAnchors(closeBounds,new Vector2(.91f,.865f),new Vector2(.975f,.97f));
                var close=closeBounds.GetComponentInChildren<Button>(true);Skin(close.image);
                if(close.GetComponent<AspectRatioFitter>() is AspectRatioFitter fit)fit.enabled=false;
                DLWMarketUi.SetAnchors(close.image.rectTransform,Vector2.zero,Vector2.one);
                close.transform.Find("ActionIcon")?.gameObject.SetActive(false);
                var cross=new GameObject("RadioCloseGlyph",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWSector34CloseGlyph)).GetComponent<DLWSector34CloseGlyph>();cross.transform.SetParent(close.transform,false);cross.color=new Color(.8f,.66f,.44f);cross.raycastTarget=false;
                cross.rectTransform.anchorMin=cross.rectTransform.anchorMax=new Vector2(.5f,.5f);cross.rectTransform.sizeDelta=new Vector2(40,40);
            }
            for(int i=0;i<channels.Length;i++)
            {
                int channel=i;float left=.035f+i*.48f;
                var button=DLWObjectWindowUi.Button(panel,"Channel_"+i,DLWRadioPlayback.Names[i],()=>receiver.Tune(channel),new Vector2(left,.44f),new Vector2(left+.45f,.74f));
                channelButtons[i]=button;Skin(button.image);
                channels[i]=button.GetComponentInChildren<TMP_Text>();Readable(channels[i],42);
                DLWMarketUi.SetAnchors(channels[i].rectTransform,new Vector2(.25f,.15f),new Vector2(.94f,.85f));channels[i].alignment=TextAlignmentOptions.MidlineLeft;channels[i].richText=false;
                var icon=DLWPhoneHudStyle.Icon(button.image.rectTransform,"radio",new Color(.80f,.66f,.44f),96,0,"RadioIcon");DLWMarketUi.SetAnchors(icon.rectTransform,new Vector2(.045f,.25f),new Vector2(.21f,.75f));
            }
            status=DLWObjectWindowUi.Label(panel,"RadioStatus","",34,new Vector2(.05f,.225f),new Vector2(.95f,.39f));Readable(status,34);status.richText=false;status.alignment=TextAlignmentOptions.Center;
            credits=DLWObjectWindowUi.Button(panel,"RadioCredits","",()=>Application.OpenURL(BackendEndpoints.PrimaryBaseUrl+PlaylistPathForCredits),new Vector2(.035f,.06f),new Vector2(.34f,.18f));Skin(credits.image);Readable(credits.GetComponentInChildren<TMP_Text>(),34);
            stop=DLWObjectWindowUi.Button(panel,"StopRadio","",()=>receiver.Stop(),new Vector2(.66f,.06f),new Vector2(.965f,.18f));Skin(stop.image);Readable(stop.GetComponentInChildren<TMP_Text>(),34);
        }
        private void Skin(Image image)
        {
            if(!sector34){DLWCharacterSelectionMenuSkin.ApplySurface(image,"row-shell",new Color(.04f,.08f,.1f,1));return;}
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);image.overrideSprite=null;image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/button");image.type=Image.Type.Sliced;image.color=Color.white;
            foreach(Shadow edge in image.GetComponents<Shadow>())edge.enabled=false;
        }
        private static void Readable(TMP_Text label,float size){DLWCharacterSelectionMenuSkin.ApplyFont(label);label.fontSize=label.fontSizeMax=size;label.fontSizeMin=size-7;label.enableAutoSizing=true;label.textWrappingMode=TextWrappingModes.Normal;label.color=new Color(.89f,.85f,.78f);label.raycastTarget=false;}
        private void LanguageChanged(GameLanguage language)=>Refresh();
        private static string StatusText(string value)
        {
            string key=value switch
            {
                "Выберите волну"=>"select", "Подключение к эфиру…"=>"connecting", "Радио выключено"=>"off", "В эфире"=>"playing",
                "Не удалось запустить звук · нажмите на волну для повтора"=>"audio_retry", "Эфир недоступен · нажмите на волну для повтора"=>"unavailable",
                "Некорректный плейлист"=>"invalid_playlist", "Трек недоступен · нажмите на волну для повтора"=>"track_retry", "Не удалось запустить звук"=>"audio_failed", _=>null
            };
            return key==null?value:GameLocalization.Text("dlw.radio."+key);
        }
        private void OnEnable()
        {
            receiver = DLWRadioPlayback.Instance;
            receiver.Changed += Refresh;
            AppSettings.OnLanguageChanged+=LanguageChanged;
            Refresh();
        }

        private void OnDisable()
        {
            if (receiver != null) receiver.Changed -= Refresh;
            AppSettings.OnLanguageChanged-=LanguageChanged;
        }

        private void Refresh()
        {
            if(status==null||receiver==null)return;
            heading.text=GameLocalization.Text("dlw.radio.title");waveHeading.text=GameLocalization.Text("dlw.radio.waves");
            credits.GetComponentInChildren<TMP_Text>().text=GameLocalization.Text("dlw.radio.credits");stop.GetComponentInChildren<TMP_Text>().text=GameLocalization.Text("dlw.radio.stop");
            status.text = receiver.Channel < 0 ? StatusText(receiver.Status)
                : DLWRadioPlayback.Names[receiver.Channel] + " · " + StatusText(receiver.Status);
            for (int i = 0; i < channels.Length; i++)
            {
                string name = DLWRadioPlayback.Names[i];
                channels[i].text = i == receiver.Channel ? name + "\n"+GameLocalization.Text("dlw.radio.selected") : name;
                channels[i].color=i==receiver.Channel?new Color(.85f,.69f,.43f):new Color(.89f,.85f,.78f);
            }
            stop.interactable = receiver.Channel >= 0;
        }
    }
}