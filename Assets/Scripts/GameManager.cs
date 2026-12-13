using System.Collections.Generic;
using UnityEngine;


/// <summary>
/// Manages the levels, the turn sequence and the interface of the game
/// </summary>
public class GameManager : MonoBehaviour
{
    public const int NoTurn = -1;  // value of Turn when there is no level running

    [Header("Game")]
    public DungeonLayout dungeonPrefab;
    public CanvasGroup panel;  // panel of the interface, shown by MineMadnessApp
    public bool advancedStart = false;  // for testing, set to true and change level attribute
    public int advancedStartLevel = 1;

    [Header("Labels")]
    public GameLabel nameLabel;
    public GameLabel levelLabel;
    public GameLabel weaponsLabel;
    public GameLabel shovelsLabel;
    public GameLabel gemsLabel;

    [Header("Buttons")]
    public AbilityButton abilityButton;
    public TrapDetectionButton trapDetectionButton;
    public JerkyButton jerkyButton;
    public CoffeeButton coffeeButton;
    public TobaccoButton tobaccoButton;
    public WhiskyButton whiskyButton;
    public TalismanButton talismanButton;
    public GameButton optionsButton;
    public GameButton mainMenuButton;

    [HideInInspector] public int level = 1;
    [HideInInspector] public DungeonLayout dungeon;

    private int turn = NoTurn;
    private Character activeCharacter;

    /// <summary>
    /// Turn number (even for players, odd for monsters). Changing it starts a new turn
    /// </summary>
    public int Turn
    {
        get
        {
            return turn;
        }
        set
        {
            if (turn != value)
            {
                turn = value;
                OnTurn();
            }
        }
    }

    /// <summary>
    /// Character that is currently playing. Changing it activates the new character
    /// </summary>
    public Character ActiveCharacter
    {
        get
        {
            return activeCharacter;
        }
        set
        {
            if (activeCharacter != value)
            {
                activeCharacter = value;
                OnActiveCharacter();
            }
        }
    }

    private void Awake()
    {
        abilityButton.Setup(this);
        trapDetectionButton.Setup(this);
        jerkyButton.Setup(this);
        coffeeButton.Setup(this);
        tobaccoButton.Setup(this);
        whiskyButton.Setup(this);
        talismanButton.Setup(this);
        optionsButton.button.onClick.AddListener(OnOptionsButton);
        mainMenuButton.button.onClick.AddListener(OnMainMenuButton);
    }

    private void OnOptionsButton()
    {
        MineMadnessApp.instance.ShowOptions();
    }

    private void OnMainMenuButton()
    {
        MineMadnessApp.instance.ShowMainMenu();
    }

    /// <summary>
    /// Sets up the characters and starts the level. The dungeon must be already assigned
    /// </summary>
    private void StartLevel()
    {
        dungeon.BuildLevel();
        if (level == 1 || advancedStart)
        {
            Player.SetPlayerOrder();
        }
        foreach (Player player in Player.data)
        {
            player.UpdateLevelTrack();
        }
        Player.gems = 0;
        MineMadnessApp.instance.SaveGame();
        Turn = 0;  // this starts the game
        dungeon.HidePenumbras();
        dungeon.dm.EnableDarkness();
    }

