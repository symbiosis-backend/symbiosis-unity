#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.DebugTools
{
    public sealed class AppStoreScreenshotAutomation : MonoBehaviour
    {
        private const string DirectoryArgument = "-appstore-screenshot-dir";
        private const string CommandFileName = "command.txt";
        private const string StatusFileName = "status.txt";
        private const string UiDumpFileName = "ui.txt";

        private string outputDirectory;
        private float nextPollTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            string directory = ReadArgumentValue(Environment.GetCommandLineArgs(), DirectoryArgument);
            if (string.IsNullOrWhiteSpace(directory))
                return;

            GameObject serviceObject = new GameObject(nameof(AppStoreScreenshotAutomation));
            AppStoreScreenshotAutomation automation = serviceObject.AddComponent<AppStoreScreenshotAutomation>();
            automation.outputDirectory = Path.GetFullPath(directory);
            Directory.CreateDirectory(automation.outputDirectory);
            DontDestroyOnLoad(serviceObject);
            Application.runInBackground = true;
            automation.WriteStatus("ready");
        }

        private void Update()
        {
            if (Time.unscaledTime < nextPollTime)
                return;

            nextPollTime = Time.unscaledTime + 0.2f;
            string commandPath = Path.Combine(outputDirectory, CommandFileName);
            if (!File.Exists(commandPath))
                return;

            string command;
            try
            {
                command = File.ReadAllText(commandPath, Encoding.UTF8).Trim();
                File.Delete(commandPath);
            }
            catch (Exception ex)
            {
                WriteStatus("command-read-error: " + ex.Message);
                return;
            }

            ExecuteCommand(command);
        }

        private void ExecuteCommand(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
            {
                WriteStatus("empty-command");
                return;
            }

            string[] parts = command.Split(new[] { '|' }, 3);
            string action = parts[0].Trim().ToLowerInvariant();

            try
            {
                switch (action)
                {
                    case "dump":
                        DumpUi();
                        WriteStatus("dumped");
                        break;
                    case "click":
                        ClickButton(parts.Length > 1 ? parts[1] : string.Empty);
                        break;
                    case "set":
                        SetInput(parts.Length > 1 ? parts[1] : string.Empty, parts.Length > 2 ? parts[2] : string.Empty);
                        break;
                    case "load":
                        LoadScene(parts.Length > 1 ? parts[1] : string.Empty);
                        break;
                    case "capture":
                        StartCoroutine(Capture(parts.Length > 1 ? parts[1] : "screenshot.png"));
                        break;
                    default:
                        WriteStatus("unknown-command: " + action);
                        break;
                }
            }
            catch (Exception ex)
            {
                WriteStatus(action + "-error: " + ex.Message);
            }
        }

        private void DumpUi()
        {
            StringBuilder dump = new StringBuilder();
            dump.AppendLine("scene=" + SceneManager.GetActiveScene().name);
            dump.AppendLine("resolution=" + Screen.width + "x" + Screen.height);

            Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                dump.AppendLine("button|" + button.gameObject.name + "|" + GetButtonLabel(button));
            }

            TMP_InputField[] inputs = FindObjectsByType<TMP_InputField>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < inputs.Length; i++)
            {
                TMP_InputField input = inputs[i];
                string placeholder = input.placeholder is TMP_Text text ? text.text : string.Empty;
                dump.AppendLine("input|" + i + "|" + input.gameObject.name + "|" + placeholder + "|" + input.text);
            }

            File.WriteAllText(Path.Combine(outputDirectory, UiDumpFileName), dump.ToString(), Encoding.UTF8);
        }

        private void ClickButton(string key)
        {
            Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            Button match = buttons.FirstOrDefault(button => Matches(button.gameObject.name, key) || Matches(GetButtonLabel(button), key));
            if (match == null)
            {
                WriteStatus("button-not-found: " + key);
                return;
            }

            match.onClick.Invoke();
            WriteStatus("clicked: " + match.gameObject.name + " | " + GetButtonLabel(match));
        }

        private void SetInput(string key, string value)
        {
            TMP_InputField[] inputs = FindObjectsByType<TMP_InputField>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            TMP_InputField match = null;

            if (int.TryParse(key, out int index) && index >= 0 && index < inputs.Length)
                match = inputs[index];

            match ??= inputs.FirstOrDefault(input =>
                Matches(input.gameObject.name, key) ||
                input.placeholder is TMP_Text placeholder && Matches(placeholder.text, key));

            if (match == null)
            {
                WriteStatus("input-not-found: " + key);
                return;
            }

            match.text = value;
            match.onValueChanged.Invoke(value);
            match.onEndEdit.Invoke(value);
            WriteStatus("set-input: " + match.gameObject.name);
        }

        private void LoadScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                WriteStatus("scene-not-found: " + sceneName);
                return;
            }

            SceneManager.LoadScene(sceneName);
            WriteStatus("loading-scene: " + sceneName);
        }

        private IEnumerator Capture(string fileName)
        {
            yield return new WaitForEndOfFrame();

            string safeFileName = Path.GetFileName(fileName);
            if (!safeFileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                safeFileName += ".png";

            Texture2D texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
            texture.Apply(false, false);

            string path = Path.Combine(outputDirectory, safeFileName);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Destroy(texture);
            WriteStatus("captured: " + path + " " + Screen.width + "x" + Screen.height);
        }

        private static string GetButtonLabel(Button button)
        {
            TMP_Text label = button.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(text => !string.IsNullOrWhiteSpace(text.text));
            if (label != null)
                return label.text.Trim();

            Text legacyLabel = button.GetComponentsInChildren<Text>(true).FirstOrDefault(text => !string.IsNullOrWhiteSpace(text.text));
            return legacyLabel != null ? legacyLabel.text.Trim() : string.Empty;
        }

        private static bool Matches(string value, string key)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   !string.IsNullOrWhiteSpace(key) &&
                   value.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void WriteStatus(string value)
        {
            if (string.IsNullOrWhiteSpace(outputDirectory))
                return;

            File.WriteAllText(
                Path.Combine(outputDirectory, StatusFileName),
                DateTime.UtcNow.ToString("O") + " " + value,
                Encoding.UTF8);
        }

        private static string ReadArgumentValue(string[] args, string name)
        {
            if (args == null)
                return string.Empty;

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }

            return string.Empty;
        }
    }
}
#endif
