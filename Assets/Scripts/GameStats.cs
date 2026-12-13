using System.Collections.Generic;
using System.Linq;
using UnityEngine;


/// <summary>
/// The game progression is designed to last 30 levels. From level 30, levels will be still created but no
/// progression will be happening
/// </summary>
public class DungeonStats
{
    public int statsLevel;
    public int xpEndLevel = 5;
    public float maxTotalFreq = 0.8f;  // max total frequency of all items placed

    public DungeonStats(int dungeonLevel)
    {
        statsLevel = dungeonLevel;
    }

    /// <summary>
    /// Number of rows and columns of the dungeon
    /// </summary>
    public int Size
    {
        get { return 6 + statsLevel / 4; }
    }

    /// <summary>
    /// Number of gems of the dungeon
    /// </summary>
    public int GemNumber
    {
        get { return Mathf.Max(1, statsLevel / 5); }
    }

    /// <summary>
    /// Talisman does not appear in very first levels. In other levels has low frequency, gets higher when characters
    /// are dead
    /// </summary>
    /// <returns>random number of talismans</returns>
    public int GetTalismanNumber()
    {
        int deadChar = Player.GetAllWithState("dead").Count;
        int trigger = Random.Range(1, 11);

        if (deadChar == 0)
        {
            if (trigger < 7 || statsLevel < 4)
            {
                return 0;
            }
            return 1;
        }

        if (trigger < 3)
        {
            return 0;
        }
        if (trigger < 9)
        {
            return 1;
        }
        return 2;
    }

    /// <summary>
    /// Dynamites are rare unless Hawkins runs out of dynamites
    /// </summary>
    /// <returns>random number of dynamites</returns>
    public int GetDynamiteNumber()
    {
        if (statsLevel < 3)
        {
            return 0;
        }

        foreach (Player player in Player.GetAllWithState("exited"))
        {
            if (player.species == "hawkins")
            {
                int dynamites = player.specialItems["dynamite"];
                int trigger = Random.Range(1, 11);

                if (dynamites == 0)
                {
                    if (trigger < 4)
                    {
                        return 0;
                    }
                    if (trigger < 9)
                    {
                        return 1;
                    }
                    return 2;
                }

                if (trigger == 10 && dynamites < 5)  // jackpot
                {
                    return 2;
                }
                if (trigger < 5 || trigger < dynamites * 2)
                {
                    return 0;
                }
                return 1;
            }
        }

        // if hawkins dead
        return 0;
    }

    /// <summary>
    /// Powders are rare unless Sawyer has run out of powders
    /// </summary>
    /// <returns>random number of powders</returns>
    public int GetPowderNumber()
    {
        if (statsLevel < 3)
        {
            return 0;
        }

        foreach (Player player in Player.GetAllWithState("exited"))
        {
            if (player.species == "sawyer")
            {
                int powders = player.specialItems["powder"];
                int trigger = Random.Range(1, 11);

                if (powders == 0)
                {
                    if (trigger < 4)
                    {
                        return 0;
                    }
                    if (trigger < 9)
                    {
                        return 1;
                    }
                    return 2;
                }

                if (trigger == 10 && powders < 6)  // jackpot
                {
                    return 2;
                }
                if (trigger < 4 || trigger < powders * 2 || powders > 8)
                {
                    return 0;
                }
                return 1;
            }
        }

        // if sawyer dead
        return 0;
    }

    /// <summary>
    /// Number of torches depends on the area of the dungeon
    /// </summary>
    /// <returns>random number of torches</returns>
    public int GetTorchNumber()
    {
        int area = Size * Size;
        return Random.Range(area / 25, area / 12 + 1);
    }

