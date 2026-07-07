using UnityEngine;
using Sisus.Init;
using System;

[Service]
public class GameManager : MonoBehaviour<LevelManager, EnemyManager, HeroManager, EconomyManager>
{
    LevelManager m_LevelManager;
    HeroManager m_HeroManager;
    EnemyManager m_EnemyManager;
    EconomyManager m_EconomyManager;

    [SerializeField] public int maxHeroesInParty = 4;
    [SerializeField] public int maxEnemiesInParty = 4;

    public int currentLevel = 1;

    public GameState CurrentGameState { get; private set; } = GameState.Intro;

    protected override void Init(LevelManager firstArgument, EnemyManager secondArgument, HeroManager thirdArgument, EconomyManager fourthArgument)
    {
        this.m_LevelManager = firstArgument;
        this.m_EnemyManager = secondArgument;
        this.m_HeroManager = thirdArgument;
        this.m_EconomyManager = fourthArgument;
    }

    private void Start()
    {
        InitializeGameManager();
        //InitializeManagers();
    }

    private void InitializeManagers()
    {
        m_LevelManager.InitializeLevelManager(0);   // Start from zone 0 by default, replace with saved value later
        m_HeroManager.InitializeHeroManager(maxHeroesInParty);
        m_EnemyManager.InitializeEnemyManager(maxEnemiesInParty);
        m_EconomyManager.InitializeEconomyManager();
    }

    public void InitializeGameManager()
    {
        InitializeManagers();

        RequestGameStateChange(GameState.Menu);
        // wait for first recruit to start game
        EventBus.Subscribe(GameEvent.HeroRecruited, StartGame);     // change to some other event later, like "StartGame" button pressed or something

    }

    public void StartGame(object parameter)
    {
        if (IsValidTransition(CurrentGameState, GameState.Fight))
        {
            m_EnemyManager.ResetEnemies();

            EnemyWave enemyWave = m_LevelManager.InitializeLevel();
            m_EnemyManager.InitializeLevel(enemyWave);

            RequestGameStateChange(GameState.Fight);

            EventBus.Unsubscribe(GameEvent.HeroRecruited, StartGame);

            EventBus.Subscribe(GameEvent.HeroPartyWiped, GameOver);
            EventBus.Subscribe(GameEvent.EnemyPartyWiped, LevelCompleted);
            EventBus.Subscribe(GameEvent.ZoneCompleted, ZoneCompleted);

            EventBus.Publish(GameEvent.GameStarted, this);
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
        EventBus.Unsubscribe(GameEvent.EnemyPartyWiped, LevelCompleted);
        EventBus.Unsubscribe(GameEvent.ZoneCompleted, ZoneCompleted);
        EventBus.Publish(GameEvent.GameOver, this);

        ResetGame();
    }

    public void LevelCompleted(object parameter)
    {
        RequestGameStateChange(GameState.Victory);
        EventBus.Publish(GameEvent.LevelCompleted, this);
        Invoke("ProgressLevel", 2f);
    }

    public void ProgressLevel()
    {
        RequestGameStateChange(GameState.Fight);

        EnemyWave enemyWave = m_LevelManager.ProgressLevel();
        m_EnemyManager.InitializeLevel(enemyWave);
    }

    public void ZoneCompleted(object parameter)
    {
        RequestGameStateChange(GameState.Victory);
        
        EventBus.Publish(GameEvent.ZoneCompleted, this);
        Invoke("ProgressLevel", 2f);
    }

    public void ResetGame()
    {
        RequestGameStateChange(GameState.Menu);
        m_LevelManager.ResetToCheckpoint();     // keep zone, reset level to last checkpoint / first level in zone
        //m_EnemyManager.ResetEnemies();
        EventBus.Subscribe(GameEvent.HeroRecruited, StartGame);
    }

    public void RequestGameStateChange (GameState newState)
    {
        // check if state transition is allowed
        if (!IsValidTransition(CurrentGameState, newState))
        {
            Logging.Instance.Log($"Invalid state transition from {CurrentGameState} to {newState}", LoggingLevel.Warning);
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
                return newState == GameState.Menu || newState == GameState.Resting;
            case GameState.Victory:
                return newState == GameState.Menu || newState == GameState.Fight || newState == GameState.Resting;
        }

        return false;
    }
}

public enum GameState
{
    Intro,      // when application starts, before input is allowed
    Menu,       // application loaded, waiting for user input to start game
    Fight,      // game is in progress, there are heroes and enemies on the field
    Defeat,     // all heroes are dead, game over
    Victory,    // all enemies are dead, level completed
    Resting,    // between zones, heroes can rest and recover, and the player can itemize in a relaxed state
}