    /// <summary>
    /// Updates the interface display: text of the labels and buttons, and which buttons are enabled
    /// </summary>
    private void UpdateInterface()
    {
        nameLabel.SetText(ActiveCharacter.name.ToUpper());
        UpdateInventoryInterface();
        UpdateLowerInterface();

        if (ActiveCharacter.kind == "player")
        {
            Player player = (Player)ActiveCharacter;
            levelLabel.SetText("Depth: " + level * 30 + " ft.");
            UpdateShovelsLabel(player.Shovels);
            UpdateWeaponsLabel(player.Weapons);
            UpdateGemsLabel(Player.gems);
            jerkyButton.SetText("Jerky");
            coffeeButton.SetText("Coffee");
            tobaccoButton.SetText("Tobacco");
            whiskyButton.SetText("Whisky");
            talismanButton.SetText("Talisman");
            // lower interface
            optionsButton.SetText("Options");
            mainMenuButton.SetText("Main Menu");
        }
        else
        {
            levelLabel.SetText("");
            shovelsLabel.SetText("");
            weaponsLabel.SetText("");
            gemsLabel.SetText("");
            jerkyButton.SetText("");
            coffeeButton.SetText("");
            tobaccoButton.SetText("");
            whiskyButton.SetText("");
            talismanButton.SetText("");
            // lower interface
            optionsButton.SetText("");
            mainMenuButton.SetText("");
        }

        UpdateAbilityButton();
        UpdateTrapDetectionButton();
    }

    public void UpdateShovelsLabel(int value)
    {
        shovelsLabel.SetText("Shovels: " + value);
    }

    public void UpdateWeaponsLabel(int value)
    {
        weaponsLabel.SetText("Weapons: " + value);
    }

    public void UpdateGemsLabel(int value)
    {
        gemsLabel.SetText("Gems: " + value + "/" + dungeon.totalGems);
    }

    /// <summary>
    /// Enables the button of an item if the active character has any, otherwise disables it
    /// </summary>
    /// <param name="item">item to update</param>
    /// <param name="itemValue">new value of the item</param>
    public void UpdateInventoryButton(string item, int itemValue)
    {
        bool disabled = itemValue == 0;

        switch (item)
        {
            case "jerky":
                jerkyButton.SetDisabled(disabled);
                break;
            case "coffee":
                coffeeButton.SetDisabled(disabled);
                break;
            case "tobacco":
                tobaccoButton.SetDisabled(disabled);
                break;
            case "whisky":
                whiskyButton.SetDisabled(disabled);
                break;
            case "talisman":
                talismanButton.SetDisabled(disabled);
                break;
        }
    }

    /// <summary>
    /// Updates the whole inventory interface
    /// </summary>
    private void UpdateInventoryInterface()
    {
        foreach (string item in ActiveCharacter.inventory.Keys)
        {
            UpdateInventoryButton(item, ActiveCharacter.inventory[item]);
        }
    }

    /// <summary>
    /// Updates the interface showed at the bottom of the game screen
    /// </summary>
    private void UpdateLowerInterface()
    {
        DisableLowerInterface(Turn % 2 != 0);
    }

    /// <summary>
    /// Disables or enables the lower interface buttons
    /// </summary>
    /// <param name="disabled">boolean indicating if they should be disabled</param>
    public void DisableLowerInterface(bool disabled)
    {
        optionsButton.SetDisabled(disabled);
        mainMenuButton.SetDisabled(disabled);
    }

    /// <summary>
    /// Updates the display of the ability button
    /// </summary>
    public void UpdateAbilityButton()
    {
        if (ActiveCharacter.kind == "monster")
        {
            abilityButton.SetText("");
            abilityButton.SetDisabled(true);
            abilityButton.SetPressed(false);
        }
        else
        {
            abilityButton.SetButtonText();
            abilityButton.SetDisabled(!abilityButton.ConditionActive);
            abilityButton.SetPressed(((Player)ActiveCharacter).AbilityActive);
        }
    }

    /// <summary>
    /// Updates the display of the trap detection button
    /// </summary>
    private void UpdateTrapDetectionButton()
    {
        if (ActiveCharacter.kind == "monster")
        {
            trapDetectionButton.SetText("");
            trapDetectionButton.SetDisabled(true);
            trapDetectionButton.SetPressed(false);
        }
        else
        {
            trapDetectionButton.SetButtonText();
            trapDetectionButton.SetDisabled(!trapDetectionButton.ConditionActive);
            trapDetectionButton.SetPressed(((Player)ActiveCharacter).isDetectingTraps);
        }
    }

