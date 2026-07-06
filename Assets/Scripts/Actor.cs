using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Sisus.Init;
using Unity.VisualScripting;

public class Actor : MonoBehaviour<GameManager, HeroManager, EnemyManager, LevelManager>
{
    public GameManager m_GameManager { get; private set; }
    public HeroManager m_HeroManager { get; private set; }
    public EnemyManager m_EnemyManager { get; private set; }
    public LevelManager m_LevelManager { get; private set; }


    public float m_CurrentHealth { get; protected set; }
    public float m_CurrentStamina { get; protected set; }
    [SerializeField] protected Animator animator;
    [SerializeField] protected ActorStats m_BaseActorStats;
    public ActorStats m_CurrentActorStats;
    protected Attributes m_BaseAttributes;
    public Attributes m_CurrentAttributes;
    public bool PreventOneShot = false;
    protected bool m_Busy;
    [HideInInspector] public bool m_Targetable;
    [HideInInspector] public bool m_IsAlive;

    protected List<Ability> m_Abilities;

    [SerializeField] Slider m_HealthBar;
    [SerializeField] Slider m_StaminaBar;
    private bool m_Resting;
    private float m_RestStaminaBonus = 5f;

    SpriteRenderer m_actorSprite;
    List<SpriteRenderer> m_SpriteRenderers;

    [SerializeField] public int xpValue = 100;
    protected float xpMultiplier = 1.75f;

    [SerializeField] ActorSprites m_actorSprites;
    Coroutine actorSpriteResetCoroutine;

    protected override void Init(GameManager gameManager, HeroManager heroManager, EnemyManager enemyManager, LevelManager levelManager)
    {
        this.m_GameManager = gameManager;
        this.m_HeroManager = heroManager;
        this.m_EnemyManager = enemyManager;
        this.m_LevelManager = levelManager;
    }

    protected virtual void Update()
    {
        UpdateHealthBar();
        if (!m_IsAlive || m_Busy)
        {
            return;
        }

        // cast abilities
        if (!m_Resting)
            CastAbility();

        // regenerate health over time
        m_CurrentHealth = Mathf.Clamp(m_CurrentHealth + m_CurrentActorStats.s_HealthRegeneration * m_CurrentActorStats.s_MiracleEfficiency * Time.deltaTime, 0, m_CurrentActorStats.s_MaximumHealth);
        
        // regenerate stamina over time
        float staminaRegen = m_CurrentActorStats.s_StaminaRegeneration * Time.deltaTime;
        if (m_Resting)
        {
            staminaRegen *= m_RestStaminaBonus;
            if (m_CurrentStamina >= m_CurrentActorStats.s_MaximumStamina)
            {
                m_Resting = false;
                animator.SetBool("Recovery", false);
            }
        }
        m_CurrentStamina = Mathf.Clamp(m_CurrentStamina + staminaRegen, 0, m_CurrentActorStats.s_MaximumStamina);
        UpdateStaminaBar();
    }

