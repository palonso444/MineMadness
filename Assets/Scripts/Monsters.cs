using System;
using System.Collections.Generic;
using UnityEngine;


// RANDOM MOVEMENT MONSTERS


/// <summary>
/// HIGH movement
/// LOW strength
/// </summary>
public class Kobold : Monster
{
    public Kobold()
    {
        symbol = "K";
        name = "Kobold";
        species = "kobold";
        stepTransition = "in_out_quad";  // walking
        stepDuration = 0.35f;
        stats = new KoboldStats();
    }

    public override void Move()
    {
        MoveRandomly();
    }
}


/// <summary>
/// MEDIUM movement
/// MEDIUM strength
/// </summary>
public class BlindLizard : Monster
{
    public BlindLizard()
    {
        symbol = "L";
        name = "Blind Lizard";
        species = "lizard";
        stepTransition = "in_out_quad";  // walking
        stepDuration = 0.35f;
        stats = new BlindLizardStats();
    }

    public override void Move()
    {
        MoveRandomly();
    }
}


/// <summary>
/// VERY HIGH movement
/// VERY HIGH strength
/// </summary>
public class BlackDeath : Monster
{
    public BlackDeath()
    {
        symbol = "B";
        name = "Black Death";
        species = "blackdeath";
        stepTransition = "linear";  // gliding
        stepDuration = 0.3f;
        stats = new BlackDeathStats();
    }

    public override void Move()
    {
        MoveRandomly();
    }
}


// DIRECT MOVEMENT MONSTERS


/// <summary>
/// HIGH movement
/// MEDIUM strength
/// </summary>
public class CaveHound : Monster
{
    public CaveHound()
    {
        symbol = "H";
        name = "Cave Hound";
        species = "hound";
        stepTransition = "in_quart";  // gallop
        stepDuration = 0.3f;
        stats = new CaveHoundStats();
    }

    public override void Move()
    {
        Chase(false);
    }
}


/// <summary>
/// MEDIUM movement
/// HIGH strength
/// </summary>
public class Growl : Monster
{
    public Growl()
    {
        symbol = "G";
        name = "Growl";
        species = "growl";
        stepTransition = "in_out_elastic";  // stomping
        stepDuration = 0.7f;
        stats = new GrowlStats();
    }

    public override void Move()
    {
        Chase(false);
    }
}


/// <summary>
/// LOW movement
/// VERY HIGH strength
/// </summary>
public class RockGolem : Monster
{
    public RockGolem()
    {
        symbol = "R";
        name = "Rock Golem";
        species = "golem";
        stepTransition = "in_out_elastic";  // stomping
        stepDuration = 0.7f;
        stats = new RockGolemStats();
    }

    public override void Move()
    {
        Chase(false);
    }
}


// SMART MOVEMENT MONSTERS


/// <summary>
/// LOW strength
/// MEDIUM movement
/// </summary>
public class DarkGnome : Monster
{
    public DarkGnome()
    {
        symbol = "O";
        name = "Dark Gnome";
        species = "gnome";
        stepTransition = "in_out_quad";  // walking
        stepDuration = 0.35f;
        stats = new DarkGnomeStats();
    }

    public override void Move()
    {
        Chase(true);
    }
}


/// <summary>
/// VERY HIGH movement
/// HIGH strength
/// </summary>
public class NightMare : Monster
{
    public NightMare()
    {
        symbol = "N";
        name = "Nightmare";
        species = "nightmare";
        stepTransition = "in_quart";  // gallop
        stepDuration = 0.3f;
        stats = new NightmareStats();
    }

    public override void Move()
    {
        Chase(true);
    }
}


/// <summary>
/// VERY HIGH movement
/// VERY HIGH strength
/// </summary>
public class LindWorm : Monster
{
    public LindWorm()
    {
        symbol = "Y";
        name = "Lindworm";
        species = "lindworm";
        stepTransition = "in_out_elastic";  // stomping
        stepDuration = 0.55f;
        stats = new LindWormStats();
    }

    public override void Move()
    {
        Chase(true);
    }
}


// GHOSTS


