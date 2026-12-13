using System;
using System.Collections.Generic;


/// <summary>
/// Slow digger (takes half of initial moves each dig)
/// Can pick gems
/// LOW strength
/// LOW health
/// HIGH movement
/// </summary>
public class Sawyer : Player
{
    public override bool IsHidden
    {
        get { return AbilityActive; }
    }

    public Sawyer()
    {
        symbol = "%";
        name = "Sawyer";
        species = "sawyer";
        ignores.Add("dynamite");

        stats = new SawyerStats();

        specialItems = new Dictionary<string, int>() {{"powder", 2}};
        abilityDisplay = "Hide";
    }

    /// <summary>
    /// Calculates the XP cost of upgrading strength
    /// </summary>
    public override int UpgradeCostNaturalStrength(int level)
    {
        if (level == 2)
        {
            return 3;
        }
        if (level < 6)
        {
            return 4;
        }
        if (level < 8)
        {
            return 5;
        }
        return 6;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading health
    /// </summary>
    public override int UpgradeCostNaturalHealth(int level)
    {
        if (level < 5)
        {
            return 1;
        }
        if (level < 6)
        {
            return 2;
        }
        if (level < 8)
        {
            return 3;
        }
        return 4;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading percentage of critical hit
    /// </summary>
    public override int UpgradeCostPercentCritical(int level)
    {
        if (level < 4)
        {
            return 1;
        }
        if (level < 7)
        {
            return 2;
        }
        if (level < 10)
        {
            return 3;
        }
        return 4;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading moves
    /// </summary>
    public override int UpgradeCostNaturalMoves(int level)
    {
        if (level < 4)
        {
            return 2;
        }
        if (level < 6)
        {
            return 3;
        }
        if (level < 8)
        {
            return 4;
        }
        return 5;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading recovery
    /// </summary>
    public override int UpgradeCostRecovery(int level)
    {
        if (level < 4)
        {
            return 2;
        }
        if (level < 10)
        {
            return 3;
        }
        return 4;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading trap detection
    /// </summary>
    public override int UpgradeCostTrapDetectionRange(int level)
    {
        if (level < 6)
        {
            return 1;
        }
        if (level < 11)
        {
            return 2;
        }
        return 3;
    }

    /// <summary>
    /// Determines if a Character is able to dig a certain kind of wall
    /// </summary>
    /// <param name="tokenSpecies">species of the wall Token</param>
    /// <returns>true if can dig, false otherwise</returns>
    public override bool CanDig(string tokenSpecies)
    {
        switch (tokenSpecies)
        {
            case "rock":
                return Shovels > 0 && RemainingMoves >= stats.diggingMoves;
            case "granite":
            case "quartz":
                return false;
            default:
                throw new ArgumentException("Invalid tokenSpecies " + tokenSpecies);
        }
    }

    /// <summary>
    /// Checks if Sawyer can fight a certain monster
    /// </summary>
    /// <param name="tokenSpecies">species of the MonsterToken to fight</param>
    /// <returns>true if Sawyer can fight, false otherwise</returns>
    public override bool CanFight(string tokenSpecies)
    {
        return Weapons > 0;
    }

    /// <summary>
    /// Hides Sawyer
    /// </summary>
    public override void Hide()
    {
        UpdateSpecialItem("powder", -1);
        ignores.Add("pickable");
        ignores.Add("treasure");
        token.SetAlpha(0.6f);  // changes transparency
        AbilityActive = true;
        RemainingMoves -= 1;
    }

    /// <summary>
    /// Reverts hiding
    /// </summary>
    public override void Unhide()
    {
        token.SetAlpha(1);  // changes transparency
        ignores.Remove("pickable");
        ignores.Remove("treasure");
        AbilityActive = false;
    }

    /// <summary>
    /// Enhances attack damage
    /// </summary>
    /// <param name="damage">damage to enhance</param>
    /// <returns>enhanced damage</returns>
    public override int EnhanceDamage(int damage)
    {
        if (AbilityActive)
        {
            damage *= stats.advantageStrengthIncr;
        }
        return damage;
    }
}


/// <summary>
/// Can fight with no weapons (MEDIUM strength)
/// Stronger if fight with weapons (HIGH strength)
/// Cannot pick gems
/// LOW movement
/// </summary>
public class CrusherJane : Player
{
    public CrusherJane()
    {
        symbol = "&";
        name = "Crusher Jane";
        species = "crusherjane";
        ignores.Add("powder");
        ignores.Add("dynamite");
        ignores.Add("treasure");

        stats = new CrusherJaneStats();

        specialItems = new Dictionary<string, int>() {{"weapons", 0}};
        abilityDisplay = "Weapons";
    }

    /// <summary>
    /// Calculates the XP cost of upgrading strength
    /// </summary>
    public override int UpgradeCostNaturalStrength(int level)
    {
        if (level < 6)
        {
            return 1;
        }
        if (level < 11)
        {
            return 2;
        }
        return 3;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading health
    /// </summary>
    public override int UpgradeCostNaturalHealth(int level)
    {
        if (level < 8)
        {
            return 1;
        }
        if (level < 13)
        {
            return 2;
        }
        return 3;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading percentage of critical hit
    /// </summary>
    public override int UpgradeCostPercentCritical(int level)
    {
        if (level < 4)
        {
            return 1;
        }
        return 2;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading moves
    /// </summary>
    public override int UpgradeCostNaturalMoves(int level)
    {
        if (level < 6)
        {
            return 4;
        }
        if (level < 11)
        {
            return 5;
        }
        return 6;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading recovery
    /// </summary>
    public override int UpgradeCostRecovery(int level)
    {
        if (level < 4)
        {
            return 2;
        }
        if (level < 10)
        {
            return 3;
        }
        return 4;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading trap detection
    /// </summary>
    public override int UpgradeCostTrapDetectionRange(int level)
    {
        if (level < 4)
        {
            return 1;
        }
        if (level < 10)
        {
            return 2;
        }
        return 3;
    }

    /// <summary>
    /// Updates the special items dictionary and calls the base method to update the game label
    /// </summary>
    protected override void OnWeaponsChanged()
    {
        specialItems["weapons"] = Weapons;
        if (game != null && game.Turn != GameManager.NoTurn)
        {
            game.UpdateAbilityButton();
        }
        base.OnWeaponsChanged();
    }

    /// <summary>
    /// Checks if CrusherJane can dig
    /// </summary>
    /// <param name="tokenSpecies">species of the wall to dig</param>
    /// <returns>true if can dig, false otherwise</returns>
    public override bool CanDig(string tokenSpecies)
    {
        switch (tokenSpecies)
        {
            case "rock":
                return Shovels > 0 && RemainingMoves >= stats.diggingMoves;
            case "granite":
            case "quartz":
                return false;
            default:
                throw new ArgumentException("Invalid tokenSpecies " + tokenSpecies);
        }
    }

    /// <summary>
    /// Crusher Jane can always fight
    /// </summary>
    /// <param name="tokenSpecies">species of the MonsterToken to fight</param>
    /// <returns>true, always</returns>
    public override bool CanFight(string tokenSpecies)
    {
        return true;
    }

    /// <summary>
    /// Enhances attack damage
    /// </summary>
    /// <param name="damage">damage to enhance</param>
    /// <returns>enhanced damage</returns>
    public override int EnhanceDamage(int damage)
    {
        if (AbilityActive)
        {
            damage *= stats.advantageStrengthIncr;
        }
        return damage;
    }

    /// <summary>
    /// Manages what happens with the ability button when the weapon is subtracted
    /// </summary>
    protected override void SubtractWeapon()
    {
        if (AbilityActive)
        {
            base.SubtractWeapon();
            if (Weapons == 0)
            {
                AbilityActive = false;
            }
        }
    }
}


/// <summary>
/// Can dig without shovels
/// Does not pick shovels
/// Can fight with weapons
/// Cannot pick gems
/// LOW health
/// MEDIUM strength
/// MEDIUM movement
/// </summary>
public class Hawkins : Player
{
    public Hawkins()
    {
        symbol = "?";
        name = "Hawkins";
        species = "hawkins";
        ignores.Add("powder");
        ignores.Add("treasure");

        stats = new HawkinsStats();

        specialItems = new Dictionary<string, int>() {{"dynamite", 2}};
        abilityDisplay = "Dynamite";
    }

    /// <summary>
    /// Calculates the XP cost of upgrading strength
    /// </summary>
    public override int UpgradeCostNaturalStrength(int level)
    {
        if (level < 4)
        {
            return 1;
        }
        if (level < 8)
        {
            return 2;
        }
        if (level < 12)
        {
            return 3;
        }
        return 4;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading health
    /// </summary>
    public override int UpgradeCostNaturalHealth(int level)
    {
        if (level < 8)
        {
            return 1;
        }
        if (level < 13)
        {
            return 2;
        }
        return 3;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading percentage of critical hit
    /// </summary>
    public override int UpgradeCostPercentCritical(int level)
    {
        if (level < 4)
        {
            return 1;
        }
        if (level < 6)
        {
            return 2;
        }
        if (level < 8)
        {
            return 3;
        }
        return 4;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading moves
    /// </summary>
    public override int UpgradeCostNaturalMoves(int level)
    {
        if (level < 6)
        {
            return 3;
        }
        if (level < 10)
        {
            return 4;
        }
        return 5;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading recovery
    /// </summary>
    public override int UpgradeCostRecovery(int level)
    {
        if (level < 3)
        {
            return 2;
        }
        if (level < 6)
        {
            return 3;
        }
        if (level < 8)
        {
            return 4;
        }
        return 5;
    }

    /// <summary>
    /// Calculates the XP cost of upgrading trap detection
    /// </summary>
    public override int UpgradeCostTrapDetectionRange(int level)
    {
        if (level < 7)
        {
            return 1;
        }
        return 2;
    }

    /// <summary>
    /// Checks if Hawkins can dig
    /// </summary>
    /// <param name="tokenSpecies">species of the wall to dig</param>
    /// <returns>true if can dig, false otherwise</returns>
    public override bool CanDig(string tokenSpecies)
    {
        switch (tokenSpecies)
        {
            case "rock":
                return true;
            case "granite":
                return Shovels > 0 && RemainingMoves >= stats.diggingMoves;
            case "quartz":
                return false;
            default:
                throw new ArgumentException("Invalid tokenSpecies " + tokenSpecies);
        }
    }

    /// <summary>
    /// Checks if Hawkins can fight
    /// </summary>
    /// <param name="tokenSpecies">species of the MonsterToken to fight</param>
    /// <returns>true if Hawkins can fight, false otherwise</returns>
    public override bool CanFight(string tokenSpecies)
    {
        return Weapons > 0;
    }

    /// <summary>
    /// Checks if Hawkins is using dynamite
    /// </summary>
    public override bool UsingDynamite
    {
        get { return AbilityActive; }
    }

    /// <summary>
    /// Throws dynamite
    /// </summary>
    /// <param name="tile">Tile where dynamite lands</param>
    public void ThrowDynamite(Tile tile)
    {
        UpdateSpecialItem("dynamite", -1);
        AbilityActive = false;
        tile.DynamiteFall();

        // if a monster is dodging, the move is subtracted when it finishes. See MonsterToken.OnDodgeCompleted()
        if (GetDungeon().movingToken == null)
        {
            RemainingMoves -= 1;
        }
    }
}
