using System.Collections.Generic;
using OverlayHeroes.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    internal static class StatDisplay
    {
        internal static void ShowAttributes(VisualElement parent, Attributes values)
        {
            parent.Clear();
            foreach (AttributeList attribute in Attributes.Kinds)
                Add(parent, attribute.ToString(), values[attribute].ToString(), AttributeHelp(attribute),
                    "actor-detail-" + attribute.ToString().ToLowerInvariant());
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
            yield return ("Health", $"{s.s_MaximumHealth:0.##}", "Maximum health. The actor dies when health reaches zero.", "health");
            yield return ("HP regen", $"{s.s_HealthRegeneration:0.##}/s", "Health restored each second while regenerating.", "health_regeneration");
            yield return ("Stamina", $"{s.s_MaximumStamina:0.##}", "Maximum stamina available for ability costs.", "stamina");
            yield return ("Stamina regen", $"{s.s_StaminaRegeneration:0.##}/s", "Base stamina restored per second. Recovery changes the rate.", "stamina_regeneration");
            yield return ("Attack Power", $"{s.s_AttackDamage:0.##}×", "Multiplier for abilities that select Attack Power.", "attack_power");
            yield return ("Arcane Power", $"{s.s_ArcaneEfficiency:0.##}×", "Multiplier for abilities that select Arcane Power.", "arcane_power");
            yield return ("Holy Power", $"{s.s_HolyPower:0.##}×", "Multiplier for abilities that select Holy Power.", "holy_power");
            yield return ("Alchemy Power", $"{s.s_AlchemyEfficiency:0.##}×", "Multiplier for abilities that select Alchemy Power.", "alchemy_power");
            yield return ("Healing Power", $"{s.s_MiracleEfficiency:0.##}×", "Multiplier on healing received.", "healing_power");
            yield return ("Speed", $"{s.s_AttackSpeed:0.##}×", "Shortens the scaled part of action intervals and cooldowns. Approaches 3×.", "speed");
            yield return ("Crit", s.s_CriticalChance.ToString("0.##%"), "Chance for a critical hit when the ability can crit. Approaches 80%.", "critical_chance");
            yield return ("Crit damage", $"{s.s_CriticalDamageMultiplier:0.##}×", "Damage multiplier when an attack crits. Capped at 3×.", "critical_damage");
            yield return ("Dodge", s.s_DodgeChance.ToString("0.##%"), "Chance to avoid a dodgeable effect. Approaches 80%.", "dodge_chance");
            yield return ( "Discovery", s.s_ItemDropChance.ToString("0.##%"), "Chance of an item or extra Essence on an enemy kill credited to this actor.", "discovery");
            yield return Resistance("Armor", s.s_PhysicalResistance, "physical");
            yield return Resistance("Arcane resist", s.s_ArcaneResistance, "arcane");
            yield return Resistance("Holy resist", s.s_MiracleResistance, "holy");
            yield return Resistance("Poison resist", s.s_ResistancePoison, "poison", true);
            yield return Resistance("Freeze resist", s.s_ResistanceFreeze, "freeze", true);
            yield return Resistance("Curse resist", s.s_ResistanceCurse, "curse", true);
            yield return Resistance("Bleed resist", s.s_ResistanceBleed, "bleed", true);
        }

        private static (string, string, string, string) Resistance(string name, float rating, string type, bool status = false) =>
            (name, $"{rating:0.##} ({StatCurves.DamageReduction(rating):0.#%})",
                $"Reduces {type} damage by {StatCurves.DamageReduction(rating):0.##%}." +
                (status ? $" Reduces initial buildup by {StatCurves.BuildupReduction(rating):0.##%}." : ""),
                type == "physical" ? "armor" : type + "_resistance");

        internal static void ShowStats(VisualElement parent, ActorStats values)
        {
            parent.Clear();
            foreach (var row in Rows(values))
                Add(parent, row.Name, row.Value, row.Help, "actor-modifier-" + row.Icon);
        }

        private static void Add(VisualElement parent, string name, string value, string help, string iconClass)
        {
            var row = ActorDetailDisplay.CreateValueRow(name, value, iconClass);
            AddTooltip(row, () => help);
            parent.Add(row);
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
}
