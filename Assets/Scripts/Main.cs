using System.Collections;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;


/// <summary>
/// Main class of the app. Manages the screens, the music, the options and the saved game.
/// It must be the first class of the file: as the file name is different, Unity takes the first class as the component
/// </summary>
public class MineMadnessApp : MonoBehaviour
{
    public static MineMadnessApp instance;

    public GameManager game;
    public AudioSource music;

    [Header("Screens")]
    public LoadingScreen loadingScreen;
    public MainMenu mainMenu;
    public HowToPlay howToPlay;
    public GameOver gameOver;
    public OutGameOptions outGameOptions;
    public InGameOptions inGameOptions;
    public NewGameConfig newGameConfig;
    public CharacterProgressionMenu progressionMenu;

    [Header("Transitions between screens (in seconds)")]
    public float transitionDuration = 0.3f;
    public float gameOverTransitionDuration = 1.5f;

    [HideInInspector] public bool gameModeNormal = true;
    [HideInInspector] public bool flickeringTorchesOn = true;
    [HideInInspector] public bool ongoingGame = false;
    [HideInInspector] public bool savedGame = false;

    private string savedGameFile;
    private bool musicOn = false;
    private CanvasGroup currentPanel;

    /// <summary>
    /// Plays or stops the music
    /// </summary>
    public bool MusicOn
    {
        get
        {
            return musicOn;
        }
        set
        {
            musicOn = value;
            if (musicOn)
            {
                music.Play();
            }
            else
            {
                music.Stop();
            }
        }
    }

    private void Awake()
    {
        instance = this;
        Application.targetFrameRate = 60;
        savedGameFile = Path.Combine(Application.persistentDataPath, "saved_game.json");
        savedGame = File.Exists(savedGameFile);

        // static data may be kept from the last time the game was played in the Unity editor
        Player.groupXp = 0;
        game.CleanPreviousGame();
    }

    /// <summary>
    /// Shows a loading screen during the first frame and then launches the app
    /// </summary>
    private IEnumerator Start()
    {
        foreach (GameScreen screen in GetAllScreens())
        {
            screen.Setup(this);
            screen.panel.gameObject.SetActive(false);
        }
        game.panel.gameObject.SetActive(false);

        ShowLoadingScreen();
        yield return null;

        MusicOn = true;
        ShowMainMenu();
    }

    /// <summary>
    /// Returns all the screens of the app, except the one of the game
    /// </summary>
    /// <returns>list of screens</returns>
    private List<GameScreen> GetAllScreens()
    {
        return new List<GameScreen>()
        {
            loadingScreen,
            mainMenu,
            howToPlay,
            gameOver,
            outGameOptions,
            inGameOptions,
            newGameConfig,
            progressionMenu
        };
    }

    /// <summary>
    /// Shows a loading screen
    /// </summary>
    private void ShowLoadingScreen()
    {
        currentPanel = loadingScreen.panel;
        currentPanel.gameObject.SetActive(true);
    }

    /// <summary>
    /// Shows one of the screens of the app
    /// </summary>
    /// <param name="screen">screen to show</param>
    public void ShowScreen(GameScreen screen)
    {
        screen.OnPreEnter();
        ShowPanel(screen.panel, transitionDuration);
    }

    /// <summary>
    /// Shows the main menu. If there is an ongoing game, it is paused
    /// </summary>
    public void ShowMainMenu()
    {
        PauseGame();
        ShowScreen(mainMenu);
    }

    /// <summary>
    /// Shows the options. If there is an ongoing game, it is paused
    /// </summary>
    public void ShowOptions()
    {
        PauseGame();
        if (ongoingGame)
        {
            ShowScreen(inGameOptions);
        }
        else
        {
            ShowScreen(outGameOptions);
        }
    }

    /// <summary>
    /// Stops the flickering of lights and other events, if there is an ongoing game
    /// </summary>
    private void PauseGame()
    {
        if (ongoingGame)
        {
            game.dungeon.UnscheduleAllEvents();
        }
    }

