using UnityEngine;
using Sisus.Init;

[Service]
public class GameManager : MonoBehaviour
{
    [SerializeField] public int maxHeroesInParty = 4;

    public int currentLevel = 1;

    [SerializeField] public float ActorSize = .7f;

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
