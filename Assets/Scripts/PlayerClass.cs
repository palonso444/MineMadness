using System;
using System.Collections.Generic;
using UnityEngine;


/// <summary>
/// Temporary effect of an item (coffee, tobacco or whisky) on a Player
/// </summary>
public class ItemEffect
{
    public int size;
    public int endTurn;
}


/// <summary>
/// Stats of a Player at the beginning of a level
/// </summary>
public class LevelStats
{
    public int health;
    public int moves;
    public int strength;
}


/// <summary>
/// Data of a Player that is written to the saved game file
/// </summary>
public class PlayerData
{
    public string species;
    public string state;
    public PlayerStats stats;
    public List<string> ignores;
    public Dictionary<string, int> inventory;
    public Dictionary<string, int> specialItems;
    public Dictionary<string, List<ItemEffect>> effects;
    public Dictionary<int, LevelStats> levelTrack;
    public int shovels;
    public int weapons;
}


public abstract class Player : Character
{
    public static List<Character> data = new List<Character>();
    public static int gems = 0;
    public static int groupXp = 0;

    // intervals of stats upgrading, depending whether they are int or double
    public const int UpgradeIntervalInt = 1;
    public const double UpgradeIntervalDouble = 0.05;

    public PlayerStats stats;
    public string abilityDisplay;
    public int playerLevel = 1;

    // inventory and specialItems must be modified exclusively by calling UpdateInventory() and UpdateSpecialItem()!
    public Dictionary<string, int> specialItems;
    public Dictionary<string, List<ItemEffect>> effects;
    public Dictionary<int, LevelStats> levelTrack = new Dictionary<int, LevelStats>();

    public bool firstActivation;  // tracks if it's the first activation in the turn
    public bool isDetectingTraps = false;

    private int shovels;
    private int weapons;
    private bool abilityActive = false;

    /// <summary>
    /// Number of shovels. Notifies the game when a shovel is used or picked up
    /// </summary>
    public int Shovels
    {
        get
        {
            return shovels;
        }
        set
        {
            shovels = value;
            if (game != null)
            {
                game.UpdateShovelsLabel(shovels);
            }
        }
    }

    /// <summary>
    /// Number of weapons. Notifies the game when a weapon is used or picked up
    /// </summary>
    public int Weapons
    {
        get
        {
            return weapons;
        }
        set
        {
            weapons = value;
            OnWeaponsChanged();
        }
    }

    /// <summary>
    /// State of the ability of the Player. Notifies the game to update the state of the ability button
    /// </summary>
    public bool AbilityActive
    {
        get
        {
            return abilityActive;
        }
        set
        {
            if (abilityActive == value)
            {
                return;
            }

            abilityActive = value;
            if (game.Turn != GameManager.NoTurn)
            {
                game.UpdateAbilityButton();
            }
        }
    }

    /// <summary>
    /// Sets the player turn order: Sawyer, Hawkins, Crusher Jane
    /// </summary>
    public static void SetPlayerOrder()
    {
        Character sawyer = data.Find(player => player.species == "sawyer");
        Character hawkins = data.Find(player => player.species == "hawkins");
        Character jane = data.Find(player => player.species == "crusherjane");
        data[0] = sawyer;
        data[1] = hawkins;
        data[2] = jane;
    }

    /// <summary>
    /// Checks if all players are dead
    /// </summary>
    /// <returns>true if all are dead, false otherwise</returns>
    public static bool AllDead()
    {
        return CheckIfAllDead(data);
    }

