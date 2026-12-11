using System;
using UnityEngine;

namespace OverlayHeroes.Runtime
{
    public abstract class GameModeModuleAsset : ScriptableObject
    {
        internal abstract IGameModeModule Create(EnemyManager enemies, Func<bool> isCombatActive);
    }

    internal interface IGameModeModule : IDisposable
    {
        void Tick();
    }
}
