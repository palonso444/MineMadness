using System.Collections.Generic;
using UnityEngine;


/// <summary>
/// Base abstract class defining all Characters (Players and Monsters). Characters only contain the logic of the game.
/// Their representation on the board is the CharacterToken
/// </summary>
public abstract class Character
{
    // Those are common attributes to all characters (Players and Monsters).
    // Initialized to corresponding type when instantiating Player or Monster, except token, initialized in
    // Tile.PlaceItem(). Exclusive attributes of each class are added within corresponding classes.
    public GameManager game;  // needed to update for remaining moves, weapons and shovels
    public string symbol;
    public string name;
    public string state;  // in_game, dead, exited
    public string kind;
    public string species;
    public CharacterToken token;  // initialized in Tile.PlaceItem()
    public List<string> blockedBy;
    public List<string> cannotShareTileWith;
    public List<string> ignores;
    public bool invisible;
    public string stepTransition;  // defines kind of movement (walk, stomp, glide...)
    public float stepDuration;  // defines speed of movement, in seconds per step
    public Dictionary<string, int> inventory;  // needed for GameManager.UpdateInventoryInterface()

    private int remainingMoves;

    /// <summary>
    /// Moves left this turn. Notifies the game when the character moves
    /// </summary>
    public int RemainingMoves
    {
        get
        {
            return remainingMoves;
        }
        set
        {
            if (remainingMoves == value)
            {
                return;
            }

            remainingMoves = value;

            if (game.Turn != GameManager.NoTurn && state == "in_game" && HasMoved)
            {
                game.CharacterMoved();
            }
        }
    }

    /// <summary>
    /// Returns the stats of the character
    /// </summary>
    /// <returns>PlayerStats or MonsterStats</returns>
    public abstract CharacterStats GetStats();

    /// <summary>
    /// Returns the list with all the characters of the same team
    /// </summary>
    /// <returns>Player.data or Monster.data</returns>
    public abstract List<Character> GetTeam();

    /// <summary>
    /// Checks if all characters of a team are dead
    /// </summary>
    /// <param name="team">list of characters (Player.data or Monster.data)</param>
    /// <returns>true if all are dead, false otherwise</returns>
    protected static bool CheckIfAllDead(List<Character> team)
    {
        foreach (Character character in team)
        {
            if (character.state != "dead")
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Finds the next character of the team that can still move. Returns null if no character can move.
    /// </summary>
    /// <param name="startingIndex">index of the team list to start the search</param>
    /// <returns>the Character with remaining moves</returns>
    public Character GetNextInGameWithMoves(int startingIndex)
    {
        List<Character> team = GetTeam();

        for (int i = 1; i < team.Count + 1; i++)
        {
            int nextIndex = (startingIndex + i) % team.Count;
            Character character = team[nextIndex];
            if (character.state == "in_game" && character.RemainingMoves > 0)
            {
                return character;
            }
        }
        return null;
    }

    /// <summary>
    /// Sets up the character when it first enters the game
    /// </summary>
    /// <param name="game">current GameManager</param>
    public virtual void SetupCharacter(GameManager game)
    {
        this.game = game;
        GetTeam().Add(this);
        state = "in_game";
        RemainingMoves = 0;
    }

    /// <summary>
    /// Returns the position of the Character.token
    /// </summary>
    /// <returns>coordinates of the position of the Character.token</returns>
    public Vector2Int GetPosition()
    {
        return token.position;
    }

    /// <summary>
    /// Returns the dungeon where the Character.token is
    /// </summary>
    /// <returns>DungeonLayout of the dungeon</returns>
    public DungeonLayout GetDungeon()
    {
        return token.dungeon;
    }

    /// <summary>
    /// Abstract method defining the behavior of a character when landing on a new tile
    /// </summary>
    /// <param name="tile">tile where character lands</param>
    public abstract void ActOnTile(Tile tile);

    /// <summary>
    /// Abstract method defining if the character fulfills the requirements to dig a wall
    /// represented by a Token of the specified species
    /// </summary>
    /// <param name="tokenSpecies">species of the wall</param>
    /// <returns>true if the character can dig, false otherwise</returns>
    public abstract bool CanDig(string tokenSpecies);

    /// <summary>
    /// Checks if the character is hidden
    /// </summary>
    public virtual bool IsHidden
    {
        get { return false; }
    }

    /// <summary>
    /// Checks if the character is using dynamite
    /// </summary>
    public virtual bool UsingDynamite
    {
        get { return false; }
    }

    /// <summary>
    /// Checks if the character has moves left
    /// </summary>
    public bool HasMovesLeft
    {
        get { return RemainingMoves > 0; }
    }

    /// <summary>
    /// Checks if the character has moved this turn
    /// </summary>
    public bool HasMoved
    {
        get { return RemainingMoves < GetStats().moves; }
    }

    /// <summary>
    /// Checks if the character is alive
    /// </summary>
    public bool IsAlive
    {
        get { return state != "dead"; }
    }

    /// <summary>
    /// Placeholder
    /// </summary>
    public virtual void Hide()
    {

    }

    /// <summary>
    /// Placeholder, needed for FightOpponent()
    /// </summary>
    public virtual void Unhide()
    {

    }

    /// <summary>
    /// Placeholder, needed for FightOpponent()
    /// </summary>
    /// <param name="damage">damage to enhance</param>
    /// <returns>enhanced damage (if applicable)</returns>
    public virtual int EnhanceDamage(int damage)
    {
        return damage;
    }

    /// <summary>
    /// Placeholder, needed for FightOpponent()
    /// </summary>
    /// <param name="damage">damage to reduce</param>
    /// <returns>reduced damage (if applicable)</returns>
    public virtual int ApplyToughness(int damage)
    {
        return damage;
    }

    /// <summary>
    /// Generic fighting method. See Player class for particularities in players
    /// </summary>
    /// <param name="opponent">opponent Character, receives the damage</param>
    public void FightOpponent(Character opponent)
    {
        int damage = GetStats().strength;
        damage = opponent.ApplyToughness(damage);
        damage = EnhanceDamage(damage);

        if (IsHidden)
        {
            Unhide();
        }
        if (opponent.IsHidden)
        {
            opponent.Unhide();
        }

        opponent.GetStats().health -= damage;
        opponent.token.ShowDamage();
    }

    /// <summary>
    /// Removes the character from the game
    /// </summary>
    /// <param name="tile">tile in which the character to kill is located</param>
    public virtual void KillCharacter(Tile tile)
    {
        tile.DeleteToken(token);
        state = "dead";
    }
}