    /// <summary>
    /// Organizes in a dictionary the frequency of tokens in the level. Distinguishes between walls (may be placed on
    /// top of things) and non walls. Example:
    /// {
    ///     "non_walls": { "K": 0.082, "L": 0, "B": 0, ... },
    ///     "walls": { "#": 0.311, "{": 0, "*": 0 }
    /// }
    /// </summary>
    /// <returns>dictionary with the symbol of the items as key and their frequency as value</returns>
    public Dictionary<string, Dictionary<string, float>> LevelProgression()
    {
        Dictionary<string, float> monsterFrequencies;
        Dictionary<string, float> wallFrequencies;
        Dictionary<string, float> weaponShovelFrequencies;
        Dictionary<string, float> itemFrequencies;
        Dictionary<string, float> trapFrequency;
        float totalFreq;

        do
        {
            float totalMonsterFreq;
            do
            {
                monsterFrequencies = new Dictionary<string, float>()
                {
                    {KoboldStats.Symbol, KoboldStats.CalculateFrequency(statsLevel)},
                    {BlindLizardStats.Symbol, BlindLizardStats.CalculateFrequency(statsLevel)},
                    {BlackDeathStats.Symbol, BlackDeathStats.CalculateFrequency(statsLevel)},
                    {CaveHoundStats.Symbol, CaveHoundStats.CalculateFrequency(statsLevel)},
                    {GrowlStats.Symbol, GrowlStats.CalculateFrequency(statsLevel)},
                    {RockGolemStats.Symbol, RockGolemStats.CalculateFrequency(statsLevel)},
                    {DarkGnomeStats.Symbol, DarkGnomeStats.CalculateFrequency(statsLevel)},
                    {NightmareStats.Symbol, NightmareStats.CalculateFrequency(statsLevel)},
                    {LindWormStats.Symbol, LindWormStats.CalculateFrequency(statsLevel)},
                    {WanderingShadowStats.Symbol, WanderingShadowStats.CalculateFrequency(statsLevel)},
                    {DepthsWispStats.Symbol, DepthsWispStats.CalculateFrequency(statsLevel)},
                    {MountainDjinnStats.Symbol, MountainDjinnStats.CalculateFrequency(statsLevel)},
                    {PixieStats.Symbol, PixieStats.CalculateFrequency(statsLevel)},
                    {RattleSnakeStats.Symbol, RattleSnakeStats.CalculateFrequency(statsLevel)},
                    {PenumbraStats.Symbol, PenumbraStats.CalculateFrequency(statsLevel)},
                    {ClawJawStats.Symbol, ClawJawStats.CalculateFrequency(statsLevel)}
                };
                totalMonsterFreq = monsterFrequencies.Values.Sum();
            }
            while (totalMonsterFreq < MonsterStats.MinGroupFreq || totalMonsterFreq > MonsterStats.MaxGroupFreq);

            float totalWallFreq;
            do
            {
                wallFrequencies = new Dictionary<string, float>()
                {
                    {RockWallStats.Symbol, RockWallStats.CalculateFrequency(statsLevel)},
                    {GraniteWallStats.Symbol, GraniteWallStats.CalculateFrequency(statsLevel)},
                    {QuartzWallStats.Symbol, QuartzWallStats.CalculateFrequency(statsLevel)}
                };
                totalWallFreq = wallFrequencies.Values.Sum();
            }
            while (totalWallFreq < WallStats.MinGroupFreq || totalWallFreq > WallStats.MaxGroupFreq);

            float totalWeaponShovelFreq;
            float diggableWallFrequency = wallFrequencies[RockWallStats.Symbol] + wallFrequencies[GraniteWallStats.Symbol];
            do
            {
                weaponShovelFrequencies = new Dictionary<string, float>()
                {
                    {ShovelStats.Symbol, ShovelStats.CalculateFrequency(diggableWallFrequency)},
                    {WeaponStats.Symbol, WeaponStats.CalculateFrequency(totalMonsterFreq)}
                };
                totalWeaponShovelFreq = weaponShovelFrequencies.Values.Sum();
            }
            while (totalWeaponShovelFreq < WeaponShovelStats.MinGroupFreq
                   || totalWeaponShovelFreq > WeaponShovelStats.MaxGroupFreq);

            float totalItemFreq;
            do
            {
                itemFrequencies = new Dictionary<string, float>()
                {
                    {JerkyStats.Symbol, ItemStats.CalculateFrequency(totalMonsterFreq)},
                    {CoffeeStats.Symbol, ItemStats.CalculateFrequency(totalMonsterFreq)},
                    {WhiskyStats.Symbol, ItemStats.CalculateFrequency(totalMonsterFreq)},
                    {TobaccoStats.Symbol, ItemStats.CalculateFrequency(totalMonsterFreq)}
                };
                totalItemFreq = itemFrequencies.Values.Sum();
            }
            while (totalItemFreq < ItemStats.MinGroupFreq || totalItemFreq > ItemStats.MaxGroupFreq);

            float totalTrapFreq;
            do
            {
                trapFrequency = new Dictionary<string, float>()
                {
                    {TrapStats.Symbol, TrapStats.CalculateFrequency(statsLevel)}
                };
                totalTrapFreq = trapFrequency.Values.Sum();
            }
            while (totalTrapFreq < TrapStats.MinGroupFreq || totalTrapFreq > TrapStats.MaxGroupFreq);

            // totalItemFreq is not added. Items don't count as they are mostly hidden
            totalFreq = totalMonsterFreq + totalWallFreq + totalWeaponShovelFreq + totalTrapFreq;
        }
        while (totalFreq > maxTotalFreq);

        Dictionary<string, float> nonWallFrequencies = new Dictionary<string, float>();
        AddFrequencies(nonWallFrequencies, monsterFrequencies);
        AddFrequencies(nonWallFrequencies, weaponShovelFrequencies);
        AddFrequencies(nonWallFrequencies, itemFrequencies);
        AddFrequencies(nonWallFrequencies, trapFrequency);

        return new Dictionary<string, Dictionary<string, float>>()
        {
            {"non_walls", nonWallFrequencies},
            {"walls", wallFrequencies}
        };
    }