/// <summary>
/// RANDOM HIGH movement
/// MEDIUM strength
/// </summary>
public class WanderingShadow : Monster
{
    public WanderingShadow()
    {
        symbol = "S";
        name = "Wandering Shadow";
        species = "shadow";
        stepTransition = "linear";  // gliding
        stepDuration = 0.3f;
        stats = new WanderingShadowStats();

        blockedBy = new List<string>();  // ghosts don't care about walls nor traps
        cannotShareTileWith = new List<string>() {"monster", "player"};
        ignores.Add("wall");
    }

    public override void Move()
    {
        MoveRandomly();
    }
}


/// <summary>
/// DIRECT MEDIUM movement
/// LOW strength
/// </summary>
public class DepthsWisp : Monster
{
    public DepthsWisp()
    {
        symbol = "W";
        name = "Depths Wisp";
        species = "wisp";
        stepTransition = "linear";  // gliding
        stepDuration = 0.3f;
        stats = new DepthsWispStats();

        blockedBy = new List<string>();  // ghosts don't care about walls nor traps
        cannotShareTileWith = new List<string>() {"monster", "player"};
        ignores.Add("wall");
    }

    public override void Move()
    {
        Chase(false);
    }
}


/// <summary>
/// DIRECT MEDIUM movement
/// HIGH strength
/// </summary>
public class MountainDjinn : Monster
{
    public MountainDjinn()
    {
        symbol = "D";
        name = "Mountain Djinn";
        species = "djinn";
        stepTransition = "linear";  // gliding
        stepDuration = 0.3f;
        stats = new MountainDjinnStats();

        blockedBy = new List<string>();  // ghosts don't care about walls nor traps
        cannotShareTileWith = new List<string>() {"monster", "player"};
        ignores.Add("wall");
    }

    public override void Move()
    {
        Chase(false);
    }
}


// SPECIAL MONSTERS


/// <summary>
/// HIGH movement
/// LOW health
/// DOES NOT attack player
/// Chases pickables and makes them disappear
/// </summary>
public class Pixie : Monster
{
    public Pixie()
    {
        symbol = "P";
        name = "Pixie";
        species = "pixie";
        stepTransition = "in_out_quad";  // walking
        stepDuration = 0.35f;
        stats = new PixieStats();

        chases = "pickable";
    }

    /// <summary>
    /// Consumes pickables before calling the base method
    /// </summary>
    /// <param name="tile">Tile on which to act</param>
    public override void ActOnTile(Tile tile)
    {
        if (tile.HasToken("pickable"))
        {
            tile.DeleteToken(tile.GetToken("pickable"));
            actedOnTile = true;
        }
        base.ActOnTile(tile);
    }

    /// <summary>
    /// Special method for picking up objects, if no object left, move randomly
    /// </summary>
    public override void Move()
    {
        List<Vector2Int> targets = FindPossibleTargets(true);

        if (targets.Count > 0)
        {
            MoveTokenOrActOnTile(SelectPathToTarget(targets));
        }
        else
        {
            MoveRandomly();
        }
    }
}


/// <summary>
/// HIGH movement
/// Attacks player once and tries to escape
/// </summary>
public class RattleSnake : Monster
{
    public RattleSnake()
    {
        symbol = "V";
        name = "Rattlesnake";
        species = "rattlesnake";
        stepTransition = "linear";  // sliding
        stepDuration = 0.4f;
        stats = new RattleSnakeStats();
    }

    /// <summary>
    /// Checks if a Monster can retreat after an attack
    /// </summary>
    public override bool CanRetreat
    {
        get { return HasActed && token.steps < RemainingMoves; }
    }

    /// <summary>
    /// Special method for attack only if enough movements left to retreat
    /// </summary>
    public override void Move()
    {
        Vector2Int? target = FindTargetByPath(FindPossibleTargets(false));

        if (target == null)
        {
            MoveRandomly();
        }
        else if (DungeonLayout.AreNearby(GetPosition(), target.Value))
        {
            MoveTokenOrActOnTile(new List<Vector2Int>() {GetPosition()});
        }
        else
        {
            // only consider accesses if next to player and close enough to monster to retreat after attack
            List<Vector2Int> accesses = new List<Vector2Int>();
            foreach (Vector2Int access in FindClosestAccesses(target.Value))
            {
                int maxSteps = (RemainingMoves - token.steps) / UnityEngine.Random.Range(2, 5);
                if (DungeonLayout.AreNearby(access, target.Value)
                    && GetDungeon().CheckIfConnexion(GetPosition(), access, blockedBy, maxSteps))
                {
                    accesses.Add(access);
                }
            }

            if (accesses.Count == 0)
            {
                token.SkipMoves();
            }
            else
            {
                MoveTokenOrActOnTile(SelectPathToTarget(accesses));
            }
        }
    }
}


