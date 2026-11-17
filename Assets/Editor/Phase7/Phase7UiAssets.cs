using System.Linq;
using OverlayHeroes.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Editor
{
    [InitializeOnLoad]
    static class Phase7UiAssets
    {
        const string PanelPath = "Assets/Resources/UI Toolkit/OverlayPanelSettings.asset";
        const string CatalogPath = "Assets/Resources/RuntimeContentCatalog.asset";
        const string RecruitPath = "Assets/Resources/RecruitList.asset";

        static Phase7UiAssets() => EditorApplication.delayCall += Build;

        [MenuItem("Tools/Overlay Heroes/Rebuild Runtime Catalog")]
        public static void Build()
        {
            PanelSettings panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, PanelPath);
            }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Resources/UI Toolkit/OverlayTheme.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);

            RecruitList recruits = AssetDatabase.LoadAssetAtPath<RecruitList>(RecruitPath);
            if (recruits == null)
            {
                recruits = ScriptableObject.CreateInstance<RecruitList>();
                AssetDatabase.CreateAsset(recruits, RecruitPath);
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/Prefabs/Heroes/FinalHeroes" }))
                    recruits.AddHeroPrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            RuntimeContentCatalog catalog = AssetDatabase.LoadAssetAtPath<RuntimeContentCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<RuntimeContentCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.panelSettings = panel;
            catalog.actorStatus = Ui("ActorStatus"); catalog.dialogue = Ui("Dialogue");
            catalog.dismissHero = Ui("DismissHero"); catalog.enemyDetail = Ui("EnemyDetail");
            catalog.enemyMenu = Ui("EnemyMenu"); catalog.heroActions = Ui("HeroActions");
            catalog.heroDetail = Ui("HeroDetail"); catalog.hud = Ui("Hud");
            catalog.recruitMenu = Ui("RecruitMenu"); catalog.settings = Ui("Settings");
            catalog.tarotDetail = Ui("TarotDetail"); catalog.tarotMenu = Ui("TarotMenu");
            catalog.defaultSettings = AssetDatabase.LoadAssetAtPath<GameSettingsSO>("Assets/Resources/Settings/GameSettings.asset");
            catalog.recruits = recruits;
            catalog.damageNumberPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/DamageNumber.prefab");
            catalog.visualFxSettings = AssetDatabase.LoadAssetAtPath<VisualFXSettingsSO>("Assets/Resources/Settings/VisualFXSettings.asset");
            catalog.zones = AssetDatabase.FindAssets("t:ZoneSO", new[] { "Assets/Resources/Levels/Zones" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<ZoneSO>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(zone => zone != null).OrderBy(zone => zone.ZoneOrder).ToList();

            EditorUtility.SetDirty(panel);
            EditorUtility.SetDirty(recruits);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        static VisualTreeAsset Ui(string name) => AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"Assets/Resources/UI Toolkit/{name}.uxml");
    }
}
