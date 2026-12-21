using OverlayHeroes.Combat;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    internal sealed class ActorModifierGrid
    {
        private const int IconsPerRow = 4;

        private static readonly (CombatStat Stat, string Icon)[] Icons =
        {
            (CombatStat.HealthRegeneration, "health_regeneration"),
            (CombatStat.StaminaRegeneration, "stamina_regeneration"),
            (CombatStat.AttackDamage, "attack_power"),
            (CombatStat.ArcanePower, "arcane_power"),
            (CombatStat.HolyPower, "holy_power"),
            (CombatStat.AlchemyEfficiency, "alchemy_power"),
            (CombatStat.HealingEfficiency, "healing_power"),
            (CombatStat.AttackSpeed, "speed"),
            (CombatStat.CriticalChance, "critical_chance"),
            (CombatStat.CriticalDamage, "critical_damage"),
            (CombatStat.DodgeChance, "dodge_chance"),
            (CombatStat.Discovery, "discovery"),
            (CombatStat.PhysicalResistance, "armor"),
            (CombatStat.ArcaneResistance, "arcane_resistance"),
            (CombatStat.HolyResistance, "holy_resistance"),
            (CombatStat.PoisonResistance, "poison_resistance"),
            (CombatStat.FreezeResistance, "freeze_resistance"),
            (CombatStat.CurseResistance, "curse_resistance"),
            (CombatStat.BleedResistance, "bleed_resistance")
        };

        private readonly VisualElement container;
        private readonly VisualElement[] rows = new VisualElement[(Icons.Length + IconsPerRow - 1) / IconsPerRow];
        private readonly (VisualElement Icon, VisualElement Buff, VisualElement Debuff)[] tiles =
            new (VisualElement, VisualElement, VisualElement)[Icons.Length];
        private CombatantState previousState;
        private uint modifierVersion;
        private uint baseStatsVersion;

        internal ActorModifierGrid(VisualElement container)
        {
            this.container = container;
            for (int index = 0; index < rows.Length; index++)
            {
                rows[index] = Element("actor-modifier-row");
                container.Add(rows[index]);
            }
        }

        internal void Update(CombatantState state)
        {
            if (state == previousState && (state == null ||
                (modifierVersion == state.Modifiers.Version && baseStatsVersion == state.BaseStatsVersion)))
                return;

            previousState = state;
            modifierVersion = state?.Modifiers.Version ?? 0;
            baseStatsVersion = state?.BaseStatsVersion ?? 0;
            foreach (VisualElement row in rows)
                row.Clear();

            int visibleCount = 0;
            for (int index = 0; state != null && index < Icons.Length; index++)
            {
                ModifierDirection directions = state.GetModifierDirections(Icons[index].Stat);
                if (directions == ModifierDirection.None)
                    continue;

                var tile = tiles[index];
                if (tile.Icon == null)
                {
                    tile = (Element("actor-modifier-icon"), Element("actor-modifier-buff"), Element("actor-modifier-debuff"));
                    tile.Icon.AddToClassList("actor-modifier-" + Icons[index].Icon);
                    tile.Icon.Add(tile.Buff);
                    tile.Icon.Add(tile.Debuff);
                    tiles[index] = tile;
                }

                ToolkitView.SetVisible(tile.Buff, (directions & ModifierDirection.Buff) != 0);
                ToolkitView.SetVisible(tile.Debuff, (directions & ModifierDirection.Debuff) != 0);
                rows[visibleCount / IconsPerRow].Add(tile.Icon);
                visibleCount++;
            }

            for (int index = 0; index < rows.Length; index++)
                ToolkitView.SetVisible(rows[index], index * IconsPerRow < visibleCount);
            ToolkitView.SetVisible(container, visibleCount > 0);
        }

        private static VisualElement Element(string className)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(className);
            return element;
        }
    }
}