    /// <summary>
    /// Adds a dungeon to the game and starts the level
    /// </summary>
    /// <param name="blueprint">blueprint of the dungeon. If null, a random one according to the level is
    /// generated</param>
    /// <param name="torchesDict">torches of the dungeon. If null, they are randomly placed</param>
    public void AddDungeonToGame(Blueprint blueprint = null,
                                 Dictionary<Vector2Int, List<Vector2Int>> torchesDict = null)
    {
        dungeon = Instantiate(dungeonPrefab);
        dungeon.Setup(this, blueprint, torchesDict);
        StartLevel();
    }

    /// <summary>
    /// Removes the dungeon from the game
    /// </summary>
    private void RemoveDungeonFromGame()
    {
        Destroy(dungeon.gameObject);
        dungeon = null;
    }

    /// <summary>
    /// Cleans the data from the previous game
    /// </summary>
    public void CleanPreviousGame()
    {
        Player.data.Clear();
        Monster.data.Clear();
        activeCharacter = null;
        turn = NoTurn;
        level = advancedStart ? advancedStartLevel : 1;

        if (dungeon != null)
        {
            RemoveDungeonFromGame();
        }
    }

    /////// THE FOLLOWING GROUP OF METHODS MANAGE THE TURN SEQUENCE  ///////////

    /// <summary>
    /// Triggered when the turn changes. Resets movements of the characters (monsters or players) and sets the active
    /// character to the first Character with state in_game
    /// </summary>
    private void OnTurn()
    {
        if (turn == NoTurn || FinishGameOrFinishLevel())
        {
            return;
        }

        // monsters all dead and players starts turn with other than Sawyer
        if (ActiveCharacter != null)
        {
            Player.ResetValues();
            OnActiveCharacter();  // same character is activated again
        }
        else if (turn % 2 == 0 || Monster.AllDead())
        {
            Player.ResetValues();
            ActiveCharacter = Player.data.Find(player => player.state == "in_game");
        }
        else
        {
            Monster.ResetValues();
            ActiveCharacter = Monster.data.Find(monster => monster.state == "in_game");
        }
    }

    /// <summary>
    /// Triggered when the active character changes. Checks what to do with the new one
    /// </summary>
    private void OnActiveCharacter()
    {
        Character character = activeCharacter;

        if (character == null)
        {
            return;
        }

        // if no monsters and character is selected again after moves run out, a turn passes
        if (Monster.AllDead() && !character.HasMovesLeft)
        {
            // initialize moves here so OnTurn() knows turn must start with this character
            character.RemainingMoves = character.GetStats().moves;
            Turn += 1;
        }

        // player turn
        else if (character.kind == "player")
        {
            Player player = (Player)character;
            player.token.SelectToken();
            UpdateInterface();
            if (player.firstActivation && player.CanDetectTraps)
            {
                player.DetectTraps(player.stats.trapDetectionRange);
            }
            ActivateAccessibleTiles(ActiveCharacter.RemainingMoves);
            player.firstActivation = false;
        }

        // monsters turn
        else
        {
            dungeon.DisableAllTiles();  // tiles deactivated in monster turn
            UpdateInterface();
            ((Monster)character).Move();
        }
    }

    /// <summary>
    /// Checks what to do when a character finishes a movement, but it may still have movements left
    /// </summary>
    public void CharacterMoved()
    {
        // turn continues
        if (ActiveCharacter.HasMovesLeft)
        {
            if (ActiveCharacter.kind == "player")
            {
                DisableLowerInterface(false);
                ActivateAccessibleTiles(ActiveCharacter.RemainingMoves);
            }
            else
            {
                Monster monster = (Monster)ActiveCharacter;
                if (monster.HasActed)
                {
                    monster.actedOnTile = false;
                    monster.Move();
                }
                else
                {
                    ActivateNextCharacter();
                }
            }
        }

        // end turn
        else
        {
            if (ActiveCharacter.kind == "player")
            {
                ((Player)ActiveCharacter).RemoveEffectsIfOver(Turn);
                if (ActiveCharacter.token != null)  // dead characters have no Token
                {
                    ActiveCharacter.token.UnselectToken();
                }
            }
            if (CheckIfGameOver() == null && !(Player.AllOut() && !Player.AllDead()))
            {
                ActivateNextCharacter();
            }
        }
    }

