using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using OverlayHeroes.Progression;
using OverlayHeroes.Runtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class ActorReadinessTests
    {
        readonly List<Object> owned = new List<Object>();
        Transform templates;
        HeroManager heroes;
        EnemyManager enemies;
        Transform heroSlots;
        Transform enemySlots;

        [SetUp]
        public void SetUp()
        {
            if (Logging.Instance == null)
                Root("Logging").AddComponent<Logging>();
            templates = Root("Templates", false).transform;
            var services = Root("Services", false);
            var game = services.AddComponent<GameManager>();
            var levels = services.AddComponent<LevelManager>();
            var settings = services.AddComponent<GameSettings>();
            SetField(settings, "<gameSettings>k__BackingField", Asset<GameSettingsSO>());
            SetField(levels, "progression", new CampaignProgression(new List<IReadOnlyList<int>> { new[] { 1 } }));

            var heroHost = Root("Heroes", false);
            heroes = heroHost.AddComponent<HeroManager>();
            var heroPositions = heroHost.AddComponent<HeroSpawnPositionService>();
            heroSlots = CreateSlots(heroPositions);
            ((Sisus.Init.IInitializable<GameSettings, HeroSpawnPositionService>)heroes).Init(settings, heroPositions);
            heroHost.SetActive(true);
            heroes.InitializeHeroManager(2, game);

            var enemyHost = Root("Enemies", false);
            enemies = enemyHost.AddComponent<EnemyManager>();
            var enemyPositions = enemyHost.AddComponent<EnemySpawnPositionService>();
            enemySlots = CreateSlots(enemyPositions);
            ((Sisus.Init.IInitializable<GameSettings, EnemySpawnPositionService>)enemies).Init(settings, enemyPositions);
            enemyHost.SetActive(true);
            enemies.InitializeEnemyManager(2, game);

            SetField(game, "m_HeroManager", heroes);
            SetField(game, "m_EnemyManager", enemies);
            SetField(game, "m_LevelManager", levels);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (Object item in owned)
                if (item != null)
                    Object.Destroy(item);
            owned.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator RecruitmentPublishesReadyHeroAndRepeatedInitializationKeepsState()
        {
            var template = Template<Hero>("Hero template");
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
                Assert.That(hero.GetAttributes().Vitality, Is.EqualTo(1));
                Assert.That(hero.currentPosition, Is.Zero);
                clone = OwnedAbility(hero);
                Assert.That(clone.Owner, Is.SameAs(hero));
                Assert.That(clone, Is.Not.SameAs(authored));
            }))
                heroes.AddHeroToParty(template.gameObject);

            Assert.That(recruited, Is.Not.Null);
            var state = recruited.CombatantState;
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
            using (RuntimeEvents.EnemyPartySpawned.Subscribe(roster =>
            {
                publications++;
                Assert.That(roster.Select(actor => actor.GetPreferredPosition()), Is.EqualTo(new[] { 1, 2 }));
                foreach (Enemy enemy in roster)
                {
                    Assert.That(enemy.CombatantState.IsTargetable, Is.True);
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

        private T Template<T>(string name) where T : Actor
        {
            var root = new GameObject(name);
            root.transform.SetParent(templates);
            root.AddComponent<Animator>();
            root.AddComponent<SpriteRenderer>();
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
    }
}
