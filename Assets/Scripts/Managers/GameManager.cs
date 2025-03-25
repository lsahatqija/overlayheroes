using UnityEngine;

public class GameManager : MonoBehaviour
{
    #region Singleton
    public static GameManager Instance;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    #endregion

    [SerializeField] public int maxHeroesInParty = 4;

    public int currentLevel = 1;

    [SerializeField] [Range(0.1f, 2f)] public float ActorSize = 1f;

    private void Start()
    {
        InitializeGameManager();
    }

    public void InitializeGameManager()
    {
        // wait for first recruit to start game
        EventBus.Subscribe(GameEvent.HeroRecruited, StartGame);
        //HeroManager.Instance.InitializeHeroManager();
    }

    public void StartGame(object parameter)
    {
        EventBus.Unsubscribe(GameEvent.HeroRecruited, StartGame);
        EventBus.Publish(GameEvent.GameStarted, this);
        //EnemyManager.Instance.InitializeEnemyManager();
    }
}
