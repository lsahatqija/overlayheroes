using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OverlayHeroes.Phase0.Tests
{
    public sealed class BootstrapSmokeTests
    {
        private const string MainScenePath = "Assets/Resources/Art/Scenes/SampleScene.unity";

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
            Type zoneType = RuntimeType("ZoneSO");
            UnityEngine.Object[] zones = Resources.LoadAll("Levels/Zones", zoneType);
            Assert.That(zones, Is.Not.Empty);

            object levels = zoneType.GetField("levels").GetValue(zones[0]);
            Assert.That(levels, Is.InstanceOf<IList>());
            Assert.That(((IList)levels).Count, Is.GreaterThan(0));
            yield return null;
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
