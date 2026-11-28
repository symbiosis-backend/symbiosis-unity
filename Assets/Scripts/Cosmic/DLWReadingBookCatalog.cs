using System;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal static class DLWReadingBookCatalog
    {
        [Serializable] internal sealed class LocalText
        {
            public string ru,en,tr,de;
            internal string Value => AppSettings.I==null?ru:AppSettings.I.Language==GameLanguage.Russian?ru:
                AppSettings.I.Language==GameLanguage.German?de:AppSettings.I.Language==GameLanguage.Turkish?tr:en;
        }
        [Serializable] internal sealed class Page {public LocalText title,body;}
        [Serializable] internal sealed class Book {public string id;public LocalText title;public Page[] pages;}
        private static Book current;
        internal static Book Current
        {
            get
            {
                if(current==null)
                {
                    var asset=global::DownloadedResources.Load<TextAsset>("DynastyLegacy/Books/sector34_lore_v1");
                    if(asset!=null)current=JsonUtility.FromJson<Book>(asset.text);
                }
                return current;
            }
        }
    }
}