    /// <summary>
    /// Adds the contents of a frequency dictionary to another one
    /// </summary>
    /// <param name="target">dictionary to which frequencies are added</param>
    /// <param name="source">dictionary with the frequencies to add</param>
    private void AddFrequencies(Dictionary<string, float> target, Dictionary<string, float> source)
    {
        foreach (string symbol in source.Keys)
        {
            target[symbol] = source[symbol];
        }
    }
}


public abstract class WallStats
{
    public const float MinGroupFreq = 0.25f;
    public const float MaxGroupFreq = 0.5f;
}


public abstract class WeaponShovelStats
{
    public const float MinGroupFreq = 0.05f;
    public const float MaxGroupFreq = 0.25f;
}


public abstract class ItemStats
{
    public const float MinGroupFreq = 0.0f;
    public const float MaxGroupFreq = 0.18f;

    public double effectSize;  // percentage of increase respect character stats
    public int effectDuration;
    public int useTime = 1;

    public int minEffect = 3;
    public int maxEffect = int.MaxValue;  // by default, effects have no maximum

    public static float CalculateFrequency(float seed)  // seed is monster frequency
    {
        // Items depend on pooled monster frequency. They have 70% chance to get a frequency.
        int trigger = Random.Range(1, 11);
        if (trigger < 4)
        {
            return 0;
        }
        if (trigger < 9)
        {
            float frequency = Random.Range(0, seed * 0.2f);
            return Mathf.Min(frequency, 0.075f);
        }
        return 0.05f;
    }
}


public class RockWallStats : WallStats  // BALANCED
{
    public const string Symbol = "#";

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // RockWalls are common at early levels. Later they may be rare or (50% chance) or from rare to common
        if (seed < 10)
        {
            return Random.Range(0.15f, 0.5f);
        }
        if (Random.Range(1, 11) < 5)
        {
            return Random.Range(0, 0.3f);
        }
        return Random.Range(0, 0.2f);
    }
}


public class GraniteWallStats : WallStats  // BALANCED
{
    public const string Symbol = "{";

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // GraniteWalls appear first at level 10. Later they may be rare or (50% chance) or from rare to common-ish
        if (seed < 10)
        {
            return 0;
        }
        if (Random.Range(1, 11) < 5)
        {
            return Random.Range(0, 0.2f);
        }
        return Random.Range(0.05f, 0.4f);
    }
}


public class QuartzWallStats : WallStats  // BALANCED
{
    public const string Symbol = "*";

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // QuartzWalls appear first at level 22. Later they may be rare or (50% chance) or from rare to mid-frequent
        if (seed < 22)
        {
            return 0;
        }
        if (Random.Range(1, 11) < 7)
        {
            return Random.Range(0, 0.15f);
        }
        return Random.Range(0.1f, 0.3f);
    }
}


public class ShovelStats : WeaponShovelStats  // BALANCED
{
    public const string Symbol = "p";