/// <summary>
/// HIGH movement
/// Hides, attacks players and tries to escape
/// </summary>
public class Penumbra : Monster
{
    // exclusive of penumbra
    public bool abilityActive = false;

    private PenumbraStats penumbraStats = new PenumbraStats();

    public Penumbra()
    {
        symbol = "A";
        name = "Penumbra";
        species = "penumbra";
        stepTransition = "in_out_quad";  // walking
        stepDuration = 0.35f;
        invisible = true;
        stats = penumbraStats;
    }

    /// <summary>
    /// Checks if a Monster can retreat after an attack. Remaining moves are set to 0 when it cannot reach any player
    /// with enough remaining moves to attack and retreat
    /// </summary>
    public override bool CanRetreat
    {
        get { return HasActed && token.steps < RemainingMoves; }
    }

    /// <summary>
    /// Determines if the Monster is hidden
    /// </summary>
    public override bool IsHidden
    {
        get { return abilityActive; }
    }

    /// <summary>
    /// Hides if there is a Player within reachable range
    /// </summary>
    /// <param name="steps">range within which the Player must be</param>
    /// <param name="position">position from which the steps should be counted</param>
    public void HideIfPlayerInRange(int steps, Vector2Int position)
    {
        foreach (Vector2Int playerPosition in GetDungeon().ScanTiles(new List<string>() {"player"}))
        {
            if (GetDungeon().CheckIfConnexion(position, playerPosition, blockedBy, steps))
            {
                Hide();
                return;
            }
        }
    }

    /// <summary>
    /// Hides the Monster
    /// </summary>
    public override void Hide()
    {
        token.SetAlpha(0);  // changes transparency
        abilityActive = true;
    }

    /// <summary>
    /// Unhides the Monster if all players are unreachable (no possible path to them)
    /// </summary>
    private void UnhideIfAllPlayersUnreachable()
    {
        foreach (Vector2Int playerPosition in GetDungeon().ScanTiles(new List<string>() {"player"}))
        {
            if (GetDungeon().FindShortestPath(GetPosition(), playerPosition, blockedBy).Count > 1)
            {
                return;
            }
        }
        Unhide();
    }

    /// <summary>
    /// Unhides the Monster
    /// </summary>
    public override void Unhide()
    {
        token.SetAlpha(1);  // changes transparency
        abilityActive = false;
    }

    /// <summary>
    /// Special method for hiding and attacking
    /// </summary>
    public override void Move()
    {
        UnhideIfAllPlayersUnreachable();
        Vector2Int? target = FindTargetByPath(FindPossibleTargets(false));

        if (target == null)
        {
            MoveRandomly();
        }
        else if (DungeonLayout.AreNearby(GetPosition(), target.Value))
        {
            MoveTokenOrActOnTile(new List<Vector2Int>() {GetPosition()});
        }
        else
        {
            List<Vector2Int> path = SelectPathToTarget(FindClosestAccesses(target.Value));

            int maxDist = Mathf.Max(0, RemainingMoves - stats.maxAttacks - penumbraStats.minRetreatDist);
            int distanceToTarget = DungeonLayout.GetDistance(GetPosition(), target.Value);
            // penumbra does not get too close to player. It ensures max attacks and retreat moves
            // if still far, will approach full movement
            if (path.Count > maxDist + 1 && distanceToTarget < maxDist * 2 + 1)
            {
                path = RemoveLandingConflicts(TrimPath(path, maxDist + 1));
            }

            MoveTokenOrActOnTile(path);
        }
    }
}


/// <summary>
/// Chases players and destroys walls if any on the way.
/// </summary>
public class ClawJaw : Monster
{
    // exclusive of ClawJaw
    private Vector2Int? digPosition = null;  // position of the wall to dig
    private float digFactor = 0.75f;  // the higher, the higher the chance of taking digging path if free available

