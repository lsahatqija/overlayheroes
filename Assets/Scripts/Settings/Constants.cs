namespace OverlayHeroes.Runtime
{
public class Constants
{
    public const string HERO_TAG = "Hero";
    public const string ENEMY_TAG = "Enemy";
    public const string PLAYER_TAG = "Player";
    public const string ENEMY_PARTY_TAG = "EnemyParty";
    public const string HERO_PARTY_TAG = "HeroParty";
    public const string HERO_LAYER = "Hero";
    public const string ENEMY_LAYER = "Enemy";
    public const string PLAYER_LAYER = "Player";

    public const float DIALOGUE_LINE_SECONDS = 6f;
    public const float REST_DIALOGUE_SECONDS = 2f;
    public const float REWARD_SECONDS = 5f;
    public const float EMPTY_REWARD_SECONDS = 1f;
    public const float QUIP_SECONDS = 3f;
    
    
    public const float ABILITY_TOKEN_RESET_TIME = .5f; // Time in seconds to reset the ability token
    public const float STATUS_EFFECT_DURATION_SECONDS = 20f;
    public const float STATUS_EFFECT_TICK_INTERVAL_SECONDS = 1f;
    public const float STATUS_EFFECT_DIMINISHING_DAMAGE_FACTOR = 2f;

    public const string ACTOR_INSPECT_BUFF_TEXT_COLOR = "#4dac5a";
    public const string ACTOR_INSPECT_DEBUFF_TEXT_COLOR = "#d6574e";

    public const float CHARACTER_SIZE_MIN = 0.1f;
    public const float CHARACTER_SIZE_MAX = 2.0f;
    public const float CHARACTER_SIZE_DEFAULT = 0.7f;

    public const float CHARACTER_SPACING_DEFAULT = 1.0f;
    public const float CHARACTER_SPACING_MIN = 0.5f;
    public const float CHARACTER_SPACING_MAX = 2.0f;

    public const float ESSENCE_SCALING = 1f;
    public const float HEALING_POTION_HEALTH_FRACTION = 0.5f;
    public const float HEALING_POTION_BASE_COOLDOWN_SECONDS = 10f;
    public const float HEALING_POTION_MAX_COOLDOWN_SECONDS = 30f;
    public const float HEALING_POTION_TIER_WINDOW_SECONDS = 60f;
    public const int IdealAllocationPoints = 99;
    public static bool Dev_Item_Proc { get; set; } = true;
    public static bool EnablePartialEnemyCatchUp { get; set; } = true;
}
}
