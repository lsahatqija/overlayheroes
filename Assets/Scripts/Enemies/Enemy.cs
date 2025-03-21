using UnityEngine;

public class Enemy : Actor
{
    [SerializeField] EnemyData m_enemyData;



    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitializeActor();
    }

    public override void InitializeActor()
    {
        base.InitializeActor();

        m_CurrentHealth = m_CurrentActorStats.s_MaximumHealth;
        m_CurrentStamina = m_CurrentActorStats.s_MaximumStamina;

        m_Abilities = m_enemyData.abilities;
    }

}
