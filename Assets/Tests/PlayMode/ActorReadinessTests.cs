using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BigInteger = System.Numerics.BigInteger;
using Guid = System.Guid;
using System.Reflection;
using NUnit.Framework;
using OverlayHeroes.Combat;
using OverlayHeroes.Dialogue;
using OverlayHeroes.Loadouts;
using OverlayHeroes.Progression;
using OverlayHeroes.Runtime;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class ActorReadinessTests
    {
        readonly List<Object> owned = new List<Object>();
        Transform templates;
        GameManager game;
        EconomyManager economy;
        LevelManager levels;
        HeroManager heroes;
        EnemyManager enemies;
        Transform heroSlots;
        Transform enemySlots;
        DialogueMode? previousDialogueMode;

        [SetUp]
        public void SetUp()
        {
            if (Logging.Instance == null)
                Root("Logging").AddComponent<Logging>();
            templates = Root("Templates", false).transform;
            var services = Root("Services", false);
            game = services.AddComponent<GameManager>();
            economy = services.AddComponent<EconomyManager>();
            levels = services.AddComponent<LevelManager>();
            var settings = services.AddComponent<GameSettings>();
            SetField(settings, "<gameSettings>k__BackingField", Asset<GameSettingsSO>());
            SetField(levels, "progression", new CampaignProgression(new List<IReadOnlyList<int>> { new[] { 1 } }));

            var heroHost = Root("Heroes", false);
            var heroPositions = heroHost.AddComponent<HeroSpawnPositionService>();
            heroSlots = CreateSlots(heroPositions);
            heroes = Sisus.Init.AddComponentExtensions.AddComponent<HeroManager, GameSettings, HeroSpawnPositionService>(
                heroHost, settings, heroPositions);
            heroHost.SetActive(true);
            heroes.InitializeHeroManager(2, game);

            var enemyHost = Root("Enemies", false);
            var enemyPositions = enemyHost.AddComponent<EnemySpawnPositionService>();
            enemySlots = CreateSlots(enemyPositions);
            enemies = Sisus.Init.AddComponentExtensions.AddComponent<EnemyManager, GameSettings, EnemySpawnPositionService>(
                enemyHost, settings, enemyPositions);
            enemyHost.SetActive(true);
            enemies.InitializeEnemyManager(2, game);

            SetField(game, "m_HeroManager", heroes);
            SetField(game, "m_EnemyManager", enemies);
            SetField(game, "m_LevelManager", levels);
            SetField(game, "m_EconomyManager", economy);
            game.OpenStartupGate();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (previousDialogueMode is DialogueMode mode)
                typeof(GameSettings).GetProperty(nameof(GameSettings.CurrentDialogueMode)).SetValue(null, mode);
            previousDialogueMode = null;
            if (game != null)
                typeof(GameManager).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(game, null);
            foreach (Object item in owned)
                if (item != null)
                    Object.Destroy(item);
            owned.Clear();
            yield return null;
        }

        [Test]
        public void ModeReplacementStopsBeforeStartingAndRejectsStaleTransitions()
        {
            game.RequestGameStateChange(GameState.Menu);
            var lifecycle = new List<string>();
            var first = new TestGameMode("first", lifecycle);
            var second = new TestGameMode("second", lifecycle);
            Assert.That(game.ReplaceMode(() => first), Is.True);
            Assert.That(game.ReplaceMode(() => second), Is.True);
            Assert.That(lifecycle, Is.EqualTo(new[] { "start first", "stop first", "start second" }));

            first.RequestReward();
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
            second.RequestReward();
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Reward));
            Assert.That(game.ReplaceMode(() => first), Is.False);
        }

        [Test]
        public void RestartWaitsForTheOldTickToFinishBeforeStartingAFreshMode()
        {
            game.RequestGameStateChange(GameState.Menu);
            var lifecycle = new List<string>();
            var first = new TestGameMode("first", lifecycle);
            var second = new TestGameMode("second", lifecycle);
            var instances = new Queue<IGameMode>(new IGameMode[] { first, second });
            Assert.That(game.ReplaceMode(instances.Dequeue), Is.True);
            first.RequestReward();
            first.OnTick = () =>
            {
                game.ResetGame();
                Assert.That(game.ActiveMode, Is.Null);
                lifecycle.Add("tick finished");
            };

            game.AdvanceWaveCountdown(0f);

            Assert.That(lifecycle, Is.EqualTo(new[] { "start first", "stop first", "tick finished", "start second" }));
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
        }

        sealed class TestGameMode : IGameMode
        {
            readonly string name;
            readonly List<string> lifecycle;
            IGameModeHost host;

            internal TestGameMode(string name, List<string> lifecycle)
            {
                this.name = name;
                this.lifecycle = lifecycle;
            }

            internal void RequestReward() => host.RequestGameStateChange(this, GameState.Reward);
            internal System.Action OnTick { get; set; }

            public void Start(IGameModeHost host)
            {
                this.host = host;
                lifecycle.Add("start " + name);
            }

            public void Stop(bool restarting) => lifecycle.Add("stop " + name);
            public bool IsValidTransition(GameState currentState, GameState newState) =>
                currentState == GameState.Menu && newState == GameState.Reward;
            public bool IsEncounterResting => false;
            public WaveRewardQuality PendingReward => WaveRewardQuality.None;
            public void Tick(float elapsed) => OnTick?.Invoke();
            public void StartGame(Hero hero) { }
            public void RecruitmentCommitted(Hero hero) { }
            public void HeroLevelCommitted() { }
            public bool CanLoadGame => false;
            public bool TryLoadGame() => false;
            public void PartyWiped() { }
            public bool CanReset() => host.CurrentGameState == GameState.Reward;
            public void SkipReward() { }
            public void GrantDevItems() { }
            public bool CanCommitWave(Guid encounter) => false;
            public void WaveCompleted(Guid encounter) { }
            public int? GetRecruitmentCost(GameObject prefab) => null;
            public bool StartsNewPartyOnRecruit => false;
            public void AutoLevelHeroes() { }
            public void AwardEnemyDefeat(Enemy enemy, DamageInfo damage) { }
            public bool PlayHeroQuip(DialogueTrigger trigger, Hero hero) => false;
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CampaignSaveRequiresExplicitLoadAndRecruitingReplacesIt(bool load)
        {
            var template = Template<Hero>("Saved knight");
            var data = Asset<HeroData>();
            data.HeroClass = HeroClass.Knight;
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.abilities = new List<Ability> { Asset<Ability>() };
            SetField(template, "m_heroData", data);
            var recruits = Asset<RecruitList>();
            recruits.AddHeroPrefab(template.gameObject);
            heroes.RecruitCatalog = recruits;

            var enemy = EnemyTemplate("Checkpoint enemy", 1);
            var wave = new EnemyWave { m_Enemies = new List<GameObject> { enemy.gameObject } };
            var level = Asset<LevelSO>();
            level.preBossWaveCount = 2;
            level.Waves = new List<EnemyWave> { wave };
            level.bossWave = wave;
            var zone = Asset<ZoneSO>();
            zone.levels = new List<LevelSO> { level };
            Assert.That(levels.TryInitializeLevelManager(new[] { zone }, 2), Is.True);

            string key = System.IO.Path.Combine(Application.temporaryCachePath, $"OverlayHeroes.Tests.{Guid.NewGuid()}" + ".json");
            var checkpoint = new CampaignCheckpoint(key);
            var savedEssence = BigInteger.Parse("123456789012345678901234567890");
            checkpoint.Save(new CampaignRunSave
            {
                version = CampaignRunSave.CurrentVersion,
                progression = new CampaignSaveDto { wave = 1 },
                heroes = new[]
                {
                    new HeroSave { heroClass = HeroClass.Knight, level = 4, attributes = new Attributes { Strength = 4 } },
                    new HeroSave { heroClass = HeroClass.Knight, level = 2, attributes = new Attributes { Luck = 2 } }
                },
                inventory = load ? null : new InventorySave
                {
                    items = new[] { new OwnedItem { item = new RolledItem { instanceId = "old-gear" } } }
                },
                essence = savedEssence.ToString(),
                essenceEarned = "250"
            });

            try
            {
                game.RequestGameStateChange(GameState.Menu);
                Assert.That(game.ReplaceMode(() => new CampaignGameMode(levels, heroes, enemies, economy,
                    new ProgressionPresentationDelays(), checkpoint)), Is.True);
                Assert.That(game.CanLoadGame, Is.True);
                Assert.That(levels.curWaveInLevel, Is.Zero);
                Assert.That(heroes.GetHeroParty(), Is.Empty);
                Assert.That(economy.Essence.Value, Is.EqualTo(BigInteger.Zero));

                if (load)
                {
                    Assert.That(game.TryLoadGame(), Is.True);
                    Hero hero = heroes.GetHeroParty().Single();
                    Assert.That(game.Inventory.Count, Is.Zero);
                    Assert.That(levels.curWaveInLevel, Is.EqualTo(1));
                    Assert.That(hero.currentLevel.Value, Is.EqualTo(4));
                    Assert.That(hero.GetAttributes().Strength, Is.EqualTo(4));
                    Assert.That(hero.GetAttributes().Vitality, Is.EqualTo(1));
                    Assert.That(economy.Essence.Value, Is.EqualTo(savedEssence));
                    Assert.That(economy.EssenceEarned, Is.EqualTo(new BigInteger(250)));
                    game.AdvanceWaveCountdown(5f);
                    DefeatWaveEnemy();
                    Assert.That(checkpoint.TryRead(out var next, out _, out _), Is.True);
                    Assert.That(next.progression.phase, Is.EqualTo(EncounterPhase.BossWave));
                    Assert.That(next.heroes.Single(member => member.level == 4).attributes.Strength, Is.EqualTo(4));
                }
                else
                {
                    heroes.AddHeroToParty(template.gameObject);
                    Hero recruit = heroes.GetHeroParty().Single();
                    Assert.That(recruit.currentLevel.Value, Is.EqualTo(1));
                    Assert.That(checkpoint.TryRead(out var replacement, out var balance, out _), Is.True);
                    Assert.That(replacement.progression.wave, Is.Zero);
                    Assert.That(replacement.heroes.Single().level, Is.EqualTo(1));
                    Assert.That(replacement.inventory.items, Is.Empty);
                    Assert.That(balance, Is.EqualTo(BigInteger.Zero));

                    economy.CreditEssence(10000);
                    for (int point = 0; point < 3; point++)
                        Assert.That(LevelingService.TryPurchaseLevel(recruit, economy, AttributeList.Luck), Is.True);
                    BigInteger afterUpgrades = economy.Essence.Value;

                    game.ResetGame();
                    Assert.That(game.TryLoadGame(), Is.True);
                    Hero restored = heroes.GetHeroParty().Single();
                    Assert.That(restored.currentLevel.Value, Is.EqualTo(4));
                    Assert.That(restored.GetAttributes().Luck, Is.EqualTo(4));
                    Assert.That(economy.Essence.Value, Is.EqualTo(afterUpgrades));
                    Assert.That(levels.curWaveInLevel, Is.Zero);
                    Assert.That(game.Inventory.Grant(new RolledItem { instanceId = "replacement-gear" }), Is.True);
                    game.ResetGame();
                    System.IO.File.Delete(key);
                    Assert.That(game.CanLoadGame, Is.False);
                    Assert.That(game.Inventory.Count, Is.Zero);
                }

                Assert.That(game.CanLoadGame, Is.False);
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        [Test]
        public void ResetDuringSpawnRollsBackTheStagedEnemyBeforeRestart()
        {
            var template = EnemyTemplate("Staged enemy", 1);
            template.gameObject.AddComponent<SpawnResetProbe>();
            var wave = new EnemyWave { m_Enemies = new List<GameObject> { template.gameObject } };
            var level = Asset<LevelSO>();
            level.preBossWaveCount = 1;
            level.Waves = new List<EnemyWave> { wave };
            level.bossWave = wave;
            var zone = Asset<ZoneSO>();
            zone.levels = new List<LevelSO> { level };
            Assert.That(levels.TryInitializeLevelManager(new[] { zone }, 2), Is.True);
            game.RequestGameStateChange(GameState.Menu);
            IGameMode previous = game.ActiveMode;
            GameObject staged = null;
            SpawnResetProbe.OnSpawn = instance =>
            {
                staged = instance;
                game.ResetGame();
            };

            try
            {
                game.StartGame(null);
                game.AdvanceWaveCountdown(5f);
            }
            finally
            {
                SpawnResetProbe.OnSpawn = null;
            }

            Assert.That(staged, Is.Not.Null);
            Assert.That(staged.activeSelf, Is.False);
            Assert.That(enemies.m_Enemies, Is.Empty);
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
            Assert.That(game.ActiveMode, Is.Not.SameAs(previous));
            game.StartGame(null);
            game.AdvanceWaveCountdown(5f);
            Assert.That(enemies.m_Enemies, Has.Count.EqualTo(1));
        }

        sealed class SpawnResetProbe : UnityEngine.MonoBehaviour
        {
            internal static System.Action<GameObject> OnSpawn;

            void OnEnable() => OnSpawn?.Invoke(gameObject);
        }

        [Test]
        public void StoppingModeCancelsACastOnARetainedHero()
        {
            var template = Template<Hero>("Caster");
            var data = Asset<HeroData>();
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            var authored = Asset<Ability>();
            authored.cost.stamina = 20f;
            data.abilities = new List<Ability> { authored };
            SetField(template, "m_heroData", data);
            heroes.RecruitHeroAtLevel(template.gameObject, 1);
            Hero hero = heroes.GetHeroParty().Single();
            var enemy = EnemyTemplate("Target", 1);
            enemies.SpawnWave(new EnemyWave { m_Enemies = new List<GameObject> { enemy.gameObject } });
            FinishIntro(hero, enemies.m_Enemies[0]);
            SetField(hero, "m_Busy", false);
            float startingStamina = hero.CombatantState.Stamina;
            hero.CastAbility();
            Assert.That(hero.CombatantState.Stamina, Is.EqualTo(startingStamina - 20f));

            typeof(GameManager).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(game, null);

            Assert.That(heroes.GetHeroParty().Single(), Is.SameAs(hero));
            Assert.That(hero.CombatantState.Stamina, Is.EqualTo(startingStamina - 10f));
            Assert.That(OwnedAbility(hero).isUseable, Is.False);
            Assert.That(enemies.m_Enemies, Is.Empty);
        }

        [Test]
        public void EncounterSelectsOnlyPreparedWavesAndPreservesAuthoredPool()
        {
            var opening = EnemyTemplate("Opening enemy", 1).gameObject;
            var later = EnemyTemplate("Later enemy", 1).gameObject;
            var level = Asset<LevelSO>();
            var empty = new EnemyWave { m_Enemies = new List<GameObject>() };
            level.Waves = new List<EnemyWave>
            {
                null, new EnemyWave { m_Enemies = new List<GameObject> { opening } },
                empty, new EnemyWave { m_Enemies = new List<GameObject> { later } }
            };
            level.preBossWaveCount = 2;
            level.bossWave = new EnemyWave { IsBossWave = true, m_Enemies = new List<GameObject> { opening } };
            var zone = Asset<ZoneSO>();
            zone.levels = new List<LevelSO> { level };

            Assert.That(levels.TryInitializeLevelManager(new[] { zone }, 2), Is.True);
            Assert.That(levels.InitializeLevel().m_Enemies, Is.EqualTo(new[] { opening }));
            Assert.That(level.Waves.Count, Is.EqualTo(4));
            Assert.That(level.Waves[0], Is.Null);
            Assert.That(level.Waves[2], Is.SameAs(empty));
            level.Waves[3].m_Enemies.Clear();
            AdvanceFixtureProgression();
            Assert.That(levels.GetCurrentWave().m_Enemies, Is.EqualTo(new[] { later }));
            AdvanceFixtureProgression();
            Assert.That(levels.GetCurrentWave().IsBossWave, Is.True);
        }

        [Test]
        public void OnlyActiveSpawnedEncounterCanAdvanceCampaign()
        {
            var prefab = EnemyTemplate("Campaign enemy", 1).gameObject;
            var wave = new EnemyWave { m_Enemies = new List<GameObject> { prefab } };
            var level = Asset<LevelSO>();
            level.preBossWaveCount = 2;
            level.Waves = new List<EnemyWave> { wave };
            level.bossWave = wave;
            var zone = Asset<ZoneSO>();
            zone.levels = new List<LevelSO> { level };
            Assert.That(levels.TryInitializeLevelManager(new[] { zone }, 2), Is.True);
            game.RequestGameStateChange(GameState.Menu);
            game.StartGame(null);

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            object mode = game.ActiveMode;
            var pending = mode.GetType().GetField("pendingEncounter", flags);
            Guid wipedEncounter = Guid.Empty;
            using var wiped = RuntimeEvents.EnemyPartyWiped.Subscribe(encounter => wipedEncounter = encounter);
            int waveCompletions = 0;
            using var completed = RuntimeEvents.WaveCompleted.Subscribe(_ => waveCompletions++);

            RuntimeEvents.EnemyPartyWiped.Publish((Guid)pending.GetValue(mode));
            Assert.That(levels.curWaveInLevel, Is.Zero);
            wipedEncounter = Guid.Empty;
            game.AdvanceWaveCountdown(5f);
            Enemy corpse;
            using (CombatEvents.EnemyDefeated.Subscribe(_ => throw new System.InvalidOperationException("Broken kill presentation")))
            {
                LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("Broken kill presentation"));
                corpse = DefeatWaveEnemy(finishPresentation: false);
            }
            Assert.That(corpse.gameObject.activeInHierarchy, Is.True);
            Assert.That(enemies.m_Enemies, Is.Empty);
            Assert.That(wipedEncounter, Is.EqualTo(Guid.Empty));
            var active = mode.GetType().GetField("activeEncounter", flags);
            RuntimeEvents.EnemyPartyWiped.Publish((Guid)active.GetValue(mode));
            Assert.That(levels.curWaveInLevel, Is.Zero);
            FinishDeathPresentation(corpse);
            Guid first = wipedEncounter;
            Assert.That(first, Is.Not.EqualTo(Guid.Empty));
            Assert.That(levels.curWaveInLevel, Is.EqualTo(1));

            RuntimeEvents.EnemyPartyWiped.Publish(first);
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Resting));
            game.AdvanceWaveCountdown(7f);
            RuntimeEvents.EnemyPartyWiped.Publish(first);
            game.ResetGame();
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Fight));
            Assert.That(levels.curWaveInLevel, Is.EqualTo(1));
            Assert.That(waveCompletions, Is.EqualTo(1));

            game.GameOver(OverlayHeroes.Core.Unit.Value);
            game.StartGame(null);
            game.AdvanceWaveCountdown(5f);
            RuntimeEvents.EnemyPartyWiped.Publish(first);
            Assert.That(levels.curWaveInLevel, Is.Zero);
            Assert.That(waveCompletions, Is.EqualTo(1));

            using var resetOnVictory = RuntimeEvents.GameStateChanged.Subscribe(state =>
            {
                if (state == GameState.Victory)
                    game.ResetGame();
            });
            DefeatWaveEnemy();
            game.AdvanceWaveCountdown(30f);
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
            Assert.That(levels.curWaveInLevel, Is.Zero);
            Assert.That(waveCompletions, Is.EqualTo(1));
            Assert.That(enemies.m_Enemies, Is.Empty);

            game.StartGame(null);
            game.AdvanceWaveCountdown(5f);
            corpse = DefeatWaveEnemy(finishPresentation: false);
            game.ResetGame();
            FinishDeathPresentation(corpse);
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
            Assert.That(levels.curWaveInLevel, Is.Zero);
            Assert.That(waveCompletions, Is.EqualTo(1));
        }

        [Test]
        public void NestedDefeatsCommitEachRewardOnceAndPublishTheOriginalSpawnRoster()
        {
            var template = Template<Hero>("Reward hero");
            var data = Asset<HeroData>();
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.abilities = new List<Ability> { Asset<Ability>() };
            SetField(template, "m_heroData", data);
            heroes.AddHeroToParty(template.gameObject);
            Hero hero = heroes.GetHeroParty().Single();

            var enemyTemplate = EnemyTemplate("Reward enemy", 1);
            IReadOnlyList<Enemy> spawned = null;
            using (RuntimeEvents.EnemyRosterSpawned.Subscribe(roster => spawned = roster))
                enemies.SpawnWave(new EnemyWave { m_Enemies = new List<GameObject>
                    { enemyTemplate.gameObject, enemyTemplate.gameObject } });
            Enemy first = spawned[0];
            Enemy last = spawned[1];
            FinishIntro(first, last);

            var reward = typeof(Actor).GetProperty("EssenceReward", BindingFlags.Instance | BindingFlags.NonPublic);
            reward.SetValue(first, new BigInteger(10));
            reward.SetValue(last, new BigInteger(20));
            economy.SetEssenceScaling(1);
            var firstKill = new DamageInfo(hero, first, 10000f, 0f, 1f, DamageType.Physical, false);
            var lastKill = new DamageInfo(hero, last, 10000f, 0f, 1f, DamageType.Physical, false);
            var balances = new List<BigInteger>();
            using var defeated = CombatEvents.EnemyDefeated.Subscribe(death =>
            {
                balances.Add(economy.Essence.Value);
                if (death.Target == first)
                {
                    first.TakeDamage(firstKill);
                    last.TakeDamage(lastKill);
                }
            });

            first.TakeDamage(firstKill);
            CombatEvents.EnemyDefeated.Publish(lastKill);
            Assert.That(balances, Is.EqualTo(new BigInteger[] { 10, 30, 30 }));
            Assert.That(economy.EssenceEarned, Is.EqualTo(new BigInteger(30)));
            Assert.That(enemies.GetEnemyList(), Is.Empty);
            Assert.That(spawned, Is.EqualTo(new[] { first, last }));

            int wipes = 0;
            using var wiped = RuntimeEvents.EnemyPartyWiped.Subscribe(_ => wipes++);
            enemies.ResetEnemies();
            FinishDeathPresentation(last);
            Assert.That(wipes, Is.Zero);
        }

        [Test]
        public void FailedWavesAreSkippedWithoutVictoryAndKeepPacing()
        {
            Enemy broken = EnemyTemplate("Broken enemy", 1);
            Enemy ready = EnemyTemplate("Ready enemy", 1);
            var brokenWave = new EnemyWave { m_Enemies = new List<GameObject> { broken.gameObject } };
            var readyWave = new EnemyWave { m_Enemies = new List<GameObject> { ready.gameObject } };
            var first = Asset<LevelSO>();
            first.name = "First level";
            first.preBossWaveCount = 2;
            first.Waves = new List<EnemyWave> { brokenWave, readyWave };
            first.bossWave = brokenWave;
            var next = Asset<LevelSO>();
            next.preBossWaveCount = 1;
            next.Waves = new List<EnemyWave> { readyWave };
            next.bossWave = readyWave;
            var zone = Asset<ZoneSO>();
            zone.levels = new List<LevelSO> { first, next };
            Assert.That(levels.TryInitializeLevelManager(new[] { zone }, 2), Is.True);
            broken.enabled = false;

            int victories = 0;
            int completedWaves = 0;
            int defeatedBosses = 0;
            using var states = RuntimeEvents.GameStateChanged.Subscribe(state =>
            {
                if (state == GameState.Victory)
                    victories++;
            });
            using var waves = RuntimeEvents.WaveCompleted.Subscribe(_ => completedWaves++);
            using var bosses = RuntimeEvents.BossDefeated.Subscribe(_ => defeatedBosses++);
            void Tick(float seconds) => game.AdvanceWaveCountdown(seconds);

            game.RequestGameStateChange(GameState.Menu);
            game.StartGame(null);
            Tick(4f);
            Assert.That(levels.curWaveInLevel, Is.Zero);
            LogAssert.Expect(LogType.Warning, "First level: Ordinary wave 1 failed to spawn any ready enemies and was skipped.");
            Tick(1f);
            Assert.That(levels.curWaveInLevel, Is.EqualTo(1));
            Assert.That(victories, Is.Zero);
            Assert.That(completedWaves, Is.Zero);
            Tick(6f);
            Assert.That(enemies.m_Enemies, Is.Empty);
            Tick(1f);
            DefeatWaveEnemy();
            Assert.That(victories, Is.EqualTo(1));
            Assert.That(completedWaves, Is.EqualTo(1));

            LogAssert.Expect(LogType.Warning, "First level: Boss wave failed to spawn any ready enemies and was skipped.");
            Tick(1f);
            Tick(7f);
            Assert.That(levels.currentLevelInZone, Is.EqualTo(1));
            Assert.That(levels.GetLevelsCompleted(), Is.Zero);
            Assert.That(defeatedBosses, Is.Zero);
            Assert.That(victories, Is.EqualTo(1));
            Tick(9f);
            Assert.That(enemies.m_Enemies, Is.Empty);
            Tick(1f);
            Assert.That(enemies.m_Enemies, Has.Count.EqualTo(1));
            DefeatWaveEnemy();
            game.GameOver(OverlayHeroes.Core.Unit.Value);
            Tick(20f);
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
            Assert.That(enemies.m_Enemies, Is.Empty);
        }

        [Test]
        public void ResetAndStopCancelPendingWavesBeforeRestart()
        {
            Enemy template = EnemyTemplate("Campaign enemy", 1);
            var wave = new EnemyWave { m_Enemies = new List<GameObject> { template.gameObject } };
            var level = Asset<LevelSO>();
            level.preBossWaveCount = 1;
            level.Waves = new List<EnemyWave> { wave };
            level.bossWave = wave;
            var zone = Asset<ZoneSO>();
            zone.levels = new List<LevelSO> { level };
            Assert.That(levels.TryInitializeLevelManager(new[] { zone }, 2), Is.True);
            game.RequestGameStateChange(GameState.Menu);

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            void Tick(float seconds) => game.AdvanceWaveCountdown(seconds);
            game.StartGame(null);
            Tick(2f);
            game.ResetGame();
            Tick(20f);
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
            Assert.That(enemies.m_Enemies, Is.Empty);

            game.StartGame(null);
            Tick(5f);
            DefeatWaveEnemy();
            typeof(GameManager).GetMethod("OnDisable", flags).Invoke(game, null);
            Tick(20f);
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
            Assert.That(enemies.m_Enemies, Is.Empty);

            typeof(GameManager).GetMethod("OnEnable", flags).Invoke(game, null);
            game.StartGame(null);
            Tick(4f);
            Assert.That(enemies.m_Enemies, Is.Empty);
            Tick(1f);
            Assert.That(enemies.m_Enemies, Has.Count.EqualTo(1));
        }

        [Test]
        public void CampaignSkipsTestingZonesAndLevelsWithoutChangingAuthoredLists()
        {
            var wave = new EnemyWave { m_Enemies = new List<GameObject> { EnemyTemplate("Production enemy", 1).gameObject } };
            var first = Asset<LevelSO>();
            first.preBossWaveCount = 1;
            first.Waves = new List<EnemyWave> { wave };
            first.bossWave = wave;
            var last = Object.Instantiate(first);
            owned.Add(last);
            var testingLevel = Asset<LevelSO>();
            testingLevel.Testing = true;

            var testingZone = Asset<ZoneSO>();
            testingZone.Testing = true;
            var firstZone = Asset<ZoneSO>();
            firstZone.levels = new List<LevelSO> { testingLevel, first, testingLevel, last };
            var emptyProductionZone = Asset<ZoneSO>();
            emptyProductionZone.levels = new List<LevelSO> { testingLevel };

            Assert.That(levels.TryInitializeLevelManager(new[] { testingZone, firstZone, emptyProductionZone }, 2), Is.True);
            Assert.That(levels.zones, Is.EqualTo(new[] { firstZone }));
            Assert.That(levels.GetCurrentLevel(), Is.SameAs(first));
            Assert.That(levels.GetZoneProgression().y, Is.EqualTo(2f));
            levels.CompleteEncounter();
            levels.CompleteEncounter();
            Assert.That(levels.GetCurrentLevel(), Is.SameAs(last));
            Assert.That(firstZone.levels, Is.EqualTo(new[] { testingLevel, first, testingLevel, last }));

            LogAssert.Expect(LogType.Error, "RuntimeContentCatalog: The runtime catalog contains no production zones with playable levels.");
            Assert.That(levels.TryInitializeLevelManager(new[] { testingZone, emptyProductionZone }, 2), Is.False);
        }

        [Test]
        public void ConfirmedModeSwitchSavesTheOutgoingRunAndResetsGameplayInPlace()
        {
            var template = Template<Hero>("Switching knight");
            var data = Asset<HeroData>();
            data.HeroClass = HeroClass.Knight;
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.abilities = new List<Ability> { Asset<Ability>() };
            SetField(template, "m_heroData", data);

            var wave = new EnemyWave
            {
                m_Enemies = new List<GameObject> { EnemyTemplate("Switching enemy", 1).gameObject }
            };
            var level = Asset<LevelSO>();
            level.preBossWaveCount = 1;
            level.Waves = new List<EnemyWave> { wave };
            level.bossWave = wave;
            var zone = Asset<ZoneSO>();
            zone.levels = new List<LevelSO> { level };
            Assert.That(levels.TryInitializeLevelManager(new[] { zone }, 2), Is.True);

            const string modePreference = "overlayheroes.gameMode";
            int previousMode = PlayerPrefs.GetInt(modePreference, -1);
            string checkpointKey = System.IO.Path.Combine(Application.temporaryCachePath, $"OverlayHeroes.Tests.{Guid.NewGuid()}" + ".json");
            var checkpoint = new CampaignCheckpoint(checkpointKey);
            try
            {
                game.RequestGameStateChange(GameState.Menu);
                Assert.That(game.ReplaceMode(() => new CampaignGameMode(levels, heroes, enemies, economy,
                    new ProgressionPresentationDelays(), checkpoint)), Is.True);
                heroes.AddHeroToParty(template.gameObject);
                game.AdvanceWaveCountdown(5f);
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Fight));
                Assert.That(enemies.m_Enemies, Has.Count.EqualTo(1));
                economy.CreditEssence(125);

                var scene = game.gameObject.scene;
                Assert.That(game.TrySelectMode(GameModeSelection.Chaos), Is.True);
                Assert.That(game.gameObject.scene, Is.EqualTo(scene));
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
                Assert.That(game.SelectedMode, Is.EqualTo(GameModeSelection.Chaos));
                Assert.That(heroes.GetHeroParty(), Is.Empty);
                Assert.That(enemies.m_Enemies, Is.Empty);
                Assert.That(economy.Essence.Value, Is.EqualTo(BigInteger.Zero));
                Assert.That(levels.CaptureCampaignCheckpoint().chaosSeed, Is.Positive);
                Assert.That(checkpoint.TryRead(out var saved, out var essence, out _), Is.True);
                Assert.That(saved.progression.chaosSeed, Is.Zero);
                Assert.That(saved.heroes.Single().heroClass, Is.EqualTo(HeroClass.Knight));
                Assert.That(essence, Is.EqualTo(new BigInteger(125)));
            }
            finally
            {
                System.IO.File.Delete(checkpointKey);
                if (previousMode < 0)
                    PlayerPrefs.DeleteKey(modePreference);
                else
                    PlayerPrefs.SetInt(modePreference, previousMode);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void ChaosKeepsItsBossCadenceAndResumesTheShuffledOrder()
        {
            var wave = new EnemyWave
            {
                m_Enemies = new List<GameObject> { EnemyTemplate("Chaos enemy", 1).gameObject }
            };
            var zones = new List<ZoneSO>();
            for (int index = 0; index < 2; index++)
            {
                var level = Asset<LevelSO>();
                level.LevelName = $"Boss level {index + 1}";
                level.preBossWaveCount = 3;
                level.Waves = index == 0 ? new List<EnemyWave> { wave, wave, wave } : new List<EnemyWave>();
                level.bossWave = wave;
                var zone = Asset<ZoneSO>();
                zone.levels = new List<LevelSO> { level };
                zones.Add(zone);
            }

            Assert.That(levels.TryInitializeLevelManager(zones, 2), Is.True);
            levels.RestartCampaign(chaos: true);
            var bosses = new HashSet<EnemyWave>();
            var ordinary = new HashSet<EnemyWave>();
            var expected = new List<(string Zone, string Level, EnemyWave Wave, bool Boss)>();
            CampaignSaveDto save = null;
            string blockLevel = null;
            for (int waveNumber = 1; waveNumber <= 20; waveNumber++)
            {
                if (waveNumber % 5 == 1)
                    blockLevel = levels.CurrentLevelName;
                if (waveNumber == 8)
                    save = JsonUtility.FromJson<CampaignSaveDto>(JsonUtility.ToJson(levels.CaptureCampaignCheckpoint()));

                EnemyWave waveInBlock = levels.GetCurrentWave();
                Assert.That(waveInBlock, Is.Not.Null);
                Assert.That(levels.GetCurrentWave(), Is.SameAs(waveInBlock));
                Assert.That(levels.inBossWave, Is.EqualTo(waveNumber % 5 == 0));
                Assert.That(levels.CurrentZoneName, Is.EqualTo($"[Chaos Zone {(waveNumber - 1) / 10 + 1}]"));
                Assert.That(levels.CurrentLevelName, Is.EqualTo(blockLevel));
                if (levels.inBossWave)
                {
                    Assert.That(bosses.Add(waveInBlock), Is.True);
                    Assert.That(levels.GetCurrentLevel().LevelName, Is.EqualTo(blockLevel));
                }
                else
                    ordinary.Add(waveInBlock);
                if (waveNumber % 10 == 0)
                    bosses.Clear();
                if (waveNumber >= 8)
                    expected.Add((levels.CurrentZoneName, blockLevel, waveInBlock, levels.inBossWave));
                levels.CompleteEncounter();
            }
            Assert.That(ordinary.Count, Is.LessThanOrEqualTo(3));

            levels.RestartCampaign(chaos: true);
            levels.SetCampaign(levels.ReadCampaign(save), save.chaosSeed);
            foreach (var encounter in expected)
            {
                Assert.That((levels.CurrentZoneName, levels.CurrentLevelName, levels.GetCurrentWave(), levels.inBossWave),
                    Is.EqualTo(encounter));
                levels.CompleteEncounter();
            }
        }

        [Test]
        public void InvalidContentWarnsAndSinglePhaseLevelsStillAdvanceAndSave()
        {
            var enemy = EnemyTemplate("Valid enemy", 1).gameObject;
            var usableWave = new EnemyWave { m_Enemies = new List<GameObject> { enemy } };
            var invalid = Asset<LevelSO>();
            invalid.name = "Invalid level";
            invalid.preBossWaveCount = 1;
            invalid.Waves = new List<EnemyWave>
            {
                new EnemyWave { m_Enemies = new List<GameObject> { Root("Missing enemy component"), null } }
            };
            var ordinaryOnly = Asset<LevelSO>();
            ordinaryOnly.name = "Ordinary level";
            ordinaryOnly.preBossWaveCount = 1;
            ordinaryOnly.Waves = new List<EnemyWave> { usableWave };
            var bossOnly = Asset<LevelSO>();
            bossOnly.name = "Boss level";
            bossOnly.bossWave = usableWave;
            var zone = Asset<ZoneSO>();
            zone.name = "Campaign zone";
            zone.levels = new List<LevelSO> { invalid, ordinaryOnly, bossOnly };
            var issues = new List<(Object Asset, bool Error, string Message)>();
            void Report(Object asset, bool error, string message) => issues.Add((asset, error, message));

            Assert.That(EncounterContent.TryPrepare(new[] { zone }, 1, Report, out var prepared), Is.True);
            Assert.That(prepared.Keys, Is.EquivalentTo(new[] { ordinaryOnly, bossOnly }));
            Assert.That(issues.All(issue => !issue.Error), Is.True);
            Assert.That(issues.Any(issue => issue.Asset == invalid && issue.Message.Contains("capacity is 1")), Is.True);
            Assert.That(issues.Any(issue => issue.Asset == invalid && issue.Message.Contains("Missing enemy component")), Is.True);
            Assert.That(issues.Any(issue => issue.Asset == invalid && issue.Message.Contains("missing prefab")), Is.True);
            Assert.That(issues.Any(issue => issue.Asset == invalid && issue.Message.Contains("no usable ordinary or boss waves")), Is.True);

            Assert.That(levels.TryInitializeLevelManager(new[] { zone }, 1), Is.True);
            Assert.That(levels.GetCurrentLevel(), Is.SameAs(ordinaryOnly));
            Assert.That(levels.inBossWave, Is.False);
            Assert.That(levels.GetCurrentWave(), Is.Not.Null);
            Assert.That(levels.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.LevelCompleted));
            Assert.That(levels.GetCurrentLevel(), Is.SameAs(bossOnly));
            Assert.That(levels.inBossWave, Is.True);
            Assert.That(levels.GetCurrentWave(), Is.Not.Null);
            Assert.That(levels.CompleteEncounter().Step, Is.EqualTo(ProgressionStep.CycleCompleted));

            var saved = JsonUtility.FromJson<CampaignSaveDto>(JsonUtility.ToJson(levels.CaptureCampaignCheckpoint()));
            var restored = levels.ReadCampaign(saved);
            Assert.That(restored.Campaign.Cycle, Is.EqualTo(1));
            Assert.That(restored.Campaign.CompletedWaves, Is.EqualTo(2));
            Assert.That(restored.Campaign.CompletedLevels, Is.EqualTo(2));
            Assert.That(restored.Campaign.CompletedZones, Is.EqualTo(1));
            Assert.That(zone.levels.Count, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator RecruitmentPublishesReadyHeroAndRepeatedInitializationKeepsState()
        {
            var template = Template<Hero>("Hero template");
            Object.DestroyImmediate(template.GetComponent<ActorPresentation>());
            var authored = Asset<Ability>();
            var data = Asset<HeroData>();
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.abilities = new List<Ability> { authored };
            SetField(template, "m_heroData", data);

            Hero recruited = null;
            Ability clone = null;
            using (RuntimeEvents.HeroRecruited.Subscribe(hero =>
            {
                recruited = hero;
                Assert.That(heroes.m_Party, Is.EqualTo(new[] { hero }));
                Assert.That(hero.CombatantState.Health, Is.EqualTo(100f));
                Assert.That(hero.CombatantState.IsTargetable, Is.True);
                Assert.That(hero.IsTargetable, Is.False);
                Assert.That(hero.GetAttributes().Vitality, Is.EqualTo(1));
                Assert.That(hero.currentPosition, Is.Zero);
                clone = OwnedAbility(hero);
                Assert.That(clone.Owner, Is.SameAs(hero));
                Assert.That(clone, Is.Not.SameAs(authored));
            }))
                heroes.AddHeroToParty(template.gameObject);

            Assert.That(recruited, Is.Not.Null);
            Assert.That(recruited.GetComponent<ActorPresentation>(), Is.Null);
            var state = recruited.CombatantState;
            var damage = new DamageInfo(recruited, recruited, 10f, 0f, 1f, DamageType.Physical, false);
            Assert.That(recruited.TakeDamage(damage), Is.Zero);
            yield return new WaitForSeconds(1.5f);
            Assert.That(recruited.IsTargetable, Is.True);
            recruited.ProcessStamina(10f);
            typeof(Actor).GetMethod("InitializeActor", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(recruited, null);
            Assert.That(recruited.CombatantState, Is.SameAs(state));
            Assert.That(state.Stamina, Is.EqualTo(40f));
            Assert.That(OwnedAbility(recruited), Is.SameAs(clone));
            yield return null;
        }

        [UnityTest]
        public IEnumerator FailedRecruitmentLeavesNoInstanceOrRosterEntry()
        {
            var template = Template<Hero>("Malformed hero");
            LogAssert.Expect(LogType.Warning, "Cannot spawn Malformed hero: Hero data, attributes, or base stats are missing.");
            int publications = 0;
            using (RuntimeEvents.HeroRecruited.Subscribe(_ => publications++))
                heroes.AddHeroToParty(template.gameObject);

            Assert.That(publications, Is.Zero);
            Assert.That(heroes.m_Party, Is.Empty);
            yield return null;
            Assert.That(heroSlots.childCount, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator WaveRetriesThenPublishesOnlyReadyEnemies()
        {
            var first = EnemyTemplate("First", 2);
            var malformed = Template<Enemy>("Malformed enemy");
            var second = EnemyTemplate("Second", 1);
            var wave = new EnemyWave { m_Enemies = new List<GameObject> { first.gameObject, malformed.gameObject, second.gameObject } };
            for (int attempt = 0; attempt < 3; attempt++)
                LogAssert.Expect(LogType.Warning, "Cannot spawn Malformed enemy: Enemy data, attributes, or base stats are missing.");
            int publications = 0;
            using (RuntimeEvents.EnemyRosterSpawned.Subscribe(roster =>
            {
                publications++;
                Assert.That(roster.Select(actor => actor.GetPreferredPosition()), Is.EqualTo(new[] { 1, 2 }));
                foreach (Enemy enemy in roster)
                {
                    Assert.That(enemy.CombatantState.IsTargetable, Is.True);
                    Assert.That(enemy.IsTargetable, Is.False);
                    Assert.That(OwnedAbility(enemy).Owner, Is.SameAs(enemy));
                }
                Assert.That(roster[0].transform.position, Is.EqualTo(enemySlots.GetChild(0).position));
                Assert.That(roster[1].transform.position, Is.EqualTo(enemySlots.GetChild(1).position));
            }))
                enemies.SpawnWave(wave);

            Assert.That(publications, Is.EqualTo(1));
            yield return null;
            Assert.That(enemySlots.childCount, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator RetirementCancelsWindupAndPreservesPoisonOnSurvivors()
        {
            Enemy casterTemplate = EnemyTemplate("Caster", 1);
            Enemy targetTemplate = EnemyTemplate("Target", 2);
            var authored = Asset<Ability>();
            authored.targeting.side = AbilityTargetSide.Allies;
            authored.targeting.position1 = false;
            casterTemplate.GetEnemyData().abilities = new List<Ability> { authored };
            var texture = new Texture2D(1, 1);
            owned.Add(texture);
            Sprite deathSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.zero);
            owned.Add(deathSprite);
            SetField(casterTemplate.GetComponent<ActorPresentation>(), "sprites",
                new ActorSprites { death = deathSprite });
            casterTemplate.gameObject.AddComponent<StatusEffectHandler>();
            targetTemplate.gameObject.AddComponent<StatusEffectHandler>();
            enemies.SpawnWave(new EnemyWave
            {
                m_Enemies = new List<GameObject> { casterTemplate.gameObject, targetTemplate.gameObject }
            });
            Enemy caster = enemies.m_Enemies[0];
            Enemy target = enemies.m_Enemies[1];
            FinishIntro(caster, target);
            Ability ability = OwnedAbility(caster);
            int hits = 0;
            using var damaged = CombatEvents.DamageResolved.Subscribe(result =>
            {
                if (result.Attacker == caster && result.Target == target && result.DamageType == DamageType.Physical)
                    hits++;
            });
            var casterStatus = caster.GetComponent<StatusEffectHandler>();
            var targetStatus = target.GetComponent<StatusEffectHandler>();
            targetStatus.ApplyMeter(new StatusEffectInfo(caster, target, StatusEffectType.Poison, 1f, 1f, .05f, 200f));
            casterStatus.ApplyMeter(new StatusEffectInfo(target, caster, StatusEffectType.Poison, 1f, 1f, .05f, 200f));
            Assert.That(casterStatus.HasAnyActiveStatus, Is.True);
            Assert.That(targetStatus.HasAnyActiveStatus, Is.True);
            float health = target.CombatantState.Health;
            float stamina = caster.CombatantState.Stamina;
            typeof(Actor).GetField("m_Busy", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(caster, false);
            caster.CastAbility();
            Assert.That(ability.isUseable, Is.False);
            Assert.That(hits, Is.Zero);

            int defeats = 0;
            int wipes = 0;
            bool wasInRosterAtDefeat = true;
            using var defeated = CombatEvents.EnemyDefeated.Subscribe(_ =>
            {
                defeats++;
                wasInRosterAtDefeat = enemies.m_Enemies.Contains(caster);
            });
            using var wiped = RuntimeEvents.EnemyPartyWiped.Subscribe(_ => wipes++);
            var lethal = new DamageInfo(target, caster, 10000f, 0f, 1f, DamageType.Physical, false);
            caster.TakeDamage(lethal);
            caster.TakeDamage(lethal);
            caster.Heal(new HealInfo(target, caster, 100f, 0f, 1f, false));
            caster.ProcessStamina(10f);
            caster.CastAbility();
            Assert.That(caster.IsAlive, Is.False);
            Assert.That(caster.CombatantState.IsTargetable, Is.False);
            Assert.That(caster.CombatantState.Health, Is.Zero);
            Assert.That(caster.CombatantState.Stamina, Is.EqualTo(stamina));
            Assert.That(casterStatus.HasAnyActiveStatus, Is.False);
            Assert.That(caster.gameObject.activeInHierarchy, Is.True);
            Assert.That(caster.GetComponent<SpriteRenderer>().sprite, Is.SameAs(deathSprite));
            Assert.That(caster.GetComponent<OverlayHeroes.Platform.PresentationExpiry>(), Is.Not.Null);
            Assert.That(enemies.m_Enemies, Is.EqualTo(new[] { target }));
            Assert.That(defeats, Is.EqualTo(1));
            Assert.That(wasInRosterAtDefeat, Is.False);

            yield return new WaitForSeconds(.15f);
            Assert.That(hits, Is.Zero);
            Assert.That(ability == null, Is.True);
            Assert.That(target.CombatantState.Health, Is.LessThan(health));

            enemies.ResetEnemies();
            Assert.That(enemies.m_Enemies, Is.Empty);
            Assert.That(target.IsAlive, Is.False);
            Assert.That(targetStatus.HasAnyActiveStatus, Is.False);
            Assert.That(defeats, Is.EqualTo(1));
            Assert.That(wipes, Is.Zero);
        }

        [UnityTest]
        public IEnumerator AscendingKeepsItsSpriteWhileAnAcceptedCastResolves()
        {
            Hero template = Template<Hero>("Ascending hero");
            template.gameObject.AddComponent<StatusEffectHandler>();
            HeroData data = Asset<HeroData>();
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            var authored = Asset<Ability>();
            authored.animation = AbilityAnimation.Ability;
            authored.cooldownDefinition.seconds = 10f;
            data.abilities = new List<Ability> { authored };
            SetField(template, "m_heroData", data);

            var texture = new Texture2D(3, 1);
            owned.Add(texture);
            Sprite idle = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.zero);
            Sprite ascending = Sprite.Create(texture, new Rect(1, 0, 1, 1), Vector2.zero);
            Sprite abilitySprite = Sprite.Create(texture, new Rect(2, 0, 1, 1), Vector2.zero);
            owned.Add(idle);
            owned.Add(ascending);
            owned.Add(abilitySprite);
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            SetField(template.GetComponent<ActorPresentation>(), "sprites",
                new ActorSprites { idle = idle, attack = idle, ability = abilitySprite, levelup = ascending });
            typeof(Actor).GetField("ascendingDuration", fields).SetValue(template, .3f);
            heroes.RecruitHeroAtLevel(template.gameObject, 1);
            Hero hero = heroes.GetHeroParty().Single();
            var sprite = hero.GetComponent<SpriteRenderer>();
            Assert.That(sprite.sprite, Is.SameAs(ascending), "Intro shares the authored LevelUp sprite.");
            Ability ability = OwnedAbility(hero);
            var enemy = EnemyTemplate("Target", 1);
            enemies.SpawnWave(new EnemyWave { m_Enemies = new List<GameObject> { enemy.gameObject } });
            Enemy target = enemies.m_Enemies.Single();
            FinishIntro(hero, target);
            int effects = 0;
            using var damaged = CombatEvents.DamageResolved.Subscribe(result =>
            {
                if (result.Attacker == hero && result.Target == target)
                    effects++;
            });
            var dialogue = Root("Dialogue", false).AddComponent<DialogueCoordinatorService>();
            ((Sisus.Init.IInitializable<HeroManager>)dialogue).Init(heroes);
            var statuses = hero.GetComponent<StatusEffectHandler>();
            statuses.ApplyMeter(new StatusEffectInfo(hero, hero, StatusEffectType.Poison, 5f, .1f, .05f, 200f));
            Assert.That(statuses.HasAnyActiveStatus, Is.True);

            typeof(Actor).GetField("m_Busy", fields).SetValue(hero, false);
            hero.CastAbility();
            Assert.That(sprite.sprite, Is.SameAs(abilitySprite));
            Assert.That(ability.isUseable, Is.False);
            Assert.That(effects, Is.Zero);
            Assert.That(LevelingService.TryGrantLevels(hero, 1), Is.True);
            Assert.That(hero.IsAscending, Is.True);
            Assert.That(ability.isUseable, Is.True);
            float health = hero.CombatantState.Health;
            float stamina = hero.CombatantState.Stamina;
            hero.TakeDamage(new DamageInfo(hero, hero, 10000f, 0f, 1f, DamageType.Physical, false));
            hero.ProcessStamina(10f);
            statuses.ApplyMeter(new StatusEffectInfo(hero, hero, StatusEffectType.Freeze, 5f, 1f, .1f, 200f));
            Assert.That(sprite.sprite, Is.SameAs(ascending));
            Assert.That(statuses.HasActiveStatus(StatusEffectType.Freeze), Is.False);

            dialogue.Queue.Enqueue(new DialogueLine<Sprite>(new LocalizedText("test.speaker"),
                new LocalizedText("test.line"), null, false));
            yield return new WaitForSeconds(.45f);
            Assert.That(hero.IsAscending, Is.True);
            Assert.That(effects, Is.Zero);
            Assert.That(sprite.sprite, Is.SameAs(ascending));
            Assert.That(hero.CombatantState.Health, Is.EqualTo(health));
            Assert.That(hero.CombatantState.Stamina, Is.EqualTo(stamina));
            Assert.That(statuses.HasAnyActiveStatus, Is.True);

            Assert.That(LevelingService.TryGrantLevels(hero, 1), Is.True);
            dialogue.Queue.Skip();
            yield return new WaitUntil(() => effects == 1);
            Assert.That(statuses.HasAnyActiveStatus, Is.False);
            Assert.That(hero.IsAscending, Is.True);
            Assert.That(sprite.sprite, Is.SameAs(ascending));
            yield return new WaitForSeconds(.35f);
            Assert.That(hero.IsAscending, Is.False);
            Assert.That(sprite.sprite, Is.SameAs(idle));
        }

        [UnityTest]
        public IEnumerator HolyStrikeDoesNotStartWhenTheEnemyRosterIsEmpty()
        {
            Hero template = Template<Hero>("Cleric");
            var data = Asset<HeroData>();
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            var holyStrike = Resources.Load<Ability>("Abilities/Hero/Cleric/Cleric-Holy Strike");
            Assert.That(holyStrike, Is.Not.Null);
            data.abilities = new List<Ability> { holyStrike };
            SetField(template, "m_heroData", data);
            heroes.RecruitHeroAtLevel(template.gameObject, 1);
            Hero hero = heroes.GetHeroParty().Single();
            typeof(Actor).GetField("m_Busy", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(hero, false);
            float stamina = hero.CombatantState.Stamina;

            Assert.That(enemies.GetEnemyList(), Is.Empty);
            Assert.That(hero.StaminaPercentage(), Is.GreaterThan(.5f));
            Assert.DoesNotThrow(hero.CastAbility);
            Assert.That(OwnedAbility(hero).isUseable, Is.True);
            Assert.That(hero.CombatantState.Stamina, Is.EqualTo(stamina));
            yield return null;
        }

        [UnityTest]
        public IEnumerator CastCancelsWithoutRetargetingAndRefundsActualSpend()
        {
            var template = Template<Hero>("Caster");
            var data = Asset<HeroData>();
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            var authored = Asset<Ability>();
            authored.cost.stamina = 20f;
            authored.cost.requireFullStamina = false;
            authored.cooldownDefinition.seconds = 5f;
            data.abilities = new List<Ability> { authored };
            SetField(template, "m_heroData", data);
            heroes.RecruitHeroAtLevel(template.gameObject, 1);
            Hero hero = heroes.GetHeroParty().Single();
            var first = EnemyTemplate("First", 1);
            var second = EnemyTemplate("Second", 2);
            enemies.SpawnWave(new EnemyWave { m_Enemies = new List<GameObject> { first.gameObject, second.gameObject } });
            Enemy locked = enemies.m_Enemies[0];

            FinishIntro(hero, enemies.m_Enemies[0], enemies.m_Enemies[1]);
            Enemy replacement = enemies.m_Enemies[1];
            float originalHealth = replacement.CombatantState.Health;
            Ability ability = OwnedAbility(hero);
            using var noRegeneration = hero.ApplyModifier(new CombatModifier("test-regeneration",
                CombatStat.StaminaRegeneration, ModifierOperation.Multiply, 0f,
                "test-regeneration", ModifierStackingPolicy.Stack));
            hero.ProcessStamina(hero.CombatantState.Stamina - 5f);
            typeof(Actor).GetField("m_Busy", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(hero, false);
            hero.CastAbility();
            Assert.That(hero.CombatantState.Stamina, Is.Zero);

            int misses = 0;
            float refunded = 0f;
            using var resolved = CombatEvents.DamageResolved.Subscribe(result =>
            {
                if (result.Outcome == DamageOutcome.Miss && result.Target == locked)
                {
                    misses++;
                    refunded = hero.CombatantState.Stamina;
                }
            });
            locked.TakeDamage(new DamageInfo(hero, locked, 10000f, 0f, 1f, DamageType.Physical, false));
            yield return new WaitForSeconds(.3f);

            Assert.That(misses, Is.EqualTo(1));
            Assert.That(refunded, Is.EqualTo(2.5f).Within(.001f));
            Assert.That(replacement.CombatantState.Health, Is.EqualTo(originalHealth));
            Assert.That(ability.isUseable, Is.False);
            yield return new WaitForSeconds(1f);
            Assert.That(ability.isUseable, Is.True);
            Assert.That(misses, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator AuthoredCastResolvesSurvivingLockedTargetsAndReportsActualHealing()
        {
            var template = Template<Hero>("Authored caster");
            var data = Asset<HeroData>();
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.baseStats.s_AttackDamage = 1f;
            var authored = Asset<Ability>();
            authored.targeting.position2 = true;
            authored.targeting.maximumTargets = 2;
            authored.conditions.minimumValidTargets = 2;
            authored.damage.canCritical = false;
            authored.damage.canBeDodged = false;
            data.abilities = new List<Ability> { authored };
            SetField(template, "m_heroData", data);
            heroes.RecruitHeroAtLevel(template.gameObject, 1);
            Hero hero = heroes.GetHeroParty().Single();
            var first = EnemyTemplate("First", 1);
            var second = EnemyTemplate("Second", 2);
            enemies.SpawnWave(new EnemyWave { m_Enemies = new List<GameObject> { first.gameObject, second.gameObject } });
            Enemy locked = enemies.m_Enemies[0];
            Enemy survivor = enemies.m_Enemies[1];
            FinishIntro(hero, locked, survivor);
            using var healingEfficiency = survivor.ApplyModifier(new CombatModifier("test-healing",
                CombatStat.HealingEfficiency, ModifierOperation.Add, 1f, "test-healing", ModifierStackingPolicy.Stack));
            float originalHealth = survivor.CombatantState.Health;
            typeof(Actor).GetField("m_Busy", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(hero, false);
            hero.CastAbility();
            Assert.That(OwnedAbility(hero).isUseable, Is.False);

            float damage = 0f;
            using var damaged = CombatEvents.DamageResolved.Subscribe(result =>
            {
                if (result.Target == survivor)
                    damage += result.DamageAmount;
            });
            locked.TakeDamage(new DamageInfo(hero, locked, 10000f, 0f, 1f, DamageType.Physical, false));
            yield return new WaitForSeconds(.3f);

            Assert.That(damage, Is.GreaterThan(0f));
            Assert.That(survivor.CombatantState.Health, Is.LessThan(originalHealth));
            float missing = survivor.CombatantState.MaximumHealth - survivor.CombatantState.Health;
            var healing = new List<float>();
            using var healed = CombatEvents.HealingResolved.Subscribe(result => healing.Add(result.HealAmount));
            var request = new HealInfo(hero, survivor, 10000f, 0f, 1f, false);
            CombatCommands.ApplyHealing(request);
            CombatCommands.ApplyHealing(request);
            Assert.That(healing, Is.EqualTo(new[] { missing }));
            Assert.That(request.HealAmount, Is.EqualTo(10000f));
        }

        [UnityTest]
        public IEnumerator PiercingLocksTheNextEnemyAtHalfStrength() => VerifyTargetExpansion(true);

        [UnityTest]
        public IEnumerator ConsecutiveTargetingIncludesAFrontNeighborFromTheLastSlot() => VerifyTargetExpansion(false);

        private IEnumerator VerifyTargetExpansion(bool piercing)
        {
            var template = Template<Hero>("Caster");
            var data = Asset<HeroData>();
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.baseStats.s_AttackDamage = 1f;
            var authored = Asset<Ability>();
            authored.targeting.position1 = piercing;
            authored.targeting.position2 = !piercing;
            authored.targeting.piercing = piercing;
            authored.targeting.affectedNeighbors = piercing ? 0 : 1;
            authored.damage.canCritical = false;
            authored.damage.canBeDodged = false;
            authored.staminaEffect.enabled = true;
            authored.staminaEffect.amount = 10f;
            data.abilities = new List<Ability> { authored };
            SetField(template, "m_heroData", data);
            heroes.RecruitHeroAtLevel(template.gameObject, 1);
            Hero hero = heroes.GetHeroParty().Single();

            var first = EnemyTemplate("Front", 1);
            var second = EnemyTemplate("Back", 2);
            enemies.SpawnWave(new EnemyWave { m_Enemies = new List<GameObject> { first.gameObject, second.gameObject } });
            Enemy front = enemies.m_Enemies[0];
            Enemy back = enemies.m_Enemies[1];
            FinishIntro(hero, front, back);
            float frontHealth = front.CombatantState.Health;
            float backHealth = back.CombatantState.Health;
            float backStamina = back.CombatantState.Stamina;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(Actor).GetField("m_Busy", flags).SetValue(hero, false);
            hero.CastAbility();
            Assert.That(OwnedAbility(hero).isUseable, Is.False);
            typeof(Actor).GetMethod("ResolvePendingCast", flags).Invoke(hero, null);

            float primaryDamage = frontHealth - front.CombatantState.Health;
            Assert.That(primaryDamage, Is.GreaterThan(0f));
            Assert.That(backHealth - back.CombatantState.Health, Is.EqualTo(primaryDamage * (piercing ? .5f : 1f)).Within(.001f));
            Assert.That(backStamina - back.CombatantState.Stamina, Is.EqualTo(piercing ? 5f : 10f).Within(.001f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator BusyActorsRegenerateAndRecoverAtTheirActivityRate()
        {
            Hero template = Template<Hero>("Recovering hero");
            var data = Asset<HeroData>();
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.abilities = new List<Ability> { Asset<Ability>() };
            SetField(template, "m_heroData", data);
            heroes.RecruitHeroAtLevel(template.gameObject, 1);
            Hero hero = heroes.GetHeroParty().Single();
            var state = hero.CombatantState;
            var stats = new CombatStats
            {
                MaximumHealth = 100f, MaximumStamina = 50f, HealthRegeneration = 4f, StaminaRegeneration = 8f
            };
            state.UpdateBaseStatsAndResources(stats, 20f, 20f);
            var advance = typeof(Actor).GetMethod("AdvanceCombat", BindingFlags.Instance | BindingFlags.NonPublic);

            advance.Invoke(hero, new object[] { 2f });
            Assert.That(state.Health, Is.EqualTo(28f));
            Assert.That(state.Stamina, Is.EqualTo(28f));

            FinishIntro(hero);
            hero.ProcessStamina(100f);
            Assert.That(hero.Activity, Is.EqualTo(CombatActivity.Recovering));
            advance.Invoke(hero, new object[] { 2f });
            Assert.That(state.Health, Is.EqualTo(32f));
            Assert.That(state.Stamina, Is.EqualTo(16f));

            state.UpdateBaseStatsAndResources(stats, 32f, 48f);
            advance.Invoke(hero, new object[] { 1f });
            Assert.That(hero.Activity, Is.EqualTo(CombatActivity.Normal));
            Assert.That(state.Health, Is.EqualTo(35.5f));
            Assert.That(state.Stamina, Is.EqualTo(50f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator WaveRestWaitsThroughDialogueAndFullResourcesUntilTheNextSpawn()
        {
            previousDialogueMode = GameSettings.CurrentDialogueMode;
            typeof(GameSettings).GetProperty(nameof(GameSettings.CurrentDialogueMode)).SetValue(null, DialogueMode.Full);
            var delays = new ProgressionPresentationDelays { betweenWaves = 3.25f };
            Hero template = Template<Hero>("Resting hero");
            var data = Asset<HeroData>();
            data.HeroClass = HeroClass.Knight;
            data.HeroName = "Resting Knight";
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            var authored = Asset<Ability>();
            authored.targeting.side = AbilityTargetSide.Self;
            authored.cost.stamina = 10f;
            data.abilities = new List<Ability> { authored };
            SetField(template, "m_heroData", data);
            heroes.RecruitHeroAtLevel(template.gameObject, 1);
            Hero hero = heroes.GetHeroParty().Single();
            Hero retired = RecruitEquipmentFixture(HeroClass.Cleric);
            var retiredState = retired.CombatantState;
            var state = hero.CombatantState;
            var stats = new CombatStats
            {
                MaximumHealth = 100f, MaximumStamina = 50f, HealthRegeneration = 80f, StaminaRegeneration = 40f
            };
            state.UpdateBaseStatsAndResources(stats, 20f, 10f);

            var enemy = EnemyTemplate("Next wave", 1);
            var wave = new EnemyWave
            {
                m_Enemies = new List<GameObject> { enemy.gameObject },
                RewardQuality = WaveRewardQuality.Common
            };
            var level = Asset<LevelSO>();
            level.preBossWaveCount = 2;
            level.Waves = new List<EnemyWave> { wave, wave };
            level.bossWave = wave;
            var zone = Asset<ZoneSO>();
            zone.levels = new List<LevelSO> { level };
            Assert.That(levels.TryInitializeLevelManager(new[] { zone }, 2), Is.True);
            game.RequestGameStateChange(GameState.Menu);
            Assert.That(game.ReplaceMode(() => new CampaignGameMode(levels, heroes, enemies, economy,
                delays, itemDrops: RewardFixtureDrops(1f))), Is.True);
            game.StartGame(hero);

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var tickActor = typeof(Actor).GetMethod("AdvanceCombat", flags);
            typeof(Actor).GetField("m_Busy", flags).SetValue(hero, false);

            game.AdvanceWaveCountdown(5f);
            DefeatWaveEnemy();
            Assert.That(hero.Activity, Is.EqualTo(CombatActivity.Normal));
            Assert.That(retired.Activity, Is.EqualTo(CombatActivity.Normal));
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Reward));
            Assert.That(game.PendingReward, Is.EqualTo(WaveRewardQuality.Common));
            game.AdvanceWaveCountdown(4f);
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Reward));
            game.SkipReward();
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Reward));
            game.Campaign.ClaimWaveRewards();
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Resting));
            Assert.That(hero.Activity, Is.EqualTo(CombatActivity.Resting));
            Assert.That(retired.Activity, Is.EqualTo(CombatActivity.Resting));
            float retiredStamina = retiredState.Stamina;
            heroes.DismissHeroFromParty(retired);
            tickActor.Invoke(retired, new object[] { 5f });
            Assert.That(retiredState.Stamina, Is.EqualTo(retiredStamina));
            Assert.That(retired.IsAlive, Is.False);

            AuthoredDialogueLine Line(string text) => new AuthoredDialogueLine
            {
                SpeakerId = DialogueSpeaker.HeroKnight, DialogueText = text
            };
            DialogueAsset conversation = Asset<DialogueAsset>();
            conversation.IsActive = true;
            conversation.Id = "test.rest";
            conversation.Trigger = DialogueTrigger.Rest;
            conversation.Exchanges = new List<DialogueExchange>
                {
                    new DialogueExchange { Opening = Line("First"), Replies = new List<AuthoredDialogueLine> { Line("Reply") } },
                    new DialogueExchange { Opening = Line("Last") }
                };
            var dialogueHost = Root("Dialogue", false);
            var dialogue = Sisus.Init.AddComponentExtensions.AddComponent<DialogueCoordinatorService, HeroManager>(dialogueHost, heroes);
            SetField(dialogue, "catalog", new[] { conversation });
            dialogueHost.SetActive(true);
            game.AdvanceWaveCountdown(1f);
            Assert.That(dialogue.Queue.IsActive, Is.False);
            game.AdvanceWaveCountdown(1f);
            Assert.That(dialogue.Queue.Current.Value.Text.EnglishFallback, Is.EqualTo("First"));
            Assert.That(dialogue.Queue.Current.Value.Speaker.EnglishFallback, Is.EqualTo(data.HeroName));
            Assert.That(dialogue.Queue.Current.Value.Speaker.Key, Is.EqualTo("hero.knight.name"));
            typeof(DialogueCoordinatorService).GetMethod("AdvanceDialogue", flags).Invoke(dialogue, new object[] { 6f });
            Assert.That(dialogue.Queue.Current.Value.Text.EnglishFallback, Is.EqualTo("Reply"));
            dialogue.Queue.Advance();
            Assert.That(dialogue.Queue.Current.Value.Text.EnglishFallback, Is.EqualTo("Last"));
            tickActor.Invoke(hero, new object[] { 10f });
            game.AdvanceWaveCountdown(10f);
            Assert.That(state.Health, Is.EqualTo(20f));
            Assert.That(state.Stamina, Is.EqualTo(10f));
            Assert.That(enemies.m_Enemies, Is.Empty);
            dialogue.Queue.Skip();

            tickActor.Invoke(hero, new object[] { 1f });
            game.AdvanceWaveCountdown(1f);
            Assert.That(state.Health, Is.EqualTo(100f));
            Assert.That(state.Stamina, Is.EqualTo(50f));
            Assert.That(hero.Activity, Is.EqualTo(CombatActivity.Resting));
            hero.CastAbility();
            Assert.That(OwnedAbility(hero).isUseable, Is.True);
            Assert.That(enemies.m_Enemies, Is.Empty);

            game.AdvanceWaveCountdown(.25f);
            Assert.That(enemies.m_Enemies, Has.Count.EqualTo(1));
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Fight));
            Assert.That(hero.Activity, Is.EqualTo(CombatActivity.Normal));

            DefeatWaveEnemy();
            dialogue.Queue.Enqueue(new DialogueLine<Sprite>(new LocalizedText("test.speaker"),
                new LocalizedText("test.reward"), null, false));
            dialogue.Queue.Skip();
            game.AdvanceWaveCountdown(4f);
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Reward));
            game.Campaign.ClaimWaveRewards();
            game.AdvanceWaveCountdown(2f);
            Assert.That(dialogue.Queue.IsActive, Is.True);
            typeof(GameManager).GetMethod("OnDisable", flags).Invoke(game, null);
            Assert.That(dialogue.Queue.IsActive, Is.False);
            game.AdvanceWaveCountdown(30f);
            Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
            Assert.That(enemies.m_Enemies, Is.Empty);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PaidUpgradeAndFreeGrantCommitOnceAndPreserveModifiers()
        {
            Hero template = Template<Hero>("Leveling hero");
            HeroData data = Asset<HeroData>();
            data.HeroClass = HeroClass.Knight;
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.idealAllocation = new Attributes { Strength = 100 };
            data.abilities = new List<Ability> { Asset<Ability>() };
            SetField(template, "m_heroData", data);
            heroes.RecruitHeroAtLevel(template.gameObject, 4);

            Hero hero = heroes.GetHeroParty().Single();
            var combat = hero.CombatantState;
            Assert.That(hero.currentLevel.Value, Is.EqualTo(4));
            Assert.That(combat.Health, Is.EqualTo(109f));
            Assert.That(combat.Health, Is.EqualTo(combat.MaximumHealth));
            Assert.That(combat.Stamina, Is.EqualTo(50f));
            Assert.That(hero.GetAttributes().Strength, Is.EqualTo(4));
            Assert.That(hero.LevelUp(), Is.False);
            Assert.That(hero.currentLevel.Value, Is.EqualTo(4));

            BigInteger cost = hero.requiredEssence;
            economy.Essence.Value = cost + 10;
            typeof(GameManager).GetProperty(nameof(GameManager.CurrentGameState)).SetValue(game, GameState.Victory);
            Assert.That(hero.LevelUp(), Is.False);
            typeof(GameManager).GetProperty(nameof(GameManager.CurrentGameState)).SetValue(game, GameState.Fight);
            SetField(game.ActiveMode, "waitingForNextWave", true);
            Assert.That(hero.LevelUp(), Is.False);
            SetField(game.ActiveMode, "waitingForNextWave", false);
            Assert.That(economy.Essence.Value, Is.EqualTo(cost + 10));

            var applyDamage = typeof(CombatantState).GetMethod("ApplyDamage", BindingFlags.Instance | BindingFlags.NonPublic);
            applyDamage.Invoke(combat, new object[] { 105f });
            FinishIntro(hero);
            hero.ProcessStamina(5f);
            using var modifier = hero.ApplyModifier(new CombatModifier("status", CombatStat.AttackDamage,
                ModifierOperation.Add, 3f, "status", ModifierStackingPolicy.Stack));

            int publications = 0;
            BigInteger publishedBalance = -1;
            int publishedLevel = 0;
            bool reentrantUpgrade = true;
            economy.Essence.OnValueChanged += balance =>
            {
                publishedBalance = balance;
                publishedLevel = hero.currentLevel.Value;
                reentrantUpgrade = LevelingService.TryGrantLevels(hero, 1);
            };
            using var subscription = RuntimeEvents.HeroLeveledUp.Subscribe(_ => publications++);
            Assert.That(economy.TryLevelUp(hero, AttributeList.Vitality), Is.True);
            Assert.That(hero.GetAttributes().Vitality, Is.EqualTo(2));
            Assert.That(publishedLevel, Is.EqualTo(5));
            Assert.That(publishedBalance, Is.EqualTo(new BigInteger(10)));
            Assert.That(reentrantUpgrade, Is.False);
            Assert.That(combat.Health, Is.EqualTo(58f));
            Assert.That(combat.Stamina, Is.EqualTo(50f));

            applyDamage.Invoke(combat, new object[] { 13f });
            Assert.That(LevelingService.TryGrantLevels(hero, 3), Is.True);
            Assert.That(hero.currentLevel.Value, Is.EqualTo(8));
            Assert.That(economy.Essence.Value, Is.EqualTo(new BigInteger(10)));
            Assert.That(combat.Health, Is.EqualTo(82.5f).Within(0.0001f));
            Assert.That(hero.CombatantState, Is.SameAs(combat));
            Assert.That(combat.GetStat(CombatStat.AttackDamage), Is.EqualTo(3.144f).Within(0.0001f));
            Assert.That(publications, Is.EqualTo(2));

            applyDamage.Invoke(combat, new object[] { 200f });
            Assert.That(LevelingService.TryGrantLevels(hero, 1), Is.False);
            Assert.That(LevelingService.TryGrantLevels(template, 1), Is.False);

            Hero dismissed = RecruitEquipmentFixture(HeroClass.Cleric, initialLevel: 4);
            heroes.DismissHeroFromParty(dismissed);
            Assert.That(dismissed.IsAlive, Is.False);
            Assert.That(dismissed.CombatantState.IsTargetable, Is.False);
            Assert.That(LevelingService.TryGrantLevels(dismissed, 1), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EnemiesShareEarnedEssenceDespiteSpendingAndCycleChanges()
        {
            RecruitEquipmentFixture(initialLevel: 4);
            const int earned = 650;
            var credit = typeof(EconomyManager).GetMethod("CreditEssence", BindingFlags.Instance | BindingFlags.NonPublic);
            credit.Invoke(economy, new object[] { new BigInteger(earned) });
            Assert.That(economy.TrySpendEssence(earned), Is.True);

            for (int encounter = 0; encounter < 10; encounter++)
                AdvanceFixtureProgression();
            Assert.That(levels.GetLevelsCompleted(), Is.EqualTo(5));

            Enemy first = EnemyTemplate("First enemy", 1);
            Enemy second = EnemyTemplate("Second enemy", 2);
            enemies.SpawnWave(new EnemyWave { m_Enemies = new List<GameObject> { first.gameObject, second.gameObject } });

            var roster = enemies.GetEnemyList();
            Assert.That(roster.Select(enemy => enemy.currentLevel.Value), Is.EqualTo(new[] { 4, 3 }));
            Assert.That(roster[0].GetAttributes().Vitality, Is.EqualTo(2));
            Assert.That(roster[0].CombatantState.Health, Is.EqualTo(113f));
            Assert.That(economy.EssenceEarned, Is.EqualTo(new BigInteger(earned)));
            Assert.That(economy.Essence.Value.IsZero, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RecruitingAgainRetargetsAHeroAlreadyMoving()
        {
            Hero Recruit(string name, HeroClass heroClass, int positionPreference)
            {
                var template = Template<Hero>(name);
                var data = Asset<HeroData>();
                data.HeroClass = heroClass;
                data.heroAttributes = new Attributes();
                data.baseStats = Stats();
                data.abilities = new List<Ability> { Asset<Ability>() };
                data.positionPreference = positionPreference;
                SetField(template, "m_heroData", data);
                heroes.RecruitHeroAtLevel(template.gameObject, 1);
                return heroes.GetHeroParty().Single(hero => hero.GetHeroData() == data);
            }

            Vector3 frontSlot = heroSlots.GetChild(0).position;
            Vector3 rearSlot = heroSlots.GetChild(1).position;
            Hero moving = Recruit("Moving hero", HeroClass.Knight, 2);
            Hero firstRecruit = Recruit("Front recruit", HeroClass.Cleric, 1);
            Assert.That(heroes.GetHeroParty()[1], Is.SameAs(moving));
            moving.transform.position = Vector3.Lerp(frontSlot, rearSlot, .5f);

            heroes.DismissHeroFromParty(firstRecruit);
            Hero secondRecruit = Recruit("Rear recruit", HeroClass.Ranger, 3);
            Assert.That(heroes.GetHeroParty()[0], Is.SameAs(moving));

            float deadline = Time.realtimeSinceStartup + 3f;
            while ((moving.transform.position != frontSlot || secondRecruit.transform.position != rearSlot) &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.That(moving.transform.position, Is.EqualTo(frontSlot));
            Assert.That(secondRecruit.transform.position, Is.EqualTo(rearSlot));
            yield return null;
            Assert.That(moving.transform.position, Is.EqualTo(frontSlot));
        }

        [UnityTest]
        public IEnumerator DismissingMovingHeroStopsPartyMovementCoroutine()
        {
            var template = Template<Hero>("Moving hero");
            var data = Asset<HeroData>();
            data.HeroClass = HeroClass.Knight;
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.abilities = new List<Ability> { Asset<Ability>() };
            data.positionPreference = 2;
            SetField(template, "m_heroData", data);
            heroes.RecruitHeroAtLevel(template.gameObject, 1);
            Hero dismissed = heroes.GetHeroParty().Single();
            Assert.That(Vector3.Distance(dismissed.transform.position, heroSlots.GetChild(1).position), Is.GreaterThan(.1f));

            var frontTemplate = Template<Hero>("Front hero");
            var frontData = Asset<HeroData>();
            frontData.HeroClass = HeroClass.Cleric;
            frontData.heroAttributes = data.heroAttributes;
            frontData.baseStats = data.baseStats;
            frontData.abilities = data.abilities;
            frontData.positionPreference = 1;
            SetField(frontTemplate, "m_heroData", frontData);
            heroes.RecruitHeroAtLevel(frontTemplate.gameObject, 1);
            Assert.That(heroes.GetHeroParty(), Has.Count.EqualTo(2));
            Assert.That(heroes.GetHeroParty()[1], Is.SameAs(dismissed));

            heroes.DismissHeroFromParty(dismissed);
            yield return null;
            yield return null;

            Assert.That(dismissed == null, Is.True);
            Assert.That(heroes.GetHeroParty(), Has.Count.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator RecruitmentWaivesFirstCostAndChargesOnlySuccessfulAdditionalRecruits()
        {
            Hero template = Template<Hero>("Recruitment hero");
            HeroData data = Asset<HeroData>();
            data.HeroClass = HeroClass.Knight;
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.abilities = new List<Ability> { Asset<Ability>() };
            data.recruitmentEssenceCost = 30;
            SetField(template, "m_heroData", data);

            heroes.AddHeroToParty(template.gameObject);
            Assert.That(heroes.GetHeroParty(), Has.Count.EqualTo(1));
            Assert.That(economy.Essence.Value.IsZero, Is.True);

            Hero additional = Template<Hero>("Additional recruit");
            HeroData additionalData = Asset<HeroData>();
            additionalData.HeroClass = HeroClass.Cleric;
            additionalData.heroAttributes = new Attributes();
            additionalData.baseStats = Stats();
            additionalData.abilities = new List<Ability> { Asset<Ability>() };
            additionalData.recruitmentEssenceCost = 30;
            SetField(additional, "m_heroData", additionalData);
            heroes.AddHeroToParty(additional.gameObject);
            Assert.That(heroes.GetHeroParty(), Has.Count.EqualTo(1));

            economy.Essence.Value = 50;
            additionalData.abilities = null;
            LogAssert.Expect(LogType.Warning, "Cannot spawn Additional recruit: Actor ability list is missing or contains an empty entry.");
            heroes.AddHeroToParty(additional.gameObject);
            Assert.That(economy.Essence.Value, Is.EqualTo(new BigInteger(50)));
            Assert.That(heroes.GetHeroParty(), Has.Count.EqualTo(1));

            additionalData.abilities = new List<Ability> { Asset<Ability>() };
            BigInteger publishedBalance = -1;
            using (RuntimeEvents.HeroRecruited.Subscribe(_ => publishedBalance = economy.Essence.Value))
                heroes.AddHeroToParty(additional.gameObject);

            Assert.That(heroes.GetHeroParty(), Has.Count.EqualTo(2));
            Assert.That(publishedBalance, Is.EqualTo(new BigInteger(20)));
            yield return null;
        }

        [UnityTest]
        public IEnumerator BleedBurstAndTicksUseCurrentHealthWithoutPowerScaling()
        {
            Hero template = Template<Hero>("Bleeding hero");
            template.gameObject.AddComponent<StatusEffectHandler>();
            HeroData data = Asset<HeroData>();
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.baseStats.s_AttackDamage = 2f;
            var authored = Asset<Ability>();
            authored.damage.enabled = false;
            authored.status.enabled = true;
            authored.status.type = StatusEffectType.Bleed;
            authored.status.buildup = 100f;
            authored.status.tickDamage = .1f;
            data.abilities = new List<Ability> { authored };
            SetField(template, "m_heroData", data);
            heroes.RecruitHeroAtLevel(template.gameObject, 1);
            Hero hero = heroes.GetHeroParty().Single();
            FinishIntro(hero);
            hero.TakeDamage(new DamageInfo(hero, hero, 50f, 0f, 1f, DamageType.Physical, false));

            OwnedAbility(hero).ResolveEffect(new List<Actor> { hero }, null);
            Assert.That(hero.CombatantState.Health, Is.EqualTo(42.5f).Within(.0001f));

            yield return new WaitForSeconds(.5f);
            Assert.That(hero.CombatantState.Health, Is.EqualTo(42.5f).Within(.0001f));
            yield return new WaitForSeconds(.65f);
            Assert.That(hero.CombatantState.Health, Is.EqualTo(41.5f).Within(.0001f));

            hero.GetComponent<StatusEffectHandler>().ApplyMeter(
                new StatusEffectInfo(hero, hero, StatusEffectType.Bleed, 4f, 2f, 1f, 200f));
            float healthAfterBurst = 41.5f * .85f;
            Assert.That(hero.CombatantState.Health, Is.EqualTo(healthAfterBurst).Within(.0001f));
            yield return new WaitForSeconds(1.15f);
            Assert.That(hero.CombatantState.Health, Is.EqualTo(healthAfterBurst * .94f).Within(.0001f));
        }

        [UnityTest]
        public IEnumerator FreezeRestoresSpeedAtEachTickAndReapplicationReplacesTheStack()
        {
            Hero template = Template<Hero>("Frozen hero");
            template.gameObject.AddComponent<StatusEffectHandler>();
            HeroData data = Asset<HeroData>();
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.baseStats.s_AttackSpeed = .75f;
            data.abilities = new List<Ability> { Asset<Ability>() };
            SetField(template, "m_heroData", data);
            heroes.RecruitHeroAtLevel(template.gameObject, 1);
            Hero hero = heroes.GetHeroParty().Single();
            FinishIntro(hero);
            var statuses = hero.GetComponent<StatusEffectHandler>();
            float speed = hero.CombatantState.GetStat(CombatStat.AttackSpeed);

            statuses.ApplyMeter(new StatusEffectInfo(hero, hero, StatusEffectType.Freeze, 1f, 20f, 1f, 200f));
            Assert.That(hero.CombatantState.GetStat(CombatStat.AttackSpeed), Is.Zero);
            yield return new WaitForSeconds(1.15f);
            Assert.That(hero.CombatantState.GetStat(CombatStat.AttackSpeed), Is.EqualTo(speed * .05f).Within(.0001f));

            float health = hero.CombatantState.Health;
            statuses.ApplyMeter(new StatusEffectInfo(hero, hero, StatusEffectType.Freeze, 1f, 20f, 1f, 200f));
            Assert.That(hero.CombatantState.GetStat(CombatStat.AttackSpeed), Is.Zero);
            Assert.That(hero.CombatantState.Health, Is.EqualTo(health - 1f).Within(.0001f));
        }

        [UnityTest]
        public IEnumerator EvasionAndResistanceBreakRefreshWithoutStackingAndExpire()
        {
            Hero template = Template<Hero>("Evasion hero");
            template.gameObject.AddComponent<HeroBuffHandler>();
            HeroData data = Asset<HeroData>();
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.baseStats.s_DodgeChance = .2f;
            data.baseStats.s_ArcaneResistance = 40f;
            data.baseStats.s_MiracleResistance = 40f;
            data.baseStats.s_ResistanceFreeze = 40f;
            data.baseStats.s_ResistanceCurse = 40f;
            data.baseStats.s_PhysicalResistance = 40f;
            data.abilities = new List<Ability> { Asset<Ability>() };
            SetField(template, "m_heroData", data);
            heroes.RecruitHeroAtLevel(template.gameObject, 1);
            Hero hero = heroes.GetHeroParty().Single();
            FinishIntro(hero);
            var affected = new[] { DamageType.Arcane, DamageType.Holy, DamageType.Freeze, DamageType.Curse };
            var smoke = Asset<Ability>();
            smoke.abilityName = "Test smoke";
            smoke.damage.enabled = false;
            smoke.timedModifiers.enabled = true;
            smoke.timedModifiers.duration = .05f;
            smoke.timedModifiers.modifiers.Add(new AbilityTimedModifierDefinition
                { stat = CombatStat.DodgeChance, value = 1.5f });
            smoke.Initialize(hero);

            var sunder = Asset<Ability>();
            sunder.abilityName = "Test sunder";
            sunder.damage.enabled = false;
            sunder.timedModifiers.enabled = true;
            sunder.timedModifiers.duration = .05f;
            foreach (CombatStat stat in new[] { CombatStat.ArcaneResistance, CombatStat.HolyResistance,
                CombatStat.FreezeResistance, CombatStat.CurseResistance })
                sunder.timedModifiers.modifiers.Add(new AbilityTimedModifierDefinition { stat = stat, value = .75f });
            sunder.Initialize(hero);

            var targets = new List<Actor> { hero };
            smoke.ResolveEffect(targets, null);
            smoke.ResolveEffect(targets, null);
            sunder.ResolveEffect(targets, null);
            sunder.ResolveEffect(targets, null);
            Assert.That(hero.CombatantState.GetStat(CombatStat.DodgeChance), Is.EqualTo(.3f).Within(.0001f));
            foreach (DamageType type in affected)
                Assert.That(hero.CombatantState.Resistance(type), Is.EqualTo(30f));
            Assert.That(hero.CombatantState.Resistance(DamageType.Physical), Is.EqualTo(40f));

            yield return new WaitForSeconds(.15f);
            Assert.That(hero.CombatantState.GetStat(CombatStat.DodgeChance), Is.EqualTo(.2f).Within(.0001f));
            foreach (DamageType type in affected)
                Assert.That(hero.CombatantState.Resistance(type), Is.EqualTo(40f));
        }

        [UnityTest]
        public IEnumerator LevelOneHundredMatchesIdealAndHigherLevelsExtendIt()
        {
            Hero template = Template<Hero>("Growth hero");
            HeroData data = Asset<HeroData>();
            data.heroAttributes = new Attributes();
            data.idealAllocation = new Attributes { Dexterity = 41, Luck = 60 };
            data.baseStats = Stats();
            data.baseStats.s_AttackSpeed = .75f;
            data.baseStats.s_DodgeChance = .1f;
            data.baseStats.s_CriticalChance = .05f;
            data.abilities = new List<Ability> { Asset<Ability>() };
            SetField(template, "m_heroData", data);

            heroes.RecruitHeroAtLevel(template.gameObject, 1);
            Hero hero = heroes.GetHeroParty().Single();
            Assert.That(hero.CombatantState.MaximumHealth, Is.EqualTo(100f));
            Assert.That(hero.CombatantState.CriticalChance, Is.EqualTo(.05f));
            Assert.That(hero.CombatantState.GetStat(CombatStat.DodgeChance), Is.EqualTo(.1f));
            Assert.That(hero.CombatantState.GetStat(CombatStat.AttackSpeed), Is.EqualTo(.75f));
            Assert.That(LevelingService.TryGrantLevels(hero, 99), Is.True);
            Assert.That(hero.CombatantState.MaximumHealth, Is.EqualTo(397f));
            Assert.That(hero.GetAttributes().Dexterity, Is.EqualTo(41));
            Assert.That(hero.GetAttributes().Luck, Is.EqualTo(60));
            Assert.That(hero.CombatantState.CriticalChance, Is.EqualTo(StatCurves.Bounded(59f, .05f, .8f, 30f)));
            Assert.That(hero.CombatantState.GetStat(CombatStat.DodgeChance), Is.EqualTo(StatCurves.Bounded(34.75f, .1f, .8f, 40f)));
            Assert.That(hero.CombatantState.GetStat(CombatStat.AttackSpeed), Is.EqualTo(StatCurves.Bounded(20f, .75f, 3f, 25f)));
            Assert.That(LevelingService.TryGrantLevels(hero, 990), Is.True);
            Assert.That(hero.GetAttributes().Dexterity, Is.EqualTo(441));
            Assert.That(hero.GetAttributes().Luck, Is.EqualTo(650));
            Assert.That(hero.CombatantState.CriticalChance, Is.LessThan(.8f));
            Assert.That(hero.CombatantState.GetStat(CombatStat.DodgeChance), Is.LessThan(.8f));
            Assert.That(hero.CombatantState.GetStat(CombatStat.AttackSpeed), Is.LessThan(3f));
            Assert.That(hero.requiredEssence > long.MaxValue / 1_000_000L, Is.True);
            yield return null;
        }

        [Test]
        public void ProgressionAddsHealthFromDefensiveAttributesAndDoublesOffensiveGrowth()
        {
            var starting = new Attributes();
            var current = new Attributes
            {
                Vitality = 21, Willpower = 21, Endurance = 21, Constitution = 21, Strength = 20
            };
            ActorStats stats = ActorProgression.Derive(Stats(), starting, current, 100);

            Assert.That(stats.s_MaximumHealth, Is.EqualTo(507f));
            Assert.That(stats.s_AttackDamage, Is.EqualTo(.456f).Within(.0001f));
            Assert.That(stats.s_AlchemyEfficiency, Is.EqualTo(.48f).Within(.0001f));
        }

        [Test]
        public void LevelingPreservesAllAuthoredResistances()
        {
            ActorStats authored = Stats();
            authored.s_PhysicalResistance = 10f;
            authored.s_ArcaneResistance = 20f;
            authored.s_MiracleResistance = 30f;
            authored.s_ResistancePoison = 40f;
            authored.s_ResistanceFreeze = 50f;
            authored.s_ResistanceCurse = 60f;
            authored.s_ResistanceBleed = 70f;
            var current = new Attributes
            {
                Vitality = 112, Strength = 112, Dexterity = 112,
                Intelligence = 112, Faith = 112, Endurance = 112,
                Willpower = 112, Constitution = 112, Luck = 112
            };

            ActorStats derived = ActorProgression.Derive(authored, new Attributes(), current, 1000);

            Assert.That(new[] {
                derived.s_PhysicalResistance, derived.s_ArcaneResistance, derived.s_MiracleResistance,
                derived.s_ResistancePoison, derived.s_ResistanceFreeze, derived.s_ResistanceCurse,
                derived.s_ResistanceBleed
            }, Is.EqualTo(new[] { 10f, 20f, 30f, 40f, 50f, 60f, 70f }));
        }

        [TestCase(0f, 0f)]
        [TestCase(0f, .5f)]
        [TestCase(1.5f, 2f)]
        public void ProgressionAppliesAuthoredRegenerationMultipliers(float healthMultiplier, float staminaMultiplier)
        {
            ActorStats authored = Stats();
            authored.s_HealthRegenerationMultiplier = healthMultiplier;
            authored.s_StaminaRegenerationMultiplier = staminaMultiplier;
            var starting = new Attributes();
            var current = new Attributes { Dexterity = 100 };

            ActorStats initial = ActorProgression.Derive(authored, starting, starting, 1);
            ActorStats leveled = ActorProgression.Derive(authored, starting, current, 100);

            Assert.That(initial.s_HealthRegeneration, Is.Zero);
            Assert.That(initial.s_StaminaRegeneration, Is.EqualTo(6f * staminaMultiplier));
            Assert.That(leveled.s_HealthRegeneration,
                Is.EqualTo(leveled.s_MaximumHealth * .01875f * healthMultiplier).Within(.0001f));
            Assert.That(leveled.s_StaminaRegeneration,
                Is.EqualTo((leveled.s_MaximumStamina * .025f + 5f) * staminaMultiplier).Within(.0001f));
        }

        [UnityTest]
        public IEnumerator AutomaticUpgradeKeepsCheapestRecruitReserveAndFavorsLowestLevel()
        {
            Hero template = Template<Hero>("Automatic hero");
            HeroData data = Asset<HeroData>();
            data.HeroClass = HeroClass.Knight;
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.abilities = new List<Ability> { Asset<Ability>() };
            SetField(template, "m_heroData", data);

            Hero cheap = Template<Hero>("Cheap recruit");
            HeroData cheapData = Asset<HeroData>();
            cheapData.HeroClass = HeroClass.Cleric;
            cheapData.heroAttributes = new Attributes();
            cheapData.baseStats = Stats();
            cheapData.abilities = new List<Ability> { Asset<Ability>() };
            cheapData.recruitmentEssenceCost = 30;
            SetField(cheap, "m_heroData", cheapData);

            Hero expensive = Template<Hero>("Expensive recruit");
            HeroData expensiveData = Asset<HeroData>();
            expensiveData.HeroClass = HeroClass.Ranger;
            expensiveData.recruitmentEssenceCost = 80;
            SetField(expensive, "m_heroData", expensiveData);
            var recruits = Asset<RecruitList>();
            recruits.AddHeroPrefab(template.gameObject);
            recruits.AddHeroPrefab(cheap.gameObject);
            recruits.AddHeroPrefab(expensive.gameObject);
            typeof(HeroManager).GetProperty("RecruitCatalog", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(heroes, recruits);

            heroes.RecruitHeroAtLevel(template.gameObject, 4);
            Hero senior = heroes.GetHeroParty().Single();
            var settings = (GameSettings)typeof(HeroManager).GetField("m_GameSettings",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(heroes);
            settings.gameSettings.Leveling = LevelingMethod.Automatic;
            var update = typeof(HeroManager).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);

            economy.Essence.Value = senior.requiredEssence + 29;
            update.Invoke(heroes, null);
            Assert.That(senior.currentLevel.Value, Is.EqualTo(4));
            economy.Essence.Value += 1;
            update.Invoke(heroes, null);
            Assert.That(senior.currentLevel.Value, Is.EqualTo(5));
            Assert.That(economy.Essence.Value, Is.EqualTo(new BigInteger(30)));

            Assert.That(senior.IsAscending, Is.True);
            BigInteger affordableBalance = senior.requiredEssence + 30;
            economy.Essence.Value = affordableBalance;
            update.Invoke(heroes, null);
            Assert.That(senior.currentLevel.Value, Is.EqualTo(5));
            Assert.That(economy.Essence.Value, Is.EqualTo(affordableBalance));

            FinishIntro(senior);
            typeof(Actor).GetMethod("AdvanceCombat", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(senior, new object[] { 5f });
            Assert.That(senior.IsAscending, Is.False);
            heroes.RecruitHeroAtLevel(cheap.gameObject, 1);
            Hero junior = heroes.GetHeroParty().Single(hero => hero != senior);
            FinishIntro(junior);
            economy.Essence.Value = senior.requiredEssence + 80;
            update.Invoke(heroes, null);
            Assert.That(senior.currentLevel.Value, Is.EqualTo(5));
            Assert.That(junior.currentLevel.Value, Is.EqualTo(2));
            settings.gameSettings.Leveling = LevelingMethod.Manual;
            yield return null;
        }

        [UnityTest]
        public IEnumerator WaveRewardsUiShowsCountdownAndRightClickCancelsIt()
        {
            string key = System.IO.Path.Combine(Application.temporaryCachePath, "tests.wave-ui." + Guid.NewGuid() + ".json");
            try
            {
                StartRewardCampaign(key, 1f, boss: false);
                game.AdvanceWaveCountdown(5f);
                DefeatWaveEnemy();
                var host = Root("Reward test UI", false);
                var document = host.AddComponent<UIDocument>();
                document.panelSettings = RuntimeAssets.Catalog.panelSettings;
                document.visualTreeAsset = RuntimeAssets.Catalog.hud;
                host.SetActive(true);
                VisualElement root = document.rootVisualElement;
                root.StretchToParentSize();
                var view = new WaveRewardView(root);
                var campaign = game.Campaign;
                view.Refresh(campaign);
                yield return null;

                Assert.That(root.Q<Label>("claimLabel").text, Is.EqualTo("Claim (10s)"));
                Assert.That(root.Q("claimProgress").style.width.value.value, Is.EqualTo(100f));
                var rewardList = root.Q<ScrollView>("waveRewardItems");
                VisualElement row = rewardList.contentContainer[0];
                Assert.That(rewardList.contentViewport.resolvedStyle.height,
                    Is.GreaterThanOrEqualTo(4 * (row.resolvedStyle.height + row.resolvedStyle.marginBottom) - 1f),
                    $"Reward list height: {rewardList.resolvedStyle.height}");
                using (var move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseMove }))
                {
                    move.target = row;
                    row.SendEvent(move);
                }
                game.AdvanceWaveCountdown(2f);
                view.Refresh(campaign);
                Assert.That(root.Q<Label>("claimLabel").text, Is.EqualTo("Claim (8s)"));
                Assert.That(root.Q("claimProgress").style.width.value.value, Is.EqualTo(80f));

                using (var inspect = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, button = 1 }))
                {
                    inspect.target = row;
                    row.SendEvent(inspect);
                }
                var inspector = root.Q<ItemInspectorView>("itemInspector");
                Assert.That(inspector.ItemId, Is.EqualTo(campaign.WaveItems.Single().instanceId));
                var rewardWindow = root.Q("waveRewardWindow");
                Assert.That(rewardWindow.ClassListContains("rpg-panel"), Is.True);
                Assert.That(rewardWindow.resolvedStyle.backgroundImage.sprite, Is.Not.Null);
                Assert.That(rewardWindow.Contains(inspector), Is.False);
                var sellButton = rewardWindow.Q<Button>("sellRewardItem");
                Assert.That(sellButton.text, Is.EqualTo($"Sell ({campaign.WaveItems.Single().essenceSaleValue})"));
                Assert.That(sellButton.ClassListContains("rpg-button"), Is.True);
                Assert.That(row.Q(className: "reward-item-slot").resolvedStyle.width, Is.GreaterThan(36));
                var slot = row.Q(className: "reward-item-slot");
                Assert.That(slot.Q(className: "reward-item-icon").resolvedStyle.width,
                    Is.EqualTo(slot.resolvedStyle.width * 1.222f).Within(1f));
                var close = inspector.Query<Button>().ToList().Single();
                Assert.That(close.name, Is.EqualTo("closeItemInspector"));
                Assert.That(close.text, Is.Null.Or.Empty);
                yield return null;
                Assert.That(close.resolvedStyle.backgroundImage.sprite, Is.Not.Null);
                var inspectedSlot = inspector.Q(className: "item-inspector-slot");
                Assert.That(inspectedSlot.resolvedStyle.width, Is.EqualTo(84).Within(1f));
                Assert.That(inspectedSlot.resolvedStyle.height, Is.EqualTo(84).Within(1f));
                Assert.That(inspectedSlot.Q<Label>("itemSlotLevel").text,
                    Is.EqualTo(campaign.WaveItems.Single().level.ToString()));
                Assert.That(close.worldBound.yMin,
                    Is.GreaterThan(inspector.Q(className: "item-inspector-properties").worldBound.yMin));
                game.AdvanceWaveCountdown(20f);
                view.Refresh(campaign);
                Assert.That(root.Q<Label>("claimLabel").text, Is.EqualTo("Claim"));
                Assert.That(root.Q("claimProgress").style.width.value.value, Is.Zero);
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Reward));
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        [UnityTest]
        public IEnumerator InventoryGridPacksRowsAndOpensOverWaveRewards()
        {
            string key = System.IO.Path.Combine(Application.temporaryCachePath, "tests.inventory-ui." + Guid.NewGuid() + ".json");
            try
            {
                StartRewardCampaign(key, 1f, boss: false);
                var host = Root("Inventory test UI", false);
                var document = host.AddComponent<UIDocument>();
                document.panelSettings = RuntimeAssets.Catalog.panelSettings;
                document.visualTreeAsset = RuntimeAssets.Catalog.hud;
                host.SetActive(true);
                VisualElement root = document.rootVisualElement;
                root.StretchToParentSize();
                var campaign = game.Campaign;
                InventoryView inventory = null;
                var rewards = new WaveRewardView(root, () => inventory.Open(campaign));
                inventory = new InventoryView(root, heroes.GetHeroParty);
                inventory.Open(campaign);
                yield return null;

                var grid = root.Q<ScrollView>("inventoryGrid");
                var heroSections = root.Q("inventoryHeroes");
                Assert.That(grid.contentContainer.childCount, Is.EqualTo(3));
                Assert.That(grid.contentContainer[0].childCount, Is.EqualTo(9));
                Assert.That(grid.contentContainer[0][0].resolvedStyle.width, Is.GreaterThanOrEqualTo(48f));
                Assert.That(RuntimeAssets.Catalog.emptyItemSlot, Is.Not.Null);
                Assert.That(grid.contentContainer[0][0].resolvedStyle.backgroundImage.sprite,
                    Is.EqualTo(RuntimeAssets.Catalog.emptyItemSlot));
                Assert.That(heroSections.childCount, Is.EqualTo(1));
                Assert.That(heroSections[0].ClassListContains("rpg-panel"), Is.True);
                Assert.That(heroSections.worldBound.yMax,
                    Is.EqualTo(root.Q("inventoryWindow").worldBound.yMin).Within(1f));
                Assert.That(heroSections[0].childCount, Is.EqualTo(3));
                Assert.That(heroSections[0][0].ClassListContains("inventory-portrait"), Is.True);
                var sortControls = root.Q(className: "inventory-sort-controls");
                Assert.That(sortControls[0].worldBound.center.y,
                    Is.EqualTo(sortControls[1].worldBound.center.y).Within(1f));
                Assert.That(sortControls[1].worldBound.center.y,
                    Is.EqualTo(sortControls[2].worldBound.center.y).Within(1f));

                for (int i = 0; i < 27; i++)
                    Assert.That(campaign.Inventory.Grant(new RolledItem
                        { instanceId = $"grid-{i}", nameKey = $"Grid {i}", level = i + 1 }), Is.True);
                inventory.Refresh(campaign);
                Assert.That(grid.contentContainer.childCount, Is.EqualTo(3));
                Assert.That(campaign.Inventory.Grant(new RolledItem
                    { instanceId = "grid-27", nameKey = "Overflow row", level = 28 }), Is.True);
                inventory.Refresh(campaign);
                Assert.That(grid.contentContainer.childCount, Is.EqualTo(4));
                root.Q<DropdownField>().value = "Level";
                var firstCell = grid.contentContainer[0][0];
                var menu = root.Q("inventoryItemMenu");
                var inspector = root.Q("inventoryLayer").Q<ItemInspectorView>();
                var window = root.Q("inventoryWindow");
                HoverInventoryItem(firstCell);
                Assert.That(inspector.ItemId, Is.EqualTo("grid-27"));
                Assert.That(inspector.Q<Label>(className: "reward-item-name").text, Is.EqualTo("Overflow row"));
                Assert.That(window.Contains(inspector), Is.False);
                LeaveInventoryItem(firstCell);
                Assert.That(inspector.ItemId, Is.Null);
                yield return null;

                Assert.That(firstCell.worldBound.xMax, Is.EqualTo(grid.contentContainer[0][1].worldBound.xMin).Within(1f));
                OpenInventoryItemMenu(firstCell);
                Assert.That(inspector.ItemId, Is.Null);
                Assert.That(menu.Query<Button>().ToList().Single(button =>
                    button.text == $"Equip to {heroes.GetHeroParty()[0].GetHeroData().HeroClass}")
                    .enabledSelf, Is.True);
                Assert.That(window.Contains(menu), Is.False);
                using (var escape = KeyDownEvent.GetPooled(new Event { type = EventType.KeyDown, keyCode = KeyCode.Escape }))
                {
                    escape.target = menu;
                    menu.SendEvent(escape);
                }

                DragInventoryItem(firstCell, root.Q<Label>("inventoryCount"), window);
                Assert.That(campaign.Inventory.GetEquippedItem(HeroClass.Knight, 0), Is.Null);
                HoverInventoryItem(grid.contentContainer[0][0]);
                Assert.That(inspector.ItemId, Is.EqualTo("grid-27"));
                LeaveInventoryItem(grid.contentContainer[0][0]);
                Assert.That(root.Q(className: "inventory-drag"), Is.Null);
                DragInventoryItem(firstCell, heroSections[0][1], window);
                Assert.That(campaign.Inventory.GetEquippedItem(HeroClass.Knight, 0)?.instanceId, Is.EqualTo("grid-27"));
                yield return null;
                DragInventoryItem(grid.contentContainer[0][0], heroSections[0][1], window);
                Assert.That(campaign.Inventory.GetEquippedItem(HeroClass.Knight, 0)?.instanceId, Is.EqualTo("grid-26"));
                Assert.That(campaign.Inventory.Snapshot().Items.Single(item => item.item.instanceId == "grid-27").hero,
                    Is.EqualTo(HeroClass.None));
                Assert.That(root.Q("inventoryConfirmation").style.display.value, Is.EqualTo(DisplayStyle.None));
                var clericPrefab = Template<Hero>("Inventory transfer cleric");
                var clericData = Asset<HeroData>();
                clericData.HeroClass = HeroClass.Cleric;
                clericData.positionPreference = 10;
                clericData.heroAttributes = new Attributes();
                clericData.baseStats = Stats();
                clericData.abilities = new List<Ability> { Asset<Ability>() };
                SetField(clericPrefab, "m_heroData", clericData);
                heroes.RecruitHeroAtLevel(clericPrefab.gameObject, 1);
                inventory.Refresh(campaign);
                yield return null;
                Assert.That(heroSections.childCount, Is.EqualTo(2));
                DragInventoryItem(heroSections[0][1], heroSections[1][1], window);
                Assert.That(campaign.Inventory.GetEquippedItem(HeroClass.Knight, 0), Is.Null);
                Assert.That(campaign.Inventory.GetEquippedItem(HeroClass.Cleric, 0)?.instanceId, Is.EqualTo("grid-26"));
                yield return null;
                DragInventoryItem(heroSections[1][1], grid.contentContainer[0][0], window);
                Assert.That(campaign.Inventory.GetEquippedItem(HeroClass.Cleric, 0), Is.Null);
                for (int i = 28; i < 37; i++)
                    Assert.That(campaign.Inventory.Grant(new RolledItem { instanceId = $"grid-{i}" }), Is.True);
                inventory.Refresh(campaign);
                Assert.That(grid.contentContainer.childCount, Is.EqualTo(5));
                yield return null;
                Assert.That(grid.contentViewport.worldBound.height,
                    Is.LessThanOrEqualTo(3 * grid.contentContainer[0].worldBound.height + 1f));
                Assert.That(grid.contentContainer[3].worldBound.yMin,
                    Is.GreaterThanOrEqualTo(grid.contentViewport.worldBound.yMax - 1f));
                Assert.That(grid.verticalScroller.highValue, Is.GreaterThan(0f));
                for (int i = 37; i < CampaignInventory.Capacity; i++)
                    Assert.That(campaign.Inventory.Grant(new RolledItem { instanceId = $"grid-{i}" }), Is.True);
                inventory.Refresh(campaign);
                yield return null;
                float heroTop = heroSections.worldBound.yMin;
                grid.scrollOffset = new Vector2(0, 100);
                yield return null;
                Assert.That(grid.scrollOffset.y, Is.GreaterThan(0));
                Assert.That(heroSections.worldBound.yMin, Is.EqualTo(heroTop));
                float originalWidth = window.worldBound.width;
                root.style.width = Length.Percent(65);
                yield return null;
                yield return null;
                Assert.That(window.worldBound.width, Is.LessThan(originalWidth));
                Assert.That(grid.contentContainer[0].childCount, Is.EqualTo(9));
                Assert.That(grid.contentViewport.worldBound.height,
                    Is.LessThanOrEqualTo(3 * grid.contentContainer[0].worldBound.height + 1f));
                root.style.width = StyleKeyword.Null;
                inventory.Toggle(campaign);

                game.AdvanceWaveCountdown(5f);
                DefeatWaveEnemy();
                rewards.Refresh(campaign);
                var inventoryButton = root.Q("waveRewardWindow").Query<Button>().ToList()
                    .Single(button => button.text == "Inventory");
                SubmitInventoryButton(inventoryButton);
                Assert.That(root.Q("inventoryLayer").style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(root.Q("waveRewardLayer").style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(campaign.RewardTimeRemaining, Is.Zero);
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        [UnityTest]
        public IEnumerator InventoryInspectorShowsRarityAndTracksFavoriteAndDeferredSale()
        {
            string key = System.IO.Path.Combine(Application.temporaryCachePath, "tests.inventory-inspector." + Guid.NewGuid() + ".json");
            try
            {
                StartRewardCampaign(key, 1f, boss: false);
                var campaign = game.Campaign;
                var inventory = campaign.Inventory;
                foreach (ItemRarity rarity in System.Enum.GetValues(typeof(ItemRarity)))
                {
                    var item = new RolledItem
                    {
                        instanceId = rarity.ToString(), nameKey = "Fixture ring", itemTypeId = "Ring",
                        rarity = rarity, level = (int)rarity + 1, essenceSaleValue = (int)rarity + 10
                    };
                    item.effects.Add(new RolledItemEffect
                    {
                        nameKey = "Fixture effect", activation = EffectActivation.Triggered, cooldownSeconds = 3,
                        modifiers = new List<RolledItemModifier>
                        {
                            new RolledItemModifier { stat = CombatStat.Luck, value = (int)rarity + 1 },
                            new RolledItemModifier { stat = CombatStat.AttackSpeed, value = -.12f }
                        }
                    });
                    Assert.That(inventory.Grant(item), Is.True);
                }

                var host = Root("Inventory inspector test UI", false);
                var document = host.AddComponent<UIDocument>();
                document.panelSettings = RuntimeAssets.Catalog.panelSettings;
                document.visualTreeAsset = RuntimeAssets.Catalog.hud;
                host.SetActive(true);
                var root = document.rootVisualElement;
                root.StretchToParentSize();
                var view = new InventoryView(root, heroes.GetHeroParty);
                view.Open(campaign);
                yield return null;

                var grid = root.Q<ScrollView>("inventoryGrid");
                var inspector = root.Q<ItemInspectorView>();
                var menu = root.Q("inventoryItemMenu");
                Button Action(string label) => menu.Query<Button>().ToList().Single(button => button.text == label);
                for (int rarity = 5; rarity >= 0; rarity--)
                {
                    var slot = grid.contentContainer[0][5 - rarity];
                    HoverInventoryItem(slot);
                    Assert.That(inspector.ItemId, Is.EqualTo(((ItemRarity)rarity).ToString()));
                    Assert.That(inspector.Q<Label>(className: "reward-item-name").style.color.value,
                        Is.EqualTo(ItemInspectorView.RarityColor((ItemRarity)rarity)));
                    var sprite = RuntimeAssets.Catalog.itemRaritySlots[rarity];
                    Assert.That(sprite, Is.Not.Null);
                    Assert.That(inspector.Q(className: "reward-item-slot").style.backgroundImage.value.sprite,
                        Is.EqualTo(sprite));
                    var text = inspector.Query<Label>().ToList().Select(label => label.text).ToArray();
                    Assert.That(text.Any(label => label.Contains("Essence") || label.Contains("Level ")), Is.False);
                    Assert.That(text, Does.Contain("Triggered \u00B7 Cooldown 3s"));
                    Assert.That(text, Does.Contain($"+{rarity + 1}"));
                    var penalty = inspector.Q<Label>(className: "item-effect-negative");
                    Assert.That(penalty.text, Is.EqualTo("-12%"));
                    Assert.That(penalty.parent.Q<Label>(className: "item-effect-stat").text, Is.EqualTo("Attack Speed"));
                    LeaveInventoryItem(slot);
                    Assert.That(inspector.ItemId, Is.Null);
                }

                OpenInventoryItemMenu(grid.contentContainer[0][5]);
                Assert.That(Action("Sell (10)").enabledSelf, Is.True);
                Assert.That(grid.contentContainer[0][5].Q<Label>("itemSlotLevel").text, Is.EqualTo("1"));
                SubmitInventoryButton(Action("Favorite"));
                view.Refresh(campaign);
                Assert.That(grid.contentContainer[0][5].Q(className: "inventory-favorite"), Is.Not.Null);
                OpenInventoryItemMenu(grid.contentContainer[0][5]);
                var equip = Action("Equip to Knight");
                Assert.That(menu.Q("inventoryEquipActions").Query<Button>().ToList()
                    .Select(button => button.text), Is.EqualTo(new[] { "Equip to Knight" }));
                SubmitInventoryButton(equip);
                view.Refresh(campaign);
                var equipped = root.Q("inventoryHeroes")[0][1];
                Assert.That(equipped.Q(className: "inventory-favorite"), Is.Not.Null);
                Assert.That(equipped.Q<Label>("itemSlotLevel").text, Is.EqualTo("1"));
                Assert.That(inventory.Equip(inventory.Revision, "Rare", HeroClass.Knight, 1),
                    Is.EqualTo(InventoryCommandResult.Applied));
                view.Refresh(campaign);
                OpenInventoryItemMenu(grid.contentContainer[0][0]);
                Assert.That(Action("Equip to Knight").enabledSelf, Is.False);
                Assert.That(inventory.Unequip(inventory.Revision, "Rare"), Is.EqualTo(InventoryCommandResult.Applied));
                view.Refresh(campaign);
                equipped = root.Q("inventoryHeroes")[0][1];
                OpenInventoryItemMenu(equipped);
                Assert.That(Action("Unequip").enabledSelf, Is.True);
                SubmitInventoryButton(Action("Remove Favorite"));
                view.Refresh(campaign);
                Assert.That(root.Q("inventoryHeroes")[0][1].Q(className: "inventory-favorite"), Is.Null);

                using (var effect = inventory.BeginEffect("Common", HeroClass.Knight))
                {
                    Assert.That(effect, Is.Not.Null);
                    OpenInventoryItemMenu(root.Q("inventoryHeroes")[0][1]);
                    SubmitInventoryButton(Action("Sell (10)"));
                    view.Refresh(campaign);
                    OpenInventoryItemMenu(root.Q("inventoryHeroes")[0][1]);
                    Assert.That(Action("Sell (10)").enabledSelf, Is.False);
                    Assert.That(inventory.GetEquippedItem(HeroClass.Knight, 0)?.instanceId, Is.EqualTo("Common"));
                }
                view.Refresh(campaign);
                Assert.That(inspector.ItemId, Is.Null);
                Assert.That(inventory.GetEquippedItem(HeroClass.Knight, 0), Is.Null);

                OpenInventoryItemMenu(grid.contentContainer[0][0]);
                SubmitInventoryButton(Action("Favorite"));
                view.Refresh(campaign);
                SubmitInventoryButton(root.Q("inventoryWindow").Query<Button>().ToList()
                    .Single(button => button.text == "Sell All"));
                Assert.That(inventory.Snapshot().Items.Single().item.instanceId, Is.EqualTo("Unique"));
                Assert.That(grid.contentContainer[0][0].Q(className: "inventory-favorite"), Is.Not.Null);

                Button Confirmation(string label) => root.Q("inventoryConfirmation").Query<Button>().ToList()
                    .Single(button => button.text == label);
                OpenInventoryItemMenu(grid.contentContainer[0][0]);
                SubmitInventoryButton(Action("Sell (15)"));
                Assert.That(inventory.Snapshot().Items.Single().item.instanceId, Is.EqualTo("Unique"));
                SubmitInventoryButton(Confirmation("Cancel"));
                Assert.That(inventory.Snapshot().Items.Single().item.instanceId, Is.EqualTo("Unique"));
                OpenInventoryItemMenu(grid.contentContainer[0][0]);
                SubmitInventoryButton(Action("Sell (15)"));
                SubmitInventoryButton(Confirmation("Confirm"));
                Assert.That(inventory.Snapshot().Items, Is.Empty);
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        static void HoverInventoryItem(VisualElement slot)
        {
            using var evt = PointerEnterEvent.GetPooled(new Event { type = EventType.MouseMove });
            evt.target = slot;
            slot.SendEvent(evt);
        }

        static void LeaveInventoryItem(VisualElement slot)
        {
            using var evt = PointerLeaveEvent.GetPooled(new Event { type = EventType.MouseMove });
            evt.target = slot;
            slot.SendEvent(evt);
        }

        static void OpenInventoryItemMenu(VisualElement slot)
        {
            using var evt = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, button = 1 });
            evt.target = slot;
            slot.SendEvent(evt);
        }

        static void DragInventoryItem(VisualElement source, VisualElement target, VisualElement window)
        {
            Vector2 start = source.worldBound.center;
            Vector2 end = target.worldBound.center;
            var picked = window.panel.Pick(end);
            Assert.That(picked == target || target.Contains(picked), Is.True,
                $"Drop should hit its slot at {end}. Picked {picked}.");
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = start }))
            {
                down.target = source;
                source.SendEvent(down);
            }
            using (var move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, mousePosition = end }))
            {
                move.target = window;
                window.SendEvent(move);
            }
            Assert.That(window.panel.visualTree.Q(className: "inventory-drag"), Is.Not.Null,
                $"Expected a drag preview from {start} to {end}.");
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = end }))
            {
                up.target = window;
                window.SendEvent(up);
            }
        }

        static void SubmitInventoryButton(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        [TestCase(false, false, false, false)]
        [TestCase(true, false, false, false)]
        [TestCase(false, true, false, false)]
        [TestCase(false, false, true, false)]
        [TestCase(false, false, false, true)]
        public void TarotMilestonesSettleOnlyForEligibleClears(bool chaos, bool training, bool abandoned, bool failed)
        {
            string path = System.IO.Path.Combine(Application.temporaryCachePath, "tests.tarot." + Guid.NewGuid() + ".json");
            TarotDefinition Card(string id, TarotMilestone unlock, TarotMilestoneMetric upgrade)
            {
                var effect = new EffectDefinition(id, id, EffectActivation.Passive, null);
                var ranks = new TarotRankDefinition[TarotDefinition.MaxRank];
                ranks[0] = new TarotRankDefinition(effect);
                for (int index = 1; index < ranks.Length; index++)
                    ranks[index] = new TarotRankDefinition(effect, new TarotMilestone(upgrade, index));
                return new TarotDefinition(unlock, ranks);
            }

            TarotDefinition magician = Card("magician",
                new TarotMilestone(TarotMilestoneMetric.TypedHits, 2, damageType: DamageType.Arcane),
                TarotMilestoneMetric.WaveClears);
            TarotDefinition chariot = Card("chariot", new TarotMilestone(TarotMilestoneMetric.WaveClearsWithinTime, 1, 30),
                TarotMilestoneMetric.WaveClears);
            TarotDefinition sun = Card("sun", new TarotMilestone(TarotMilestoneMetric.ZonesCleared, 1),
                TarotMilestoneMetric.WaveClears);
            TarotDefinition world = Card("world", new TarotMilestone(TarotMilestoneMetric.EnteredNewGamePlus, 1),
                TarotMilestoneMetric.NewGamePlusWaveClears);

            TarotCardProgress Read(TarotDefinition card)
            {
                Assert.That(new TarotCollectionStore(path).TryLoad(out var collection), Is.True);
                return TarotCollectionStore.FindCard(collection, card.Id);
            }

            try
            {
                SetField(game, "<RankedTarot>k__BackingField", new[] { magician, chariot, sun, world });
                Hero hero = StartRewardCampaign(path, 1f, boss: false, waveCount: 1, chaos: chaos,
                    enemyClass: training ? EnemyClass.TrainingDummy : EnemyClass.SkeletonSoldier);

                Enemy Fight(float seconds)
                {
                    game.AdvanceWaveCountdown(100f);
                    Enemy target = enemies.m_Enemies.Single();
                    FinishIntro(target);
                    game.AdvanceWaveCountdown(seconds);
                    var hit = new DamageObject(hero, target, 1f, false, DamageOutcome.Hit, DamageType.Arcane);
                    CombatEvents.DamageResolved.Publish(hit);
                    CombatEvents.DamageResolved.Publish(hit);
                    target.TakeDamage(new DamageInfo(hero, target, 10000f, 0f, 1f, DamageType.Arcane, false));
                    return target;
                }

                Enemy first = Fight(30f);
                Assert.That(Read(magician), Is.Null);
                if (abandoned)
                    game.ResetGame();
                else if (failed)
                    game.Campaign.PartyWiped();
                FinishDeathPresentation(first);

                bool eligible = !training && !abandoned && !failed;
                Assert.That(Read(magician)?.rank ?? 0, Is.EqualTo(eligible ? 1 : 0));
                Assert.That(TarotCollectionStore.GetCount(Read(magician), magician.Unlock, unlocking: true),
                    Is.EqualTo(eligible ? 2 : 0));
                Assert.That(Read(chariot)?.rank ?? 0, Is.EqualTo(eligible ? 1 : 0));
                bool adventureBoundary = eligible && !chaos;
                Assert.That(Read(sun)?.rank ?? 0, Is.EqualTo(adventureBoundary ? 1 : 0));
                Assert.That(Read(world)?.rank ?? 0, Is.EqualTo(adventureBoundary ? 1 : 0));

                if (adventureBoundary)
                {
                    Assert.That(TarotCollectionStore.GetCount(Read(world), world.GetRank(2).Milestone), Is.Zero);
                    game.Campaign.ClaimWaveRewards();
                    FinishDeathPresentation(Fight(40f));
                    Assert.That(Read(world).rank, Is.EqualTo(2));
                }
                else if (chaos)
                {
                    for (int wave = 0; wave < 10 && levels.NewGamePlusCycle == 0; wave++)
                    {
                        game.Campaign.ClaimWaveRewards();
                        FinishDeathPresentation(Fight(30f));
                    }
                    Assert.That(levels.NewGamePlusCycle, Is.EqualTo(1));
                    Assert.That(Read(sun), Is.Null);
                    Assert.That(Read(world), Is.Null);
                }
            }
            finally
            {
                System.IO.File.Delete(path);
            }
        }

        [UnityTest]
        public IEnumerator TarotMenuShowsRankFramesAndInspectorProgressInSavedSlotOrder()
        {
            string path = System.IO.Path.Combine(Application.temporaryCachePath, "tests.tarot-ui." + Guid.NewGuid() + ".json");
            var file = new PlayerSaveFile(path);
            var store = new TarotCollectionStore(path);
            TarotCard fool = Resources.Load<TarotCard>("TarotCards/TSO-00-TheFool");
            TarotCard death = Resources.Load<TarotCard>("TarotCards/TSO-13-Death");
            TarotCard world = Resources.Load<TarotCard>("TarotCards/TSO-21-World");
            TarotCard[] cards = { fool, death, world };
            TarotDefinition[] definitions = cards.Select(card => card.CreateDefinition()).ToArray();
            var loadout = new SavedTarotLoadout(file);
            try
            {
                Assert.That(file.TryUpdate(profile =>
                {
                    var waves = new List<TarotWaveClear>
                    {
                        new TarotWaveClear(Guid.NewGuid(), 0, null),
                        new TarotWaveClear(Guid.NewGuid(), 72, new Dictionary<EnemyTags, long> { { EnemyTags.Undead, 6 } })
                    };
                    TarotCollectionStore.SettleWaveClears(profile, new CampaignRunSave(), definitions, waves,
                        new List<(TarotDefinition, int, int)>());
                    var owned = TarotCollectionStore.GetCollection(profile);
                    owned.cards = owned.cards.Concat(new[]
                    {
                        new TarotCardProgress { cardId = world.cardId, rank = 6, counters = System.Array.Empty<TarotMilestoneCounter>() }
                    }).ToArray();
                    profile.tarotLoadout = new[] { "", "", world.cardId, "" };
                }), Is.True);

                loadout.Restore(cards);
                SetField(game, "<TarotCollection>k__BackingField", store);
                SetField(game, "<EquippedTarot>k__BackingField", loadout);
                SetField(game, "<RankedTarot>k__BackingField", definitions);

                var menuHost = Root("Tarot menu test", false);
                var inspectHost = Root("Tarot inspector test", false);
                var menu = Sisus.Init.AddComponentExtensions.AddComponent<TarotMenu, GameManager>(menuHost, game);
                var inspector = Sisus.Init.AddComponentExtensions.AddComponent<TarotDetailMenu, GameManager>(inspectHost, game);
                SetField(menu, "tarotCards", cards.ToList());
                menuHost.SetActive(true);
                inspectHost.SetActive(true);
                yield return null;
                menu.ToggleMenu();
                yield return null;

                var root = menuHost.GetComponent<UIDocument>().rootVisualElement;
                var detail = inspectHost.GetComponent<UIDocument>().rootVisualElement;
                var slots = root.Q("equippedCards");
                var palette = RuntimeAssets.Catalog;
                for (int rank = 1; rank <= TarotDefinition.MaxRank; rank++)
                    Assert.That(TarotPresentation.Frame(rank), Is.SameAs(palette.itemRaritySlots[rank - 1]));
                Assert.That(slots.childCount, Is.EqualTo(4));
                Assert.That(slots[0].resolvedStyle.backgroundImage.sprite, Is.SameAs(palette.emptyItemSlot));
                Assert.That(slots[2].resolvedStyle.backgroundImage.sprite, Is.SameAs(palette.itemRaritySlots[5]));
                Assert.That(slots[0].worldBound.width, Is.GreaterThan(40f));
                Assert.That(slots[3].worldBound.xMax, Is.LessThanOrEqualTo(root.worldBound.xMax));

                SubmitInventoryButton(root.Q<Button>("tarotSlot2"));
                yield return null;
                Assert.That(root.Q("cardList").ClassListContains("is-open"), Is.True);
                Assert.That(slots[1].ClassListContains("is-selected"), Is.True);
                Assert.That(root.Q<Button>(fool.cardId).resolvedStyle.backgroundImage.sprite,
                    Is.SameAs(palette.itemRaritySlots[1]));
                SubmitInventoryButton(root.Q<Button>(fool.cardId));
                yield return null;
                Assert.That(loadout.GetCard(0), Is.Null);
                Assert.That(loadout.GetCard(1), Is.SameAs(fool));
                Assert.That(loadout.GetCard(2), Is.SameAs(world));
                Assert.That(slots[1].resolvedStyle.backgroundImage.sprite, Is.SameAs(palette.itemRaritySlots[1]));

                SubmitInventoryButton(root.Q<Button>(death.cardId));
                yield return null;
                Assert.That(detail.Q<Label>("cardRank").text, Is.EqualTo("Locked"));
                Assert.That(detail.Q<Label>("effectHeading").text, Is.EqualTo("Rank I Effect"));
                Assert.That(detail.Q<Label>("cardDescription").text, Does.Contain("4% less damage"));
                Assert.That(detail.Q<Label>("progressRequirement").text, Does.Contain("Undead"));
                Assert.That(detail.Q<Label>("progressCount").text, Is.EqualTo("6 / 10"));
                Assert.That(detail.Q("nextEffect").ClassListContains("is-hidden"), Is.True);

                inspector.OpenCard(fool);
                Assert.That(detail.Q<Label>("cardRank").text, Is.EqualTo("Rank II"));
                Assert.That(detail.Q<Label>("cardDescription").text, Does.Contain("3 percentage points"));
                Assert.That(detail.Q<Label>("progressCount").text, Is.EqualTo("72 / 160"));
                Assert.That(detail.Q<Label>("nextEffect").text, Does.Contain("4 percentage points"));
                yield return null;

                Assert.That(file.TryUpdate(profile =>
                {
                    var progress = TarotCollectionStore.FindCard(TarotCollectionStore.GetCollection(profile), fool.cardId);
                    progress.rank = 3;
                    progress.counters.Single(counter => counter.milestoneId == "Dodges").count = 160;
                }), Is.True);
                loadout.RefreshProgress(new[] { (definitions[0], 2, 3) });
                yield return null;
                Assert.That(detail.Q<Label>("cardRank").text, Is.EqualTo("Rank III"));
                Assert.That(detail.Q<Label>("progressCount").text, Is.EqualTo("160 / 360"));
                Assert.That(slots[1].resolvedStyle.backgroundImage.sprite, Is.SameAs(palette.itemRaritySlots[2]));

                inspector.OpenCard(world);
                Assert.That(detail.Q<Label>("progressHeading").text, Is.EqualTo("Max Rank"));
                Assert.That(detail.Q("progressTrack").ClassListContains("is-hidden"), Is.True);
                Assert.That(detail.Q<Label>("cardDescription").text, Does.Contain("each primary attribute"));
                var restored = new SavedTarotLoadout(new PlayerSaveFile(path));
                restored.Restore(cards);
                Assert.That(restored.GetCard(0), Is.Null);
                Assert.That(restored.GetCard(1), Is.SameAs(fool));
                Assert.That(restored.GetCard(2), Is.SameAs(world));
                Assert.That(restored.GetCard(3), Is.Null);

                inspector.CloseMenu();
                const string gameModePreference = "overlayheroes.gameMode";
                bool hadModePreference = PlayerPrefs.HasKey(gameModePreference);
                int previousModePreference = PlayerPrefs.GetInt(gameModePreference);
                try
                {
                    var wave = new EnemyWave { m_Enemies = new List<GameObject> { EnemyTemplate("Test enemy", 1).gameObject } };
                    var level = Asset<LevelSO>();
                    level.Waves = new List<EnemyWave> { wave };
                    level.preBossWaveCount = 1;
                    level.bossWave = wave;
                    var zone = Asset<ZoneSO>();
                    zone.levels = new List<LevelSO> { level };
                    Assert.That(levels.TryInitializeLevelManager(new[] { zone }, 2), Is.True);
                    Assert.That(game.TrySelectMode(GameModeSelection.Chaos), Is.True);
                    Assert.That(loadout.GetCard(1), Is.SameAs(fool));
                    Assert.That(game.TrySelectMode(GameModeSelection.Adventure), Is.True);
                    Assert.That(loadout.GetCard(2), Is.SameAs(world));
                    Assert.That(slots[1].style.backgroundImage.value.sprite, Is.SameAs(palette.itemRaritySlots[2]));
                }
                finally
                {
                    if (hadModePreference)
                        PlayerPrefs.SetInt(gameModePreference, previousModePreference);
                    else
                        PlayerPrefs.DeleteKey(gameModePreference);
                    PlayerPrefs.Save();
                }

                yield return null;
                var equippedButton = root.Q<Button>("tarotSlot2");
                equippedButton.Focus();
                SubmitInventoryButton(equippedButton);
                Assert.That(loadout.GetCard(1), Is.Null, "Selecting an equipped slot unequips its card.");
                Assert.That(slots[1].style.backgroundImage.value.sprite, Is.SameAs(palette.emptyItemSlot));
                restored.Restore(cards);
                Assert.That(restored.GetCard(1), Is.Null);
                Assert.That(restored.GetCard(2), Is.SameAs(world));
            }
            finally
            {
                System.IO.File.Delete(path);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TarotEncounterEffectsUseTheCampaignClockAndRosterEvents(bool chaos)
        {
            string path = System.IO.Path.Combine(Application.temporaryCachePath, "tests.tarot-effects." + Guid.NewGuid() + ".json");
            TarotDefinition Card(string id) => Resources.Load<TarotCard>("TarotCards/" + id).CreateDefinition().AtRank(6);

            try
            {
                Hero hero = StartRewardCampaign(path, 1f, boss: false, enemyCount: 2, chaos: chaos);
                Hero ally = RecruitEquipmentFixture(HeroClass.Cleric);
                CombatantState state = hero.CombatantState;
                float baseline = state.GetStat(CombatStat.AttackDamage);
                float missingHealth = state.MaximumHealth * .25f;
                hero.TakeDamage(new DamageInfo(null, hero, missingHealth, 0f, 1f, DamageType.Physical, false)
                    { FixedAmount = true });
                float before = state.Health;
                var sun = Card("TSO-19-Sun");
                var temperance = Card("TSO-14-Temperance");
                var judgement = Card("TSO-20-Judgement");
                var hangedMan = Card("TSO-12-HangedMan");
                game.TarotLoadout.Equip(0, sun);
                game.TarotLoadout.Equip(1, temperance);
                game.TarotLoadout.Equip(2, judgement);
                game.TarotLoadout.Equip(3, hangedMan);
                game.AdvanceWaveCountdown(5f);
                Assert.That(state.Health, Is.EqualTo(before + state.MaximumHealth * .1f).Within(.001f));

                Enemy[] roster = enemies.m_Enemies.ToArray();
                Assert.That(roster, Has.Length.EqualTo(2));
                FinishIntro(roster);
                game.AdvanceWaveCountdown(29f);
                var dialogueHost = Root("Tarot test dialogue", false);
                var dialogue = Sisus.Init.AddComponentExtensions.AddComponent<DialogueCoordinatorService, HeroManager>(
                    dialogueHost, heroes);
                dialogueHost.SetActive(true);
                SetField(dialogue, "<BlocksGameplay>k__BackingField", true);
                game.AdvanceWaveCountdown(100f);
                Assert.That(state.GetStat(CombatStat.AttackDamage), Is.EqualTo(baseline));
                SetField(dialogue, "<BlocksGameplay>k__BackingField", false);
                game.AdvanceWaveCountdown(1f);
                Assert.That(state.GetStat(CombatStat.AttackDamage), Is.EqualTo(baseline * 1.04f).Within(.001f));

                void Defeat(Actor target) => target.TakeDamage(
                    new DamageInfo(null, target, 10000f, 0f, 1f, DamageType.Physical, false) { FixedAmount = true });

                Defeat(ally);
                Assert.That(state.Modifiers.Evaluate(CombatStat.IncomingDamageMultiplier, 1f, DamageType.Physical),
                    Is.EqualTo(.75f).Within(.001f));
                Defeat(roster[0]);
                Assert.That(state.GetStat(CombatStat.AttackDamage), Is.EqualTo(baseline * 1.04f * 1.04f).Within(.001f));
                Defeat(roster[1]);
                FinishDeathPresentation(roster[1]);
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Reward));
                Assert.That(state.GetStat(CombatStat.AttackDamage), Is.EqualTo(baseline).Within(.001f));
                Assert.That(state.Modifiers.Evaluate(CombatStat.IncomingDamageMultiplier, 1f, DamageType.Physical),
                    Is.EqualTo(1f));
            }
            finally
            {
                System.IO.File.Delete(path);
            }
        }

        [Test]
        public void TheWorldRankSixChangesDerivedStatsWithoutChangingAllocatedPoints()
        {
            string path = System.IO.Path.Combine(Application.temporaryCachePath, "tests.tarot-world." + Guid.NewGuid() + ".json");
            try
            {
                Hero hero = StartRewardCampaign(path, 0f, boss: false);
                Assert.That(LevelingService.TryGrantLevels(hero, 99), Is.True);
                Attributes allocated = hero.GetAttributes().Copy();
                CombatantState state = hero.CombatantState;
                float health = state.MaximumHealth;
                float attack = state.GetStat(CombatStat.AttackDamage);
                TarotDefinition world = Resources.Load<TarotCard>("TarotCards/TSO-21-World").CreateDefinition();
                game.TarotLoadout.Equip(0, world.AtRank(6));

                foreach (AttributeList attribute in Attributes.Kinds)
                {
                    var stat = CombatStat.Vitality + ((int)attribute - (int)AttributeList.Vitality);
                    Assert.That(state.Modifiers.Evaluate(stat, allocated[attribute]),
                        Is.EqualTo(allocated[attribute] * 1.06f).Within(.0001f), attribute.ToString());
                    Assert.That(hero.GetAttributes()[attribute], Is.EqualTo(allocated[attribute]), attribute.ToString());
                }
                Assert.That(state.MaximumHealth, Is.GreaterThan(health));
                Assert.That(state.GetStat(CombatStat.AttackDamage), Is.GreaterThan(attack));

                game.TarotLoadout.Unequip(0);
                Assert.That(state.MaximumHealth, Is.EqualTo(health).Within(.0001f));
                Assert.That(state.GetStat(CombatStat.AttackDamage), Is.EqualTo(attack).Within(.0001f));
            }
            finally
            {
                System.IO.File.Delete(path);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DeathDebuffFollowsCampaignEnemyRosterAndClearsOnUnequipAndWaveEnd(bool chaos)
        {
            string path = System.IO.Path.Combine(Application.temporaryCachePath, "tests.death." + Guid.NewGuid() + ".json");
            try
            {
                StartRewardCampaign(path, 1f, boss: false, enemyCount: 2, chaos: chaos);
                TarotDefinition death = Resources.Load<TarotCard>("TarotCards/TSO-13-Death").CreateDefinition();
                game.TarotLoadout.Equip(0, death.AtRank(6));
                game.AdvanceWaveCountdown(5f);
                Enemy[] roster = enemies.m_Enemies.ToArray();
                Assert.That(roster, Has.Length.EqualTo(2));

                float DamageMultiplier(Enemy enemy) =>
                    enemy.CombatantState.Modifiers.Evaluate(CombatStat.OutgoingDamageMultiplier, 1f);
                void Defeat(Enemy enemy)
                {
                    FinishIntro(enemy);
                    enemy.TakeDamage(new DamageInfo(null, enemy, 10000f, 0f, 1f, DamageType.Physical, false));
                }

                Assert.That(DamageMultiplier(roster[1]), Is.EqualTo(1f));
                Defeat(roster[0]);
                Assert.That(DamageMultiplier(roster[1]), Is.EqualTo(.85f).Within(.0001f));

                Enemy reinforcementPrefab = EnemyTemplate("Death reinforcement", 1);
                enemies.SpawnWave(new EnemyWave { m_Enemies = new List<GameObject> { reinforcementPrefab.gameObject } });
                Enemy reinforcement = enemies.m_Enemies.Single(enemy => enemy != roster[1]);
                Assert.That(DamageMultiplier(reinforcement), Is.EqualTo(.85f).Within(.0001f));

                game.TarotLoadout.Unequip(0);
                Assert.That(DamageMultiplier(roster[1]), Is.EqualTo(1f));
                Assert.That(DamageMultiplier(reinforcement), Is.EqualTo(1f));
                game.TarotLoadout.Equip(0, death.AtRank(6));
                Defeat(roster[1]);
                Assert.That(DamageMultiplier(reinforcement), Is.EqualTo(1f));
                Defeat(reinforcement);
                FinishDeathPresentation(reinforcement);
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Reward));

                game.Campaign.ClaimWaveRewards();
                game.AdvanceWaveCountdown(100f);
                Enemy[] nextRoster = enemies.m_Enemies.ToArray();
                Assert.That(nextRoster, Has.Length.EqualTo(2));
                Assert.That(DamageMultiplier(nextRoster[1]), Is.EqualTo(1f));
                Defeat(nextRoster[0]);
                Assert.That(DamageMultiplier(nextRoster[1]), Is.EqualTo(.85f).Within(.0001f));

                game.Campaign.PartyWiped();
                Assert.That(DamageMultiplier(nextRoster[1]), Is.EqualTo(1f));
            }
            finally
            {
                System.IO.File.Delete(path);
            }
        }

        [TestCase("claim")]
        [TestCase("sell-last")]
        [TestCase("sell-all")]
        [TestCase("timeout")]
        [TestCase("quit")]
        [TestCase("quit-cancelled")]
        public void WaveRewardsResolveExactlyOnce(string action)
        {
            string key = System.IO.Path.Combine(Application.temporaryCachePath, "tests.wave-rewards." + Guid.NewGuid() + ".json");
            try
            {
                StartRewardCampaign(key, 1f, boss: false, enemyCount: 2);
                game.AdvanceWaveCountdown(5f);
                Enemy[] roster = enemies.m_Enemies.ToArray();
                foreach (Enemy enemy in roster)
                {
                    FinishIntro(enemy);
                    enemy.TakeDamage(new DamageInfo(null, enemy, 10000f, 0f, 1f, DamageType.Physical, false));
                }
                Assert.That(game.Inventory.Snapshot().Items, Is.Empty);
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Fight));
                FinishDeathPresentation(roster.Last());
                CampaignGameMode campaign = game.Campaign;
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Reward));
                Assert.That(campaign.WaveItems, Has.Count.EqualTo(2));
                Assert.That(campaign.RewardTimeRemaining, Is.EqualTo(10f));
                string first = campaign.WaveItems[0].instanceId;
                string second = campaign.WaveItems[1].instanceId;
                game.SkipReward();
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Reward));

                if (action == "timeout")
                {
                    game.AdvanceWaveCountdown(9f);
                    Assert.That(campaign.RewardTimeRemaining, Is.EqualTo(1f));
                    game.AdvanceWaveCountdown(1f);
                }
                else if (action == "sell-all")
                    campaign.SellWaveRewards();
                else
                {
                    bool quitting = action is "quit" or "quit-cancelled";
                    campaign.CancelRewardTimer(campaign.RewardWindowId);
                    game.AdvanceWaveCountdown(20f);
                    Assert.That(campaign.WaveItems, Has.Count.EqualTo(2));
                    if (action != "quit-cancelled")
                    {
                        campaign.SellWaveRewards(first);
                        campaign.SellWaveRewards(first);
                        Assert.That(campaign.WaveItems.Single().instanceId, Is.EqualTo(second));
                    }
                    if (quitting)
                    {
                        string[] expectedIds = campaign.WaveItems.Select(item => item.instanceId).ToArray();
                        typeof(GameManager).GetMethod("OnApplicationQuit", BindingFlags.Instance | BindingFlags.NonPublic)
                            .Invoke(game, null);
                        Assert.That(new CampaignCheckpoint(key).TryRead(out CampaignRunSave saved, out var balance, out _),
                            Is.True);
                        Assert.That(saved.waveRewards.pending, Is.Empty);
                        Assert.That(saved.inventory.items.Select(item => item.item.instanceId), Is.EqualTo(expectedIds));
                        Assert.That(balance, Is.EqualTo(new BigInteger((2 - expectedIds.Length) * 10)));
                        game.ResetGame();
                        Assert.That(game.TryLoadGame(), Is.True);
                        campaign = game.Campaign;
                        Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Fight));
                        Assert.That(game.Inventory.Snapshot().Items.Select(item => item.item.instanceId), Is.EqualTo(expectedIds));
                    }
                    else if (action == "sell-last")
                        campaign.SellWaveRewards(second);
                    else
                        campaign.ClaimWaveRewards();
                }

                campaign.ClaimWaveRewards();
                campaign.SellWaveRewards();
                Assert.That(campaign.WaveItems, Is.Empty);
                int expectedOwned = action is "timeout" or "quit-cancelled" ? 2 : action is "claim" or "quit" ? 1 : 0;
                Assert.That(game.Inventory.Snapshot().Items, Has.Count.EqualTo(expectedOwned));
                Assert.That(economy.Essence.Value, Is.EqualTo(new BigInteger((2 - expectedOwned) * 10)));
                if (action is not ("quit" or "quit-cancelled"))
                    Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Resting));
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FullInventoryRewardClaimPreservesProtectedItemsAndCheckpoints(bool autoSell)
        {
            const string preference = "Inventory.AutoSell";
            int previous = PlayerPrefs.GetInt(preference, -1);
            string key = System.IO.Path.Combine(Application.temporaryCachePath, "tests.wave-capacity." + Guid.NewGuid() + ".json");
            try
            {
                PlayerPrefs.DeleteKey(preference);
                Assert.That(CampaignInventory.AutoSell, Is.True);
                CampaignInventory.AutoSell = autoSell;
                StartRewardCampaign(key, 1f, boss: false);
                CampaignGameMode campaign = game.Campaign;
                for (int i = 0; i < CampaignInventory.Capacity; i++)
                    Assert.That(campaign.Inventory.Grant(new RolledItem
                        { instanceId = $"owned-{i}", essenceSaleValue = i + 1 }), Is.True);
                campaign.Inventory.SetFavorite(campaign.Inventory.Revision, "owned-0", true);
                campaign.Inventory.Equip(campaign.Inventory.Revision, "owned-1", HeroClass.Knight, 0);
                Assert.That(campaign.Inventory.Grant(new RolledItem { instanceId = "overflow" }), Is.False);

                game.AdvanceWaveCountdown(5f);
                DefeatWaveEnemy();
                string reward = campaign.WaveItems.Single().instanceId;
                BigInteger before = economy.Essence.Value;
                if (!autoSell)
                {
                    game.AdvanceWaveCountdown(20f);
                    Assert.That(campaign.WaveItems.Single().instanceId, Is.EqualTo(reward));
                    Assert.That(campaign.RewardTimeRemaining, Is.Zero);
                    Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Reward));
                    Assert.That(economy.Essence.Value, Is.EqualTo(before));
                    Assert.That(campaign.Inventory.Sell(campaign.Inventory.Revision, "owned-2"),
                        Is.EqualTo(InventoryCommandResult.Applied));
                }
                campaign.ClaimWaveRewards();

                Assert.That(campaign.WaveItems, Is.Empty);
                Assert.That(campaign.Inventory.Count, Is.EqualTo(CampaignInventory.Capacity));
                Assert.That(economy.Essence.Value, Is.EqualTo(before + 3));
                Assert.That(new CampaignCheckpoint(key).TryRead(out CampaignRunSave saved, out var balance, out _), Is.True);
                Assert.That(balance, Is.EqualTo(before + 3));
                Assert.That(saved.waveRewards.pending, Is.Empty);
                Assert.That(saved.inventory.items.Length, Is.EqualTo(CampaignInventory.Capacity));
                Assert.That(saved.inventory.items.Single(item => item.item.instanceId == "owned-0").favorite, Is.True);
                Assert.That(saved.inventory.items.Single(item => item.item.instanceId == "owned-1").hero,
                    Is.EqualTo(HeroClass.Knight));
                Assert.That(saved.inventory.items.Any(item => item.item.instanceId == reward), Is.True);
                Assert.That(saved.inventory.soldIds, Does.Contain("owned-2"));
                campaign.ClaimWaveRewards();
                Assert.That(economy.Essence.Value, Is.EqualTo(before + 3));
            }
            finally
            {
                System.IO.File.Delete(key);
                if (previous < 0)
                    PlayerPrefs.DeleteKey(preference);
                else
                    PlayerPrefs.SetInt(preference, previous);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void ThirdDryVictoryForcesAnItemAndKeepsTheStreakAcrossReload()
        {
            string key = System.IO.Path.Combine(Application.temporaryCachePath, "tests.wave-drop-grace." + Guid.NewGuid() + ".json");
            try
            {
                StartRewardCampaign(key, 0f, boss: false, waveCount: 5);
                for (int wave = 1; wave < CampaignGameMode.DryWavesBeforeGuaranteedDrop; wave++)
                {
                    game.AdvanceWaveCountdown(30f);
                    DefeatWaveEnemy();
                    Assert.That(game.Campaign.WaveItems, Is.Empty);
                    Assert.That(new CampaignCheckpoint(key).TryRead(out var saved, out _, out _), Is.True);
                    Assert.That(saved.waveRewards.consecutiveDryWaves, Is.EqualTo(wave));
                }

                game.ResetGame();
                Assert.That(game.TryLoadGame(), Is.True);
                game.AdvanceWaveCountdown(30f);
                int lastKillLevel = enemies.m_Enemies.Single().currentLevel.Value;
                DefeatWaveEnemy();
                var item = game.Campaign.WaveItems.Single();
                Assert.That(item.rarity, Is.EqualTo(ItemRarity.Common));
                Assert.That(item.level, Is.EqualTo(lastKillLevel));
                Assert.That(new CampaignCheckpoint(key).TryRead(out var after, out _, out _), Is.True);
                Assert.That(after.waveRewards.consecutiveDryWaves, Is.Zero);
                game.Campaign.ClaimWaveRewards();
                game.AdvanceWaveCountdown(30f);
                DefeatWaveEnemy();
                Assert.That(game.Campaign.WaveItems, Is.Empty);
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        [Test]
        public void WaveRewardsKeepTheLastDamagingHeroAcrossPlayerClicks()
        {
            string key = System.IO.Path.Combine(Application.temporaryCachePath, "tests.wave-credit." + Guid.NewGuid() + ".json");
            try
            {
                Hero hero = StartRewardCampaign(key, 0f, boss: false);
                game.AdvanceWaveCountdown(5f);
                Enemy enemy = enemies.m_Enemies.Single();
                FinishIntro(enemy);
                Assert.That(enemy.DropCredit, Is.Null);
                using var bonus = hero.ApplyModifier(new CombatModifier("fixture-discovery", CombatStat.Discovery,
                    ModifierOperation.Add, 100f, "fixture", ModifierStackingPolicy.Stack));
                enemy.TakeDamage(new DamageInfo(hero, enemy, 1f, 0f, 1f, DamageType.Physical, false));
                Assert.That(enemy.DropCredit.Value.Discovery, Is.EqualTo(hero.CombatantState.GetStat(CombatStat.Discovery)));
                enemy.TakeDamage(new DamageInfo(null, enemy, 1f, 0f, 1f, DamageType.Physical, false));
                Assert.That(enemy.DropCredit.Value.Luck, Is.EqualTo(hero.CombatantState.GetStat(CombatStat.Luck)));
                bonus.Dispose();
                Assert.That(enemy.DropCredit.Value.Discovery, Is.EqualTo(hero.CombatantState.GetStat(CombatStat.Discovery)));
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WaveRewardsRetainEarnedUniquesAcrossDefeatOrAbortAndReload(bool mutualWipe)
        {
            string key = System.IO.Path.Combine(Application.temporaryCachePath, "tests.wave-unique." + Guid.NewGuid() + ".json");
            try
            {
                Hero hero = StartRewardCampaign(key, 0f, boss: mutualWipe);
                Assert.That(game.TryQueueUniqueReward("fixture:cycle0", "reward-fixture", 17), Is.True);
                Assert.That(game.TryQueueUniqueReward("fixture:cycle0", "reward-fixture", 17), Is.False);
                game.AdvanceWaveCountdown(5f);
                Enemy corpse = DefeatWaveEnemy(finishPresentation: false);
                if (mutualWipe)
                {
                    for (int hit = 0; hit < 2 && hero.IsAlive; hit++)
                        hero.TakeDamage(new DamageInfo(hero, hero, 10000f, 0f, 1f, DamageType.Physical, false));
                    Assert.That(hero.IsAlive, Is.False);
                }
                else
                    game.ResetGame();
                FinishDeathPresentation(corpse);
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Menu));
                Assert.That(new CampaignCheckpoint(key).TryRead(out var beforeVictory, out _, out _), Is.True);
                Assert.That(beforeVictory.waveRewards.pending, Is.Empty);
                Assert.That(beforeVictory.waveRewards.earned, Has.Length.EqualTo(1));
                Assert.That(game.TryLoadGame(), Is.True);
                Assert.That(game.Inventory.Snapshot().Items, Is.Empty);
                game.AdvanceWaveCountdown(5f);
                DefeatWaveEnemy();
                Assert.That(game.Campaign.WaveItems, Has.Count.EqualTo(mutualWipe ? 2 : 1));
                Assert.That(game.Campaign.WaveItems.All(item => item.rarity == ItemRarity.Unique), Is.True);
                Assert.That(game.Campaign.WaveItems.Last().level, Is.EqualTo(17));
                Assert.That(game.TryQueueUniqueReward("fixture:cycle0", "reward-fixture", 17), Is.False);
                Assert.That(game.TryQueueUniqueReward("fixture:cycle1", "reward-fixture", 18), Is.True);

                // Restart without the quit hook to exercise interruption at the victory checkpoint.
                var disable = typeof(GameManager).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
                var enable = typeof(GameManager).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
                string[] rewardIds = game.Campaign.WaveItems.Select(item => item.instanceId).ToArray();
                disable.Invoke(game, null);
                enable.Invoke(game, null);
                Assert.That(game.TryLoadGame(), Is.True);
                Assert.That(game.CurrentGameState, Is.EqualTo(GameState.Reward));
                Assert.That(game.Campaign.WaveItems.Select(item => item.instanceId), Is.EqualTo(rewardIds));
                game.Campaign.ClaimWaveRewards();
                Assert.That(game.Inventory.Snapshot().Items, Has.Count.EqualTo(rewardIds.Length));
                game.ResetGame();
                Assert.That(game.TryLoadGame(), Is.True);
                Assert.That(game.Campaign.WaveItems, Is.Empty);
                Assert.That(game.TryQueueUniqueReward("fixture:cycle0", "reward-fixture", 17), Is.False);
                game.AdvanceWaveCountdown(5f);
                DefeatWaveEnemy();
                Assert.That(game.Campaign.WaveItems.All(item => !rewardIds.Contains(item.instanceId)), Is.True);
                Assert.That(game.Campaign.WaveItems.Last().level, Is.EqualTo(18));
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        [Test]
        public void EquipmentCooldownSurvivesReequippingAndResetsOnCampaignLoad()
        {
            string key = System.IO.Path.Combine(Application.temporaryCachePath, "tests.inventory-cooldown." + Guid.NewGuid() + ".json");
            try
            {
                Hero hero = StartRewardCampaign(key, 0f, boss: false);
                var item = EquipmentFixture("cooldown", EffectActivation.Active, CombatStat.AttackDamage, 5f);
                item.effects[0].cooldownSeconds = 60;
                CampaignInventory inventory = game.Inventory;
                Assert.That(inventory.Grant(item), Is.True);
                Assert.That(inventory.Equip(inventory.Revision, "cooldown", HeroClass.Knight, 0),
                    Is.EqualTo(InventoryCommandResult.Applied));
                using var effect = hero.TryActivateEquipmentEffect("cooldown", "cooldown", 1);
                Assert.That(effect, Is.Not.Null);
                effect.Dispose();
                Assert.That(inventory.Unequip(inventory.Revision, "cooldown"),
                    Is.EqualTo(InventoryCommandResult.Applied));
                Assert.That(inventory.Equip(inventory.Revision, "cooldown", HeroClass.Knight, 0),
                    Is.EqualTo(InventoryCommandResult.Applied));
                Assert.That(hero.TryActivateEquipmentEffect("cooldown", "cooldown", 1), Is.Null);

                game.ResetGame();
                Assert.That(game.TryLoadGame(), Is.True);
                hero = heroes.GetHeroParty().Single();
                using var restored = hero.TryActivateEquipmentEffect("cooldown", "cooldown", 1);
                Assert.That(restored, Is.Not.Null);
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SavedGearReturnsWithAnAbsentOrMissingHero(bool missingPrefab)
        {
            string key = System.IO.Path.Combine(Application.temporaryCachePath, "tests.inventory-absent-hero." + Guid.NewGuid() + ".json");
            try
            {
                Hero wearer = StartRewardCampaign(key, 0f, boss: false);
                GameObject prefab = heroes.RecruitCatalog.HeroPrefabs.Single();
                RecruitEquipmentFixture(HeroClass.Cleric, register: true);
                var item = EquipmentFixture("saved-gear", EffectActivation.Passive, CombatStat.AttackDamage, 5f);
                float baseline = wearer.CombatantState.GetStat(CombatStat.AttackDamage);
                Assert.That(game.Inventory.Grant(item), Is.True);
                Assert.That(game.Inventory.Equip(game.Inventory.Revision, "saved-gear", HeroClass.Knight, 1),
                    Is.EqualTo(InventoryCommandResult.Applied));
                if (missingPrefab)
                    heroes.RecruitCatalog.RemoveHeroPrefab(prefab);
                else
                    heroes.DismissHeroFromParty(wearer);

                game.ResetGame();
                Assert.That(game.TryLoadGame(), Is.True);
                Assert.That(heroes.GetHeroParty().Single().GetHeroData().HeroClass, Is.EqualTo(HeroClass.Cleric));
                OwnedItem saved = game.Inventory.Snapshot().Items.Single();
                Assert.That(saved.hero, Is.EqualTo(HeroClass.Knight));
                Assert.That(saved.slot, Is.EqualTo(1));
                if (missingPrefab)
                    heroes.RecruitCatalog.AddHeroPrefab(prefab);
                heroes.RecruitHeroAtLevel(prefab, 1);
                Hero returning = heroes.GetHeroParty().Single(hero => hero.GetHeroData().HeroClass == HeroClass.Knight);
                Assert.That(returning.CombatantState.GetStat(CombatStat.AttackDamage), Is.EqualTo(baseline + 5f));
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        [Test]
        public void ClaimedGearSurvivesReloadAndPersistsUnequipAndSaleBeforeNextWave()
        {
            string key = System.IO.Path.Combine(Application.temporaryCachePath, "tests.inventory-checkpoint." + Guid.NewGuid() + ".json");
            try
            {
                Hero hero = StartRewardCampaign(key, 1f, boss: false, withGearEffects: true);
                float baseline = hero.CombatantState.GetStat(CombatStat.AttackDamage);
                game.AdvanceWaveCountdown(5f);
                DefeatWaveEnemy();
                RolledItem reward = game.Campaign.WaveItems.Single();
                string id = reward.instanceId;
                float equippedAttack = baseline + reward.effects.Single().modifiers.Single().value;
                game.Campaign.ClaimWaveRewards();
                CampaignInventory inventory = game.Inventory;
                Assert.That(inventory.Equip(inventory.Revision, id, HeroClass.Knight, 0),
                    Is.EqualTo(InventoryCommandResult.Applied));
                Assert.That(hero.CombatantState.GetStat(CombatStat.AttackDamage), Is.EqualTo(equippedAttack));
                Assert.That(inventory.SetFavorite(inventory.Revision, id, true), Is.True);

                game.ResetGame();
                Assert.That(game.TryLoadGame(), Is.True);
                hero = heroes.GetHeroParty().Single();
                inventory = game.Inventory;
                Assert.That(hero.CombatantState.GetStat(CombatStat.AttackDamage), Is.EqualTo(equippedAttack));
                Assert.That(inventory.Unequip(inventory.Revision, id), Is.EqualTo(InventoryCommandResult.Applied));
                Assert.That(hero.CombatantState.GetStat(CombatStat.AttackDamage), Is.EqualTo(baseline));
                Assert.That(inventory.SellAll(inventory.Revision), Is.Zero);
                BigInteger before = economy.Essence.Value;
                Assert.That(inventory.Sell(inventory.Revision, id), Is.EqualTo(InventoryCommandResult.Applied));

                game.ResetGame();
                Assert.That(game.TryLoadGame(), Is.True);
                Assert.That(game.Inventory.Count, Is.Zero);
                Assert.That(economy.Essence.Value, Is.EqualTo(before + reward.essenceSaleValue));
                Assert.That(heroes.GetHeroParty().Single().CombatantState.GetStat(CombatStat.AttackDamage),
                    Is.EqualTo(baseline));
                game.AdvanceWaveCountdown(5f);
                Assert.That(enemies.m_Enemies, Has.Count.EqualTo(1));
                DefeatWaveEnemy();
                Assert.That(game.Campaign.WaveItems.Single().instanceId, Is.Not.EqualTo(id));
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        [Test]
        public void HeroMilestonesQueueAtTheHeroLevelAndSurviveReload()
        {
            string key = System.IO.Path.Combine(Application.temporaryCachePath, "tests.hero-milestones." + Guid.NewGuid() + ".json");
            try
            {
                ItemBaseAsset[] knightItems = RuntimeAssets.Catalog.items.BaseItems
                    .Where(item => item.HeroSource == HeroClass.Knight)
                    .Select(item =>
                    {
                        var copy = Asset<ItemBaseAsset>();
                        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(item), copy);
                        if (copy.HeroMilestoneMetric == HeroMilestoneMetric.DamageTaken)
                            SetField(copy, "heroMilestoneInterval", 20);
                        return copy;
                    }).ToArray();
                var catalog = new ItemCatalog(knightItems.Select(item => item.CreateDefinition()).ToArray(), null, null);
                var drops = new CombatItemDrops(catalog, new ItemDropSettings { baseDropChance = 0f },
                    new SeededRandomSource(2), heroItems: knightItems);
                Hero hero = StartRewardCampaign(key, 0f, boss: false, drops: drops);
                game.AdvanceWaveCountdown(5f);
                Enemy enemy = enemies.m_Enemies.Single();
                Assert.That(hero.TakeDamage(new DamageInfo(enemy, hero, 12f, 0f, 1f, DamageType.Physical, false)
                    { FixedAmount = true }), Is.EqualTo(12f));
                Assert.That(hero.TakeDamage(new DamageInfo(enemy, hero, 12f, 0f, 1f, DamageType.Physical, false)
                    { FixedAmount = true }), Is.EqualTo(12f));
                Assert.That(LevelingService.TryGrantLevels(hero, 8), Is.True);
                Assert.That(LevelingService.TryGrantLevels(hero, 1), Is.True);
                Assert.That(game.TryQueueUniqueReward("external", "hero.knight.orders-oathbound-brooch", 10), Is.False);

                var checkpoint = new CampaignCheckpoint(key);
                Assert.That(checkpoint.TryRead(out var before, out _, out _), Is.True);
                Assert.That(before.waveRewards.earned.Select(item => item.level), Is.EqualTo(new[] { 1, 10 }));
                Assert.That(before.waveRewards.heroMilestones.Single(progress =>
                    progress.templateId == "hero.knight.knights-field-bandages").total, Is.EqualTo(24d));
                var corpse = DefeatWaveEnemy(finishPresentation: false);
                game.ResetGame();
                FinishDeathPresentation(corpse);
                Assert.That(game.TryLoadGame(), Is.True);
                game.AdvanceWaveCountdown(5f);
                DefeatWaveEnemy();
                Assert.That(game.Campaign.WaveItems.Select(item => item.instanceId),
                    Is.EqualTo(before.waveRewards.earned.Select(item => item.instanceId)));
            }
            finally
            {
                System.IO.File.Delete(key);
            }
        }

        Hero StartRewardCampaign(string key, float discovery, bool boss, int enemyCount = 1,
            bool withGearEffects = false, int waveCount = 2, CombatItemDrops drops = null, bool chaos = false,
            EnemyClass enemyClass = EnemyClass.None)
        {
            Enemy prefab = EnemyTemplate("Reward fixture enemy", 1);
            if (enemyClass != EnemyClass.None)
                prefab.GetEnemyData().EnemyClass = enemyClass;
            var wave = new EnemyWave
            {
                IsBossWave = boss,
                BossUniqueTemplateId = boss ? "reward-fixture" : null,
                m_Enemies = Enumerable.Repeat(prefab.gameObject, enemyCount).ToList()
            };
            var level = Asset<LevelSO>();
            level.LevelId = "reward-test";
            level.preBossWaveCount = boss ? 0 : waveCount;
            level.Waves = boss ? new List<EnemyWave>() : new List<EnemyWave> { wave };
            level.bossWave = boss ? wave : null;
            if (chaos && !boss)
                level.bossWave = new EnemyWave { IsBossWave = true, m_Enemies = new List<GameObject> { prefab.gameObject } };
            var zone = Asset<ZoneSO>();
            zone.levels = new List<LevelSO> { level };
            Assert.That(levels.TryInitializeLevelManager(new[] { zone }, 2), Is.True);
            game.RequestGameStateChange(GameState.Menu);
            Assert.That(game.ReplaceMode(() => new CampaignGameMode(levels, heroes, enemies, economy,
                new ProgressionPresentationDelays(), new CampaignCheckpoint(key, chaos: chaos), chaos: chaos,
                itemDrops: drops ?? RewardFixtureDrops(discovery, withGearEffects))),
                Is.True);

            var heroPrefab = Template<Hero>("Reward fixture hero");
            var heroData = Asset<HeroData>();
            heroData.HeroClass = HeroClass.Knight;
            heroData.heroAttributes = new Attributes();
            heroData.baseStats = Stats();
            heroData.abilities = new List<Ability> { Asset<Ability>() };
            SetField(heroPrefab, "m_heroData", heroData);
            heroes.RecruitCatalog = Asset<RecruitList>();
            heroes.RecruitCatalog.AddHeroPrefab(heroPrefab.gameObject);
            heroes.RecruitHeroAtLevel(heroPrefab.gameObject, 1);
            Hero hero = heroes.GetHeroParty().Single();
            FinishIntro(hero);
            return hero;
        }

        static CombatItemDrops RewardFixtureDrops(float discovery, bool withGearEffects = false)
        {
            var empty = new ItemEffectPool(0, null);
            var positive = empty;
            if (withGearEffects)
            {
                var modifier = new CombatModifier("fixture", CombatStat.AttackDamage, ModifierOperation.Add, 5f,
                    "fixture", ModifierStackingPolicy.Stack);
                var effect = new EffectDefinition("fixture", "Fixture", EffectActivation.Passive, new[] { modifier });
                positive = new ItemEffectPool(1, new[] { new ItemEffectRoll(ItemAffixKind.Prefix, effect, 1f) });
            }
            var tiers = new[]
            {
                new ItemTierDefinition(ItemRarity.Common, positive, empty, 1f),
                new ItemTierDefinition(ItemRarity.Unique, empty, empty, 2f)
            };
            var template = new ItemTemplate(new[] { "fixture-icon" }, 10, 1f, tiers);
            var item = new ItemBaseDefinition("reward-fixture", "Reward fixture", null, template);
            return new CombatItemDrops(new ItemCatalog(new[] { item }, null, null),
                new ItemDropSettings { baseDropChance = 0f, uncreditedDiscovery = discovery }, new SeededRandomSource(2));
        }

        private void AdvanceFixtureProgression()
        {
            var field = typeof(LevelManager).GetField("progression", BindingFlags.Instance | BindingFlags.NonPublic);
            ((CampaignProgression)field.GetValue(levels)).CompleteEncounter();
        }

        private Enemy DefeatWaveEnemy(bool finishPresentation = true)
        {
            var enemy = enemies.m_Enemies.Single();
            FinishIntro(enemy);
            enemy.TakeDamage(new DamageInfo(enemy, enemy, 10000f, 0f, 1f, DamageType.Physical, false));
            if (finishPresentation)
                FinishDeathPresentation(enemy);
            return enemy;
        }

        private static void FinishDeathPresentation(Enemy enemy)
        {
            var expiry = enemy.GetComponent<OverlayHeroes.Platform.PresentationExpiry>();
            typeof(OverlayHeroes.Platform.PresentationExpiry)
                .GetMethod("Expire", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(expiry, null);
        }

        private Enemy EnemyTemplate(string name, int preference)
        {
            var template = Template<Enemy>(name);
            var data = Asset<EnemyData>();
            data.enemyAttributes = new Attributes();
            data.baseStats = Stats();
            data.positionPreference = preference;
            data.abilities = new List<Ability> { Asset<Ability>() };
            SetField(template, "m_enemyData", data);
            return template;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EquippedEffectsResolveDeferredReplacementOnCompletionOrCancellation(bool cancel)
        {
            Hero hero = RecruitEquipmentFixture();
            var inventory = new CampaignInventory(_ => hero.IsAlive, _ => { }, () => true);
            hero.AttachEquipment(inventory);
            var passive = EquipmentFixture("old", EffectActivation.Passive, CombatStat.AttackDamage, 4f);
            passive.effects.Add(EquipmentFixture("active", EffectActivation.Active, CombatStat.AttackDamage, 8f).effects[0]);
            var replacement = EquipmentFixture("new", EffectActivation.Passive, CombatStat.AttackDamage, 16f);
            Assert.That(inventory.Grant(passive), Is.True);
            Assert.That(inventory.Grant(replacement), Is.True);
            long Revision() => inventory.Snapshot().Revision;
            float Attack() => hero.CombatantState.GetStat(CombatStat.AttackDamage);
            float baseline = Attack();

            Assert.That(inventory.Equip(Revision(), "old", HeroClass.Knight, 0), Is.EqualTo(InventoryCommandResult.Applied));
            Assert.That(Attack(), Is.EqualTo(baseline + 4f));
            using var active = hero.TryActivateEquipmentEffect("old", "active", .25f);
            Assert.That(active, Is.Not.Null);
            Assert.That(inventory.Equip(Revision(), "new", HeroClass.Knight, 0, "old"),
                Is.EqualTo(InventoryCommandResult.Deferred));
            Assert.That(Attack(), Is.EqualTo(baseline + 12f));
            var observed = new List<float>();
            void Observe(CombatStat stat)
            {
                if (stat == CombatStat.AttackDamage)
                    observed.Add(Attack());
            }

            hero.CombatantState.Modifiers.Changed += Observe;
            if (cancel)
                active.Dispose();
            else
                typeof(Actor).GetMethod("AdvanceCombat", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(hero, new object[] { .25f });
            hero.CombatantState.Modifiers.Changed -= Observe;
            Assert.That(observed, Is.EqualTo(new[] { baseline + 4f, baseline, baseline + 16f }));
            Assert.That(inventory.Unequip(Revision(), "new"), Is.EqualTo(InventoryCommandResult.Applied));
            Assert.That(Attack(), Is.EqualTo(baseline));
        }

        [Test]
        public void DeathCancelsEquipmentSaleAndRemovesEquipmentAndTarotModifiers()
        {
            Hero hero = RecruitEquipmentFixture();
            BigInteger credited = BigInteger.Zero;
            var inventory = new CampaignInventory(_ => hero.IsAlive, amount => credited += amount, () => true);
            hero.AttachEquipment(inventory);
            var state = hero.CombatantState;
            float luck = state.GetStat(CombatStat.Luck);
            float discovery = state.GetStat(CombatStat.Discovery);
            var item = EquipmentFixture("loot", EffectActivation.Passive, CombatStat.Luck, 3f);
            item.effects.Add(EquipmentFixture("active", EffectActivation.Active, CombatStat.Discovery, 10f).effects[0]);
            var tarot = new TarotDefinition(new EffectDefinition("test-tarot", "test.tarot", EffectActivation.Passive,
                new[] { new CombatModifier("tarot", CombatStat.Luck, ModifierOperation.Add, 5f,
                    "tarot", ModifierStackingPolicy.Stack) }));
            game.TarotLoadout.Equip(0, tarot);
            Assert.That(inventory.Grant(item), Is.True);
            Assert.That(inventory.Equip(inventory.Snapshot().Revision, "loot", HeroClass.Knight, 0),
                Is.EqualTo(InventoryCommandResult.Applied));
            using var active = hero.TryActivateEquipmentEffect("loot", "active", 5f);
            Assert.That(active, Is.Not.Null);
            Assert.That(state.GetStat(CombatStat.Luck), Is.EqualTo(luck + 8f));
            Assert.That(state.GetStat(CombatStat.Discovery), Is.GreaterThan(discovery));
            Assert.That(inventory.Sell(inventory.Snapshot().Revision, "loot"), Is.EqualTo(InventoryCommandResult.Deferred));

            hero.TakeDamage(new DamageInfo(hero, hero, 10000f, 0f, 1f, DamageType.Physical, false));
            hero.TakeDamage(new DamageInfo(hero, hero, 10000f, 0f, 1f, DamageType.Physical, false));
            Assert.That(hero.IsAlive, Is.False);
            Assert.That(credited, Is.EqualTo(BigInteger.Zero));
            Assert.That(inventory.Snapshot().PendingItemIds, Is.Empty);
            Assert.That(inventory.Snapshot().Items.Single().hero, Is.EqualTo(HeroClass.Knight));
            Assert.That(state.GetStat(CombatStat.Luck), Is.EqualTo(luck));
            Assert.That(state.GetStat(CombatStat.Discovery), Is.EqualTo(discovery));
        }

        [Test]
        public void DetachClearsWearerEffectsAndReturningHeroGetsSavedGear()
        {
            Hero wearer = RecruitEquipmentFixture(positionPreference: 2);
            var inventory = game.Inventory;
            Assert.That(inventory, Is.Not.Null);
            var item = EquipmentFixture("gear", EffectActivation.Passive, CombatStat.AttackDamage, 5f);
            var retiredState = wearer.CombatantState;
            float baseline = retiredState.GetStat(CombatStat.AttackDamage);
            Assert.That(inventory.Grant(item), Is.True);
            Assert.That(inventory.Equip(inventory.Snapshot().Revision, "gear", HeroClass.Knight, 0),
                Is.EqualTo(InventoryCommandResult.Applied));
            Assert.That(heroes.GetHeroParty()[0], Is.SameAs(wearer));
            Hero other = RecruitEquipmentFixture(HeroClass.Cleric, positionPreference: 1);
            Assert.That(heroes.GetHeroParty()[0], Is.SameAs(other));
            Assert.That(heroes.GetHeroParty()[1], Is.SameAs(wearer));
            Assert.That(inventory.Snapshot().Items.Single().hero, Is.EqualTo(HeroClass.Knight));
            Assert.That(inventory.Snapshot().Items.Single().slot, Is.Zero);
            Assert.That(retiredState.GetStat(CombatStat.AttackDamage), Is.EqualTo(baseline + 5f));
            Assert.That(other.CombatantState.GetStat(CombatStat.AttackDamage), Is.EqualTo(baseline));

            heroes.DismissHeroFromParty(wearer);
            Assert.That(retiredState.GetStat(CombatStat.AttackDamage), Is.EqualTo(baseline));
            Assert.That(inventory.Snapshot().Items.Single().hero, Is.EqualTo(HeroClass.Knight));
            Hero returning = RecruitEquipmentFixture();
            Assert.That(returning.CombatantState.GetStat(CombatStat.AttackDamage), Is.EqualTo(baseline + 5f));
        }

        Hero RecruitEquipmentFixture(HeroClass heroClass = HeroClass.Knight, int initialLevel = 1, bool register = false,
            int positionPreference = 0)
        {
            var template = Template<Hero>("Equipment fixture wearer");
            var data = Asset<HeroData>();
            data.HeroClass = heroClass;
            data.positionPreference = positionPreference;
            data.heroAttributes = new Attributes();
            data.baseStats = Stats();
            data.abilities = new List<Ability> { Asset<Ability>() };
            SetField(template, "m_heroData", data);
            if (register)
                heroes.RecruitCatalog.AddHeroPrefab(template.gameObject);
            heroes.RecruitHeroAtLevel(template.gameObject, initialLevel);
            Hero hero = heroes.GetHeroParty().Single(member => member.GetHeroData().HeroClass == heroClass);
            FinishIntro(hero);
            return hero;
        }

        static RolledItem EquipmentFixture(string id, EffectActivation activation, CombatStat stat, float value) =>
            new RolledItem
            {
                instanceId = id,
                essenceSaleValue = 10,
                effects = new List<RolledItemEffect>
                {
                    new RolledItemEffect
                    {
                        effectId = id,
                        activation = activation,
                        modifiers = new List<RolledItemModifier> { new RolledItemModifier { stat = stat, value = value } }
                    }
                }
            };

        private T Template<T>(string name) where T : Actor
        {
            var root = new GameObject(name);
            root.transform.SetParent(templates);
            root.AddComponent<Animator>();
            root.AddComponent<SpriteRenderer>();
            root.AddComponent<ActorPresentation>();
            return root.AddComponent<T>();
        }

        private Transform CreateSlots(SpawnPositionManager positions)
        {
            Transform parent = Root("Slots").transform;
            positions.spawnSlots = new List<Transform>();
            for (int i = 0; i < 2; i++)
            {
                var slot = new GameObject($"Slot {i}").transform;
                slot.SetParent(parent);
                slot.localPosition = Vector3.right * i;
                positions.spawnSlots.Add(slot);
            }
            return parent;
        }

        private GameObject Root(string name, bool active = true)
        {
            var root = new GameObject(name);
            root.SetActive(active);
            owned.Add(root);
            return root;
        }

        private T Asset<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            owned.Add(asset);
            return asset;
        }

        private static ActorStats Stats() => new ActorStats { s_MaximumHealth = 100f, s_MaximumStamina = 50f };

        private static Ability OwnedAbility(Actor actor) =>
            ((List<Ability>)typeof(Actor).GetField("m_Abilities", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(actor)).Single();

        private static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private static void FinishIntro(params Actor[] actors)
        {
            var deadline = typeof(Actor).GetField("introEndsAt", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (Actor actor in actors)
                deadline.SetValue(actor, 0d);
        }
    }
}