    public static float CalculateFrequency(float seed)  // seed is diggable wall frequency
    {
        float upperLimit = 0.1f;
        if (Random.Range(1, 11) < 7)
        {
            // Shovels depend on RockWalls + GraniteWalls frequency.
            upperLimit = seed * 0.3f;
        }
        float frequency = Random.Range(0, upperLimit);
        return Mathf.Min(frequency, 0.1f);
    }
}


public class WeaponStats : WeaponShovelStats  // BALANCED
{
    public const string Symbol = "x";

    public static float CalculateFrequency(float seed)  // seed is monster frequency
    {
        float upperLimit = 0.2f;
        if (Random.Range(1, 11) < 7)
        {
            // Weapons depend on pooled monster frequency.
            upperLimit = seed * 0.75f;
        }
        float frequency = Random.Range(0, upperLimit);
        return Mathf.Min(frequency, 0.2f);
    }
}


public class PowderStats  // BALANCED
{
    // Powders are not handled by frequencies. See DungeonStats.GetPowderNumber()
    public const string Symbol = "h";
}


public class DynamiteStats  // BALANCED
{
    // Dynamites are not handled by frequencies. See DungeonStats.GetDynamiteNumber()
    public const string Symbol = "d";
}


public class JerkyStats : ItemStats  // BALANCED
{
    public const string Symbol = "j";

    public JerkyStats()
    {
        effectSize = 0.3;
    }
}


public class CoffeeStats : ItemStats  // BALANCED
{
    public const string Symbol = "c";

    public CoffeeStats()
    {
        effectSize = 0.4;
        effectDuration = 7;
    }
}


public class TobaccoStats : ItemStats  // BALANCED
{
    public const string Symbol = "l";

    public TobaccoStats()
    {
        effectSize = 0.4;
        effectDuration = 7;
    }
}


public class WhiskyStats : ItemStats  // BALANCED
{
    public const string Symbol = "w";

    public WhiskyStats()
    {
        effectSize = 0.4;
        effectDuration = 7;
    }
}


public class TalismanStats : ItemStats  // BALANCED
{
    // Talismans are not handled by frequencies. See DungeonStats.GetTalismanNumber()
    public const string Symbol = "t";
}


public abstract class CharacterStats
{
    public int toughness = 0;
    public int health;
    public int strength;
    public int moves;

    // needed for players in FightOnTile()
    public int experienceWhenKilled;
}


public class PlayerStats : CharacterStats
{
    public int initialShovels = 3;
    public int diggingMoves = 1;
    public int initialWeapons = 3;
    public int trapDetectionTime = 1;
    public int advantageStrengthIncr;
    public int shootingRange;
    public double recovery;
    public int trapDetectionRange;

    public int naturalHealth;  // only modified by leveling up
    public int naturalMoves;  // only modified by leveling up
    public int naturalStrength;  // only modified by leveling up

    // tracks the level of each stat that can be upgraded
    public Dictionary<string, int> upgradeTrack = new Dictionary<string, int>()
    {
        {"natural_strength", 1},
        {"natural_health", 1},
        {"natural_moves", 1},
        {"recovery", 1},
        {"trap_detection_range", 1}
    };

    /// <summary>
    /// Sets the natural stats to the initial ones. Must be called at the end of the constructor of each player stats
    /// </summary>
    protected void SetNaturalStats()
    {
        naturalHealth = health;
        naturalMoves = moves;
        naturalStrength = strength;
    }

    /// <summary>
    /// Creates a copy of the stats, so it can be modified without altering the original
    /// </summary>
    /// <returns>copy of the stats</returns>
    public PlayerStats GetCopy()
    {
        PlayerStats copy = (PlayerStats)MemberwiseClone();
        copy.upgradeTrack = new Dictionary<string, int>(upgradeTrack);
        return copy;
    }

    /// <summary>
    /// Modifies one of the stats altered by the effects of items (coffee, tobacco, whisky)
    /// </summary>
    /// <param name="attribute">name of the stat: "moves", "toughness" or "strength"</param>
    /// <param name="value">value to add (or subtract if negative)</param>
    public void ModifyStat(string attribute, int value)
    {
        switch (attribute)
        {
            case "moves":
                moves += value;
                break;
            case "toughness":
                toughness += value;
                break;
            case "strength":
                strength += value;
                break;
            default:
                throw new System.ArgumentException("Invalid attribute " + attribute);
        }
    }
}