    public ClawJaw()
    {
        symbol = "C";
        name = "Claw Jaw";
        species = "clawjaw";
        // values of blockedBy and cannotShareTileWith vary in FindTargetsByDistanceAndPath(), Move() and MoveAcrossWalls()
        stepTransition = "linear";  // gliding
        stepDuration = 0.4f;
        stats = new ClawJawStats();
    }

    /// <summary>
    /// Sets the values of cannotShareTileWith and blockedBy needed to move around walls
    /// </summary>
    private void SetBlockedByWalls()
    {
        blockedBy = new List<string>() {"wall", "player"};
        cannotShareTileWith = new List<string>() {"wall", "monster", "player"};
    }

    /// <summary>
    /// Sets the values of cannotShareTileWith and blockedBy needed to move across walls
    /// </summary>
    private void SetNotBlockedByWalls()
    {
        blockedBy = new List<string>() {"player"};
        cannotShareTileWith = new List<string>() {"monster", "player"};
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
                return token.steps <= RemainingMoves - 1;
            case "granite":
                return token.steps <= RemainingMoves - 3;
            case "quartz":
                return token.steps == 0;
            default:
                throw new ArgumentException("Invalid tokenSpecies " + tokenSpecies);
        }
    }

    /// <summary>
    /// Digs walls, if required. Afterward acts just as any other monster
    /// </summary>
    /// <param name="tile">Tile on which to act</param>
    public override void ActOnTile(Tile tile)
    {
        if (digPosition != null)
        {
            Tile tileToDig = GetDungeon().GetTile(digPosition.Value);
            digPosition = null;
            if (CanDig(tileToDig.GetToken("wall").species))
            {
                Dig(tileToDig);
                actedOnTile = true;
            }
        }

        SetBlockedByWalls();
        base.ActOnTile(tile);
    }

    /// <summary>
    /// Digging method for Clawjaw
    /// </summary>
    /// <param name="wallTile">Tile upon which the digging must be performed</param>
    private void Dig(Tile wallTile)
    {
        SolidToken wallToken = wallTile.GetToken("wall");

        switch (wallToken.species)
        {
            case "rock":
                token.steps += 1;
                break;
            case "granite":
                token.steps += 3;
                break;
            case "quartz":
                token.steps = RemainingMoves;
                break;
        }

        wallToken.ShowDigging();
        wallTile.DeleteToken(wallToken);
    }

    /// <summary>
    /// This method allows the Claw Jaw to chase a target going across walls and stopping
    /// when encountering one
    /// </summary>
    /// <param name="target">target position to reach</param>
    private void MoveAcrossWalls(Vector2Int target)
    {
        SetNotBlockedByWalls();
        List<Vector2Int> path = SelectPathToTarget(FindClosestAccesses(target));

        // trims the path until the first wall is found so monster will stop right in front of it
        digPosition = null;
        for (int i = 0; i < path.Count; i++)
        {
            if (GetDungeon().GetTile(path[i]).HasToken("wall"))
            {
                digPosition = path[i];
                path = TrimPath(path, i);
                break;
            }
        }

        MoveTokenOrActOnTile(path);
    }

    /// <summary>
    /// Special method for moving across walls
    /// </summary>
    public override void Move()
    {
        // two possible targets, one by distance and the other by path
        SetBlockedByWalls();
        List<Vector2Int> targets = FindPossibleTargets(false);
        Vector2Int? targetDist = FindTargetByDistance(targets);
        Vector2Int? targetPath = FindTargetByPath(targets);

        if (targetDist == null)
        {
            token.SkipMoves();
        }
        else if (DungeonLayout.AreNearby(GetPosition(), targetDist.Value))
        {
            MoveTokenOrActOnTile(new List<Vector2Int>() {GetPosition()});
        }
        else if (targetPath == null)
        {
            MoveAcrossWalls(targetDist.Value);
        }
        else
        {
            List<Vector2Int> path = SelectPathToTarget(FindClosestAccesses(targetPath.Value));

            // if path too long, will go across walls
            if (path.Count * digFactor > DungeonLayout.GetDistance(GetPosition(), targetDist.Value))
            {
                MoveAcrossWalls(targetDist.Value);
            }
            else
            {
                MoveTokenOrActOnTile(path);
            }
        }
    }
}
