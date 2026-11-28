using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Embedded arena conversation. It uses the authoritative Mahjong channel so
    // arena visitors can talk without opening the global HUD.
    internal sealed class DLWArenaChatPanel : MonoBehaviour
    {
        private TMP_Text transcript;
        private TMP_InputField input;
        private TMP_Text status;
        private Coroutine refreshLoop;
        private bool sending;
        internal static DLWArenaChatPanel Bind(RectTransform parent)
        {
            if (parent == null) return null;
            Transform existing = parent.Find("ArenaChat");
            if (existing != null)
            {
                DLWArenaChatPanel old = existing.GetComponent<DLWArenaChatPanel>();
                if (old != null) return old;
            }
            GameObject root = new GameObject("ArenaChat", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero; rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero; rootRect.offsetMax = Vector2.zero;
            DLWArenaChatPanel panel = root.AddComponent<DLWArenaChatPanel>();
            panel.Build(rootRect);
            return panel;
        }

        private void Build(RectTransform root)
        {
            var contentObject = new GameObject("ArenaChatContent", typeof(RectTransform), typeof(Image));
            contentObject.transform.SetParent(root, false);
            RectTransform contentRect = contentObject.GetComponent<RectTransform>();
            DLWMarketUi.SetAnchors(contentRect, Vector2.zero, Vector2.one);
            Image background = contentObject.GetComponent<Image>();
            background.color = new Color(.008f, .022f, .04f, .94f);
            DLWPhoneHudStyle.GlassPanel(background, 24f);

            var history = new GameObject("ArenaChatHistory", typeof(RectTransform)).GetComponent<RectTransform>();
            history.SetParent(contentRect, false);
            DLWMarketUi.SetAnchors(history,
                new Vector2(.03f, .20f), new Vector2(.97f, .93f));
            transcript = DLWObjectWindowUi.ScrollText(history, "ArenaChatTranscript", 20f);
            transcript.richText = false;
            status = DLWObjectWindowUi.Label(contentRect, "ArenaChatStatus", "Канал арены · Battle Mahjong", 16f,
                new Vector2(.04f, .115f), new Vector2(.96f, .19f));
            input = CreateInput(contentRect, "Сообщение арены…");
            DLWMarketUi.SetAnchors(input.GetComponent<RectTransform>(), new Vector2(.03f, .02f), new Vector2(.73f, .105f));
            DLWObjectWindowUi.Button(contentRect, "SendArenaChat", "ОТПРАВИТЬ", Send,
                new Vector2(.76f, .02f), new Vector2(.97f, .105f));
        }

        private TMP_InputField CreateInput(Transform parent, string placeholder)
        {
            GameObject root = new GameObject("ArenaChatInput", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            root.transform.SetParent(parent, false);
            Image image = root.GetComponent<Image>();
            image.color = new Color(.02f, .06f, .10f, .98f);
            DLWPhoneHudStyle.GlassPanel(image, 14f);
            GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(root.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12, 5); textRect.offsetMax = new Vector2(-12, -5);
            TMP_Text text = textObject.GetComponent<TMP_Text>();
            MainLobbyButtonStyle.ApplyFont(text);
            text.richText = false;
            text.fontSize = 20f; text.color = Color.white; text.alignment = TextAlignmentOptions.MidlineLeft;
            GameObject placeholderObject = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
            placeholderObject.transform.SetParent(root.transform, false);
            RectTransform placeholderRect = placeholderObject.GetComponent<RectTransform>();
            placeholderRect.anchorMin = Vector2.zero; placeholderRect.anchorMax = Vector2.one;
            placeholderRect.offsetMin = new Vector2(12, 5); placeholderRect.offsetMax = new Vector2(-12, -5);
            TMP_Text hint = placeholderObject.GetComponent<TMP_Text>();
            MainLobbyButtonStyle.ApplyFont(hint);
            hint.text = placeholder; hint.fontSize = 18f; hint.color = new Color(.55f, .7f, .8f);
            hint.alignment = TextAlignmentOptions.MidlineLeft;
            TMP_InputField field = root.GetComponent<TMP_InputField>();
            field.targetGraphic = image;
            field.textViewport = root.GetComponent<RectTransform>();
            field.textComponent = text; field.placeholder = hint; field.lineType = TMP_InputField.LineType.SingleLine;
            field.characterLimit = 240; field.onSubmit.AddListener(_ => Send());
            return field;
        }

        private void OnEnable()
        {
            if (transcript != null) refreshLoop = StartCoroutine(RefreshLoop());
        }

        private IEnumerator RefreshLoop()
        {
            while (true)
            {
                if (GlobalChatService.I != null)
                {
                    yield return GlobalChatService.I.RefreshChannel(GlobalChatService.ChannelMahjong, 50);
                    Refresh();
                }
                yield return new WaitForSecondsRealtime(2.5f);
            }
        }

        private void Refresh()
        {
            if (transcript == null || GlobalChatService.I == null) return;
            var messages = GlobalChatService.I.GetMessagesForChannel(GlobalChatService.ChannelMahjong);
            StringBuilder text = new StringBuilder();
            for (int i = 0; i < messages.Count; i++)
            {
                GlobalChatService.GlobalChatMessage message = messages[i];
                string body = string.IsNullOrWhiteSpace(message.translatedText) ? message.text : message.translatedText;
                if (string.IsNullOrWhiteSpace(body)) continue;
                text.Append(message.nickname ?? "Игрок").Append("  ").Append(body).Append('\n');
            }
            transcript.text = text.Length == 0 ? "В канале пока нет сообщений." : text.ToString();
        }

        private void Send()
        {
            GlobalChatService service = GlobalChatService.I;
            if (sending || string.IsNullOrWhiteSpace(input.text) || service == null) return;
            sending = true;
            string draft = input.text;
            service.StartCoroutine(service.SendChannel(GlobalChatService.ChannelMahjong, draft.Trim(), (success, _) =>
            {
                if (this == null) return;
                sending = false;
                if (success && input.text == draft) input.text = string.Empty;
                status.text = success ? "Канал арены · Battle Mahjong" : "Не удалось отправить сообщение.";
                Refresh();
            }));
        }

        private void OnDisable()
        {
            if (refreshLoop != null) StopCoroutine(refreshLoop);
            refreshLoop = null;
        }
    }
}
