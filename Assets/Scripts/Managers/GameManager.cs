using UnityEngine;
using Sisus.Init;

[Service]
public class GameManager : MonoBehaviour
{
    [SerializeField] public int maxHeroesInParty = 4;
    [SerializeField] public int maxEnemiesInParty = 4;

    public int currentLevel = 1;

    public GameState CurrentGameState { get; private set; } = GameState.Intro;

    private void Start()
    {
        InitializeGameManager();
    }

    public void InitializeGameManager()
    {
        RequestGameStateChange(GameState.Menu);
        // wait for first recruit to start game
        EventBus.Subscribe(GameEvent.HeroRecruited, StartGame);
        //HeroManager.Instance.InitializeHeroManager();
    }

    public void StartGame(object parameter)
    {
        if (IsValidTransition(CurrentGameState, GameState.Fight))
        {
            RequestGameStateChange(GameState.Fight);
            EventBus.Unsubscribe(GameEvent.HeroRecruited, StartGame);
            EventBus.Publish(GameEvent.GameStarted, this);

            EventBus.Subscribe(GameEvent.HeroPartyWiped, GameOver);

        }
        else
        {
            Logging.Instance.Log($"Invalid state transition from {CurrentGameState} to {GameState.Fight}");
            return;
        }


    }

    public void GameOver(object parameter)
    {
        RequestGameStateChange(GameState.Defeat);
        EventBus.Unsubscribe(GameEvent.HeroPartyWiped, GameOver);
        EventBus.Publish(GameEvent.GameOver, this);


    }



    public void RequestGameStateChange (GameState newState)
    {
        // check if state transition is allowed
        if (!IsValidTransition(CurrentGameState, newState))
        {
            Logging.Instance.Log($"Invalid state transition from {CurrentGameState} to {newState}");
            return;
        }

        CurrentGameState = newState;
        EventBus.Publish(GameEvent.GameStateChanged, newState);
        Logging.Instance.Log($"Game state changed to {newState}");
    }

    public bool IsValidTransition(GameState currentState, GameState newState)
    {
        // check if state transition is allowed
        switch (currentState)
        {
            case GameState.Intro:
                return newState == GameState.Menu;
            case GameState.Menu:
                return newState == GameState.Fight;
            case GameState.Fight:
                return newState == GameState.Defeat || newState == GameState.Victory;
            case GameState.Defeat:
                return newState == GameState.Menu;
            case GameState.Victory:
                return newState == GameState.Menu;
        }

        return false;
    }
}

public enum GameState
{
    Intro,  // when application starts, before input is allowed
    Menu,   // application loaded, waiting for user input to start game
    Fight,  // game is in progress, there are heroes and enemies on the field
    Defeat, // all heroes are dead, game over
    Victory, // all enemies are dead, level completed

}