    public virtual void InitializeActor()
    {
        m_IsAlive = true;
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        //InitializeStats();

        m_SpriteRenderers = new List<SpriteRenderer>();
        SpriteRenderer[] sprites = this.GetComponentsInChildren<SpriteRenderer>();
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i].gameObject != gameObject)
            {
                m_SpriteRenderers.Add(sprites[i]);
            }
        }

        if (animator != null)
        {
            m_actorSprite = animator.GetComponentInChildren<SpriteRenderer>();
        }

        if (m_actorSprite != null)
        {
            if (m_actorSprites.idle == null)
            {
                m_actorSprites.idle = m_actorSprite.sprite;
                //Logging.Instance.Log("Idle sprite is not set for actor. Defaulting to original.", LoggingLevel.Info);
            }

            SetActorSprite(ActorSpriteState.Idle);
        }

        StartCoroutine(BusyCooldown(1f * (int)UnityEngine.Random.Range(1f, 5f)));
    }

    protected void InitializeAbilities()
    {
        List<Ability> abilities = new List<Ability>();
        foreach (var ability in m_Abilities)
        {
            abilities.Add(Instantiate(ability));
        }
        m_Abilities = abilities;
    }

    protected void InitializeStats()
    {
        m_CurrentActorStats.s_MaximumHealth = m_BaseActorStats.s_MaximumHealth;
        m_CurrentActorStats.s_MaximumStamina = m_BaseActorStats.s_MaximumStamina;
        m_CurrentActorStats.s_HealthRegeneration = m_BaseActorStats.s_HealthRegeneration;
        m_CurrentActorStats.s_StaminaRegeneration = m_BaseActorStats.s_StaminaRegeneration;
        m_CurrentActorStats.s_AttackDamage = m_BaseActorStats.s_AttackDamage;
        m_CurrentActorStats.s_AttackSpeed = m_BaseActorStats.s_AttackSpeed;
        m_CurrentActorStats.s_CriticalChance = m_BaseActorStats.s_CriticalChance;
        m_CurrentActorStats.s_CriticalDamageMultiplier = m_BaseActorStats.s_CriticalDamageMultiplier;
        m_CurrentActorStats.s_DodgeChance = m_BaseActorStats.s_DodgeChance;
        m_CurrentActorStats.s_ArcaneEfficiency = m_BaseActorStats.s_ArcaneEfficiency;
        m_CurrentActorStats.s_MiracleEfficiency = m_BaseActorStats.s_MiracleEfficiency;
        m_CurrentActorStats.s_PhysicalResistance = m_BaseActorStats.s_PhysicalResistance;
        m_CurrentActorStats.s_ArcaneResistance = m_BaseActorStats.s_ArcaneResistance;
        m_CurrentActorStats.s_MiracleResistance = m_BaseActorStats.s_MiracleResistance;
        m_CurrentActorStats.s_ResistanceCurse = m_BaseActorStats.s_ResistanceCurse;
        m_CurrentActorStats.s_ResistanceFreeze = m_BaseActorStats.s_ResistanceFreeze;
        m_CurrentActorStats.s_ResistancePoison = m_BaseActorStats.s_ResistancePoison;
        m_CurrentActorStats.s_ResistanceBleed = m_BaseActorStats.s_ResistanceBleed;
        m_CurrentActorStats.s_ItemDropChance = m_BaseActorStats.s_ItemDropChance;

        m_CurrentHealth = m_CurrentActorStats.s_MaximumHealth;
        m_CurrentStamina = m_CurrentActorStats.s_MaximumStamina;
    }

    public virtual void CastAbility()
    {
        if (m_Busy || m_Abilities.Count == 0)
            return;

        foreach (var ability in m_Abilities)
        {
            if (ability != null && ability.CanUse())
            {
                StartCoroutine(BusyCooldown(1f * (1f / m_CurrentActorStats.s_AttackSpeed) + 1f));
                StartCoroutine(AbilityCooldown(ability, ability.cooldown * (1f / m_CurrentActorStats.s_AttackSpeed) + 1f));
                ability.Use(m_CurrentActorStats);
                Logging.Instance.Log($"{this.name} is casting ability {ability.abilityName}", LoggingLevel.Verbose);
                ProcessStamina(ability.staminaCost);
                SetActorSprite(ActorSpriteState.Attack);
                break;
            }
        }
    }

    IEnumerator BusyCooldown(float cooldown = 1f)
    {
        m_Busy = true;
        yield return new WaitForSeconds(cooldown * .5f);
        SetActorSprite(ActorSpriteState.Idle);
        yield return new WaitForSeconds(cooldown * .5f);
        m_Busy = false;
    }

    IEnumerator AbilityCooldown(Ability a, float cooldown = 1f)
    {
        a.isUseable = false;
        yield return new WaitForSeconds(cooldown);
        a.isUseable = true;
    }

    public void TakeDamage(object parameter)
    {
        DamageInfo damage = parameter as DamageInfo;
        if (damage != null && damage.Target == this)
        {
            DamageObject damageObject = new DamageObject(damage.Attacker, damage.Target, damage.DamageAmount, false, false, damage.DamageType);

            if (UnityEngine.Random.value < m_CurrentActorStats.s_DodgeChance && damage.CanBeDodged)
            {
                damageObject.Miss = true;
            }
            else
            {
                bool IsCrit = UnityEngine.Random.value < damage.CritChance;
                float finalDamage = IsCrit ? damage.DamageAmount * damage.CritMultiplier : damage.DamageAmount;
                if (IsCrit)
                {
                    damageObject.Crit = true;
                    damageObject.DamageAmount = finalDamage;
                }
                switch (damage.DamageType)
                {
                    case DamageType.Physical:
                        finalDamage = Mathf.Clamp(finalDamage * (100f - m_CurrentActorStats.s_PhysicalResistance) * .01f, 0f, finalDamage);
                        break;
                    case DamageType.Arcane:
                        finalDamage = Mathf.Clamp(finalDamage * (100f - m_CurrentActorStats.s_ArcaneResistance) * .01f, 0f, finalDamage);
                        break;
                    case DamageType.Holy:
                        finalDamage = Mathf.Clamp(finalDamage * (100f - m_CurrentActorStats.s_MiracleResistance) * .01f, 0f, finalDamage);
                        break;
                    case DamageType.Poison:
                        finalDamage = Mathf.Clamp(finalDamage * (100f - m_CurrentActorStats.s_ResistancePoison) * .01f, 0f, finalDamage);
                        break;
                    case DamageType.Freeze:
                        finalDamage = Mathf.Clamp(finalDamage * (100f - m_CurrentActorStats.s_ResistanceFreeze) * .01f, 0f, finalDamage);
                        break;
                    case DamageType.Curse:
                        finalDamage = Mathf.Clamp(finalDamage * (100f - m_CurrentActorStats.s_ResistanceCurse) * .01f, 0f, finalDamage);
                        break;
                    case DamageType.Bleed:
                        finalDamage = Mathf.Clamp(finalDamage * (100f - m_CurrentActorStats.s_ResistanceBleed) * .01f, 0f, finalDamage);
                        break;
                }       // apply resistances

                // prevent one shots if enabled and above 90% health
                if (PreventOneShot && finalDamage >= m_CurrentHealth && m_CurrentHealth > m_CurrentActorStats.s_MaximumHealth * .9f)
                {
                    finalDamage = m_CurrentHealth - 1;
                }

                // Apply damage logic here (reduce health, trigger animations, etc.)
                m_CurrentHealth -= finalDamage;
                if (m_CurrentHealth <= 0)
                {
                    Die(damage);
                    animator.SetBool("Death", true);
                }
                else
                    animator.Play("Damaged");
            }

            EventBus.Publish(GameEvent.DamageEvent, damageObject);
        }
    }

    public void Heal(object parameter)
    {
        HealInfo healInfo = parameter as HealInfo;

        if (healInfo != null || healInfo.Target == this.gameObject)
        {
            if (UnityEngine.Random.value < m_CurrentActorStats.s_DodgeChance)
                return;

            bool IsCrit = UnityEngine.Random.value < healInfo.CritChance;
            float finalHeal = IsCrit ? healInfo.HealAmount * healInfo.CritMultiplier : healInfo.HealAmount;
            m_CurrentHealth = Mathf.Clamp(m_CurrentHealth + finalHeal * m_CurrentActorStats.s_MiracleEfficiency, 1f, m_CurrentActorStats.s_MaximumHealth);
        }
    }

    public void ProcessStamina(float delta)
    {
        // reduce or increase (or neither) stamina based on delta
        m_CurrentStamina -= delta;
        if (m_CurrentStamina < 0)
        {
            m_CurrentStamina = 0;
            m_Resting = true;
            animator.SetBool("Recovery", true);
        }
    }

    public virtual void Die(object parameter)
    {
        if (!m_IsAlive)
            return;

        DamageInfo damage = parameter as DamageInfo;
        Logging.Instance.Log($"{damage.Target.name} was killed by {damage.Attacker.name}", LoggingLevel.Verbose);

        m_IsAlive = false;

        SetActorSprite(ActorSpriteState.Death);
    }

    public void TriggerAbilityAnimation(string triggerName, Ability ability)
    {
        //animator.Play("Attack");
        triggerName = "Attack";
        if (ability != null)
            StartCoroutine(WaitForAnimationFrame(triggerName, ability));
    }

    private IEnumerator WaitForAnimationFrame(string animationName, Ability ability)
    {
        animator.Play(animationName);

        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        float abilityActivationTime = stateInfo.length * 0.15f; // Activate at 15% of the animation
        yield return new WaitForSeconds(abilityActivationTime);

        ability.ApplyEffect();
    }

    public float HealthPercentage()
    {
        return m_CurrentHealth / m_CurrentActorStats.s_MaximumHealth;
    }

    public float StaminaPercentage()
    {
        return m_CurrentStamina / m_CurrentActorStats.s_MaximumStamina;
    }

    public ActorStats GetCurrentStats()
    {
        return m_CurrentActorStats;
    }

    public Attributes GetAttributes()
    {
        return m_CurrentAttributes;
    }

    public virtual void Deinitialize(object parameter)
    {
        
    }

    void UpdateHealthBar()
    {
        if (m_HealthBar != null)
        {
            m_HealthBar.value = HealthPercentage();
        }
    }

    void UpdateStaminaBar()
    {
        if (m_StaminaBar != null)
        {
            m_StaminaBar.value = StaminaPercentage();
        }
    }

    private void OnMouseEnter()
    {
        foreach (var spriteRenderer in m_SpriteRenderers)
        {
            spriteRenderer.color = new Color(1, 1, 1, .2f);
            Logging.Instance.Log("Making sprite transparent", LoggingLevel.Verbose);
        }
    }

    private void OnMouseExit()
    {
        foreach (var spriteRenderer in m_SpriteRenderers)
        {
            spriteRenderer.color = new Color(1, 1, 1, 1f);
        }
    }

    public void SetActorSprite(ActorSpriteState state)
    {
        if (m_actorSprite == null)
        {
            m_actorSprite = animator.GetComponentInChildren<SpriteRenderer>();
        }

        if (!m_IsAlive)
        {
            if (m_actorSprites.death != null)
                m_actorSprite.sprite = m_actorSprites.death;
            return;
        }

        Logging.Instance.Log($"Setting actor sprite to state: {state}", LoggingLevel.Verbose);
        switch (state)
        {
            case ActorSpriteState.Idle: // idle
                m_actorSprite.sprite = m_actorSprites.idle;
                break;
            case ActorSpriteState.Attack: // attack
                if (m_actorSprites.attack != null)
                    m_actorSprite.sprite = m_actorSprites.attack;
                break;
            case ActorSpriteState.Ability: // ability
                if (m_actorSprites.ability != null)
                m_actorSprite.sprite = m_actorSprites.ability;
                break;
            case ActorSpriteState.Ultimate: // ultimate
                if (m_actorSprites.ultimate != null)
                    m_actorSprite.sprite = m_actorSprites.ultimate;
                break;
            case ActorSpriteState.Death: // death
                if (m_actorSprites.death != null)
                    m_actorSprite.sprite = m_actorSprites.death;
                break;
            case ActorSpriteState.LevelUp: // level up
                if (m_actorSprites.levelup != null)
                    m_actorSprite.sprite = m_actorSprites.levelup;
                StartCoroutine(BusyCooldown(2.5f));
                break;
            default:
                m_actorSprite.sprite = m_actorSprites.idle;
                Logging.Instance.Log($"Unknown actor sprite state: {state}. Defaulting to idle sprite.", LoggingLevel.Warning);
                break;
        }

        if (actorSpriteResetCoroutine != null)
        {
            StopCoroutine(actorSpriteResetCoroutine);
            actorSpriteResetCoroutine = null;
        }
        
        if (state == ActorSpriteState.LevelUp)
            actorSpriteResetCoroutine = StartCoroutine(ResetActorSpriteToIdle(4f));
    }

    IEnumerator ResetActorSpriteToIdle(float time)
    {
        yield return new WaitForSeconds(time); // wait for 1 second before resetting to idle

        SetActorSprite(ActorSpriteState.Idle);
    }
}


[Serializable]
public struct ActorSprites
{
    public Sprite idle;
    public Sprite death;
    public Sprite attack;
    public Sprite ability;
    public Sprite ultimate;
    public Sprite levelup;
}

public enum ActorSpriteState
{
    Idle,
    Attack,
    Ability,
    Ultimate,
    Death,
    LevelUp
}

