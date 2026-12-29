using System;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    internal interface IGameMode
    {
        void Start(IGameModeHost host);
        void Stop(bool restarting);
        void Tick(float elapsed);
        void StartGame(Hero hero);
        void RecruitmentCommitted(Hero hero);
        void HeroLevelCommitted();
        bool CanLoadGame { get; }
        bool TryLoadGame();
        void PartyWiped();
        bool CanReset();
        bool IsValidTransition(GameState currentState, GameState newState);
        bool IsEncounterResting { get; }
        WaveRewardQuality PendingReward { get; }
        void SkipReward();
        void GrantDevItems();
        bool CanCommitWave(Guid encounter);
        void WaveCompleted(Guid encounter);
        int? GetRecruitmentCost(GameObject prefab);
        bool StartsNewPartyOnRecruit { get; }
        void AutoLevelHeroes();
        void AwardEnemyDefeat(Enemy enemy, DamageInfo damage);
        bool PlayHeroQuip(DialogueTrigger trigger, Hero hero);
    }

    internal interface IGameModeHost
    {
        GameState CurrentGameState { get; }
        void RequestGameStateChange(IGameMode source, GameState state);
        void RequestRestart(IGameMode source);
    }
}
