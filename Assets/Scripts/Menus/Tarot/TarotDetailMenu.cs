using System;
using System.Linq;
using OverlayHeroes.Combat;
using OverlayHeroes.Loadouts;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    public class TarotDetailMenu : Menu
    {
        VisualElement cardFrame;
        VisualElement cardImage;
        Label cardName;
        Label cardSubtitle;
        Label cardRank;
        Label equippedLabel;
        Label effectHeading;
        Label effectText;
        Label flavorText;
        VisualElement progressSection;
        Label progressHeading;
        Label progressCount;
        Label requirementText;
        VisualElement progressTrack;
        VisualElement progressFill;
        Label nextEffectText;
        ScrollView details;
        IDisposable inspectSubscription;
        TarotCard inspectedCard;
        VisualElement previousFocus;
        SavedTarotLoadout loadout;

        protected override void Start()
        {
            base.Start();
            m_root = ToolkitView.Mount(this, "TarotDetail", 50f).Q("root");
            cardFrame = m_root.Q("cardFrame");
            cardImage = m_root.Q("cardImage");
            cardName = m_root.Q<Label>("cardName");
            cardSubtitle = m_root.Q<Label>("cardSubtitle");
            cardRank = m_root.Q<Label>("cardRank");
            equippedLabel = m_root.Q<Label>("cardEquipped");
            effectHeading = m_root.Q<Label>("effectHeading");
            effectText = m_root.Q<Label>("cardDescription");
            flavorText = m_root.Q<Label>("cardFlavor");
            progressSection = m_root.Q("progressSection");
            progressHeading = m_root.Q<Label>("progressHeading");
            progressCount = m_root.Q<Label>("progressCount");
            requirementText = m_root.Q<Label>("progressRequirement");
            progressTrack = m_root.Q("progressTrack");
            progressFill = m_root.Q("progressFill");
            nextEffectText = m_root.Q<Label>("nextEffect");
            details = m_root.Q<ScrollView>("cardDetails");
            m_root.Q<Button>("closeButton").clicked += CloseMenu;
            m_root.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Escape) return;
                CloseMenu();
                evt.StopPropagation();
            });
            inspectSubscription = RuntimeEvents.TarotCardInspect.Subscribe(OpenCard);
            loadout = m_GameManager?.EquippedTarot;
            if (loadout != null)
                loadout.Changed += RefreshProgress;
            ToolkitView.SetOpen(m_root, false);
        }

        private void OnDestroy()
        {
            inspectSubscription?.Dispose();
            if (loadout != null)
                loadout.Changed -= RefreshProgress;
        }

        public void OpenCard(TarotCard card)
        {
            if (card == null || m_root == null)
                return;

            SetCardInfo(card);
            if (!m_menuOpen)
                ToggleMenu();
        }

        public void SetCardInfo(TarotCard card)
        {
            if (card == null || m_root == null)
                return;

            inspectedCard = card;
            ToolkitView.SetSprite(cardImage, card.cardSprite);
            cardName.text = card.cardName;
            cardSubtitle.text = card.cardSubtitle;
            flavorText.text = card.cardFlavorText;
            ToolkitView.SetVisible(cardSubtitle, !string.IsNullOrWhiteSpace(card.cardSubtitle));
            ToolkitView.SetVisible(flavorText, !string.IsNullOrWhiteSpace(card.cardFlavorText));
            details.scrollOffset = Vector2.zero;
            RefreshProgress();
        }

        private void RefreshProgress()
        {
            if (inspectedCard == null)
                return;

            TarotDefinition inspectedDefinition =
                m_GameManager?.RankedTarot.FirstOrDefault(definition => definition.Id == inspectedCard.cardId);
            TarotCardProgress progress = null;
            if (inspectedDefinition != null && m_GameManager.TarotCollection.TryLoad(out TarotCollectionSave collection))
                progress = TarotCollectionStore.FindCard(collection, inspectedDefinition.Id);

            int rank = Mathf.Clamp(progress?.rank ?? 0, 0, inspectedDefinition?.RankCount ?? 0);
            ToolkitView.SetSprite(cardFrame, TarotPresentation.Frame(rank));
            ToolkitView.SetVisible(cardRank, inspectedDefinition != null);
            ToolkitView.SetVisible(equippedLabel, loadout?.IsEquipped(inspectedCard) == true);
            cardRank.text = rank == 0 ? "Locked" : TarotPresentation.RankLabel(rank);
            cardRank.style.backgroundColor = TarotPresentation.RankInk(rank);

            TarotRankDefinition current = inspectedDefinition?.GetRank(Mathf.Max(1, rank));
            effectHeading.text = rank == 0 && current != null ? "Rank I Effect" : "Current Effect";
            effectText.text = TarotPresentation.Effect(current) ?? inspectedCard.cardDescription;

            TarotMilestone goal = rank == 0 ? inspectedDefinition?.Unlock
                : rank < inspectedDefinition.RankCount ? inspectedDefinition.GetRank(rank + 1).Milestone : null;
            ToolkitView.SetVisible(progressSection, inspectedDefinition != null);
            ToolkitView.SetVisible(requirementText, goal != null);
            bool showCounter = goal != null && goal.Count > 1;
            ToolkitView.SetVisible(progressCount, showCounter);
            ToolkitView.SetVisible(progressTrack, showCounter);
            ToolkitView.SetVisible(nextEffectText, rank > 0 && goal != null);
            if (goal == null)
            {
                progressHeading.text = "Max Rank";
                return;
            }

            progressHeading.text = rank == 0 ? "Unlock Requirement" : $"Next Rank  {TarotPresentation.RankNumeral(rank + 1)}";
            requirementText.text = TarotPresentation.Requirement(goal);
            long count = Math.Min(goal.Count, TarotCollectionStore.GetCount(progress, goal, unlocking: rank == 0));
            progressCount.text = $"{count:N0} / {goal.Count:N0}";
            ToolkitView.SetPercentFill(progressFill, (float)count / goal.Count);
            progressFill.style.backgroundColor = TarotPresentation.RankInk(rank + 1);
            if (rank > 0)
                nextEffectText.text = TarotPresentation.Effect(inspectedDefinition.GetRank(rank + 1));
        }

        public override void ToggleMenu()
        {
            if (!m_menuOpen)
                previousFocus = m_root.focusController?.focusedElement as VisualElement;

            base.ToggleMenu();
            m_root.pickingMode = PickingMode.Ignore;
            if (m_menuOpen)
                m_root.Q<Button>("closeButton").Focus();
            else
            {
                previousFocus?.Focus();
                previousFocus = null;
            }
        }
    }

    internal static class TarotPresentation
    {
        private static readonly string[] Numerals = { "I", "II", "III", "IV", "V", "VI" };

        internal static string RankNumeral(int rank) => Numerals[Mathf.Clamp(rank, 1, Numerals.Length) - 1];

        internal static string RankLabel(int rank) => $"Rank {RankNumeral(rank)}";

        internal static Sprite Frame(int rank)
        {
            RuntimeContentCatalog catalog = RuntimeAssets.Catalog;
            Sprite[] frames = catalog?.itemRaritySlots;
            return rank >= 1 && frames != null && rank <= frames.Length ? frames[rank - 1] : catalog?.emptyItemSlot;
        }

        internal static Color RankInk(int rank) => rank == 0
            ? new Color(.25f, .18f, .15f)
            : ItemInspectorView.RarityColor((ItemRarity)Mathf.Clamp(rank - 1, 0, Numerals.Length - 1));

        internal static string Effect(TarotRankDefinition rank)
        {
            if (rank == null)
                return null;

            string target = rank.Target == TarotTarget.HeroParty ? "all heroes" : "enemies";
            string prefix = "";
            string suffix = "";

            switch (rank.Trigger)
            {
                case TarotEffectTrigger.TargetHealthAbove:
                    target += $" above {Percent(rank.TriggerThreshold)}% health";
                    break;
                case TarotEffectTrigger.TargetHealthBelow:
                    target += $" below {Percent(rank.TriggerThreshold)}% health";
                    break;
                case TarotEffectTrigger.MinimumLivingHeroes:
                    prefix = $"While at least {rank.TriggerThreshold:0} heroes are alive, ";
                    target = "surviving heroes";
                    break;
                case TarotEffectTrigger.FirstHeroDeath:
                    prefix = "After the first hero dies, ";
                    target = "surviving heroes";
                    suffix = " for the rest of the wave";
                    break;
                case TarotEffectTrigger.FirstEnemyDeath:
                    prefix = "After the first enemy dies, ";
                    target = "remaining enemies";
                    suffix = " for the rest of the wave";
                    break;
                case TarotEffectTrigger.EncounterInterval:
                    prefix = $"Every {rank.TriggerThreshold:0.#} seconds of combat, ";
                    suffix = " per stack";
                    break;
                case TarotEffectTrigger.EnemyCombatTime:
                    target += $" that have been alive in combat for {rank.TriggerThreshold:0.#} seconds";
                    break;
                case TarotEffectTrigger.EachEnemyDeath:
                    prefix = "After each enemy defeat, ";
                    target = "living heroes";
                    suffix = " per stack";
                    break;
            }

            string effect;
            switch (rank.Kind)
            {
                case TarotEffectKind.RestoreHealthFraction:
                    return $"At combat start, each living hero recovers {Percent(rank.Magnitude)}% of maximum health, capped at missing health.";
                case TarotEffectKind.DamageDealtMultiplier:
                case TarotEffectKind.DamageTakenMultiplier:
                    string verb = rank.Kind == TarotEffectKind.DamageDealtMultiplier ? "deal" : "take";
                    float change = rank.Magnitude - 1f;
                    string direction = change < 0f ? "less" : "more";
                    string type = rank.DamageType.HasValue ? $" {rank.DamageType.Value}" : "";
                    effect = $"{verb} {Percent(change)}% {direction}{type} damage";
                    break;
                case TarotEffectKind.StatModifiers when rank.Effect.Modifiers.Count > 0:
                    effect = DescribeStats(rank);
                    break;
                default:
                    return null;
            }

            string sentence = $"{prefix}{target} {effect}{suffix}.";
            if (rank.MaxStacks > 1)
                sentence += $" Up to {rank.MaxStacks} stacks per wave.";
            return char.ToUpperInvariant(sentence[0]) + sentence.Substring(1);
        }

        private static string DescribeStats(TarotRankDefinition rank)
        {
            var modifiers = rank.Effect.Modifiers;
            if (modifiers.Count == 1 && modifiers[0].Stat == CombatStat.ActionSpeedMultiplier)
            {
                float change = modifiers[0].Value - 1f;
                return $"act {Percent(change)}% {(change >= 0f ? "faster" : "more slowly")}";
            }
            if (modifiers.Count == 1 && modifiers[0].Stat == CombatStat.HealingEfficiency)
                return $"receive {Percent(modifiers[0].Value - 1f)}% more healing";

            return string.Join(" and ", modifiers.GroupBy(modifier => (modifier.Operation, modifier.Value)).Select(group =>
            {
                float change = group.Key.Operation == ModifierOperation.Multiply ? group.Key.Value - 1f : group.Key.Value;
                string direction = change >= 0f ? "gain" : "lose";
                string amount = group.Key.Operation == ModifierOperation.Add
                    ? $"{Percent(change)} percentage points of" : $"{Percent(change)}%";
                CombatStat[] stats = group.Select(modifier => modifier.Stat).ToArray();
                if (stats.Length == Attributes.Kinds.Length && stats.All(stat => stat >= CombatStat.Vitality && stat <= CombatStat.Luck))
                    return $"{direction} {amount} to each primary attribute";

                string names = string.Join(" and ", stats.Select(StatName));
                string floor = change < 0f && stats.Contains(CombatStat.CriticalChance) ? ", down to zero" : "";
                return $"{direction} {amount} {names}{floor}";
            }));
        }

        private static string StatName(CombatStat stat) => stat switch
        {
            CombatStat.AttackDamage => "Attack Damage",
            CombatStat.CriticalChance => "Critical Chance",
            CombatStat.DodgeChance => "Dodge Chance",
            CombatStat.HealingEfficiency => "healing received",
            CombatStat.HealthRegeneration => "Health Regeneration",
            CombatStat.MaximumHealth => "Maximum Health",
            CombatStat.StaminaRegeneration => "Stamina Regeneration",
            _ => stat.ToString()
        };

        private static string Percent(float ratio) => $"{Mathf.Abs(ratio) * 100f:0.#}";

        internal static string Requirement(TarotMilestone milestone)
        {
            string waves = milestone.Count == 1 ? "a wave" : $"{milestone.Count:N0} waves";
            return milestone.Metric switch
            {
                TarotMilestoneMetric.WaveClears => $"Clear {waves}.",
                TarotMilestoneMetric.Dodges => "Dodge enemy hits in successful waves.",
                TarotMilestoneMetric.TypedHits => $"Land {milestone.DamageType} hits on enemies.",
                TarotMilestoneMetric.AllStartingHeroesAboveHealth =>
                    $"Clear {waves} with every starting hero alive and above {Percent(milestone.ConditionThreshold)}% health.",
                TarotMilestoneMetric.SurvivorBelowHealth =>
                    $"Clear {waves} with a surviving hero below {Percent(milestone.ConditionThreshold)}% health.",
                TarotMilestoneMetric.HeroLevelReached => $"Reach level {milestone.Count} with any hero.",
                TarotMilestoneMetric.DeathlessWaveClears => $"Clear {waves} with no hero deaths.",
                TarotMilestoneMetric.DistinctHeroesRecruited => $"Recruit {milestone.Count} distinct heroes.",
                TarotMilestoneMetric.WaveClearsWithMinimumSurvivors =>
                    $"Clear {waves} with at least {milestone.ConditionThreshold:0} heroes surviving.",
                TarotMilestoneMetric.WaveClearsWithExactSurvivors => milestone.ConditionThreshold == 1f
                    ? $"Clear {waves} with exactly one hero surviving."
                    : $"Clear {waves} with exactly {milestone.ConditionThreshold:0} heroes surviving.",
                TarotMilestoneMetric.WaveClearsWithinTime =>
                    $"Clear {waves} within {milestone.ConditionThreshold:0.#} seconds of combat.",
                TarotMilestoneMetric.EnemyPhysicalHitsSurvived => "Survive enemy Physical hits across the party.",
                TarotMilestoneMetric.CriticalHits => "Land critical hits on enemies.",
                TarotMilestoneMetric.WaveClearsWithEnemyCritical => $"Clear {waves} in which an enemy lands a critical hit on a hero.",
                TarotMilestoneMetric.DeathlessWaveClearsWithLowHealth =>
                    $"Clear {waves} with every starting hero alive and at least one hero below {Percent(milestone.ConditionThreshold)}% health.",
                TarotMilestoneMetric.TaggedEnemyKills => $"Defeat {milestone.EnemyTag} enemies.",
                TarotMilestoneMetric.WaveClearsAtLeastTime =>
                    $"Clear {waves} taking at least {milestone.ConditionThreshold:0.#} seconds of combat.",
                TarotMilestoneMetric.EffectiveAllyHealsReceived => "Receive effective healing from allies.",
                TarotMilestoneMetric.WaveClearsWithHarmfulStatusTypes =>
                    $"Clear {waves} in which enemies inflict at least {milestone.ConditionThreshold:0} distinct harmful status types on heroes.",
                TarotMilestoneMetric.ZonesCleared => "Clear the first zone in Adventure.",
                TarotMilestoneMetric.EnemyKills => "Defeat enemies in successful waves.",
                TarotMilestoneMetric.EnteredNewGamePlus => "Complete the base Adventure campaign and enter New Game Plus.",
                TarotMilestoneMetric.NewGamePlusWaveClears => $"Clear {waves} in Adventure New Game Plus.",
                _ => ""
            };
        }
    }
}