    /// <summary>
    /// Checks if all players are alive
    /// </summary>
    /// <returns>true if all are alive, false otherwise</returns>
    public static bool AllAlive()
    {
        foreach (Player player in data)
        {
            if (!player.IsAlive)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Checks if there are no players left in the dungeon
    /// </summary>
    /// <returns>true if all players are dead or exited, false otherwise</returns>
    public static bool AllOut()
    {
        foreach (Player player in data)
        {
            if (player.state == "in_game")
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Returns all players with a given state
    /// </summary>
    /// <param name="state">state of the player (in_game, dead or exited)</param>
    /// <returns>list of players</returns>
    public static List<Player> GetAllWithState(string state)
    {
        List<Player> players = new List<Player>();
        foreach (Player player in data)
        {
            if (player.state == state)
            {
                players.Add(player);
            }
        }
        return players;
    }

    /// <summary>
    /// Returns all players that are alive
    /// </summary>
    /// <returns>list of players</returns>
    public static List<Player> GetAllAlive()
    {
        List<Player> players = new List<Player>();
        foreach (Player player in data)
        {
            if (player.IsAlive)
            {
                players.Add(player);
            }
        }
        return players;
    }

    /// <summary>
    /// Checks if a particular Player is dead
    /// </summary>
    /// <param name="playerSpecies">species of the player to check</param>
    /// <returns>true if dead, false otherwise</returns>
    public static bool CheckIfDead(string playerSpecies)
    {
        foreach (Player player in data)
        {
            if (player.species == playerSpecies && player.state == "dead")
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Returns the players that survived the level
    /// </summary>
    /// <returns>list containing the symbols representing live players</returns>
    public static List<string> GetAlivePlayerSymbols()
    {
        List<string> symbols = new List<string>();
        foreach (Player player in GetAllAlive())
        {
            symbols.Add(player.symbol);
        }
        return symbols;
    }

    /// <summary>
    /// Finishes the level if all players out
    /// </summary>
    /// <param name="game">current GameManager</param>
    public static void FinishIfAllPlayersOut(GameManager game)
    {
        if (AllOut())
        {
            game.FinishLevel();
        }
        else
        {
            // modify starting index because there is one less player in game
            game.ActivateNextCharacter(-1);
        }
    }

    /// <summary>
    /// Resets values of all players
    /// </summary>
    public static void ResetValues()
    {
        foreach (Player player in data)
        {
            if (player.IsAlive)
            {
                player.firstActivation = true;
                player.RemainingMoves = player.stats.moves;
            }
        }
    }

    public Player()
    {
        kind = "player";
        blockedBy = new List<string>() {"wall", "monster", "trap"};
        cannotShareTileWith = new List<string>() {"wall", "monster", "player"};
        ignores = new List<string>() {"light"};
        invisible = false;
        stepTransition = "in_out_quad";  // walking
        stepDuration = 0.35f;
        inventory = new Dictionary<string, int>()
        {
            {"jerky", 2},
            {"coffee", 0},
            {"tobacco", 0},
            {"whisky", 0},
            {"talisman", 0}
        };
        effects = new Dictionary<string, List<ItemEffect>>()
        {
            {"moves", new List<ItemEffect>()},
            {"toughness", new List<ItemEffect>()},
            {"strength", new List<ItemEffect>()}
        };
    }

    /// <summary>
    /// Collects the data of the Player that must be saved
    /// </summary>
    /// <returns>data of the Player</returns>
    public PlayerData GetPlayerData()
    {
        PlayerData playerData = new PlayerData();
        playerData.species = species;
        playerData.state = state;
        playerData.stats = stats;
        playerData.ignores = ignores;
        playerData.inventory = inventory;
        playerData.specialItems = specialItems;
        playerData.effects = effects;
        playerData.levelTrack = levelTrack;
        playerData.shovels = shovels;
        playerData.weapons = weapons;
        return playerData;
    }

    /// <summary>
    /// Overwrites the default attributes of the Player with the ones of a saved game
    /// </summary>
    /// <param name="playerData">data of the Player</param>
    public void OverwriteAttributes(PlayerData playerData)
    {
        state = playerData.state;
        stats = playerData.stats;
        ignores = playerData.ignores;
        inventory = playerData.inventory;
        specialItems = playerData.specialItems;
        effects = playerData.effects;
        levelTrack = playerData.levelTrack;
        shovels = playerData.shovels;
        weapons = playerData.weapons;
    }

    public override CharacterStats GetStats()
    {
        return stats;
    }

    public override List<Character> GetTeam()
    {
        return data;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading strength
    /// </summary>
    /// <param name="level">level trying to achieve</param>
    /// <returns>the cost</returns>
    public abstract int UpgradeCostNaturalStrength(int level);

    /// <summary>
    /// Calculates the XP cost of upgrading health
    /// </summary>
    /// <param name="level">level trying to achieve</param>
    /// <returns>the cost</returns>
    public abstract int UpgradeCostNaturalHealth(int level);

    /// <summary>
    /// Calculates the XP cost of upgrading percentage of critical hit
    /// </summary>
    /// <param name="level">level trying to achieve</param>
    /// <returns>the cost</returns>
    public abstract int UpgradeCostPercentCritical(int level);

    /// <summary>
    /// Calculates the XP cost of upgrading moves
    /// </summary>
    /// <param name="level">level trying to achieve</param>
    /// <returns>the cost</returns>
    public abstract int UpgradeCostNaturalMoves(int level);

    /// <summary>
    /// Calculates the XP cost of upgrading recovery
    /// </summary>
    /// <param name="level">level trying to achieve</param>
    /// <returns>the cost</returns>
    public abstract int UpgradeCostRecovery(int level);

    /// <summary>
    /// Calculates the XP cost of upgrading trap detection
    /// </summary>
    /// <param name="level">level trying to achieve</param>
    /// <returns>the cost</returns>
    public abstract int UpgradeCostTrapDetectionRange(int level);

    /// <summary>
    /// Gets the XP cost of upgrading a stat
    /// </summary>
    /// <param name="stat">name of the stat</param>
    /// <param name="level">level trying to achieve</param>
    /// <returns>the cost</returns>
    public int GetUpgradeCost(string stat, int level)
    {
        switch (stat)
        {
            case "natural_strength":
                return UpgradeCostNaturalStrength(level);
            case "natural_health":
                return UpgradeCostNaturalHealth(level);
            case "percent_critical":
                return UpgradeCostPercentCritical(level);
            case "natural_moves":
                return UpgradeCostNaturalMoves(level);
            case "recovery":
                return UpgradeCostRecovery(level);
            case "trap_detection_range":
                return UpgradeCostTrapDetectionRange(level);
            default:
                throw new ArgumentException("Invalid stat '" + stat + "'. Valid are: 'natural_strength', " +
                                            "'natural_health', 'percent_critical', 'natural_moves', 'recovery', " +
                                            "'trap_detection_range'");
        }
    }

    /// <summary>
    /// Sets up the character when it first enters the game
    /// </summary>
    /// <param name="game">current GameManager</param>
    public override void SetupCharacter(GameManager game)
    {
        base.SetupCharacter(game);
        Shovels = stats.initialShovels;
        Weapons = stats.initialWeapons;
    }

    /// <summary>
    /// Sets up the Player to start a new level (not level 1)
    /// </summary>
    public void SetupForNewLevel()
    {
        if (IsHidden)  // there is no token at this state, we cannot call Unhide()
        {
            ignores.Remove("pickable");
            ignores.Remove("treasure");
        }
        AbilityActive = false;
        isDetectingTraps = false;
        stats.moves = stats.naturalMoves;
        stats.strength = stats.naturalStrength;
        RemainingMoves = 0;
        state = "in_game";
    }

    /// <summary>
    /// Notifies the game when a weapon is used or picked up
    /// </summary>
    protected virtual void OnWeaponsChanged()
    {
        if (game != null)
        {
            game.UpdateWeaponsLabel(weapons);
        }
    }

    /// <summary>
    /// Updates the player inventory
    /// </summary>
    /// <param name="item">item to update</param>
    /// <param name="value">value to add (or subtract if negative) to the current value</param>
    public void UpdateInventory(string item, int value)
    {
        inventory[item] += value;
        game.UpdateInventoryButton(item, inventory[item]);
    }

    /// <summary>
    /// Updates the special items and notifies the game to update the state of the ability button
    /// </summary>
    /// <param name="item">special item to update</param>
    /// <param name="value">value to add (or subtract if negative) to the current value</param>
    public void UpdateSpecialItem(string item, int value)
    {
        specialItems[item] += value;
        if (game.Turn != GameManager.NoTurn)
        {
            game.UpdateAbilityButton();
        }
    }

    /// <summary>
    /// Checks if players have all gems
    /// </summary>
    public bool HasAllGems
    {
        get { return gems == GetDungeon().totalGems; }
    }

    /// <summary>
    /// Checks if a Player has an item
    /// </summary>
    /// <param name="item">item name to check</param>
    /// <returns>true if has the item, false otherwise</returns>
    public bool HasItem(string item)
    {
        return inventory[item] > 0;
    }

    /// <summary>
    /// Checks if a Player has any special item (powder, dynamite or weapons, depending on the Player)
    /// </summary>
    /// <returns>true if has a special item, false otherwise</returns>
    public bool HasSpecialItem()
    {
        foreach (int amount in specialItems.Values)
        {
            if (amount > 0)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Abstract method defining if the Player fulfills the requirements to fight with an opponent
    /// represented by a Token of the specified species
    /// </summary>
    /// <param name="tokenSpecies">species of the opponent</param>
    /// <returns>true if the Player can fight, false otherwise</returns>
    public abstract bool CanFight(string tokenSpecies);

    /// <summary>
    /// Checks if the Player is able to detect traps
    /// </summary>
    public bool CanDetectTraps
    {
        get { return isDetectingTraps && RemainingMoves >= stats.trapDetectionTime; }
    }

    /// <summary>
    /// Sets all inventory objects and special items to 0
    /// </summary>
    public void SetObjectsToZero()
    {
        Weapons = 0;
        Shovels = 0;
        foreach (string item in new List<string>(inventory.Keys))
        {
            inventory[item] = 0;
        }
        foreach (string item in new List<string>(specialItems.Keys))
        {
            specialItems[item] = 0;
        }
    }

    /// <summary>
    /// Subtracts the weapon used
    /// </summary>
    protected virtual void SubtractWeapon()
    {
        Weapons -= 1;
    }

    /// <summary>
    /// Removes all effects from the Player, regardless if they are over or not
    /// </summary>
    public void RemoveAllEffects()
    {
        foreach (List<ItemEffect> attributeEffects in effects.Values)
        {
            foreach (ItemEffect effect in attributeEffects)
            {
                effect.endTurn = 0;
            }
        }
        RemoveEffectsIfOver(0);
    }

    /// <summary>
    /// Removes all effects for which the effect is over
    /// </summary>
    /// <param name="turn">current turn</param>
    public void RemoveEffectsIfOver(int turn)
    {
        List<string> effectNames = new List<string>();

        // attributes are: "moves", "toughness", "strength"
        foreach (string attribute in effects.Keys)
        {
            foreach (ItemEffect effect in effects[attribute])
            {
                if (effect.endTurn <= turn)
                {
                    stats.ModifyStat(attribute, -effect.size);
                    effectNames.Add(attribute);
                }
            }

            effects[attribute].RemoveAll(effect => effect.endTurn <= turn);
        }

        if (token != null && effectNames.Count > 0)  // dead characters have no token
        {
            token.AddEndedEffectsToQueue(effectNames);
        }
    }

    /// <summary>
    /// For now is empty. Something may be implemented here in the future
    /// </summary>
    public virtual void PerformPassiveAction()
    {

    }

    /// <summary>
    /// Detects traps within a range
    /// </summary>
    /// <param name="detectionRange">detection range (tiles away from the Player)</param>
    public void DetectTraps(int detectionRange)
    {
        DungeonLayout dungeon = GetDungeon();
        List<string> obstacles = GetShootingObstacles();

        foreach (Vector2Int position in dungeon.GetRange(GetPosition(), detectionRange))
        {
            // only accessible positions are checked
            if (!dungeon.CheckIfConnexion(GetPosition(), position, obstacles, detectionRange))
            {
                continue;
            }

            Tile tile = dungeon.GetTile(position);
            if (tile.HasToken("trap") && !tile.TrapChecked)
            {
                SolidToken trapToken = tile.GetToken("trap");
                trapToken.trap.Unhide();
                trapToken.ShowEffectToken("trap");
            }
            tile.TrapChecked = true;
        }

        token.ShowEffectToken("trap");
        RemainingMoves -= stats.trapDetectionTime;
    }

    /// <summary>
    /// Returns the token kinds that block dynamites and trap detection. Those are the same ones that block the Player,
    /// except traps
    /// </summary>
    /// <returns>list of token kinds</returns>
    public List<string> GetShootingObstacles()
    {
        List<string> obstacles = new List<string>(blockedBy);
        obstacles.Remove("trap");
        return obstacles;
    }

    /// <summary>
    /// Handles the logic of Player behaviour depending on the Tokens of the Tile
    /// </summary>
    /// <param name="tile">Tile upon which the Player should act</param>
    public override void ActOnTile(Tile tile)
    {
        if (tile.HasToken("wall"))
        {
            Dig(tile);
        }
        else if (tile.HasToken("monster"))
        {
            FightOnTile(tile);
        }
        else if (tile.HasToken("trap"))
        {
            if (GetPosition() == tile.position)
            {
                FallInTrap(tile);
            }
            else
            {
                DisarmTrap(tile);
            }
        }
        else
        {
            if (tile.HasToken("pickable") && !ignores.Contains("pickable")
                && !ignores.Contains(tile.GetToken("pickable").species))
            {
                PickObject(tile);
            }
            if (tile.HasToken("treasure") && !ignores.Contains("treasure")
                && !ignores.Contains(tile.GetToken("treasure").species))
            {
                PickGem(tile);
            }
            if (tile.kind == "exit" && HasAllGems)
            {
                ExitLevel();
                FinishIfAllPlayersOut(game);
            }
        }
    }

    /// <summary>
    /// Takes a Player out of a level
    /// </summary>
    private void ExitLevel()
    {
        token.GetCurrentTile().DeleteToken(token);
        state = "exited";
    }

    /// <summary>
    /// Handles the logic of picking up objects
    /// </summary>
    /// <param name="tile">Tile where the object is</param>
    private void PickObject(Tile tile)
    {
        string objectName = tile.GetToken("pickable").species;

        if (specialItems.ContainsKey(objectName))
        {
            UpdateSpecialItem(objectName, 1);
        }
        else if (inventory.ContainsKey(objectName))
        {
            UpdateInventory(objectName, 1);
        }
        else if (objectName == "weapon")
        {
            Weapons += 1;
        }
        else if (objectName == "shovel")
        {
            Shovels += 1;
        }

        tile.DeleteToken(tile.GetToken("pickable"));
    }

    /// <summary>
    /// Handles the logic of picking gems
    /// </summary>
    /// <param name="tile">Tile where the gem is</param>
    private void PickGem(Tile tile)
    {
        gems += 1;
        game.UpdateGemsLabel(gems);
        tile.DeleteToken(tile.GetToken("treasure"));
    }

    /// <summary>
    /// Handles the logic of falling on traps
    /// </summary>
    /// <param name="tile">Tile where the trap is</param>
    public void FallInTrap(Tile tile)
    {
        tile.GetToken("trap").trap.ShowAndDamage(this);
        RemainingMoves = 0;  // TODO: move this to token! Consider that may fall also when disarming traps
    }

    /// <summary>
    /// Handles the logic of disarming traps
    /// </summary>
    /// <param name="tile">Tile where the trap is</param>
    private void DisarmTrap(Tile tile)
    {
        SolidToken trapToken = tile.GetToken("trap");
        trapToken.ShowEffectToken("trap_out");
        tile.DeleteToken(trapToken);
        RemainingMoves -= 1;
    }

    /// <summary>
    /// Handles the logic of digging
    /// </summary>
    /// <param name="wallTile">Tile where the wall to dig is</param>
    private void Dig(Tile wallTile)
    {
        if (wallTile.HasToken("wall", "granite"))
        {
            Shovels -= 1;
        }

        if (wallTile.HasToken("wall", "rock") && species != "hawkins")
        {
            Shovels -= 1;
        }

        SolidToken wallToken = wallTile.GetToken("wall");
        wallToken.ShowDigging();
        wallTile.DeleteToken(wallToken);

        RemainingMoves -= stats.diggingMoves;
    }

    /// <summary>
    /// Handles the logic of fighting for Players
    /// </summary>
    /// <param name="opponentTile">Tile where the opponent is</param>
    private void FightOnTile(Tile opponentTile)
    {
        Character opponent = opponentTile.GetToken("monster").character;
        FightOpponent(opponent);
        SubtractWeapon();

        if (opponent.GetStats().health <= 0)
        {
            opponent.KillCharacter(opponentTile);
        }

        RemainingMoves -= 1;
    }

    /// <summary>
    /// Handles the logic of healing
    /// </summary>
    /// <param name="extraPoints">points to add to the health of the Player</param>
    public void Heal(int extraPoints)
    {
        stats.health = Mathf.Min(stats.health + extraPoints, stats.naturalHealth);
    }

    /// <summary>
    /// Handles the logic of recovering health at the end of a level
    /// </summary>
    public void Recover()
    {
        int extraPoints = (int)(stats.naturalHealth * stats.recovery);
        Heal(extraPoints);
    }

    /// <summary>
    /// Kills a Player
    /// </summary>
    /// <param name="tile">Tile where the Player is</param>
    public override void KillCharacter(Tile tile)
    {
        base.KillCharacter(tile);
        RemoveAllEffects();
    }

    /// <summary>
    /// Brings a dead Player back to the game
    /// </summary>
    /// <param name="location">Tile where the Player should be resurrected</param>
    public void Resurrect(Tile location)
    {
        LevelStats levelStats = levelTrack[playerLevel];
        stats.health = levelStats.health;
        stats.moves = levelStats.moves;
        stats.strength = levelStats.strength;

        SetObjectsToZero();
        SetupForNewLevel();
        stats.naturalHealth = stats.health;  // SetupForNewLevel() does not reset health
        location.PlaceItem(kind, species, this);
    }

    /// <summary>
    /// Applies the toughness effects to mitigate damage
    /// </summary>
    /// <param name="damage">damage to mitigate</param>
    /// <returns>mitigated damage</returns>
    public override int ApplyToughness(int damage)
    {
        List<ItemEffect> toughnessEffects = effects["toughness"];

        for (int i = 0; i < toughnessEffects.Count; i++)
        {
            toughnessEffects[i].size -= damage;
            if (toughnessEffects[i].size > 0)
            {
                return 0;
            }
            damage = Mathf.Abs(toughnessEffects[i].size);
            toughnessEffects.RemoveAt(i);
        }

        return damage;
    }

    /// <summary>
    /// I don't know if this will be ever used. Check if a Player consumed too many items
    /// </summary>
    /// <param name="item">item to check</param>
    /// <returns>true if overdosed</returns>
    public bool CheckIfOverdose(string item)
    {
        return false;
    }

    /// <summary>
    /// Adds a new level to the level track
    /// </summary>
    public void UpdateLevelTrack()
    {
        LevelStats levelStats = new LevelStats();
        levelStats.health = stats.naturalHealth;
        levelStats.moves = stats.naturalMoves;
        levelStats.strength = stats.naturalStrength;
        // TODO: add other relevant stats here (trap spotting and so on)
        levelTrack[game.level] = levelStats;
    }
}