public class SawyerStats : PlayerStats  // BALANCED
{
    public SawyerStats()
    {
        health = 5;
        strength = 1;
        advantageStrengthIncr = 5;
        moves = 4;
        diggingMoves = 3;
        SetNaturalStats();
    }
}


public class HawkinsStats : PlayerStats  // BALANCED
{
    public HawkinsStats()
    {
        health = 8;
        strength = 2;
        moves = 3;
        shootingRange = 2;
        SetNaturalStats();
    }
}


public class CrusherJaneStats : PlayerStats  // BALANCED
{
    public CrusherJaneStats()
    {
        initialWeapons = 4;
        health = 10;
        strength = 3;
        advantageStrengthIncr = 2;
        moves = 3;
        SetNaturalStats();
    }
}


public abstract class MonsterStats : CharacterStats
{
    public const float MinGroupFreq = 0.075f;
    public const float MaxGroupFreq = 0.2f;

    public float randomMotility = 0;  // from 0 to 1. Percentage of moves when random movement. If only movement, set to 1
    public int dodgingAbility = 0;  // from 0 to 14. 14 always dodges if at least 1 free tile nearby
                                    // 10 always dodges if 4 free tiles nearby
    public int dodgingMoves = 1;
    public int maxAttacks;
    public int remainingAttacks;
}


// RANDOM MOVEMENT MONSTERS


public class KoboldStats : MonsterStats  // BALANCED
{
    public const string Symbol = "K";

    public KoboldStats()
    {
        health = 3;
        strength = 2;
        moves = 5;
        randomMotility = 1.0f;
        experienceWhenKilled = 6;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // Kobolds decrease with level increase
        if (seed < 3)
        {
            return Random.Range(0.05f, 0.2f);
        }
        else if (seed < 8)
        {
            return Random.Range(0, 0.075f);
        }
        return 0;
    }
}


public class BlindLizardStats : MonsterStats  // BALANCED
{
    public const string Symbol = "L";

    public BlindLizardStats()
    {
        health = 14;
        strength = 4;
        moves = 4;
        randomMotility = 1.0f;
        experienceWhenKilled = 18;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        if (seed < 6 || seed >= 15)
        {
            return 0;
        }
        else
        {
            return Random.Range(0, 0.1f);
        }
    }
}


public class BlackDeathStats : MonsterStats  // BALANCED
{
    public const string Symbol = "B";

    public BlackDeathStats()
    {
        health = 1;
        strength = 25;
        moves = 5;
        randomMotility = 1.0f;
        dodgingAbility = 8;
        experienceWhenKilled = 22;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // Blackdeath can show up at any level except the first
        if (seed == 1)
        {
            return 0;
        }
        if (seed < 16)
        {
            if (Random.Range(1, 11) == 10)
            {
                return Random.Range(0.05f, 0.1f);
            }
            else
            {
                return Random.Range(0, 0.05f);
            }
        }
        else
        {
            return Random.Range(0, 0.015f);
        }
    }
}


// DIRECT MOVEMENT MONSTERS


public class CaveHoundStats : MonsterStats  // BALANCED
{
    public const string Symbol = "H";

    public CaveHoundStats()
    {
        health = 12;
        strength = 3;
        moves = 6;
        randomMotility = 1.0f;
        experienceWhenKilled = 12;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // CaveHound may overlap with Kobold. They increase up to certain point then decrease steadily
        if (seed < 4)
        {
            return 0;
        }
        if (seed < 11)
        {
            return Random.Range(0, 0.05f);
        }
        if (seed < 14)
        {
            return Random.Range(0.05f, 0.15f);
        }
        return 0;
    }
}


public class GrowlStats : MonsterStats  // BALANCED
{
    public const string Symbol = "G";

    public GrowlStats()
    {
        health = 60;
        strength = 6;
        moves = 6;
        randomMotility = 0.5f;
        experienceWhenKilled = 30;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // Growls appear and in increasing frequencies before slowly fading
        if (seed < 14)
        {
            return 0;
        }
        else if (seed < 18)
        {
            return Random.Range(0, 0.075f);
        }
        else if (seed < 24)
        {
            return Random.Range(0.025f, 0.05f);
        }
        return 0;
    }
}


