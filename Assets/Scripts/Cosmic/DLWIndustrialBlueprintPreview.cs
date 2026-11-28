using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Read-only P0 BOM presentation. It intentionally exposes no production or trade action.</summary>
    internal sealed class DLWIndustrialBlueprintPreview
    {
        private readonly RectTransform parent;
        private readonly Action close;
        private RectTransform frame;
        private TMP_Text status, body;
        private Button[] tabs;
        private int tab;

        internal DLWIndustrialBlueprintPreview(RectTransform parent, Action close)
        {
            this.parent = parent;
            this.close = close;
        }

        internal bool Visible => frame != null && frame.gameObject.activeSelf;

        internal void Show()
        {
            if (frame == null) Build();
            frame.gameObject.SetActive(true);
            frame.SetAsLastSibling();
            Select(0);
        }

        internal void Hide()
        {
            if (frame != null) frame.gameObject.SetActive(false);
        }

        private void Build()
        {
            frame = DLWObjectWindowUi.Frame(parent, "MilitaryCruiserProductionPreview",
                "КРЕЙСЕР · ПРОИЗВОДСТВЕННОЕ ДРЕВО", Close);
            status = DLWObjectWindowUi.Label(frame, "ReadOnlyStatus", "P0 · КАТАЛОГ БЕЗ СЕРВЕРНОГО ЗАКАЗА", 19f,
                new Vector2(.035f, .735f), new Vector2(.965f, .78f));
            status.color = new Color(.63f, .78f, .86f);
            string[] labels = { "ЦЕПОЧКА", "КОМПОНЕНТЫ", "О ВЕРФИ" };
            tabs = new Button[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                int selected = i;
                tabs[i] = DLWObjectWindowUi.Button(frame, "IndustrialTab_" + i, labels[i], () => Select(selected),
                    new Vector2(.035f + .31f * i, .785f), new Vector2(.335f + .31f * i, .875f));
            }
            Image content = new GameObject("IndustrialPreviewContent", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            content.transform.SetParent(frame, false);
            content.color = new Color(.02f, .055f, .075f, .9f);
            content.rectTransform.anchorMin = new Vector2(.035f, .145f);
            content.rectTransform.anchorMax = new Vector2(.965f, .725f);
            content.rectTransform.offsetMin = content.rectTransform.offsetMax = Vector2.zero;
            body = DLWObjectWindowUi.ScrollText(content.rectTransform, "IndustrialPreviewBody", 21f);
            body.alignment = TextAlignmentOptions.TopLeft;
            body.enableAutoSizing = false;
            body.color = new Color(.9f, .94f, .96f);
            frame.gameObject.SetActive(false);
        }

        private void Close()
        {
            Hide();
            close?.Invoke();
        }

        private void Select(int value)
        {
            tab = value;
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].image.color = i == tab ? new Color(.12f, .22f, .27f) : new Color(.05f, .065f, .08f);
            switch (tab)
            {
                case 0: body.text = TreeText(); break;
                case 1: body.text = ComponentsText(); break;
                default: body.text = ShipyardText(); break;
            }
            Canvas.ForceUpdateCanvases();
            ScrollRect scroll = body.GetComponentInParent<ScrollRect>();
            if (scroll != null) { scroll.StopMovement(); scroll.verticalNormalizedPosition = 1f; }
        }

        private static string TreeText()
        {
            var blueprint = DLWIndustrialCatalog.Cruiser;
            var text = new StringBuilder(2200);
            text.AppendLine("<b>ПРЕДПРОСМОТР BOM · " + blueprint.version + "</b>");
            text.AppendLine("Военная верфь Империи, сектор 4. Количества, резервы, ETA и прогресс намеренно не показаны: свежего server snapshot пока нет.");
            text.AppendLine();
            text.AppendLine("<b>МАТЕРИАЛЫ → УЗЛЫ → КОРПУС</b>");
            foreach (string stage in blueprint.stages)
            {
                text.AppendLine("<color=#DAB35E>" + stage.ToUpperInvariant() + "</color>");
                foreach (string componentId in blueprint.componentIds)
                {
                    var component = DLWIndustrialCatalog.FindComponent(componentId);
                    if (component.stage != stage) continue;
                    text.Append("  • ").Append(component.title).Append(" ← ");
                    AppendMaterials(text, component.materialIds);
                    text.AppendLine();
                }
            }
            text.AppendLine();
            text.AppendLine("Финальная приёмка и появление корабля станут доступны только после server-authoritative проекта, поставок и receipts.");
            return text.ToString();
        }

        private static string ComponentsText()
        {
            var text = new StringBuilder(2200);
            text.AppendLine("<b>УЗЛЫ КРЕЙСЕРА</b>");
            foreach (string componentId in DLWIndustrialCatalog.Cruiser.componentIds)
            {
                var component = DLWIndustrialCatalog.FindComponent(componentId);
                text.AppendLine("<color=#DAB35E>" + component.title + "</color>");
                text.AppendLine(component.description);
                text.Append("Материалы: ");
                AppendMaterials(text, component.materialIds);
                text.AppendLine().AppendLine();
            }
            return text.ToString();
        }

        private static string ShipyardText()
        {
            var ark = DLWIndustrialCatalog.ArkBuildProfile;
            return "<b>ВОЕННАЯ ВЕРФЬ ИМПЕРИИ · СЕКТОР 4</b>\n\n" +
                "Эта витрина относится к финальной сборке пяти военных корпусов. «Аурион» в секторе 11 производит гражданские и промышленные компоненты, но не является местом финальной сборки крейсера.\n\n" +
                "Сейчас это P0-предпросмотр схемы: он не создаёт заказ, не резервирует склад, не меняет цены, не покупает и не продаёт товары. После серверной реализации здесь появятся только подтверждённые сервером поставки, стадия, ETA и действия проекта.\n\n" +
                "<b>КОВЧЕГ · ЗАБЛОКИРОВАННЫЙ " + ark.technologyTier + " ВЕРШИННЫЙ МЕГАПРОЕКТ</b>\n" +
                "Мегапроект всей династии: не разблокирован и не принадлежит одному персонажу.\n\n" +
                TechnologyText(ark) + "\n" + ProfessionText(ark) + "\n" +
                "Это строительный допуск династии, а не требования к пилоту или экипажу из каталога корпуса.\n\n" +
                "Источник презентационных данных: " + DLWIndustrialCatalog.Version + ".";
        }

        private static string TechnologyText(DLWIndustrialCatalog.BuildProfile ark)
        {
            var text = new StringBuilder("<b>ТЕХНОЛОГИИ ПРОИЗВОДСТВА · " + ark.technologyTier + "</b>\n");
            foreach (var gate in ark.technologyGates)
                text.Append("• ").Append(gate.title).Append(" <color=#7895A2>[" + gate.id + "]</color>\n");
            return text.ToString();
        }

        private static string ProfessionText(DLWIndustrialCatalog.BuildProfile ark)
        {
            var text = new StringBuilder("<b>ПРОФЕССИИ СТРОИТЕЛЬСТВА 90.00–100.00</b>\n");
            foreach (var requirement in ark.productionProfessionRequirements)
                text.Append("• ").Append(requirement.title).Append(" <color=#DAB35E>")
                    .Append(requirement.minimumLevel.ToString("F2", CultureInfo.InvariantCulture))
                    .Append("</color> <color=#7895A2>[" + requirement.skillId + "]</color>\n");
            return text.ToString();
        }

        private static void AppendMaterials(StringBuilder text, string[] materialIds)
        {
            for (int i = 0; i < materialIds.Length; i++)
            {
                if (i > 0) text.Append(", ");
                text.Append(DLWIndustrialCatalog.FindResource(materialIds[i]).title);
            }
        }
    }
}