    /// <summary>
    /// Switches the visible panel
    /// </summary>
    /// <param name="newPanel">panel to show</param>
    /// <param name="duration">duration of the transition</param>
    private void ShowPanel(CanvasGroup newPanel, float duration)
    {
        if (newPanel == currentPanel)
        {
            return;
        }

        CanvasGroup oldPanel = currentPanel;
        currentPanel = newPanel;
        StartCoroutine(FadePanels(oldPanel, newPanel, duration));
    }

    /// <summary>
    /// Coroutine with the transition between two panels. Menus have an opaque background, so they can fade in on top of
    /// the old panel. The panel of the game lets see the dungeon, so it is the old panel on top of it which fades out
    /// </summary>
    /// <param name="oldPanel">panel to hide</param>
    /// <param name="newPanel">panel to show</param>
    /// <param name="duration">duration of the transition</param>
    private IEnumerator FadePanels(CanvasGroup oldPanel, CanvasGroup newPanel, float duration)
    {
        bool fadeOut = newPanel == game.panel;
        CanvasGroup fadingPanel = fadeOut ? oldPanel : newPanel;

        newPanel.alpha = 1;
        newPanel.gameObject.SetActive(true);
        fadingPanel.transform.SetAsLastSibling();  // the last sibling is displayed on top of the others
        oldPanel.blocksRaycasts = false;
        newPanel.blocksRaycasts = true;

        float elapsedTime = 0;
        while (elapsedTime < duration)
        {
            float progress = elapsedTime / duration;
            fadingPanel.alpha = fadeOut ? 1 - progress : progress;
            yield return null;
            elapsedTime += Time.deltaTime;
        }

        newPanel.alpha = 1;
        // a new transition may have brought back the old panel in the meantime
        if (oldPanel != currentPanel)
        {
            oldPanel.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Starts a new game
    /// </summary>
    public void StartNewGame()
    {
        DeleteSavedGame();
        game.CleanPreviousGame();
        ongoingGame = true;
        game.AddDungeonToGame();
        ShowPanel(game.panel, transitionDuration);
    }

    /// <summary>
    /// Saves the game
    /// </summary>
    public void SaveGame()
    {
        File.WriteAllText(savedGameFile, JsonConvert.SerializeObject(GetGameState(), Formatting.Indented));
        savedGame = true;
    }

    /// <summary>
    /// Deletes the saved game (if any)
    /// </summary>
    private void DeleteSavedGame()
    {
        File.Delete(savedGameFile);
        savedGame = false;
    }

    /// <summary>
    /// Captures the state of the dungeon (blueprint) and the data of alive and dead players. ONLY WORKS IF USED AT THE
    /// VERY BEGINNING OF LEVEL, NOT ONCE THE LEVEL STARTED
    /// </summary>
    /// <returns>state of the game (blueprint, torches and players)</returns>
    private GameState GetGameState()
    {
        GameState gameState = new GameState();
        gameState.level = game.level;
        gameState.gameModeNormal = gameModeNormal;
        gameState.blueprint = game.dungeon.blueprint.layout;

        Dictionary<Vector2Int, List<Vector2Int>> torchesDict = game.dungeon.dm.torchesDict;
        if (torchesDict != null)
        {
            gameState.torches = new List<TorchData>();
            foreach (Vector2Int wallPosition in torchesDict.Keys)
            {
                foreach (Vector2Int relativePosition in torchesDict[wallPosition])
                {
                    TorchData torch = new TorchData();
                    torch.row = wallPosition.x;
                    torch.col = wallPosition.y;
                    torch.relativeRow = relativePosition.x;
                    torch.relativeCol = relativePosition.y;
                    gameState.torches.Add(torch);
                }
            }
        }

        gameState.players = new List<PlayerData>();
        foreach (Player player in Player.data)
        {
            gameState.players.Add(player.GetPlayerData());
        }

        return gameState;
    }

    /// <summary>
    /// Regulates the function of the continue buttons of the menus
    /// </summary>
    public void ContinueGameOrLoad()
    {
        if (ongoingGame)
        {
            // resumes the flickering of lights (if activated)
            game.dungeon.dm.EnableDarkness();
            ShowPanel(game.panel, transitionDuration);
        }
        else
        {
            LoadGame();
        }
    }

    /// <summary>
    /// Loads the game from the JSON file, cleans the previous one and generates Player.data
    /// </summary>
    private void LoadGame()
    {
        GameState gameState = JsonConvert.DeserializeObject<GameState>(File.ReadAllText(savedGameFile));

        gameModeNormal = gameState.gameModeNormal;
        game.CleanPreviousGame();
        game.level = gameState.level;

        if (game.level > 1)
        {
            foreach (PlayerData playerData in gameState.players)
            {
                Player player = CreatePlayer(playerData.species);
                player.game = game;
                player.OverwriteAttributes(playerData);
                Player.data.Add(player);
            }
        }

        ongoingGame = true;
        game.AddDungeonToGame(new Blueprint(gameState.blueprint), GetTorchesDict(gameState.torches));
        ShowPanel(game.panel, transitionDuration);
    }

    /// <summary>
    /// Creates a Player
    /// </summary>
    /// <param name="species">species of the Player to create</param>
    /// <returns>the Player</returns>
    private Player CreatePlayer(string species)
    {
        switch (species)
        {
            case "sawyer":
                return new Sawyer();
            case "hawkins":
                return new Hawkins();
            case "crusherjane":
                return new CrusherJane();
            default:
                throw new System.ArgumentException("Invalid species " + species);
        }
    }

    /// <summary>
    /// Converts the torches of a saved game to the dictionary needed by the DarknessManager
    /// </summary>
    /// <param name="torches">torches of the saved game</param>
    /// <returns>dictionary with wall positions as keys and the relative positions of their torches as values</returns>
    private Dictionary<Vector2Int, List<Vector2Int>> GetTorchesDict(List<TorchData> torches)
    {
        if (torches == null)
        {
            return null;
        }

        Dictionary<Vector2Int, List<Vector2Int>> torchesDict = new Dictionary<Vector2Int, List<Vector2Int>>();
        foreach (TorchData torch in torches)
        {
            Vector2Int wallPosition = new Vector2Int(torch.row, torch.col);
            if (!torchesDict.ContainsKey(wallPosition))
            {
                torchesDict[wallPosition] = new List<Vector2Int>();
            }
            torchesDict[wallPosition].Add(new Vector2Int(torch.relativeRow, torch.relativeCol));
        }
        return torchesDict;
    }

    /// <summary>
    /// Triggers game over screen
    /// </summary>
    /// <param name="message">message to display on game over screen (reason why game over)</param>
    public void TriggerGameOver(string message)
    {
        if (!gameModeNormal)
        {
            DeleteSavedGame();
        }
        ongoingGame = false;
        gameOver.SetMessage(message, game.level);
        ShowPanel(gameOver.panel, gameOverTransitionDuration);
        StartCoroutine(CleanGameAfterTransition());
    }

    /// <summary>
    /// Coroutine that waits until the game over screen covers the dungeon to clean the game
    /// </summary>
    private IEnumerator CleanGameAfterTransition()
    {
        yield return new WaitForSeconds(gameOverTransitionDuration);
        if (!ongoingGame)
        {
            game.CleanPreviousGame();
        }
    }

    /// <summary>
    /// Shows the character progression menu
    /// </summary>
    public void ShowProgressionMenu()
    {
        ShowScreen(progressionMenu);
    }

    /// <summary>
    /// Starts the next level
    /// </summary>
    public void StartNextLevel()
    {
        game.SetupNextLevel();
        ShowPanel(game.panel, transitionDuration);
    }
}


/// <summary>
/// Data of a torch that is written to the saved game file
/// </summary>
public class TorchData
{
    public int row;
    public int col;
    public int relativeRow;
    public int relativeCol;
}


/// <summary>
/// State of the game that is written to the saved game file
/// </summary>
public class GameState
{
    public int level;
    public bool gameModeNormal;
    public List<List<Dictionary<string, string>>> blueprint;
    public List<TorchData> torches;
    public List<PlayerData> players;
}