public class RockGolemStats : MonsterStats  // BALANCED
{
    public const string Symbol = "R";

    public RockGolemStats()
    {
        health = 140;
        strength = 22;
        moves = 3;
        experienceWhenKilled = 75;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // RockGolems appear with same odds in a wide range of levels and afterward they may still appear
        if (seed < 16)
        {
            return 0;
        }
        if (seed < 25)
        {
            return Random.Range(0, 0.025f);
        }
        else
        {
            return Random.Range(0, 0.05f);
        }
    }
}


// SMART MOVEMENT MONSTERS


public class DarkGnomeStats : MonsterStats  // BALANCED
{
    public const string Symbol = "O";

    public DarkGnomeStats()
    {
        health = 8;
        strength = 2;
        moves = 5;
        randomMotility = 0.5f;
        experienceWhenKilled = 6;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // DarkGnome show up a bit later, increase up to certain point then decrease steadily
        if (seed < 3)
        {
            return 0;
        }
        if (seed < 8)
        {
            return Random.Range(0, 0.05f);
        }
        if (seed < 11)
        {
            return Random.Range(0.05f, 0.1f);
        }
        return 0;
    }
}


public class NightmareStats : MonsterStats  // BALANCED
{
    public const string Symbol = "N";

    public NightmareStats()
    {
        health = 35;
        strength = 7;
        randomMotility = 0.2f;
        moves = 9;
        experienceWhenKilled = 30;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // Nightmares own the mine. They appear with same frequency in a wide range of levels and afterward they may
        // still appear
        if (seed < 15)
        {
            return 0;
        }
        if (seed < 20)
        {
            return Random.Range(0.025f, 0.1f);
        }
        if (seed < 25)
        {
            return Random.Range(0, 0.05f);
        }
        return 0;
    }
}


public class LindWormStats : MonsterStats  // BALANCED
{
    public const string Symbol = "Y";

    public LindWormStats()
    {
        health = 230;
        strength = 30;
        moves = 9;
        experienceWhenKilled = 150;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // Lindworms are very rare at the beginning, but they increase frequency steadily as level increases
        if (seed < 22)
        {
            return 0;
        }
        else if (seed < 25)
        {
            return Random.Range(0, 0.025f);
        }
        else if (seed < 30)
        {
            return Random.Range(0, 0.05f);
        }
        else
        {
            return Random.Range(0.01f, 0.075f);
        }
    }
}


// GHOSTS


public class WanderingShadowStats : MonsterStats  // BALANCED
{
    public const string Symbol = "S";

    public WanderingShadowStats()
    {
        health = 7;
        strength = 3;
        moves = 6;
        randomMotility = 1.0f;
        dodgingAbility = 14;
        experienceWhenKilled = 22;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // WanderingShadows appear with same odds in a wide range of levels before suddenly disappearing
        if (seed < 6)
        {
            return 0;
        }
        if (seed < 20)
        {
            return Random.Range(0.025f, 0.1f);
        }
        return 0;
    }
}


public class DepthsWispStats : MonsterStats  // BALANCED
{
    public const string Symbol = "W";

    public DepthsWispStats()
    {
        health = 1;
        strength = 1;
        moves = 4;
        dodgingAbility = 14;
        experienceWhenKilled = 3;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // Wisps increase with level increase up to certain point then decrease suddenly
        if (seed == 1)
        {
            return 0;
        }
        if (seed < 7)
        {
            return Random.Range(0, 0.05f);
        }
        if (seed < 10)
        {
            return Random.Range(0, 0.1f);
        }
        return 0;
    }
}


public class MountainDjinnStats : MonsterStats  // BALANCED
{
    public const string Symbol = "D";

    public MountainDjinnStats()
    {
        health = 65;
        strength = 10;
        moves = 7;
        dodgingAbility = 14;
        experienceWhenKilled = 40;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // MountainDjinns increase in chance when level increases up to a point. Later they appear with lower frequency
        if (seed < 21)
        {
            return 0;
        }
        if (seed < 30)
        {
            return Random.Range(0, 0.075f);
        }
        return 0;
    }
}


// SPECIAL MONSTERS


public class PixieStats : MonsterStats  // BALANCED
{
    public const string Symbol = "P";

