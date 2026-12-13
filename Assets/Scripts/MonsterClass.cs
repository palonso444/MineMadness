using System.Collections.Generic;
using UnityEngine;


public abstract class Monster : Character
{
    public static List<Character> data = new List<Character>();

    public MonsterStats stats;
    public string chases = "player";
    public bool actedOnTile = false;

    /// <summary>
    /// Checks if all monsters are dead
    /// </summary>
    /// <returns>true if all are dead, false otherwise</returns>
    public static bool AllDead()
    {
        return CheckIfAllDead(data);
    }

    /// <summary>
    /// Resets values of all monsters
    /// </summary>
    public static void ResetValues()
    {
        foreach (Monster monster in data)
        {
            if (monster.state == "in_game")
            {
                monster.actedOnTile = false;
                monster.stats.remainingAttacks = monster.stats.maxAttacks;
                monster.RemainingMoves = monster.stats.moves;
            }
        }
    }

    public Monster()
    {
        kind = "monster";
        blockedBy = new List<string>() {"wall", "player", "trap"};
        cannotShareTileWith = new List<string>() {"wall", "monster", "player", "trap"};
        ignores = new List<string>() {"pickable", "light", "treasure"};  // token kind or token species
        invisible = false;

        // placeholder needed for GameManager.UpdateInventoryInterface(). Must not be updated!
        inventory = new Dictionary<string, int>()
        {
            {"jerky", 0},
            {"coffee", 0},
            {"tobacco", 0},
            {"whisky", 0},
            {"talisman", 0}
        };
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
    /// Abstract method defining the movement pattern of the monster
    /// </summary>
    public abstract void Move();

    /// <summary>
    /// Sets up the character when it first enters the game
    /// </summary>
    /// <param name="game">current GameManager</param>
    public override void SetupCharacter(GameManager game)
    {
        base.SetupCharacter(game);
        stats.remainingAttacks = 0;
    }

    /// <summary>
    /// Checks if a Monster has performed an action this turn (attack, dig, pick object, etc.)
    /// </summary>
    public bool HasActed
    {
        get { return actedOnTile; }
    }

    /// <summary>
    /// Placeholder, most monsters are not able to dig
    /// </summary>
    /// <param name="tokenSpecies">species of the wall</param>
    /// <returns>false</returns>
    public override bool CanDig(string tokenSpecies)
    {
        return false;
    }

    /// <summary>
    /// Determines if a monster can fight a specific token kind
    /// </summary>
    /// <param name="tokenKind">kind of the opponent</param>
    /// <returns>true if the Monster can fight, false otherwise</returns>
    public bool CanFight(string tokenKind)
    {
        if (RemainingMoves <= 0 || stats.remainingAttacks <= 0)
        {
            return false;
        }

        foreach (Vector2Int position in GetDungeon().GetNearbyPositions(GetPosition()))
        {
            if (GetDungeon().GetTile(position).HasToken(tokenKind))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Checks if a Monster can retreat after an attack
    /// </summary>
    public virtual bool CanRetreat
    {
        get { return false; }
    }

    /// <summary>
    /// Determines if the Monster can dodge depending on its dodging ability and the nearby spaces. The result is random
    /// </summary>
    /// <returns>true if the Monster is able to dodge, false otherwise</returns>
    public bool CheckIfDodges()
    {
        List<Vector2Int> nearbySpaces = GetDungeon().GetNearbySpaces(GetPosition(), cannotShareTileWith);
        return Random.Range(1, 11) + (4 - nearbySpaces.Count) <= stats.dodgingAbility;
    }

    /// <summary>
    /// Handles the logic dictating if a Monster should move to a new Tile or act on the current Tile
    /// </summary>
    /// <param name="path">path to target</param>
    protected void MoveTokenOrActOnTile(List<Vector2Int> path)
    {
        if (path.Count == 1)
        {
            ActOnTile(token.GetCurrentTile());
            if (CanRetreat)
            {
                Retreat();
            }
            else
            {
                token.SkipMoves();  // if monster is blocked, this triggers next monster
            }
        }
        else
        {
            token.Slide(path, token.OnMoveCompleted);
        }
    }

    /// <summary>
    /// Manages behavior of Monsters upon landing (or staying) on a Tile
    /// </summary>
    /// <param name="tile">Tile where behavior happens</param>
    public override void ActOnTile(Tile tile)
    {
        if (CanFight("player"))
        {
            AttackPlayers();
            actedOnTile = true;
        }
    }

    /// <summary>
    /// Retreats (to be called after attack)
    /// </summary>
    public void Retreat()
    {
        Vector2Int? target = FindIsolatedTarget(RemainingMoves - token.steps, chases, new List<string>() {"wall"});
        List<Vector2Int> path = GetPathToTarget(target);

        if (path.Count > 1)  // if all players dead, no path
        {
            token.Slide(path, ((MonsterToken)token).OnRetreatCompleted);
        }
        else  // if it cannot retreat will stay in place
        {
            token.SkipMoves();
        }
    }

    /// <summary>
    /// Manages attack of monsters to surrounding players
    /// </summary>
    private void AttackPlayers()
    {
        stats.remainingAttacks = Mathf.Min(stats.remainingAttacks, RemainingMoves - token.steps);

        int attacks = stats.remainingAttacks;
        for (int i = 0; i < attacks; i++)
        {
            List<Tile> surroundingPlayerTiles = new List<Tile>();
            foreach (Vector2Int position in GetDungeon().GetNearbyPositions(GetPosition()))
            {
                Tile tile = GetDungeon().GetTile(position);
                if (tile.HasToken("player"))
                {
                    surroundingPlayerTiles.Add(tile);
                }
            }

            if (surroundingPlayerTiles.Count == 0)
            {
                break;
            }

            FightOnTile(surroundingPlayerTiles[Random.Range(0, surroundingPlayerTiles.Count)]);
            stats.remainingAttacks -= 1;
            token.steps += 1;
        }
    }

    /// <summary>
    /// Specific fighting method for monsters
    /// </summary>
    /// <param name="opponentTile">Tile where opponent is located</param>
    public void FightOnTile(Tile opponentTile)
    {
        Character opponent = opponentTile.GetToken("player").character;
        FightOpponent(opponent);
        opponent.token.UpdateHealthBar();

        if (opponent.GetStats().health <= 0)
        {
            opponent.KillCharacter(opponentTile);
        }
    }

    /// <summary>
    /// Finds the free positions that the Monster can reach within a range of steps
    /// </summary>
    /// <param name="maxSteps">max number of steps from the position of the token</param>
    /// <returns>list of positions</returns>
    private List<Vector2Int> FindReachableFreePositions(int maxSteps)
    {
        HashSet<Vector2Int> freePositions = GetDungeon().ScanTiles(cannotShareTileWith, true);
        List<Vector2Int> reachableFreePositions = new List<Vector2Int>();

        foreach (Vector2Int position in GetDungeon().GetRange(GetPosition(), maxSteps))
        {
            if (freePositions.Contains(position)
                && GetDungeon().CheckIfConnexion(GetPosition(), position, blockedBy, maxSteps))
            {
                reachableFreePositions.Add(position);
            }
        }

        return reachableFreePositions;
    }

    /// <summary>
    /// Finds a random free position within a range of steps
    /// </summary>
    /// <param name="maxSteps">max number of steps from the position of the token to the found target</param>
    /// <returns>random free position in range (if any), otherwise null</returns>
    public Vector2Int? FindRandomTarget(int maxSteps)
    {
        List<Vector2Int> positions = FindReachableFreePositions(maxSteps);

        if (positions.Count == 0)
        {
            return null;
        }
        return positions[Random.Range(0, positions.Count)];
    }

    /// <summary>
    /// Finds a free position as far as possible, within the specified number of steps,
    /// from the token kind specified in exclude
    /// </summary>
    /// <param name="steps">max number of steps from the position of the token to the found target</param>
    /// <param name="exclude">token kind to avoid</param>
    /// <param name="excludeBlockedBy">token kinds that block the characters to avoid</param>
    /// <returns>free position in range (if any), otherwise null</returns>
    private Vector2Int? FindIsolatedTarget(int steps, string exclude, List<string> excludeBlockedBy)
    {
        List<Vector2Int> reachableFreePositions = FindReachableFreePositions(steps);

        if (reachableFreePositions.Count == 0)
        {
            return null;  // exit here so no need of useless expensive computation
        }

        // all positions to avoid are considered, not only the ones in range
        List<Vector2Int> positionsToAvoid = new List<Vector2Int>();
        foreach (Vector2Int position in GetDungeon().ScanTiles(new List<string>() {exclude}))
        {
            if (GetDungeon().FindShortestPath(GetPosition(), position, excludeBlockedBy).Count > 1)
            {
                positionsToAvoid.Add(position);
            }
        }

        if (positionsToAvoid.Count == 0)
        {
            return null;
        }

        // suitable positions have the max mean distance and the min variance (equally far from all positions to avoid).
        // The number of positions to avoid is always the same, so there is no need to divide by it to compare them
        List<Vector2Int> bestPositions = new List<Vector2Int>();
        int bestSum = 0;
        int bestVariance = 0;

        foreach (Vector2Int freePosition in reachableFreePositions)
        {
            int sum = 0;
            int sumOfSquares = 0;
            foreach (Vector2Int positionToAvoid in positionsToAvoid)
            {
                int distance = GetDungeon().FindShortestPath(freePosition, positionToAvoid, excludeBlockedBy).Count;
                sum += distance;
                sumOfSquares += distance * distance;
            }
            int variance = positionsToAvoid.Count * sumOfSquares - sum * sum;

            if (bestPositions.Count == 0 || sum > bestSum || (sum == bestSum && variance < bestVariance))
            {
                bestPositions.Clear();
                bestSum = sum;
                bestVariance = variance;
            }
            if (sum == bestSum && variance == bestVariance)
            {
                bestPositions.Add(freePosition);
            }
        }

        return bestPositions[Random.Range(0, bestPositions.Count)];
    }

    /// <summary>
    /// Generates a path aiming directly to a target from the position of the Monster
    /// </summary>
    /// <param name="target">target position</param>
    /// <returns>path to the target. If target is null or unreachable, returns only the current position</returns>
    public List<Vector2Int> GetPathToTarget(Vector2Int? target)
    {
        if (target == null)
        {
            return new List<Vector2Int>() {GetPosition()};
        }

        return GetDungeon().FindShortestPath(GetPosition(), target.Value, blockedBy);
    }

    /// <summary>
    /// Returns the positions of all possible targets in the dungeon
    /// </summary>
    /// <param name="free">states if target must be in a free tile (not shared with the token kinds of
    /// cannotShareTileWith)</param>
    /// <returns>list with target coordinates</returns>
    protected List<Vector2Int> FindPossibleTargets(bool free)
    {
        List<Vector2Int> targets = new List<Vector2Int>();

        foreach (Vector2Int position in GetDungeon().ScanTiles(new List<string>() {chases}))
        {
            Tile tile = GetDungeon().GetTile(position);

            if (free && tile.HasAnyToken(cannotShareTileWith))
            {
                continue;
            }
            if (!tile.GetToken(chases).IsHidden)
            {
                targets.Add(position);
            }
        }

        return targets;
    }

    /// <summary>
    /// Returns the position of the closest target by straight distance
    /// </summary>
    /// <param name="targets">candidate target positions to evaluate</param>
    /// <returns>coordinates of the position of the target. Null if there is no valid target</returns>
    protected Vector2Int? FindTargetByDistance(List<Vector2Int> targets)
    {
        Vector2Int? closestTarget = null;
        int shortestDistance = int.MaxValue;

        foreach (Vector2Int target in targets)
        {
            int distance = DungeonLayout.GetDistance(GetPosition(), target);
            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                closestTarget = target;
            }
        }

        return closestTarget;
    }

    /// <summary>
    /// Returns the position of the closest target by path length (it considers blocking obstacles)
    /// </summary>
    /// <param name="targets">candidate target positions to evaluate</param>
    /// <returns>coordinates of the position of the target. Null if there is no accessible target</returns>
    protected Vector2Int? FindTargetByPath(List<Vector2Int> targets)
    {
        Vector2Int? closestTarget = null;
        int shortestLength = int.MaxValue;

        foreach (Vector2Int target in targets)
        {
            int length = GetDungeon().FindShortestPath(GetPosition(), target, blockedBy).Count;
            if (length > 1 && length < shortestLength)
            {
                shortestLength = length;
                closestTarget = target;
            }
        }

        return closestTarget;
    }

    /// <summary>
    /// Returns the positions of the free tiles (without any token kind of cannotShareTileWith) closest to the target
    /// </summary>
    /// <param name="target">coordinates of the target</param>
    /// <returns>list with the coordinates of the closest accesses, empty if there is no access</returns>
    protected List<Vector2Int> FindClosestAccesses(Vector2Int target)
    {
        List<Vector2Int> accesses = new List<Vector2Int>();
        int shortestLength = int.MaxValue;
        int lengthToTarget = GetDungeon().FindShortestPath(GetPosition(), target, blockedBy).Count;

        foreach (Vector2Int position in GetDungeon().ScanTiles(cannotShareTileWith, true))
        {
            // only considered access candidates with valid paths to target
            // of equal or shorter length than from the position of the token to target
            int length = GetDungeon().FindShortestPath(target, position, blockedBy).Count;
            if (length <= 1 || length > lengthToTarget || length > shortestLength)
            {
                continue;
            }

            // exclude inaccessible access candidates from current position
            if (GetDungeon().FindShortestPath(GetPosition(), position, blockedBy).Count <= 1)
            {
                continue;
            }

            if (length < shortestLength)
            {
                shortestLength = length;
                accesses.Clear();
            }
            accesses.Add(position);
        }

        return accesses;
    }

    /// <summary>
    /// Finds the best path to a target position
    /// </summary>
    /// <param name="accesses">coordinates of the closest accesses to target position</param>
    /// <param name="directToTarget">position of the target (optional). If passed, only path that brings the Character
    /// closer to the target is returned (only steps reducing distance allowed). Otherwise, the entire path is
    /// returned</param>
    /// <returns>path to target (if any), otherwise only the current position</returns>
    protected List<Vector2Int> SelectPathToTarget(List<Vector2Int> accesses, Vector2Int? directToTarget = null)
    {
        List<Vector2Int> path = new List<Vector2Int>() {GetPosition()};

        foreach (Vector2Int access in accesses)
        {
            List<Vector2Int> pathToAccess = GetDungeon().FindShortestPath(GetPosition(), access, blockedBy);
            if (pathToAccess.Count > 1 && (path.Count == 1 || pathToAccess.Count < path.Count))
            {
                path = pathToAccess;
            }
        }

        if (path.Count == 1)
        {
            return path;
        }

        if (directToTarget != null)
        {
            int maxDistance = DungeonLayout.GetDistance(GetPosition(), directToTarget.Value);
            for (int i = 1; i < path.Count; i++)
            {
                int currentDistance = DungeonLayout.GetDistance(path[i], directToTarget.Value);
                if (currentDistance > maxDistance)
                {
                    path = TrimPath(path, i);
                    break;
                }
                maxDistance = currentDistance;
            }
        }

        path = TrimPath(path, RemainingMoves + 1);  // first position is the current position
        return RemoveLandingConflicts(path);
    }

    /// <summary>
    /// Trims a path if it is longer than the specified length
    /// </summary>
    /// <param name="path">path to trim</param>
    /// <param name="maxLength">maximum number of positions of the path</param>
    /// <returns>trimmed path</returns>
    protected List<Vector2Int> TrimPath(List<Vector2Int> path, int maxLength)
    {
        return path.GetRange(0, Mathf.Min(path.Count, maxLength));
    }

    /// <summary>
    /// Removes positions starting from the end of the path where Monster cannot land until a suitable position is found
    /// </summary>
    /// <param name="path">path to check</param>
    /// <returns>trimmed path</returns>
    protected List<Vector2Int> RemoveLandingConflicts(List<Vector2Int> path)
    {
        while (path.Count > 1 && GetDungeon().GetTile(path[path.Count - 1]).HasAnyToken(cannotShareTileWith))
        {
            path.RemoveAt(path.Count - 1);
        }

        return path;
    }

    ///////////////////////////////////////////////////////////////////////////////////////////////////////////
    //                                   PRE-DEFINED MONSTER MOVEMENT PATTERNS                               //
    ///////////////////////////////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Moves randomly, does not chase anything
    /// </summary>
    protected void MoveRandomly()
    {
        int maxSteps = (int)(RemainingMoves * stats.randomMotility);
        MoveTokenOrActOnTile(GetPathToTarget(FindRandomTarget(maxSteps)));
    }

    /// <summary>
    /// Chases whatever token kind has in Monster.chases
    /// </summary>
    /// <param name="smart">if true, it goes around obstacles in a smart way. Otherwise it never moves away from target,
    /// so it gets blocked by walls if cannot move forward</param>
    protected void Chase(bool smart)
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
            List<Vector2Int> accesses = FindClosestAccesses(target.Value);
            if (smart)
            {
                MoveTokenOrActOnTile(SelectPathToTarget(accesses));
            }
            else
            {
                MoveTokenOrActOnTile(SelectPathToTarget(accesses, target));
            }
        }
    }
}