    /// <summary>
    /// Activates next active character or switches turn if all characters have been already activated
    /// </summary>
    /// <param name="startIndexMod">modifier of the index where starting the search of next character</param>
    public void ActivateNextCharacter(int startIndexMod = 0)
    {
        int startIndex = ActiveCharacter.GetTeam().IndexOf(ActiveCharacter) + startIndexMod;
        Character nextCharacter = ActiveCharacter.GetNextInGameWithMoves(startIndex);

        if (nextCharacter != null)
        {
            ActiveCharacter = nextCharacter;
        }
        else
        {
            ActiveCharacter = null;
            Turn += 1;
        }
    }

    /////// END OF METHODS MANAGING THE TURN SEQUENCE  //////////////////

    /// <summary>
    /// Gets the total range of activable tiles (player movement range and other player positions) and calls the
    /// activation check for all of them
    /// </summary>
    /// <param name="steps">number of steps within which accessible Tiles must be activated</param>
    public void ActivateAccessibleTiles(int steps)
    {
        dungeon.DisableAllTiles();

        // during the monsters turn there are no accessible tiles
        if (ActiveCharacter.kind == "monster")
        {
            return;
        }

        List<Vector2Int> positionsInRange = dungeon.GetRange(ActiveCharacter.GetPosition(), steps);
        foreach (Player player in Player.data)
        {
            if (player.state == "in_game")
            {
                positionsInRange.Add(player.GetPosition());
            }
        }
        dungeon.EnableTiles(positionsInRange, (Player)ActiveCharacter);
    }

    /// <summary>
    /// Changes the active character
    /// </summary>
    /// <param name="newActiveCharacter">character to be activated</param>
    public void SwitchCharacter(Character newActiveCharacter)
    {
        ActiveCharacter.token.UnselectToken();
        ActiveCharacter = newActiveCharacter;
    }

    /// <summary>
    /// Checks if the game is over and returns the game over message in case game is over
    /// </summary>
    /// <returns>The game over message, null if the game is not over</returns>
    private string CheckIfGameOver()
    {
        if (Player.AllDead())
        {
            return "Monsters killed y'all!";
        }

        if (Player.CheckIfDead("sawyer"))
        {
            foreach (Player player in Player.GetAllAlive())
            {
                if (player.HasItem("talisman"))
                {
                    return null;
                }
            }
            return "Only Sawyer could pick up gems...";
        }

        return null;
    }

    /// <summary>
    /// Checks if the game is over, and if yes, triggers game over screen. If not but no players in game, triggers next
    /// level
    /// </summary>
    /// <returns>true if game or level are finished, false if it continues</returns>
    public bool FinishGameOrFinishLevel()
    {
        string gameOverMessage = CheckIfGameOver();

        if (gameOverMessage != null)
        {
            Turn = NoTurn;
            MineMadnessApp.instance.TriggerGameOver(gameOverMessage);
            return true;
        }
        if (Player.AllOut())
        {
            FinishLevel();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Finishes the level
    /// </summary>
    public void FinishLevel()
    {
        Monster.data.Clear();
        dungeon.UnscheduleAllEvents();
        ActiveCharacter = null;
        Turn = NoTurn;
        Player.groupXp += dungeon.stats.xpEndLevel;
        MineMadnessApp.instance.ShowProgressionMenu();
    }

    /// <summary>
    /// Starts the next level
    /// </summary>
    public void SetupNextLevel()
    {
        RemoveDungeonFromGame();
        level += 1;  // must be updated here before adding dungeon
        AddDungeonToGame();
    }
}
