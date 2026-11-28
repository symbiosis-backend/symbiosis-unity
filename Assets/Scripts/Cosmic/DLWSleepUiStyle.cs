using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWSleepUiStyle
    {
        internal static void Panel(Image image)
        {
            image.overrideSprite=null;
            DLWPhoneHudStyle.Round(image,24f,new Color(.49f,.35f,.21f,.85f));
            image.color=new Color(.055f,.042f,.031f,.94f);
            image.raycastTarget=false;
            if(!image.TryGetComponent<DLWSleepMetalSurface>(out _))image.gameObject.AddComponent<DLWSleepMetalSurface>();
            Accent(image.transform,"TopGlint",new Vector2(.035f,.992f),new Vector2(.965f,.997f),new Color(.82f,.63f,.35f,.35f));
            Accent(image.transform,"HeaderDivider",new Vector2(.07f,.84f),new Vector2(.93f,.842f),new Color(.63f,.46f,.26f,.28f));
        }
        internal static void Button(Button button)
        {
            DLWPhoneHudStyle.StationButton(button);
            button.image.overrideSprite=null;
            DLWPhoneHudStyle.Round(button.image,18f,new Color(.64f,.46f,.27f,.9f));
            button.image.color=new Color(.095f,.070f,.048f,.98f);
            if(!button.TryGetComponent<DLWSleepMetalSurface>(out _))button.gameObject.AddComponent<DLWSleepMetalSurface>();
            var label=button.GetComponentInChildren<TMP_Text>();
            label.color=new Color(.96f,.90f,.77f);
            label.richText=true;
            label.fontSizeMax=34f;label.fontSizeMin=24f;
            label.margin=new Vector4(20f,6f,20f,6f);
            label.textWrappingMode=TextWrappingModes.Normal;
        }
        private static void Accent(Transform parent,string name,Vector2 min,Vector2 max,Color tint)
        {
            if(parent.Find(name)!=null)return;
            var line=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            line.transform.SetParent(parent,false);
            DLWMarketUi.SetAnchors(line.rectTransform,min,max);
            line.color=tint;line.raycastTarget=false;
        }
        internal static string Highlight(string text,bool highlightImportant=true)
        {
            if(string.IsNullOrEmpty(text))return text;
            const string names=@"Рада(?: Кель)?|Rada(?: Kel)?|Сем(?: Кель)?|Sem(?: Kel)?|Ася(?: Кель)?|Asya(?: Kel)?|Миран(?: Сар)?|Miran(?: Sar)?|Керем(?: Вар)?|Kerem(?: Var)?|Иллар(?: Век)?|Illar(?: Vek)?|Орхан(?: Кес)?|Orhan(?: Kes)?|Бобо(?: Тюк)?|Bobo(?: Tyuk)?|Лев(?: Ордан)?|Lev(?: Ordan)?|Мира(?: Севин)?|Mira(?: Sevin)?|Век Ранн|Vek Rann|Тесса(?: Дорн)?|Tessa(?: Dorn)?|Орен(?: Вальт)?|Oren(?: Valt)?|Рен(?: Тар)?|Ren(?: Tar)?|Лина(?: Восс)?|Lina(?: Voss)?|Лис Теней|Shadow Fox|Тёплый контур|Warm Circuit|Sıcak Devre|Wärmekreis|Последний свет|Last Light|Son Işık|Letztes Licht|Медная Башня|Copper Tower|Bakır Kule|Kupferturm|Слепой маяк|Blind Beacon|Kör Fener|Blinder Leuchtturm|Глухой шлюз|Deaf Gate|Sağır Geçit|Taubes Tor";
            const string important=@"приёмн\w* сестр\w*|родные брат и сестра|adopted sister|adoptive sister|evlatlık kız kardeş\w*|Adoptivschwester|три жилых улья|водяной лёд|очищенную техническую воду|water ice|purified technical water|su buzu|arıtılmış teknik su|Wassereis|aufbereitetes technisches Wasser|магнитный сепаратор|magnetic separator|manyetik ayırıcı|Magnetabscheider|ремонтный комплект|repair kit|onarım kiti|Reparatursatz|\+3 SOL";
            if(highlightImportant)text=Regex.Replace(text,@"(?<![\p{L}\p{N}])(?:"+important+@")(?![\p{L}\p{N}])",m=>"<color=#86D99B>"+m.Value+"</color>",RegexOptions.IgnoreCase);
            return Regex.Replace(text,@"(?<![\p{L}\p{N}])(?:"+names+@")(?![\p{L}\p{N}])",m=>"<color=#E8BD62>"+m.Value+"</color>",RegexOptions.IgnoreCase);
        }
    }
}