    public PixieStats()
    {
        health = 2;
        strength = 1;
        moves = 4;
        randomMotility = 1.0f;
        dodgingAbility = 10;
        experienceWhenKilled = 6;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // Pixie can show up at any level
        if (seed < 20)
        {
            if (Random.Range(1, 11) > 8)
            {
                return Random.Range(0.025f, 0.1f);
            }
            else
            {
                return Random.Range(0, 0.05f);
            }
        }
        else
        {
            return Random.Range(0, 0.025f);
        }
    }
}


public class RattleSnakeStats : MonsterStats
{
    public const string Symbol = "V";

    public RattleSnakeStats()
    {
        health = 9;
        strength = 6;
        moves = 8;
        maxAttacks = 1;
        randomMotility = 0.2f;
        experienceWhenKilled = 27;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // RattleSnake can show up at any level in a range of levels
        if (seed < 5)
        {
            return 0;
        }
        if (seed < 10)
        {
            return Random.Range(0, 0.025f);
        }
        if (seed < 18)
        {
            return Random.Range(0, 0.1f);
        }
        else
        {
            return Random.Range(0, 0.025f);
        }
    }
}


public class PenumbraStats : MonsterStats
{
    public const string Symbol = "A";

    // exclusive of penumbra. Minimum distance of retreat from player
    public int minRetreatDist = 3;

    public PenumbraStats()
    {
        health = 15;
        strength = 3;
        moves = 12;  // do not go below 7 or will not move due to maxAttacks and retreat moves
        maxAttacks = 3;
        randomMotility = 0.4f;
        experienceWhenKilled = 50;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // Penumbra can show up at any starting at level 15
        if (seed < 15)
        {
            return 0;
        }
        if (seed < 20)
        {
            return Random.Range(0, 0.035f);
        }
        if (seed < 25)
        {
            return Random.Range(0, 0.055f);
        }
        else
        {
            return Random.Range(0, 0.025f);
        }
    }
}


public class ClawJawStats : MonsterStats
{
    public const string Symbol = "C";

    public ClawJawStats()
    {
        health = 42;
        strength = 5;
        moves = 7;
        randomMotility = 0.7f;
        experienceWhenKilled = 32;
        maxAttacks = moves;
    }

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // ClawJaw can show up at any level from a certain level
        if (seed < 12)
        {
            return 0;
        }
        if (seed < 16)
        {
            return Random.Range(0, 0.035f);
        }
        if (seed < 22)
        {
            return Random.Range(0, 0.075f);
        }
        return 0;
    }
}


public class TrapStats
{
    public const string Symbol = "!";
    public const float MinGroupFreq = 0.0f;
    public const float MaxGroupFreq = 0.12f;

    public int baseDamage = 1;
    public int baseExperienceWhenDisarmed = 8;
    public int experienceWhenFound = 10;

    public static float CalculateFrequency(int seed)  // seed is level
    {
        // Traps start showing late and increase frequency with increasing level
        if (seed < 5)
        {
            return 0;
        }
        int trigger = Random.Range(1, 11);
        if (seed < 10 && trigger > 6)
        {
            return Random.Range(0, 0.04f);
        }
        if (seed < 15 && trigger > 5)
        {
            return Random.Range(0, 0.05f);
        }
        if (seed < 20 && trigger > 4)
        {
            return Random.Range(0, 0.06f);
        }
        if (seed >= 20 && trigger > 3)
        {
            return Random.Range(0, 0.07f);
        }
        return 0;
    }

    /// <summary>
    /// Damage dealt by traps increases with dungeon level
    /// </summary>
    /// <param name="dungeonLevel">current level of the dungeon</param>
    /// <returns>damage dealt by the trap</returns>
    public int CalculateDamage(int dungeonLevel)
    {
        int level = Mathf.Max(1, dungeonLevel / 4);
        return baseDamage * level;
    }

    /// <summary>
    /// Experience granted by traps disarming increases with dungeon level
    /// </summary>
    /// <param name="dungeonLevel">current level of the dungeon</param>
    /// <returns>experience rewarded by the trap</returns>
    public int CalculateExperience(int dungeonLevel)
    {
        int level = Mathf.Max(1, dungeonLevel / 3);
        return baseExperienceWhenDisarmed * level;
    }
}
