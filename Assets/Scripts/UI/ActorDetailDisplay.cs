using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using OverlayHeroes.Combat;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    internal static class ActorDetailDisplay
    {
        internal static void BindTabs(VisualElement root)
        {
            string[] names = { "abilities", "attributes", "stats" };
            var tabs = names.Select(name => root.Q<Button>(name + "Tab")).ToArray();
            var pages = names.Select(name => root.Q<ScrollView>(name + "Page")).ToArray();

            void Select(Button selectedTab)
            {
                for (int i = 0; i < tabs.Length; i++)
                {
                    bool selected = tabs[i] == selectedTab;
                    tabs[i].EnableInClassList("is-selected", selected);
                    ToolkitView.SetVisible(pages[i], selected);
                }
            }

            foreach (Button tab in tabs)
                tab.clicked += () => Select(tab);
            Select(tabs[0]);
        }

        internal static void ShowAbilities(VisualElement parent, IEnumerable<Ability> abilities)
        {
            parent.Clear();
            if (abilities != null)
            {
                foreach (Ability ability in abilities)
                {
                    if (ability == null)
                        continue;
                    if (parent.childCount > 0)
                    {
                        var divider = new VisualElement();
                        divider.AddToClassList("actor-detail-ability-divider");
                        parent.Add(divider);
                    }
                    parent.Add(CreateAbilitySection(ability));
                }
            }

            if (parent.childCount == 0)
                parent.Add(new Label("No abilities"));
        }

        internal static VisualElement CreateValueRow(string name, string value, string iconClass = null,
            ModifierDirection directions = ModifierDirection.None)
        {
            var row = new VisualElement();
            row.AddToClassList("actor-detail-row");
            if (iconClass != null)
            {
                var icon = new VisualElement();
                icon.AddToClassList("actor-detail-row-icon");
                icon.AddToClassList(iconClass);
                if ((directions & ModifierDirection.Buff) != 0)
                    AddBadge("actor-modifier-buff");
                if ((directions & ModifierDirection.Debuff) != 0)
                    AddBadge("actor-modifier-debuff");
                row.Add(icon);
                row.AddToClassList("actor-detail-row-with-icon");

                void AddBadge(string className)
                {
                    var badge = new VisualElement { pickingMode = PickingMode.Ignore };
                    badge.AddToClassList(className);
                    icon.Add(badge);
                }
            }
            var nameLabel = new Label(name);
            nameLabel.AddToClassList("actor-detail-row-name");
            var leader = new Label(new string('.', 160));
            leader.AddToClassList("actor-detail-row-leader");
            var valueLabel = new Label(value);
            valueLabel.AddToClassList("actor-detail-row-value");
            if (directions != ModifierDirection.None)
                valueLabel.AddToClassList("actor-detail-row-value-modified");
            row.Add(nameLabel);
            row.Add(leader);
            row.Add(valueLabel);
            if (iconClass == null)
                StatDisplay.AddTooltip(valueLabel, () => valueLabel.isElided ? value : "");
            return row;
        }

        static VisualElement CreateAbilitySection(Ability ability)
        {
            var section = new VisualElement();
            section.AddToClassList("actor-detail-ability");
            var header = new VisualElement();
            header.AddToClassList("actor-detail-ability-header");
            if (ability.icon != null)
            {
                var icon = new VisualElement();
                icon.AddToClassList("ability-icon");
                ToolkitView.SetSprite(icon, ability.icon);
                header.Add(icon);
            }
            var name = new Label(ability.abilityName);
            name.AddToClassList("actor-detail-ability-name");
            header.Add(name);
            header.Add(CreateTargetingSummary(ability.targeting));
            section.Add(header);

            void Add(string label, string value) => section.Add(CreateValueRow(label, value));

            Add("Stamina cost", $"{ability.StaminaCost:0.##}" +
                (ability.StaminaCost > 0 && ability.cost.requireFullStamina ? " (full cost required)" : ""));
            Add("Base cooldown", $"{ability.CooldownSeconds:0.##} s");
            Add("Power", ability.power.ToString());
            if (ability.scalingAttribute != AttributeList.None && ability.scalingRank != AbilityScalingRank.None)
                Add("Scaling", $"{ability.scalingAttribute} (rank {ability.scalingRank}, {ability.ScalingFactor:0.##%} per point)");

            var targeting = ability.targeting;
            if (targeting.side != AbilityTargetSide.Self && targeting.excludeOwner && targeting.side != AbilityTargetSide.Enemies)
                Add("Caster", "Excluded from targets");
            if (targeting.statePreference != AbilityTargetStatePreference.None)
                Add("Target priority", Regex.Replace(targeting.statePreference.ToString(), "(?<=[a-z])(?=[A-Z])", " "));
            if (targeting.affectedNeighbors > 0)
                Add("Adjacent targets", targeting.affectedNeighbors.ToString());
            if (targeting.piercing)
                Add("Piercing", "Hits the actor directly behind the target at half strength");
            if (targeting.minimumHealthPercent > 0 || targeting.maximumHealthPercent < 1)
                Add("Target health", $"{targeting.minimumHealthPercent:0.#%} to {targeting.maximumHealthPercent:0.#%}");

            var conditions = ability.conditions;
            if (conditions.minimumValidTargets > 1)
                Add("Minimum targets", conditions.minimumValidTargets.ToString());
            if (conditions.minimumOwnerHealthPercent > 0 || conditions.maximumOwnerHealthPercent < 1)
                Add("Caster health", $"{conditions.minimumOwnerHealthPercent:0.#%} to {conditions.maximumOwnerHealthPercent:0.#%}");
            if (conditions.minimumOwnerStaminaPercent > 0 || conditions.requireAboveMinimumOwnerStamina)
                Add("Caster stamina", $"{(conditions.requireAboveMinimumOwnerStamina ? "Above" : "At least")} {conditions.minimumOwnerStaminaPercent:0.#%}");
            if (conditions.targetHealthStates != ActorHealthState.None)
                Add("Target health states", conditions.targetHealthStates.ToString());
            if (conditions.requiredAllyHealthStates != ActorHealthState.None)
                Add("Requires an ally in", conditions.requiredAllyHealthStates.ToString());

            var damage = ability.damage;
            if (damage.enabled)
            {
                Add("Base damage", $"{damage.amount:0.##} {damage.type} ({HitRules(damage.canCritical, damage.canBeDodged)})");
                if (damage.bonusBelowTargetHealthPercent > 0 && damage.lowHealthMultiplier != 1)
                    Add("Low-health damage", $"{damage.lowHealthMultiplier:0.##}x below {damage.bonusBelowTargetHealthPercent:0.#%} target health");
            }

            if (ability.healing.enabled)
                Add("Base healing", $"{ability.healing.amount:0.##} ({HitRules(ability.healing.canCritical, ability.healing.canBeDodged)})");
            if (ability.staminaEffect.enabled)
                Add("Target stamina", ability.staminaEffect.amount.ToString("+0.##;-0.##;0") +
                    (ability.staminaEffect.scaleWithAbility ? " (scales with power)" : ""));
            if (ability.status.enabled && ability.status.type != StatusEffectType.None)
            {
                Add("Status buildup", $"{ability.status.type} {ability.status.buildup:0.##}%" +
                    (ability.status.scaleBuildupWithAbility ? " (scales with power)" : ""));
                if (ability.status.tickDamage > 0)
                    Add("Base damage per tick", ability.status.type == StatusEffectType.Bleed
                        ? $"{ability.status.tickDamage:0.##}% of current health"
                        : $"{ability.status.tickDamage:0.##}");
            }

            if (ability.timedModifiers.enabled)
            {
                Add("Temporary modifiers", ability.timedModifiers.Describe());
                if (!string.IsNullOrWhiteSpace(ability.timedModifiers.refreshGroup))
                    Add("Refresh group", ability.timedModifiers.refreshGroup);
            }

            var restoration = ability.casterRestoration;
            if (restoration.health > 0 || restoration.healthFromDamage > 0)
                Add("Caster health restored", Restoration(restoration.health, restoration.healthFromDamage));
            if (restoration.stamina > 0 || restoration.staminaFromDamage > 0)
                Add("Caster stamina restored", Restoration(restoration.stamina, restoration.staminaFromDamage));

            return section;
        }

        static VisualElement CreateTargetingSummary(AbilityTargetingDefinition targeting)
        {
            var summary = new VisualElement();
            summary.AddToClassList("actor-detail-targeting");
            bool self = targeting.side == AbilityTargetSide.Self;
            int count = self ? 1 : targeting.maximumTargets;
            var countLabel = new Label($"{count}x");
            countLabel.AddToClassList("actor-detail-target-count");
            summary.Add(countLabel);

            var selectedSlots = new List<int>();
            for (int slot = 1; slot <= 4; slot++)
            {
                var box = new VisualElement();
                box.AddToClassList("actor-detail-target-box");
                if (!self && AuthoredAbilityExecutor.IsPositionSelected(targeting, slot))
                {
                    var check = new VisualElement();
                    check.AddToClassList("actor-detail-target-check");
                    box.Add(check);
                    selectedSlots.Add(slot);
                }
                summary.Add(box);
            }

            string help = self ? "Targets the caster, regardless of position."
                : $"{targeting.side} in slots {string.Join(", ", selectedSlots)}. Up to {count} primary targets.";
            StatDisplay.AddTooltip(summary, () => help);
            return summary;
        }

        static string HitRules(bool canCrit, bool canDodge) =>
            $"{(canCrit ? "can crit" : "cannot crit")}, {(canDodge ? "dodgeable" : "undodgeable")}";

        static string Restoration(float flat, float fraction)
        {
            if (fraction <= 0)
                return $"{flat:0.##}";
            string fromEffect = $"{fraction:0.##%} of damage and healing dealt";
            return flat > 0 ? $"{flat:0.##} + {fromEffect}" : fromEffect;
        }
    }
}
