using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OverlayHeroes.Combat;
using OverlayHeroes.Core;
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
            PlayerPrefs.DeleteKey(campaignTestKey);
            PlayerPrefs.Save();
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
            campaignTestKey = $"OverlayHeroes.Tests.{Guid.NewGuid()}";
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
