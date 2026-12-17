using System;
using System.Collections;
using Sisus.Init;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Runtime
{
    [DefaultExecutionOrder(-100)]
    public sealed class EntryPoint : MonoBehaviour
    {
        GameManager game;
        GameSettings settings;
        HeroManager heroes;
        EnemyManager enemies;
        VisualElement failurePanel;
        Label failureMessage;
        bool starting;

        void Awake() => ResolveGameServices();

        void ResolveGameServices()
        {
            if (game != null)
                return;

            if (!Service.TryGetFor(this, out settings) ||
                !Service.TryGetFor(this, out LevelManager levels) ||
                !Service.TryGetFor(this, out EconomyManager economy))
                return;

            game = gameObject.AddComponent<GameManager, LevelManager, EconomyManager>(levels, economy);
            Service.AddFor(Clients.InScene, game, this);
            gameObject.AddComponent<DamageNumbersService, GameManager, GameSettings>(game, settings);
        }

        IEnumerator Start()
        {
            // Let the independently mounted scene views finish binding before opening gameplay.
            yield return null;
            Retry();

            if (failurePanel == null && settings?.gameSettings?.ShowStartup == true)
                yield return StartupLogo.Play(this);
        }

        internal void Retry() => TryStart(RuntimeAssets.Catalog);

        internal void TryStart(RuntimeContentCatalog catalog)
        {
            if (starting || game?.StartupReady == true)
                return;

            starting = true;
            try
            {
                ResolveGameServices();
                if (TryPrepare(catalog, out string error))
                {
                    EncounterLog.Begin();
                    game.ActivateInitialMode();
                    if (failurePanel != null)
                        failurePanel.style.display = DisplayStyle.None;
                    return;
                }

                ShowFailure(error);
            }
            catch (Exception exception)
            {
                RemoveRosters();
                Debug.LogException(exception, this);
                ShowFailure("The game could not finish starting.");
            }
            finally
            {
                starting = false;
            }
        }

        bool TryPrepare(RuntimeContentCatalog catalog, out string error)
        {
            if (catalog == null)
                return Fail("Game content could not be loaded.", out error);
            if (game == null || settings == null)
                return Fail("Required game services are unavailable.", out error);

            if (!Service.TryGetFor(this, out HeroSpawnPositionService heroPositions) ||
                !HasSlots(heroPositions, game.maxHeroesInParty))
                return Fail("Hero spawn positions are unavailable.", out error);
            if (!Service.TryGetFor(this, out EnemySpawnPositionService enemyPositions) ||
                !HasSlots(enemyPositions, game.maxEnemiesInParty))
                return Fail("Enemy spawn positions are unavailable.", out error);
            if (!game.Levels.TryInitializeLevelManager(catalog.zones, game.maxEnemiesInParty))
                return Fail("Encounter content could not be prepared.", out error);

            if (!settings.TryInitialize(catalog.defaultSettings))
                return Fail("Game settings could not be loaded.", out error);

            var dialogue = GetSceneComponent<DialogueCoordinatorService>();
            if (dialogue == null || dialogue.Queue == null ||
                GetSceneComponent<HeroRecruiterMenu>() is not { } recruiter || !recruiter.HasStartupView ||
                GetSceneComponent<DialogueBox>() is not { } dialogueBox || !dialogueBox.HasStartupView ||
                GetSceneComponent<SettingsMenu>() is not { } settingsMenu || !settingsMenu.HasStartupView)
                return Fail("The game overlay could not be prepared.", out error);

            if (recruiter.RecruitCatalog == null)
                return Fail("Recruitment content could not be loaded.", out error);

            settings.BindPartyPositions(heroPositions, enemyPositions);
            heroes = gameObject.AddComponent<HeroManager, GameSettings, HeroSpawnPositionService>(settings, heroPositions);
            enemies = gameObject.AddComponent<EnemyManager, GameSettings, EnemySpawnPositionService>(settings, enemyPositions);
            Service.AddFor(Clients.InScene, heroes, this);
            Service.AddFor(Clients.InScene, enemies, this);
            heroes.RecruitCatalog = recruiter.RecruitCatalog;
            dialogue.Init(heroes);
            game.InitializeGameplayServices(heroes, enemies);

            error = null;
            return true;
        }

        T GetSceneComponent<T>() where T : Component
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
                if (root.GetComponentInChildren<T>() is { } component)
                    return component;

            return null;
        }

        static bool HasSlots(SpawnPositionManager positions, int count)
        {
            var slots = positions.spawnSlots;
            return count > 0 && slots != null && slots.Count > 0 && slots[0] != null &&
                GameManager.HasSpawnSlots(slots, slots[0].parent, count);
        }

        static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }

        void ShowFailure(string message)
        {
            if (failurePanel == null)
            {
                failurePanel = ToolkitView.Mount(this, "StartupFailure", 200f).Q("startupFailure");
                failureMessage = failurePanel.Q<Label>("message");
                failurePanel.Q<Button>("retry").clicked += Retry;
                failurePanel.Q<Button>("quit").clicked += Application.Quit;
            }

            failureMessage.text = message;
            failurePanel.style.display = DisplayStyle.Flex;
            failurePanel.Q<Button>("retry").Focus();
        }

        void RemoveRosters()
        {
            if (heroes != null)
            {
                Service.RemoveFrom(Clients.InScene, heroes, this);
                Destroy(heroes);
                heroes = null;
            }

            if (enemies != null)
            {
                Service.RemoveFrom(Clients.InScene, enemies, this);
                Destroy(enemies);
                enemies = null;
            }
        }

        void OnDestroy()
        {
            RemoveRosters();
            if (game != null)
                Service.RemoveFrom(Clients.InScene, game, this);
        }
    }
}
