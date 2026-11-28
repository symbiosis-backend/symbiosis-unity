using MahjongGame;

namespace MahjongGame.Content
{
    /// <summary>Maps the remote-content UI to the shared game localization catalog.</summary>
    internal static class RemoteContentLocalization
    {
        public static string Text(RemoteContentText text)
        {
            switch (text)
            {
                case RemoteContentText.Title: return GameLocalization.Text("remote_content.title");
                case RemoteContentText.Preparing: return GameLocalization.Text("remote_content.preparing");
                case RemoteContentText.Downloading: return GameLocalization.Text("remote_content.downloading");
                case RemoteContentText.Retry: return GameLocalization.Text("remote_content.retry");
                case RemoteContentText.Error: return GameLocalization.Text("remote_content.error");
                case RemoteContentText.UnknownSize: return GameLocalization.Text("remote_content.unknown_size");
                case RemoteContentText.Remaining: return GameLocalization.Text("remote_content.remaining");
                case RemoteContentText.GateTitle: return GameLocalization.Text("remote_content.gate_title");
                case RemoteContentText.Initializing: return GameLocalization.Text("remote_content.initializing");
                case RemoteContentText.LoadingCatalog: return GameLocalization.Text("remote_content.loading_catalog");
                case RemoteContentText.Preloading: return GameLocalization.Text("remote_content.preloading");
                case RemoteContentText.ClearingCache: return GameLocalization.Text("remote_content.clearing_cache");
                default: return GameLocalization.Text("remote_content.error");
            }
        }

        public static string EstimatingTime()
        {
            switch (AppSettings.I != null ? AppSettings.I.Language : GameLanguage.English)
            {
                case GameLanguage.Russian: return "Оцениваем время…";
                case GameLanguage.Turkish: return "Süre hesaplanıyor…";
                case GameLanguage.German: return "Zeit wird geschätzt…";
                default: return "Estimating time…";
            }
        }
    }

    internal enum RemoteContentText { Title, Preparing, Downloading, Retry, Error, UnknownSize, Remaining, GateTitle, Initializing, LoadingCatalog, Preloading, ClearingCache }
}
