using UnityEngine;
using Sisus.Init;
using System.Collections.Generic;
using OverlayHeroes.Loadouts;

namespace OverlayHeroes.Runtime
{

[CreateAssetMenu(fileName = "New Tarot Card", menuName = "Tarot/Tarot Card")]
public class TarotCard : ScriptableObject<HeroManager, EnemyManager>
{
    protected HeroManager m_heroManager;
    protected EnemyManager m_enemyManager;

    public string cardId;
    public string cardNameKey;
    public string cardName;
    public string cardSubtitle;
    [TextArea] public string cardDescription;
    [TextArea] public string cardFlavorText;
    public Sprite cardSprite;
    public EffectActivation activation;
    [Min(0f)] public float cooldownSeconds;
    [Min(0)] public int charges;
    public List<CombatModifierDefinition> modifiers = new List<CombatModifierDefinition>();

    public TarotDefinition CreateDefinition() => new TarotDefinition(LoadoutAuthoring.Create(
        string.IsNullOrWhiteSpace(cardId) ? name : cardId,
        string.IsNullOrWhiteSpace(cardNameKey) ? name : cardNameKey,
        activation, modifiers, cooldownSeconds, charges));

    protected override void Init(HeroManager heroManager, EnemyManager enemyManager)
    {
        m_heroManager = heroManager;
        m_enemyManager = enemyManager;
    }
}
}
