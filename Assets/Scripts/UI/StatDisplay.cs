using System.Collections.Generic;
using OverlayHeroes.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    internal static class StatDisplay
    {
        internal static void ShowAttributes(VisualElement parent, Attributes values, CombatantState state = null)
        {
            parent.Clear();
            if (values == null)
                return;

            foreach (AttributeList attribute in Attributes.Kinds)
            {
                string name = attribute.ToString();
                var target = System.Enum.Parse<CombatStat>(name);
                float baseline = values[attribute];
                float value = state?.Modifiers.Evaluate(target, baseline) ?? baseline;
                var totals = state?.Modifiers.GetTotals(target, baseline) ?? ModifierTotals.Neutral;
                Add(parent, name, $"{value:0.##}", AttributeHelp(attribute),
                    "actor-detail-" + name.ToLowerInvariant(), totals);
            }
        }

        internal static string AttributeHelp(AttributeList attribute) => attribute switch
        {
            AttributeList.Vitality => "Increases maximum health and health regenerated per second.",
            AttributeList.Strength => "Increases Attack Power and Armor.",
            AttributeList.Dexterity => "Increases attack speed and dodge chance.",
            AttributeList.Intelligence => "Increases Arcane Power and arcane resistance.",
            AttributeList.Faith => "Increases Holy Power, healing received, and holy resistance.",
            AttributeList.Endurance => "Increases maximum stamina and stamina regenerated per second.",
            AttributeList.Willpower => "Increases Alchemy Power, health regeneration, and arcane and holy resistance.",
            AttributeList.Constitution => "Increases poison, freeze, curse, and bleed resistance.",
            AttributeList.Luck => "Increases critical hit chance, dodge chance, and Discovery.",
            _ => string.Empty
        };

        internal static IEnumerable<(string Name, string Value, string Help, string Icon)> Rows(ActorStats s)
        {
            foreach (var row in StatRows(s))
                yield return (row.Name, row.Value, row.Help, row.Icon);
        }

        private static IEnumerable<(string Name, string Value, string Help, string Icon, CombatStat Stat)> StatRows(ActorStats s)
        {
            yield return ("Health", $"{s.s_MaximumHealth:0.##}", "Maximum health. The actor dies when health reaches zero.", "health", CombatStat.MaximumHealth);
            yield return ("HP regen", $"{s.s_HealthRegeneration:0.##}/s", "Health restored each second while regenerating.", "health_regeneration", CombatStat.HealthRegeneration);
            yield return ("Stamina", $"{s.s_MaximumStamina:0.##}", "Maximum stamina available for ability costs.", "stamina", CombatStat.MaximumStamina);
            yield return ("Stamina regen", $"{s.s_StaminaRegeneration:0.##}/s", "Base stamina restored per second. Recovery changes the rate.", "stamina_regeneration", CombatStat.StaminaRegeneration);
            yield return ("Attack Power", $"{s.s_AttackDamage:0.##}×", "Multiplier for abilities that select Attack Power.", "attack_power", CombatStat.AttackDamage);
            yield return ("Arcane Power", $"{s.s_ArcaneEfficiency:0.##}×", "Multiplier for abilities that select Arcane Power.", "arcane_power", CombatStat.ArcanePower);
            yield return ("Holy Power", $"{s.s_HolyPower:0.##}×", "Multiplier for abilities that select Holy Power.", "holy_power", CombatStat.HolyPower);
            yield return ("Alchemy Power", $"{s.s_AlchemyEfficiency:0.##}×", "Multiplier for abilities that select Alchemy Power.", "alchemy_power", CombatStat.AlchemyEfficiency);
            yield return ("Healing Power", $"{s.s_MiracleEfficiency:0.##}×", "Multiplier on healing received.", "healing_power", CombatStat.HealingEfficiency);
            yield return ("Speed", $"{s.s_AttackSpeed:0.##}×", "Shortens the scaled part of action intervals and cooldowns. Approaches 3×.", "speed", CombatStat.AttackSpeed);
            yield return ("Crit", s.s_CriticalChance.ToString("0.##%"), "Chance for a critical hit when the ability can crit. Approaches 80%.", "critical_chance", CombatStat.CriticalChance);
            yield return ("Crit damage", $"{s.s_CriticalDamageMultiplier:0.##}×", "Damage multiplier when an attack crits. Capped at 3×.", "critical_damage", CombatStat.CriticalDamage);
            yield return ("Dodge", s.s_DodgeChance.ToString("0.##%"), "Chance to avoid a dodgeable effect. Approaches 80%.", "dodge_chance", CombatStat.DodgeChance);
            yield return ( "Discovery", s.s_ItemDropChance.ToString("0.##%"), "Chance of extra Essence on a credited kill. Item drops add scaled Discovery to a base chance.", "discovery", CombatStat.Discovery);
            yield return Resistance("Armor", s.s_PhysicalResistance, "physical", CombatStat.PhysicalResistance);
            yield return Resistance("Arcane resist", s.s_ArcaneResistance, "arcane", CombatStat.ArcaneResistance);
            yield return Resistance("Holy resist", s.s_MiracleResistance, "holy", CombatStat.HolyResistance);
            yield return Resistance("Poison resist", s.s_ResistancePoison, "poison", CombatStat.PoisonResistance, true);
            yield return Resistance("Freeze resist", s.s_ResistanceFreeze, "freeze", CombatStat.FreezeResistance, true);
            yield return Resistance("Curse resist", s.s_ResistanceCurse, "curse", CombatStat.CurseResistance, true);
            yield return Resistance("Bleed resist", s.s_ResistanceBleed, "bleed", CombatStat.BleedResistance, true);
        }

        private static (string, string, string, string, CombatStat) Resistance(string name, float rating, string type, CombatStat stat, bool status = false) =>
            (name, $"{rating:0.##} ({StatCurves.DamageReduction(rating):0.#%})",
                $"Reduces {type} damage by {StatCurves.DamageReduction(rating):0.##%}." +
                (status ? $" Reduces initial buildup by {StatCurves.BuildupReduction(rating):0.##%}." : ""),
                type == "physical" ? "armor" : type + "_resistance", stat);

        internal static void ShowStats(VisualElement parent, ActorStats values, CombatantState state = null)
        {
            parent.Clear();
            foreach (var row in StatRows(values))
            {
                var totals = state?.GetModifierTotals(row.Stat) ?? ModifierTotals.Neutral;
                bool percentage = row.Stat is CombatStat.CriticalChance or CombatStat.DodgeChance or CombatStat.Discovery;
                Add(parent, row.Name, row.Value, row.Help, "actor-modifier-" + row.Icon, totals, percentage);
            }
        }

        private static void Add(VisualElement parent, string name, string value, string help, string iconClass,
            ModifierTotals totals, bool percentage = false)
        {
            string buff = FormatModifier(totals.BuffAdd, totals.BuffMultiplier, percentage, Constants.ACTOR_INSPECT_BUFF_TEXT_COLOR);
            string debuff = FormatModifier(totals.DebuffAdd, totals.DebuffMultiplier, percentage, Constants.ACTOR_INSPECT_DEBUFF_TEXT_COLOR);
            ModifierDirection directions = ModifierDirection.None;
            if (buff.Length > 0)
                directions |= ModifierDirection.Buff;
            if (debuff.Length > 0)
                directions |= ModifierDirection.Debuff;

            string displayValue = directions == ModifierDirection.None ? value : value + " " + buff + debuff;
            var row = ActorDetailDisplay.CreateValueRow(name, displayValue, iconClass, directions);
            var label = row.Q<Label>(className: "actor-detail-row-value");
            AddTooltip(row, () => label.isElided ? displayValue + "\n" + help : help);
            parent.Add(row);
        }

        private static string FormatModifier(float additive, float multiplier, bool percentage, string color)
        {
            string amount = additive == 0f ? "" : additive.ToString(percentage ? "+0.##%;-0.##%" : "+0.##;-0.##");
            string factor = multiplier == 1f ? "" : (multiplier - 1f).ToString("+0.##%;-0.##%");
            if (amount.Length == 0 && factor.Length == 0)
                return "";

            string separator = amount.Length > 0 && factor.Length > 0 ? ", " : "";
            return $"(<color={color}>{amount}{separator}{factor}</color>)";
        }

        internal static void AddTooltip(VisualElement element, System.Func<string> content)
        {
            Label tip = null;
            void Hide()
            {
                tip?.RemoveFromHierarchy();
                tip = null;
            }

            element.RegisterCallback<PointerEnterEvent>(evt =>
            {
                Hide();
                string message = content();
                if (string.IsNullOrEmpty(message))
                    return;
                VisualElement panel = element.panel.visualTree;
                tip = new Label(message) { pickingMode = PickingMode.Ignore };
                tip.style.backgroundColor = new Color(.14f, .09f, .06f);
                tip.style.color = new Color(.96f, .90f, .75f);
                tip.style.paddingTop = tip.style.paddingBottom = 6;
                tip.style.paddingLeft = tip.style.paddingRight = 8;
                tip.style.position = Position.Absolute;
                tip.style.width = 250;
                tip.style.whiteSpace = WhiteSpace.Normal;
                tip.style.left = Mathf.Max(0f, Mathf.Min(evt.position.x + 12f, panel.layout.width - 250f));
                tip.style.bottom = Mathf.Max(0f, panel.layout.height - evt.position.y + 6f);
                panel.Add(tip);
            });
            element.RegisterCallback<PointerLeaveEvent>(_ => Hide());
            element.RegisterCallback<DetachFromPanelEvent>(_ => Hide());
        }
    }

    internal sealed class ActorDetailStats
    {
        private readonly VisualElement attributes;
        private readonly VisualElement stats;
        private CombatantState previousState;
        private uint modifierVersion;
        private uint baseStatsVersion;

        internal ActorDetailStats(VisualElement attributes, VisualElement stats)
        {
            this.attributes = attributes;
            this.stats = stats;
        }

        internal void Refresh(Actor actor, bool force = false)
        {
            CombatantState state = actor.CombatantState;
            if (!force && state == previousState && (state == null ||
                (modifierVersion == state.Modifiers.Version && baseStatsVersion == state.BaseStatsVersion)))
                return;

            previousState = state;
            modifierVersion = state?.Modifiers.Version ?? 0;
            baseStatsVersion = state?.BaseStatsVersion ?? 0;
            StatDisplay.ShowAttributes(attributes, actor.GetAttributes(), state);
            StatDisplay.ShowStats(stats, actor.GetCurrentStats(), state);
        }
    }
}
