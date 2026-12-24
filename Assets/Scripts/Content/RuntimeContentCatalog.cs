using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    [CreateAssetMenu(fileName = "RuntimeContentCatalog", menuName = "Overlay Heroes/Runtime Content Catalog")]
    public sealed class RuntimeContentCatalog : ScriptableObject
    {
        public PanelSettings panelSettings;
        public VisualTreeAsset actorStatus;
        public VisualTreeAsset dialogue;
        public VisualTreeAsset dismissHero;
        public VisualTreeAsset enemyDetail;
        public VisualTreeAsset enemyMenu;
        public VisualTreeAsset heroActions;
        public VisualTreeAsset heroDetail;
        public VisualTreeAsset hud;
        public VisualTreeAsset recruitMenu;
        public VisualTreeAsset settings;
        public VisualTreeAsset tarotDetail;
        public VisualTreeAsset tarotMenu;
        public GameSettingsSO defaultSettings;
        public RecruitList recruits;
        public ItemCatalogAsset items;
        public ItemDropSettings itemDropSettings = new ItemDropSettings();
        public Sprite[] itemRaritySlots;
        public Sprite emptyItemSlot;
        public GameObject damageNumberPrefab;
        public VisualFXSettingsSO visualFxSettings;
        public GameModeModuleAsset campaignModule;
        public List<ZoneSO> zones = new List<ZoneSO>();

        public VisualTreeAsset GetUi(string name)
        {
            switch (name)
            {
                case "ActorStatus": return actorStatus;
                case "Dialogue": return dialogue;
                case "DismissHero": return dismissHero;
                case "EnemyDetail": return enemyDetail;
                case "EnemyMenu": return enemyMenu;
                case "HeroActions": return heroActions;
                case "HeroDetail": return heroDetail;
                case "Hud": return hud;
                case "RecruitMenu": return recruitMenu;
                case "Settings": return settings;
                case "TarotDetail": return tarotDetail;
                case "TarotMenu": return tarotMenu;
                default: return null;
            }
        }
    }

    public static class RuntimeAssets
    {
        static RuntimeContentCatalog catalog;
        public static RuntimeContentCatalog Catalog => catalog != null
            ? catalog
            : catalog = Resources.Load<RuntimeContentCatalog>(nameof(RuntimeContentCatalog));
    }
}
