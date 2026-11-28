#if UNITY_EDITOR
using System;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Regression: a quest-marker entry must not depend on a previous conversation visit.
public static class DLWContactIdentityCheck
{
    public static void Run()
    {
        Type runtime = Type.GetType("MahjongGame.Cosmic.DLWMissingChildQuest, Assembly-CSharp", true);
        Type stepType = runtime.GetNestedType("Step", BindingFlags.NonPublic);
        MethodInfo refresh = runtime.GetMethod("RefreshSlumsContactIdentity", BindingFlags.Instance | BindingFlags.NonPublic);
        var root = new GameObject("ContactIdentityCheck", typeof(RectTransform));
        try
        {
            Component controller = root.AddComponent(runtime);
            var contact = new GameObject("Contact", typeof(RectTransform)).GetComponent<RectTransform>();
            contact.SetParent(root.transform, false);
            TextMeshProUGUI title = Label(contact, "Title");
            TextMeshProUGUI name = Label(contact, "SpeakerName");
            TextMeshProUGUI role = Label(contact, "SpeakerRole");
            var picture = new GameObject("PictureWindow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            picture.transform.SetParent(contact, false);
            Set("portrait", picture);
            Set("speakerName", name);
            Set("speakerRole", role);
            Set("slumsContactWindow", contact);
            Check("SpyGuildStation", "male_17", "dlw_npc_lev_ordan_v1");
            Check("SlumsHive01", "female_11", "dlw_npc_rada_kel_slums_v1");
            Check("SlumsHive02", "male_16", "dlw_npc_sem_kel_slums_v1");
            Check("SlumsHive03", "female_12", "dlw_npc_asya_kel_slums_v2");
            Check("ThievesGuildStation", "female_13", "dlw_npc_mira_sevin_v1");
            Check("MissingPortrait", "", null);
            Debug.Log("[DLWContactIdentityCheck] PASS: five NPC identities/resources without prior conversation; missing portrait hidden.");

            void Set(string field, object value) => runtime.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(controller, value);
            void Check(string station, string portrait, string expected)
            {
                object step = Activator.CreateInstance(stepType, true);
                stepType.GetField("station").SetValue(step, station);
                stepType.GetField("portrait").SetValue(step, portrait);
                stepType.GetField("name").SetValue(step, "Fallback NPC");
                Set("slumsStationStep", step);
                picture.sprite = null;
                picture.enabled = true;
                name.text = role.text = title.text = "";
                refresh.Invoke(controller, null);
                if (string.IsNullOrWhiteSpace(name.text) || string.IsNullOrWhiteSpace(role.text) || title.text != name.text)
                    throw new InvalidOperationException("Missing contact identity: " + station);
                if (expected == null ? picture.enabled : !picture.enabled || picture.sprite == null || picture.sprite.name != expected)
                    throw new InvalidOperationException("Invalid portrait: " + station);
                if (expected != null)
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Resources/DynastyLegacy/" + expected + ".png");
                    if (importer.spriteImportMode != SpriteImportMode.Single)
                        throw new InvalidOperationException("NPC portrait must be a single sprite: " + station);
                }
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static TextMeshProUGUI Label(Transform parent, string name)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        return label;
    }
}
#endif
