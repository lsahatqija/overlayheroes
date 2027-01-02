using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OverlayHeroes.Combat;
using OverlayHeroes.Core;
using OverlayHeroes.Dialogue;
using OverlayHeroes.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class BootstrapSmokeTests
    {
        private const string MainScenePath = "Assets/Resources/Art/Scenes/SampleScene.unity";
        private string campaignTestKey;

        [TearDown]
        public void ClearCampaignTestSave()
        {
            if (campaignTestKey == null)
                return;
            System.IO.File.Delete(campaignTestKey);
            campaignTestKey = null;
        }

        [UnityTest]
        public IEnumerator MainSceneLoadsWithBootstrapAndRecruitmentSurface()
        {
            var unexpectedErrors = new List<string>();
            Application.LogCallback callback = (condition, stackTrace, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    unexpectedErrors.Add($"{type}: {condition}\n{stackTrace}");
            };
            Application.logMessageReceived += callback;

            AsyncOperation load = SceneManager.LoadSceneAsync(MainScenePath, LoadSceneMode.Single);
            while (!load.isDone)
                yield return null;
            yield return null;
            yield return null;

            Application.logMessageReceived -= callback;
            Scene scene = SceneManager.GetActiveScene();
            Assert.That(scene.path, Is.EqualTo(MainScenePath));
            AssertComponentExists("GameManager");
            AssertComponentExists("HeroManager");
            AssertComponentExists("EnemyManager");
            AssertComponentExists("LevelManager");
            AssertComponentExists("HeroRecruiterMenu");
            Assert.That(string.Join("\n", unexpectedErrors), Is.Empty);
        }

        [UnityTest]
        public IEnumerator RecruitCardTracksDepartureAndReturn()
        {
            yield return LoadMainScene();
            RecruitFirstHero();

            var recruiter = UnityEngine.Object.FindFirstObjectByType<HeroRecruiterMenu>();
            var manager = recruiter.m_GameManager.Heroes;
            var cards = recruiter.GetComponent<UIDocument>().rootVisualElement
                .Query<VisualElement>(className: "recruit-card").ToList();
            Hero original = manager.GetHeroParty().Single();
            Assert.That(cards[0].enabledSelf, Is.False);
            recruiter.RecruiteHero(0);
            Assert.That(manager.GetHeroParty().Single(), Is.SameAs(original));

            manager.DismissHeroFromParty(original);
            Assert.That(cards[0].enabledSelf, Is.True);
            recruiter.RecruiteHero(0);
            Assert.That(manager.GetHeroParty().Single(), Is.Not.SameAs(original));
            Assert.That(cards[0].enabledSelf, Is.False);

            Hero returning = manager.GetHeroParty().Single();
            recruiter.m_GameManager.Economy.Essence.Value = 1000000;
            recruiter.RecruiteHero(1);
            Assert.That(manager.GetHeroParty(), Has.Count.EqualTo(2));
            typeof(Actor).GetField("introEndsAt", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).SetValue(returning, 0d);
            Assert.That(returning.CanReceiveAbilityEffects, Is.True);
            var lethal = new DamageInfo(returning, returning, 1000000f, 0f, 1f, DamageType.Physical, false);
            returning.TakeDamage(lethal);
            returning.TakeDamage(lethal);
            Assert.That(returning.IsAlive, Is.False);
            Assert.That(cards[0].enabledSelf, Is.True);
            recruiter.RecruiteHero(0);
            Assert.That(manager.GetHeroParty(), Has.Count.EqualTo(2));
            Assert.That(cards[0].enabledSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator GameModeDropdownCanCancelAndConfirmDuringGameplay()
        {
            const string preference = "overlayheroes.gameMode";
            int previous = PlayerPrefs.GetInt(preference, -1);
            PlayerPrefs.SetInt(preference, (int)GameModeSelection.Adventure);
            try
            {
                yield return LoadMainScene();
                RecruitFirstHero();
                var settings = UnityEngine.Object.FindFirstObjectByType<SettingsMenu>();
                settings.ToggleMenu();
                var game = settings.m_GameManager;
                var root = settings.GetComponent<UIDocument>().rootVisualElement;
                var dropdown = root.Q<DropdownField>("gameMode");
                var confirmation = root.Q("gameModeConfirmation");
                Assert.That(dropdown.choices, Is.EqualTo(new[] { "Adventure", "Chaos" }));
                Assert.That(dropdown.enabledInHierarchy, Is.True);
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Fight));

                dropdown.value = "Chaos";
                Assert.That(confirmation.ClassListContains("is-hidden"), Is.False);
                Assert.That(game.SelectedMode, Is.EqualTo(GameModeSelection.Adventure));
                Click(root.Q<Button>("cancelGameMode"));
                Assert.That(confirmation.ClassListContains("is-hidden"), Is.True);
                Assert.That(dropdown.value, Is.EqualTo("Adventure"));
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Fight));

                dropdown.value = "Chaos";
                Click(root.Q<Button>("confirmGameMode"));
                Assert.That(confirmation.ClassListContains("is-hidden"), Is.True);
                Assert.That(dropdown.value, Is.EqualTo("Chaos"));
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
            }
            finally
            {
                if (previous < 0)
                    PlayerPrefs.DeleteKey(preference);
                else
                    PlayerPrefs.SetInt(preference, previous);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator HealingPotionOpensPortraitPickerAndShowsRadialCooldown()
        {
            yield return LoadMainScene();
            var hud = UnityEngine.Object.FindFirstObjectByType<XPText>().GetComponent<UIDocument>().rootVisualElement;
            var potion = hud.Q<Button>("healingPotionButton");
            var targets = hud.Q("healingPotionTargets");
            Assert.That(potion.enabledInHierarchy, Is.False);

            RecruitFirstHero();
            yield return new WaitForSecondsRealtime(0.25f);
            Click(potion);
            yield return null;
            yield return null;

            var party = UnityEngine.Object.FindFirstObjectByType<HeroManager>().GetHeroParty();
            Assert.That(targets.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(targets.childCount, Is.EqualTo(party.Count));
            Assert.That(targets[0].userData, Is.SameAs(party[0]));
            Assert.That(targets.worldBound.width, Is.GreaterThan(0f));
            Assert.That(targets.worldBound.center.x, Is.EqualTo(potion.worldBound.center.x).Within(1f));
            var portrait = (Button)targets[0];
            Assert.That(portrait.enabledInHierarchy, Is.False);
            Assert.That(portrait.resolvedStyle.backgroundImage.renderTexture, Is.Not.Null);
            Assert.That(potion.worldBound.xMax, Is.LessThanOrEqualTo(hud.Q("essenceBox").worldBound.xMin));
            if (GameSettings.CurrentMenuPlacement == MenuPlacement.Top)
                Assert.That(targets.worldBound.yMin, Is.GreaterThanOrEqualTo(potion.worldBound.yMax));
            else
                Assert.That(targets.worldBound.yMax, Is.LessThanOrEqualTo(potion.worldBound.yMin));

            yield return new WaitForSecondsRealtime(1.6f);
            Hero hero = party[0];
            var state = hero.GetCombatantState();
            hero.TakeDamage(new DamageInfo(hero, hero, state.Health - state.MaximumHealth * 0.3f,
                0f, 1f, DamageType.Physical, false) { FixedAmount = true });
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(hero.HealthState, Is.EqualTo(ActorHealthState.Unhealthy));
            Assert.That(portrait.resolvedStyle.backgroundImage.sprite, Is.SameAs(hero.GetHeroData().heroPortrait));
            Assert.That(portrait.style.unityBackgroundImageTintColor.keyword, Is.EqualTo(StyleKeyword.Undefined));
            Click(portrait);
            yield return null;
            yield return null;

            var fill = potion.Q("healingPotionFill");
            var tooltip = hud.Q<Label>("healingPotionTooltip");
            Assert.That(potion.enabledInHierarchy, Is.False);
            Assert.That(potion.text, Is.Empty);
            Assert.That(fill.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(tooltip.text, Does.Contain("10s"));
            Assert.That(tooltip.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(hud.Q("healingPotionBoost").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void HealingPotionCooldownRisesWithRepeatedUseAndDecaysAfterIdleWindows()
        {
            var first = default(HeroManager.HealingPotionCooldown).AfterUse(0);
            Assert.That(first.Duration, Is.EqualTo(10f));
            Assert.That(first.RemainingAt(9), Is.EqualTo(1f));
            Assert.That(first.RemainingAt(10), Is.Zero);

            var second = first.AfterUse(59);
            Assert.That(second.Duration, Is.EqualTo(20f));
            var third = second.AfterUse(118);
            Assert.That(third.Duration, Is.EqualTo(30f));
            var capped = third.AfterUse(177);
            Assert.That(capped.Duration, Is.EqualTo(30f));
            Assert.That(capped.TierDurationAt(236.999), Is.EqualTo(30f));
            Assert.That(capped.TierDurationAt(237), Is.EqualTo(20f));
            Assert.That(capped.TierDurationAt(297), Is.EqualTo(10f));
            Assert.That(capped.AfterUse(236.999).Duration, Is.EqualTo(30f));
            Assert.That(capped.AfterUse(237).Duration, Is.EqualTo(20f));
            Assert.That(capped.AfterUse(297).Duration, Is.EqualTo(10f));
            Assert.That(first.AfterUse(60).Duration, Is.EqualTo(10f));
        }

        static void Click(Button button)
        {
            Assert.That(button.enabledInHierarchy, Is.True);
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var invoke = typeof(Clickable).GetMethod("Invoke", flags);
            Assert.That(invoke, Is.Not.Null);
            using var submit = NavigationSubmitEvent.GetPooled();
            invoke.Invoke(button.clickable, new object[] { submit });
        }

        [UnityTest]
        public IEnumerator DialogueBoxBecomesVisibleWheneverDialogueStarts()
        {
            yield return LoadMainScene();
            var box = UnityEngine.Object.FindFirstObjectByType<DialogueBox>();
            var queue = box.GetComponent<DialogueCoordinatorService>().Queue;
            var root = box.GetComponent<UIDocument>().rootVisualElement.Q("root");
            Assert.That(root.resolvedStyle.opacity, Is.EqualTo(0f).Within(0.01f));

            foreach (string text in new[] { "The boss appears.", "The boss returns." })
            {
                queue.Enqueue(new DialogueLine<Sprite>(new LocalizedText("test.boss", "Boss"),
                    new LocalizedText("test.line", text), null, true));
                yield return new WaitForSecondsRealtime(0.4f);
                Assert.That(root.Q<Label>("dialogueText").text, Is.EqualTo(text));
                Assert.That(root.resolvedStyle.opacity, Is.EqualTo(1f).Within(0.01f));

                queue.Advance();
                yield return new WaitForSecondsRealtime(0.4f);
                Assert.That(root.resolvedStyle.opacity, Is.EqualTo(0f).Within(0.01f));
            }
        }

        [UnityTest]
        public IEnumerator AscendQuipAppearsAboveActiveModifierRows()
        {
            yield return LoadMainScene();
            var dialogueMode = typeof(GameSettings).GetProperty(nameof(GameSettings.CurrentDialogueMode));
            var previousMode = GameSettings.CurrentDialogueMode;
            var modifiers = new List<IDisposable>();
            try
            {
                dialogueMode.SetValue(null, DialogueMode.Off);
                RecruitFirstHero();
                dialogueMode.SetValue(null, DialogueMode.Quips);
                var hero = UnityEngine.Object.FindFirstObjectByType<Hero>();
                // Bootstrap restores the player's saved tarot. Isolate the five modifiers for this layout test in memory.
                for (int slot = 0; slot < SavedTarotLoadout.SlotCount; slot++)
                    hero.m_GameManager.TarotLoadout.Unequip(slot);
                foreach (var stat in new[] { CombatStat.AttackDamage, CombatStat.ArcanePower, CombatStat.HolyPower,
                             CombatStat.HealingEfficiency, CombatStat.StaminaRegeneration })
                    modifiers.Add(hero.ApplyModifier(new CombatModifier("quip-test", stat, ModifierOperation.Add,
                        10f, "quip-test", ModifierStackingPolicy.Stack)));

                yield return null;
                Assert.That(LevelingService.TryGrantLevels(hero, 1), Is.True);
                yield return null;
                yield return null;

                var root = hero.GetComponentInChildren<HeroCanvas>().GetComponent<UIDocument>().rootVisualElement;
                var label = root.Q<Label>("quip");
                var grid = root.Q("modifiers");
                var ascendQuips = Resources.LoadAll<QuipDialogue>(QuipDialogue.ResourcesPath)
                    .Where(quip => quip.Actor == (DialogueSpeaker)(int)hero.GetHeroData().HeroClass &&
                                   quip.Trigger == QuipTrigger.OnAscend)
                    .Select(quip => quip.Text);
                Assert.That(ascendQuips, Does.Contain(label.text));
                Assert.That(label.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(grid.Query<VisualElement>(className: "actor-modifier-icon").ToList(), Has.Count.EqualTo(5));
                Assert.That(label.worldBound.yMax, Is.LessThanOrEqualTo(grid.worldBound.yMin));
            }
            finally
            {
                foreach (var modifier in modifiers)
                    modifier.Dispose();
                dialogueMode.SetValue(null, previousMode);
            }
        }

        [UnityTest]
        public IEnumerator AuthoredZoneAndWaveContentIsReachableAtRuntime()
        {
            yield return LoadMainScene();
            var spawnPositions = UnityEngine.Object.FindFirstObjectByType<EnemySpawnPositionService>();
            Assert.That(spawnPositions, Is.Not.Null);
            var errors = new List<string>();
            bool valid = EncounterContent.TryPrepare(RuntimeAssets.Catalog?.zones, spawnPositions.spawnSlots.Count,
                (asset, error, message) =>
                {
                    if (error)
                        errors.Add($"{asset?.name}: {message}");
                }, out var prepared);
            Assert.That(valid, Is.True, string.Join("\n", errors));
            Assert.That(prepared, Is.Not.Empty);
        }

        [UnityTest]
        public IEnumerator StartupFailureKeepsGameplayClosedAndCanRetryInPlace()
        {
            EnemySpawnPositionService positions = null;
            List<Transform> savedSlots = null;
            void RemoveSlots(Scene scene, LoadSceneMode mode)
            {
                if (scene.path != MainScenePath)
                    return;
                positions = UnityEngine.Object.FindFirstObjectByType<EnemySpawnPositionService>();
                savedSlots = positions.spawnSlots;
                positions.spawnSlots = new List<Transform>();
            }

            SceneManager.sceneLoaded += RemoveSlots;
            try
            {
                yield return LoadMainScene();
                var entry = UnityEngine.Object.FindFirstObjectByType<EntryPoint>();
                var game = UnityEngine.Object.FindFirstObjectByType<GameManager>();
                var panel = entry.GetComponent<UIDocument>().rootVisualElement.Q("startupFailure");
                Assert.That(panel.Q<Label>("message").text, Does.Contain("Enemy spawn positions"));
                Assert.That(panel.Q<Button>("retry"), Is.Not.Null);
                Assert.That(panel.Q<Button>("quit"), Is.Not.Null);
                Assert.That(UnityEngine.Object.FindFirstObjectByType<HeroManager>(), Is.Null);
                Assert.That(UnityEngine.Object.FindFirstObjectByType<EnemyManager>(), Is.Null);
                Assert.That(game.TryLoadGame(), Is.False);
                game.StartGame(null);
                game.RequestGameStateChange(GameState.Menu);
                Assert.That(game.ActiveMode, Is.Null);
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Intro));

                entry.TryStart(null);
                Assert.That(panel.Q<Label>("message").text, Does.Contain("Game content"));
                Assert.That(game.StartupReady, Is.False);

                positions.spawnSlots = savedSlots;
                positions.gameObject.SetActive(false);
                entry.Retry();
                Assert.That(game.StartupReady, Is.False);
                positions.gameObject.SetActive(true);

                int menuTransitions = 0;
                using var changed = RuntimeEvents.GameStateChanged.Subscribe(state =>
                {
                    if (state == GameState.Menu)
                        menuTransitions++;
                });
                entry.Retry();
                var mode = game.ActiveMode;
                entry.Retry();
                Assert.That(game.StartupReady, Is.True);
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
                Assert.That(mode, Is.Not.Null);
                Assert.That(game.ActiveMode, Is.SameAs(mode));
                Assert.That(menuTransitions, Is.EqualTo(1));
                Assert.That(panel.style.display.value, Is.EqualTo(DisplayStyle.None));
                Assert.That(UnityEngine.Object.FindObjectsByType<HeroManager>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
                Assert.That(UnityEngine.Object.FindObjectsByType<EnemyManager>(FindObjectsSortMode.None), Has.Length.EqualTo(1));

                RecruitFirstHero();
                var recruited = game.Heroes.GetHeroParty().Single();
                var presentation = recruited.GetComponent<ActorPresentation>();
                Assert.That(presentation.AnimationDriver, Is.Not.Null);
                Assert.That(presentation.AnimationDriver.GetComponentInChildren<SpriteRenderer>().sprite, Is.Not.Null);
            }
            finally
            {
                SceneManager.sceneLoaded -= RemoveSlots;
                if (positions != null)
                {
                    positions.spawnSlots = savedSlots;
                    positions.gameObject.SetActive(true);
                }
            }
        }

        [UnityTest]
        public IEnumerator RecruitmentPublishesCombatReadyHeroImmediately()
        {
            yield return LoadMainScene();

            float? healthAtPublication = null;
            bool readyAtPublication = false;
            using (RuntimeEvents.HeroRecruited.Subscribe(hero =>
            {
                healthAtPublication = hero.CombatantState?.Health;
                readyAtPublication = hero.CombatantState?.IsTargetable == true;
            }))
            {
                RecruitFirstHero();
            }

            Assert.That(healthAtPublication, Is.GreaterThan(0f));
            Assert.That(readyAtPublication, Is.True);
        }

        [UnityTest]
        public IEnumerator PaidLevelUpPreservesActiveModifierAndItsHandle()
        {
            yield return LoadMainScene();
            RecruitFirstHero();
            yield return null;

            Hero hero = UnityEngine.Object.FindFirstObjectByType<Hero>();
            EconomyManager economy = UnityEngine.Object.FindFirstObjectByType<EconomyManager>();
            economy.Essence.Value = hero.requiredEssence;
            const float bonus = 50f;
            float damageWithModifier;
            using (IDisposable modifier = hero.ApplyModifier(new CombatModifier("baseline", CombatStat.AttackDamage,
                       ModifierOperation.Add, bonus, "baseline", ModifierStackingPolicy.Stack)))
            {
                Assert.That(hero.LevelUp(), Is.True);
                damageWithModifier = hero.GetCombatantState().GetStat(CombatStat.AttackDamage);
            }

            float damageAfterDisposal = hero.GetCombatantState().GetStat(CombatStat.AttackDamage);
            Assert.That(damageWithModifier - damageAfterDisposal, Is.EqualTo(bonus).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator AuthoredManualAllocationAndLevelingMilestones()
        {
            yield return LoadMainScene();
            RecruitFirstHero();
            yield return null;

            var game = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            var hero = game.Heroes.GetHeroParty().Single();
            var settings = UnityEngine.Object.FindFirstObjectByType<GameSettings>().gameSettings;
            var previous = settings.Leveling;
            settings.Leveling = LevelingMethod.Manual;
            try
            {
                var data = hero.GetHeroData();
                var start = LevelingService.CalculateHero(data, 1);
                var recommended = LevelingService.CalculateHero(data, 100);
                var extended = LevelingService.CalculateHero(data, 1000);
                int Assigned(Attributes attributes) =>
                    Attributes.Kinds.Sum(kind => attributes[kind] - start.Attributes[kind]);

                Assert.That(Assigned(recommended.Attributes), Is.EqualTo(99));
                Assert.That(Assigned(extended.Attributes), Is.EqualTo(999));
                foreach (var attribute in Attributes.Kinds)
                    Assert.That(recommended.Attributes[attribute], Is.EqualTo(data.idealAllocation[attribute]));
                Assert.That(extended.Stats.s_MaximumHealth, Is.GreaterThan(recommended.Stats.s_MaximumHealth));
                Assert.That(extended.NextCost, Is.GreaterThan(recommended.NextCost));

                var control = hero.GetComponentInChildren<LevelUpButton>();
                var root = control.GetComponent<UIDocument>().rootVisualElement;
                var panel = root.Q("attributeAllocation");
                var actions = root.Q("actions");
                var price = hero.requiredEssence;
                game.Economy.Essence.Value = price;
                yield return null;

                // The hover menu owns both visibility and input. Open its action area for this test.
                actions.SetEnabled(true);
                ToolkitView.SetVisible(actions, true);
                Click(root.Q<Button>("levelUp"));
                Assert.That(panel.ClassListContains("is-hidden"), Is.False);
                Assert.That(panel.Query<VisualElement>(className: "allocation-row").ToList(), Has.Count.EqualTo(9));
                Assert.That(panel.Q<Label>(className: "allocation-cost").text, Does.Contain("Essence"));
                Assert.That(game.Economy.Essence.Value, Is.EqualTo(price));
                int vitality = hero.GetAttributes().Vitality;
                var vitalityRow = panel.Q<Label>(nameof(AttributeList.Vitality)).parent;
                Click(vitalityRow.Q<Button>());
                Assert.That(hero.currentLevel.Value, Is.EqualTo(2));
                Assert.That(hero.GetAttributes().Vitality, Is.EqualTo(vitality + 1));
                Assert.That(game.Economy.Essence.Value.IsZero, Is.True);
            }
            finally
            {
                settings.Leveling = previous;
            }
        }

        [UnityTest]
        public IEnumerator AuthoredCampaignClearsIntoNgPlusAndPersistsTotals()
        {
            yield return LoadMainScene();
            RecruitFirstHero();
            var game = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            var enemies = UnityEngine.Object.FindFirstObjectByType<EnemyManager>();
            var hero = game.Heroes.GetHeroParty().Single();
            var settings = UnityEngine.Object.FindFirstObjectByType<GameSettings>().gameSettings;
            var dialogueMode = typeof(GameSettings).GetProperty(nameof(GameSettings.CurrentDialogueMode));
            var previousDialogue = GameSettings.CurrentDialogueMode;
            var previousLeveling = settings.Leveling;
            dialogueMode.SetValue(null, DialogueMode.Off);
            settings.Leveling = LevelingMethod.Manual;
            const System.Reflection.BindingFlags hidden =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var introDeadline = typeof(Actor).GetField("introEndsAt", hidden);
            var expire = typeof(OverlayHeroes.Platform.PresentationExpiry).GetMethod("Expire", hidden);
            var expectedLevels = game.Levels.zones.Sum(zone => zone.levels.Count(level => !level.Testing));
            int cleared = 0;

            try
            {
                while (game.Levels.NewGamePlusCycle == 0 && cleared < 500)
                {
                    game.AdvanceWaveCountdown(10f);
                    var roster = enemies.GetEnemyList().ToArray();
                    Assert.That(roster, Is.Not.Empty, $"No roster for wave {cleared + 1}.");
                    foreach (Enemy enemy in roster)
                    {
                        introDeadline.SetValue(enemy, double.NegativeInfinity);
                        enemy.TakeDamage(new DamageInfo(hero, enemy, 1e9f, 0f, 1f, DamageType.Physical, false));
                        var expiry = enemy.GetComponent<OverlayHeroes.Platform.PresentationExpiry>();
                        Assert.That(expiry, Is.Not.Null);
                        expire.Invoke(expiry, null);
                    }

                    cleared++;
                    if (game.CurrentGameState == GameState.Reward)
                        game.Campaign.SellWaveRewards();
                    Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Resting));
                    yield return null;
                }

                var checkpoint = new CampaignCheckpoint(campaignTestKey);
                Assert.That(checkpoint.TryRead(out var saved, out _, out _), Is.True);
                Assert.That(saved.progression.cycle, Is.EqualTo(1));
                Assert.That(saved.progression.completedWaves, Is.EqualTo(cleared));
                Assert.That(saved.progression.completedLevels, Is.EqualTo(expectedLevels));
                Assert.That(saved.progression.completedZones, Is.EqualTo(game.Levels.zones.Count));
                var resumed = game.Levels.ReadCampaign(saved.progression);
                Assert.That(resumed.Campaign.Cycle, Is.EqualTo(1));
                Assert.That(resumed.Encounter.Zone, Is.Zero);
                Assert.That(resumed.Encounter.Level, Is.Zero);
            }
            finally
            {
                settings.Leveling = previousLeveling;
                dialogueMode.SetValue(null, previousDialogue);
            }
        }

        [UnityTest]
        public IEnumerator DefeatCancelsPendingWaveSpawn()
        {
            yield return LoadMainScene();
            RecruitFirstHero();
            GameManager game = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Fight));

            bool spawned = false;
            using (RuntimeEvents.EnemyRosterSpawned.Subscribe(_ => spawned = true))
            {
                game.GameOver(Unit.Value);
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
                game.AdvanceWaveCountdown(6f);
                yield return null;
            }

            Assert.That(spawned, Is.False);
            yield return LoadMainScene();
            var reloaded = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            Assert.That(game == null, Is.True);
            Assert.That(reloaded.StartupReady, Is.True);
            Assert.That(reloaded.CurrentGameState, Is.EqualTo(GameState.Menu));
            Assert.That(UnityEngine.Object.FindFirstObjectByType<EnemyManager>().GetEnemyList(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator DeathPreventsPendingAbilityEffect()
        {
            yield return LoadMainScene();
            RecruitFirstHero();
            yield return new WaitForSeconds(1.5f);

            Hero hero = UnityEngine.Object.FindFirstObjectByType<Hero>();
            var ability = ScriptableObject.CreateInstance<Ability>();
            ability.targeting.side = AbilityTargetSide.Self;
            int hits = 0;
            using var damaged = CombatEvents.DamageResolved.Subscribe(result =>
            {
                if (result.Attacker == hero && result.Target == hero)
                    hits++;
            });
            const System.Reflection.BindingFlags fields =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var abilities = (List<Ability>)typeof(Actor).GetField("m_Abilities", fields).GetValue(hero);
            ability.Initialize(hero);
            abilities.Insert(0, ability);
            try
            {
                typeof(Actor).GetField("m_Busy", fields).SetValue(hero, false);
                hero.CastAbility();
                Assert.That(ability.isUseable, Is.False);
                Assert.That(hits, Is.Zero, "The effect must still be pending before death.");
                var lethalDamage = new DamageInfo(null, hero, 1000000f, 0f, 1f, DamageType.Physical, false);
                hero.TakeDamage(lethalDamage);
                hero.TakeDamage(lethalDamage);
                Assert.That(hero.GetCombatantState().IsAlive, Is.False);
                yield return new WaitForSeconds(1f);

                Assert.That(hits, Is.Zero);
            }
            finally
            {
                abilities.Remove(ability);
                UnityEngine.Object.Destroy(ability);
            }
        }

        private static IEnumerator LoadMainScene()
        {
            yield return SceneManager.LoadSceneAsync(MainScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;
        }

        private void RecruitFirstHero()
        {
            var recruiter = UnityEngine.Object.FindFirstObjectByType<HeroRecruiterMenu>(FindObjectsInactive.Include);
            if (recruiter == null)
                Assert.Inconclusive("The baseline scene has no HeroRecruiterMenu component. Resolve the bootstrap smoke failure before running this regression.");

            var game = recruiter.m_GameManager;
            campaignTestKey = System.IO.Path.Combine(Application.temporaryCachePath, $"OverlayHeroes.Tests.{Guid.NewGuid()}" + ".json");
            var checkpoint = new CampaignCheckpoint(campaignTestKey);
            Assert.That(game.ReplaceMode(() => new CampaignGameMode(
                UnityEngine.Object.FindFirstObjectByType<LevelManager>(),
                UnityEngine.Object.FindFirstObjectByType<HeroManager>(),
                UnityEngine.Object.FindFirstObjectByType<EnemyManager>(),
                game.Economy, new ProgressionPresentationDelays(), checkpoint)), Is.True);
            recruiter.RecruiteHero(0);
        }

        private static void AssertComponentExists(string typeName)
        {
            Type type = RuntimeType(typeName);
            UnityEngine.Object[] components = UnityEngine.Object.FindObjectsByType(
                type,
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            Assert.That(components, Is.Not.Empty, $"No {typeName} component exists in the loaded baseline scene.");
        }

        private static Type RuntimeType(string name)
        {
            string fullName = "OverlayHeroes.Runtime." + name;
            Type type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(fullName, false))
                .FirstOrDefault(candidate => candidate != null);
            Assert.That(type, Is.Not.Null, $"Runtime type '{name}' was not found.");
            return type;
        }
    }
}
