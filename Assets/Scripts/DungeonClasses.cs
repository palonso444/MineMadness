using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;


/// <summary>
/// Class defining the board of the game. The level is determined by the GameManager class. The rest of
/// features are determined by DungeonStats. All positions are Vector2Int(row, column), being (0, 0) the upper left
/// corner. Each Tile measures 1 x 1 units
/// </summary>
public class DungeonLayout : MonoBehaviour, IDragHandler
{
    private static Vector2Int[] directions =
    {
        new Vector2Int(-1, 0),  // up
        new Vector2Int(1, 0),  // down
        new Vector2Int(0, -1),  // left
        new Vector2Int(0, 1)  // right
    };

    [Header("Darkness")]
    public DarknessManager dm;

    [Header("Camera")]
    public float visibleTiles = 8.2f;  // minimum number of tiles that fit in the board area of the screen

    [Header("Solid tokens")]
    public Tile tilePrefab;
    public GameObject playerTokenPrefab;
    public GameObject monsterTokenPrefab;
    public GameObject sceneryTokenPrefab;
    public GameObject wallTokenPrefab;
    public GameObject torchTokenPrefab;

    [Header("Fading tokens")]
    public GameObject damageTokenPrefab;
    public GameObject diggingTokenPrefab;
    public GameObject explosionTokenPrefab;
    public GameObject effectTokenPrefab;

    [HideInInspector] public GameManager game;
    [HideInInspector] public int rows;
    [HideInInspector] public int cols;
    [HideInInspector] public int totalGems;
    [HideInInspector] public CharacterToken movingToken;  // CharacterTokens are not associated to any Tile while sliding

    public DungeonStats stats;
    public Blueprint blueprint;

    private Dictionary<Vector2Int, Tile> tilesDict = new Dictionary<Vector2Int, Tile>();
    private List<DamageToken> damageTokens = new List<DamageToken>();  // damage tokens currently shown in the dungeon
    private Camera mainCamera;

    /// <summary>
    /// Initializes the dungeon. Must be called right after instantiating it
    /// </summary>
    /// <param name="game">current GameManager</param>
    /// <param name="blueprint">blueprint of the dungeon (if game is loaded). If null, a random one is generated</param>
    /// <param name="torchesDict">torches of the dungeon (if game is loaded). If null, they are randomly placed</param>
    public void Setup(GameManager game, Blueprint blueprint, Dictionary<Vector2Int, List<Vector2Int>> torchesDict)
    {
        this.game = game;
        stats = new DungeonStats(game.level);
        rows = stats.Size;
        cols = stats.Size;
        totalGems = stats.GemNumber;
        dm.torchesDict = torchesDict;

        if (blueprint == null)
        {
            blueprint = GenerateBlueprint(rows, cols);
        }
        this.blueprint = blueprint;
    }

    /// <summary>
    /// Places items on the blueprint depending on the stats of the dungeon
    /// </summary>
    /// <param name="yAxis">length of y axis of the blueprint</param>
    /// <param name="xAxis">length of x axis of the blueprint</param>
    /// <returns>complete blueprint of the dungeon</returns>
    private Blueprint GenerateBlueprint(int yAxis, int xAxis)
    {
        Blueprint newBlueprint = new Blueprint(yAxis, xAxis);

        List<string> playerSymbols;
        if (game.level == 1 || game.advancedStart)
        {
            playerSymbols = new List<string>() {"%", "?", "&"};
        }
        else
        {
            playerSymbols = Player.GetAlivePlayerSymbols();
        }

        newBlueprint.PlaceItemsAsGroup(playerSymbols, 1);
        newBlueprint.PlaceItems(" ", 1);
        newBlueprint.PlaceItems("o", stats.GemNumber);
        newBlueprint.PlaceItems("t", stats.GetTalismanNumber());
        newBlueprint.PlaceItems("d", stats.GetDynamiteNumber());
        newBlueprint.PlaceItems("h", stats.GetPowderNumber());

        // ADD HERE ELEMENTS TO TEST
        // newBlueprint.PlaceItems("!", 10);

        // COMMENT THE FOLLOWING LINES TO AVOID PLACING STUFF TO THE DUNGEON
        // place everything but walls
        Dictionary<string, float> nonWallFrequencies = stats.LevelProgression()["non_walls"];
        foreach (string item in nonWallFrequencies.Keys)
        {
            newBlueprint.PlaceItems(item, (int)(nonWallFrequencies[item] * newBlueprint.area));
        }

        // place walls on top of pickables except jerkys, shovels and weapons
        Dictionary<string, float> wallFrequencies = stats.LevelProgression()["walls"];
        Dictionary<string, int> numbersOfWalls = new Dictionary<string, int>();
        foreach (string wall in wallFrequencies.Keys)
        {
            numbersOfWalls[wall] = (int)(wallFrequencies[wall] * newBlueprint.area);
        }
        Dictionary<string, int> placedWalls = newBlueprint.PlaceItemsOnTopShuffled(
            numbersOfWalls, "pickable", new List<string>() {"j", "p", "x"});

        // place remaining walls as usual
        foreach (string wall in numbersOfWalls.Keys)
        {
            newBlueprint.PlaceItems(wall, numbersOfWalls[wall] - placedWalls[wall]);
        }

        return newBlueprint;
    }

    /// <summary>
    /// Transforms the blueprint into a fully fledged level
    /// </summary>
    public void BuildLevel()
    {
        SetTiles();
        PlaceTokens();
        dm.PlaceTorches(0.5f);  // must be called here to properly save torch positions in MineMadnessApp.GetGameState()
        SetupCamera();
    }

    /// <summary>
    /// Creates the Tiles and prepares the floor of the dungeon, placing the exit
    /// </summary>
    private void SetTiles()
    {
        for (int y = 0; y < blueprint.yAxis; y++)
        {
            for (int x = 0; x < blueprint.xAxis; x++)
            {
                Vector2Int position = new Vector2Int(y, x);
                string kind = blueprint.HasItem(position, " ") ? "exit" : "floor";

                Tile tile = Instantiate(tilePrefab, new Vector3(x, -y, 0), Quaternion.identity, transform);
                tile.Setup(position, kind, this);
                tilesDict[position] = tile;
            }
        }
    }

    /// <summary>
    /// Places the tokens according to the blueprint and sets up their characters (if any)
    /// </summary>
    private void PlaceTokens()
    {
        foreach (Tile tile in tilesDict.Values)
        {
            Dictionary<string, string> items = blueprint.GetPosition(tile.position);

            if (items["player"] != null)
            {
                Player player = GetPlayer(items["player"]);
                tile.PlaceItem("player", player.species, player);
            }
            if (items["monster"] != null)
            {
                Monster monster = CreateMonster(items["monster"]);
                monster.SetupCharacter(game);
                tile.PlaceItem("monster", monster.species, monster);
            }
            if (items["pickable"] != null)
            {
                tile.PlaceItem("pickable", GetPickableSpecies(items["pickable"]));
            }
            if (items["treasure"] != null)
            {
                tile.PlaceItem("treasure", "gem");
            }
            if (items["wall"] != null)
            {
                tile.PlaceItem("wall", GetWallSpecies(items["wall"]));
            }
            if (items["trap"] != null)
            {
                tile.PlaceItem("trap", "trap", new Trap(game));
            }

            tile.TrapChecked = tile.HasToken("player");
        }
    }

    /// <summary>
    /// Creates a new Player (if first level) or prepares the existing one for the new level
    /// </summary>
    /// <param name="symbol">symbol of the Player in the blueprint</param>
    /// <returns>the Player</returns>
    private Player GetPlayer(string symbol)
    {
        Player player;

        if (game.level == 1 || game.advancedStart)
        {
            switch (symbol)
            {
                case "%":
                    player = new Sawyer();
                    break;
                case "?":
                    player = new Hawkins();
                    break;
                case "&":
                    player = new CrusherJane();
                    break;
                default:
                    throw new System.ArgumentException("Invalid player symbol " + symbol);
            }
            player.SetupCharacter(game);
        }
        else
        {
            player = (Player)Player.data.Find(character => character.symbol == symbol);
            player.RemoveAllEffects();
            player.SetupForNewLevel();
            player.Recover();
        }

        return player;
    }

    /// <summary>
    /// Creates a new Monster
    /// </summary>
    /// <param name="symbol">symbol of the Monster in the blueprint</param>
    /// <returns>the Monster</returns>
    private Monster CreateMonster(string symbol)
    {
        switch (symbol)
        {
            case "K":
                return new Kobold();
            case "L":
                return new BlindLizard();
            case "B":
                return new BlackDeath();
            case "H":
                return new CaveHound();
            case "G":
                return new Growl();
            case "R":
                return new RockGolem();
            case "O":
                return new DarkGnome();
            case "N":
                return new NightMare();
            case "Y":
                return new LindWorm();
            case "S":
                return new WanderingShadow();
            case "W":
                return new DepthsWisp();
            case "D":
                return new MountainDjinn();
            case "P":
                return new Pixie();
            case "V":
                return new RattleSnake();
            case "A":
                return new Penumbra();
            case "C":
                return new ClawJaw();
            default:
                throw new System.ArgumentException("Invalid monster symbol " + symbol);
        }
    }

    /// <summary>
    /// Returns the species of a pickable object
    /// </summary>
    /// <param name="symbol">symbol of the object in the blueprint</param>
    /// <returns>species of the object</returns>
    private string GetPickableSpecies(string symbol)
    {
        switch (symbol)
        {
            case "p":
                return "shovel";
            case "x":
                return "weapon";
            case "j":
                return "jerky";
            case "c":
                return "coffee";
            case "l":
                return "tobacco";
            case "w":
                return "whisky";
            case "t":
                return "talisman";
            case "h":
                return "powder";
            case "d":
                return "dynamite";
            default:
                throw new System.ArgumentException("Invalid pickable symbol " + symbol);
        }
    }

    /// <summary>
    /// Returns the species of a wall
    /// </summary>
    /// <param name="symbol">symbol of the wall in the blueprint</param>
    /// <returns>species of the wall</returns>
    private string GetWallSpecies(string symbol)
    {
        switch (symbol)
        {
            case "#":
                return "rock";
            case "{":
                return "granite";
            case "*":
                return "quartz";
            default:
                throw new System.ArgumentException("Invalid wall symbol " + symbol);
        }
    }

    /// <summary>
    /// Adjusts the size of the camera and places it at the upper left corner of the dungeon
    /// </summary>
    private void SetupCamera()
    {
        mainCamera = Camera.main;
        mainCamera.orthographicSize = Mathf.Max(visibleTiles, visibleTiles / mainCamera.aspect) / 2;
        MoveCamera(new Vector3(0, 0, mainCamera.transform.position.z));
    }

    /// <summary>
    /// Called by the EventSystem when the player drags over the Tiles. Scrolls the dungeon
    /// </summary>
    /// <param name="eventData">data of the drag movement</param>
    public void OnDrag(PointerEventData eventData)
    {
        float unitsPerPixel = mainCamera.orthographicSize * 2 / mainCamera.pixelHeight;
        Vector3 movement = eventData.delta * unitsPerPixel;
        MoveCamera(mainCamera.transform.position - movement);
    }

    /// <summary>
    /// Moves the camera without going beyond the limits of the dungeon
    /// </summary>
    /// <param name="position">position where to move the camera</param>
    private void MoveCamera(Vector3 position)
    {
        float halfHeight = mainCamera.orthographicSize;
        float halfWidth = halfHeight * mainCamera.aspect;

        // tiles are centered on their position, so the dungeon starts half a tile before the position of the first one
        position.x = ClampCameraAxis(position.x, -0.5f, cols - 0.5f, halfWidth);
        position.y = ClampCameraAxis(position.y, 0.5f - rows, 0.5f, halfHeight);
        mainCamera.transform.position = position;
    }

    /// <summary>
    /// Limits the position of the camera in one axis. If the whole dungeon fits in the screen, it is centered
    /// </summary>
    /// <param name="value">desired position of the camera</param>
    /// <param name="min">start of the dungeon</param>
    /// <param name="max">end of the dungeon</param>
    /// <param name="halfSize">half of the size of the area shown by the camera</param>
    /// <returns>position of the camera within limits</returns>
    private float ClampCameraAxis(float value, float min, float max, float halfSize)
    {
        if (max - min <= halfSize * 2)
        {
            return (min + max) / 2;
        }
        return Mathf.Clamp(value, min + halfSize, max - halfSize);
    }

    /// <summary>
    /// Stops all events running in the background
    /// </summary>
    public void UnscheduleAllEvents()
    {
        dm.DisableFlickering();

        foreach (Tile tile in tilesDict.Values)
        {
            if (tile.HasToken("monster"))
            {
                tile.GetToken("monster").ClearEndedEffectsQueue();
            }
            else if (tile.HasToken("player"))
            {
                tile.GetToken("player").ClearEndedEffectsQueue();
            }
        }
    }

    /// <summary>
    /// Hides the penumbras throughout the dungeon (if any), if they have a Player within reachable range
    /// </summary>
    public void HidePenumbras()
    {
        foreach (Tile tile in tilesDict.Values)
        {
            if (tile.HasToken("monster", "penumbra"))
            {
                Penumbra penumbra = (Penumbra)tile.GetToken("monster").character;
                penumbra.HideIfPlayerInRange(penumbra.stats.moves, tile.position);  // remaining moves not yet established
            }
        }
    }

    /// <summary>
    /// Shows a DamageToken
    /// </summary>
    /// <param name="tokenPosition">position on the screen of the damaged Token</param>
    public void ShowDamage(Vector3 tokenPosition)
    {
        GameObject tokenObject = Instantiate(damageTokenPrefab, tokenPosition, Quaternion.identity, transform);
        DamageToken damageToken = tokenObject.AddComponent<DamageToken>();
        damageTokens.Add(damageToken);
        damageToken.Setup(this);
    }

    /// <summary>
    /// Forgets a DamageToken. When all DamageTokens in the dungeon are out, checks if game over
    /// </summary>
    /// <param name="damageToken">DamageToken to remove</param>
    public void RemoveDamageToken(DamageToken damageToken)
    {
        damageTokens.Remove(damageToken);
        if (damageTokens.Count == 0 && game.Turn != GameManager.NoTurn)
        {
            game.FinishGameOrFinishLevel();
        }
    }

    /// <summary>
    /// Shows a DiggingToken
    /// </summary>
    /// <param name="tokenPosition">position on the screen of the dug wall</param>
    public void ShowDigging(Vector3 tokenPosition)
    {
        GameObject tokenObject = Instantiate(diggingTokenPrefab, tokenPosition, Quaternion.identity, transform);
        tokenObject.AddComponent<DiggingToken>().Setup();
    }

    /// <summary>
    /// Shows an ExplosionToken
    /// </summary>
    /// <param name="tokenPosition">position on the screen of the explosion</param>
    public void ShowExplosion(Vector3 tokenPosition)
    {
        GameObject tokenObject = Instantiate(explosionTokenPrefab, tokenPosition, Quaternion.identity, transform);
        tokenObject.AddComponent<ExplosionToken>().Setup(MineMadnessApp.instance.flickeringTorchesOn);
    }

    /// <summary>
    /// Shows an EffectToken
    /// </summary>
    /// <param name="solidToken">Token on which the effect is shown</param>
    /// <param name="effect">name of the effect</param>
    /// <param name="effectEnds">specifies if the effect ends (red) or begins (green)</param>
    public void ShowEffect(SolidToken solidToken, string effect, bool effectEnds)
    {
        GameObject tokenObject = Instantiate(effectTokenPrefab, solidToken.transform.position, Quaternion.identity,
                                             transform);
        tokenObject.AddComponent<EffectToken>().Setup(effect, solidToken, effectEnds);
    }

    /// <summary>
    /// Returns the distance (in number of steps) between 2 positions of the dungeon
    /// </summary>
    /// <param name="position1">first position</param>
    /// <param name="position2">second position</param>
    /// <returns>distance between the two positions</returns>
    public static int GetDistance(Vector2Int position1, Vector2Int position2)
    {
        return Mathf.Abs(position1.x - position2.x) + Mathf.Abs(position1.y - position2.y);
    }

    /// <summary>
    /// Returns the relative position between the position and the targetPosition
    /// </summary>
    /// <param name="position">position of reference</param>
    /// <param name="targetPosition">position whose relative position must be calculated</param>
    /// <returns>relative position. Examples: (-1, 0) -> up, (1, 0) -> down, (0, -1) -> left, (0, 1) -> right</returns>
    public static Vector2Int GetRelativePosition(Vector2Int position, Vector2Int targetPosition)
    {
        return targetPosition - position;
    }

    /// <summary>
    /// Checks if two positions in the dungeon are next to each other
    /// </summary>
    /// <param name="position1">first position</param>
    /// <param name="position2">second position</param>
    /// <returns>true if they are nearby, false otherwise</returns>
    public static bool AreNearby(Vector2Int position1, Vector2Int position2)
    {
        return GetDistance(position1, position2) == 1;
    }

    /// <summary>
    /// Checks if two positions of the DungeonLayout are connected or there are obstacles on the way that makes
    /// one inaccessible from the other in the given number of steps
    /// </summary>
    /// <param name="position1">coordinates of the first position</param>
    /// <param name="position2">coordinates of the second position</param>
    /// <param name="obstaclesKinds">token kinds of the obstacles to consider</param>
    /// <param name="numOfSteps">maximum number of steps</param>
    /// <returns>true if there is a connexion, false otherwise</returns>
    public bool CheckIfConnexion(Vector2Int position1, Vector2Int position2, List<string> obstaclesKinds,
                                 int numOfSteps)
    {
        List<Vector2Int> path = FindShortestPath(position1, position2, obstaclesKinds);
        // +1 added to steps as first position of the path is position1, does not count
        return path.Count > 1 && path.Count <= numOfSteps + 1;
    }

    /// <summary>
    /// Returns the tile at the specified coordinates
    /// </summary>
    /// <param name="position">coordinates of the tile</param>
    /// <returns>tile at the specified coordinates</returns>
    public Tile GetTile(Vector2Int position)
    {
        return tilesDict[position];
    }

    /// <summary>
    /// Returns the nearby positions of the specified position
    /// </summary>
    /// <param name="position">coordinates of the position</param>
    /// <returns>list of nearby positions</returns>
    public List<Vector2Int> GetNearbyPositions(Vector2Int position)
    {
        List<Vector2Int> nearbyPositions = new List<Vector2Int>();

        foreach (Vector2Int direction in directions)
        {
            if (CheckWithinLimits(position + direction))
            {
                nearbyPositions.Add(position + direction);
            }
        }

        return nearbyPositions;
    }

    /// <summary>
    /// Returns a list with nearby positions that do not have tokens of the specified kinds
    /// </summary>
    /// <param name="position">coordinates of the position from which we are interested to get nearby spaces</param>
    /// <param name="tokenKinds">list of token kinds to avoid</param>
    /// <returns>list with nearby positions free of specified token kinds</returns>
    public List<Vector2Int> GetNearbySpaces(Vector2Int position, List<string> tokenKinds)
    {
        List<Vector2Int> nearbySpaces = new List<Vector2Int>();

        foreach (Vector2Int nearbyPosition in GetNearbyPositions(position))
        {
            if (!GetTile(nearbyPosition).HasAnyToken(tokenKinds))
            {
                nearbySpaces.Add(nearbyPosition);
            }
        }

        return nearbySpaces;
    }

    /// <summary>
    /// Checks if a position lies within the limits of the dungeon
    /// </summary>
    /// <param name="position">position</param>
    /// <returns>true if lies within limits, false otherwise</returns>
    private bool CheckWithinLimits(Vector2Int position)
    {
        return position.x >= 0 && position.x < rows && position.y >= 0 && position.y < cols;
    }

    /// <summary>
    /// Returns all the positions within a range defined by a central position and a number of steps
    /// </summary>
    /// <param name="position">coordinates of the central position of the range</param>
    /// <param name="steps">number of steps from the central position</param>
    /// <returns>list with the coordinates of all positions within the range</returns>
    public List<Vector2Int> GetRange(Vector2Int position, int steps)
    {
        List<Vector2Int> positionsInRange = new List<Vector2Int>();

        foreach (Vector2Int tilePosition in tilesDict.Keys)
        {
            if (GetDistance(position, tilePosition) <= steps)
            {
                positionsInRange.Add(tilePosition);
            }
        }

        return positionsInRange;
    }

    /// <summary>
    /// Disables all Tiles of the DungeonLayout
    /// </summary>
    public void DisableAllTiles()
    {
        foreach (Tile tile in tilesDict.Values)
        {
            tile.Disabled = true;
        }
    }

    /// <summary>
    /// Activates the Tiles within a range of positions
    /// </summary>
    /// <param name="tilePositions">coordinates of the tiles to activate if activable</param>
    /// <param name="activePlayer">current active Player in the game</param>
    public void EnableTiles(List<Vector2Int> tilePositions, Player activePlayer)
    {
        foreach (Vector2Int position in tilePositions)
        {
            Tile tile = GetTile(position);
            tile.Disabled = !tile.CheckIfEnable(activePlayer);
        }
    }

    /// <summary>
    /// Returns the coordinates of tiles having none (exclude set to true) or at least one (exclude set to false)
    /// of the Tokens of the specified kinds
    /// </summary>
    /// <param name="tokenKinds">token kinds to scan</param>
    /// <param name="exclude">determines if search is exclusive (returns coordinates of tiles NOT having
    /// any Token of the kinds provided) or inclusive (returns coordinates of tiles having at least a
    /// Token of ONE of the kinds provided)</param>
    /// <returns>set with the coordinates of the tiles.</returns>
    public HashSet<Vector2Int> ScanTiles(List<string> tokenKinds, bool exclude = false)
    {
        HashSet<Vector2Int> positions = new HashSet<Vector2Int>();

        foreach (Tile tile in tilesDict.Values)
        {
            if (tile.HasAnyToken(tokenKinds) != exclude)
            {
                positions.Add(tile.position);
            }
        }

        return positions;
    }

    /// <summary>
    /// Returns the shortest path from a start tile to an end tile in the form of list of positions
    /// e.g. [(0,1), (0,2), (1,2)]. Start and end positions are included in the path
    /// </summary>
    /// <param name="startPosition">coordinates of the starting tile</param>
    /// <param name="endPosition">coordinates of the end tile</param>
    /// <param name="excluded">token kinds that should be avoided as they block the path</param>
    /// <returns>path to target if possible, otherwise list with one element (startPosition)</returns>
    public List<Vector2Int> FindShortestPath(Vector2Int startPosition, Vector2Int endPosition, List<string> excluded)
    {
        HashSet<Vector2Int> excludedPositions = ScanTiles(excluded);
        excludedPositions.Remove(endPosition);

        // hidden traps or monsters do not block the path of players. Traps do not block the path of monsters
        string excludeKind = game.ActiveCharacter.kind == "monster" ? "trap" : null;
        foreach (Vector2Int position in new List<Vector2Int>(excludedPositions))
        {
            Tile tile = GetTile(position);
            if (tile.HasCharacter && tile.HasAllCharactersHidden(excludeKind))
            {
                excludedPositions.Remove(position);
            }
        }

        // the start position must not be visited again
        excludedPositions.Add(startPosition);

        // each element of the queue is a path. All paths grow one step at a time, so the first one reaching the end
        // position is the shortest one
        Queue<List<Vector2Int>> paths = new Queue<List<Vector2Int>>();
        paths.Enqueue(new List<Vector2Int>() {startPosition});

        while (paths.Count > 0)
        {
            List<Vector2Int> path = paths.Dequeue();
            Vector2Int currentPosition = path[path.Count - 1];

            if (currentPosition == endPosition)
            {
                return path;
            }

            // explore one step in all 4 directions
            foreach (Vector2Int nextPosition in GetNearbyPositions(currentPosition))
            {
                if (!excludedPositions.Contains(nextPosition))
                {
                    excludedPositions.Add(nextPosition);  // this avoids exploring the same position twice
                    List<Vector2Int> newPath = new List<Vector2Int>(path);
                    newPath.Add(nextPosition);
                    paths.Enqueue(newPath);
                }
            }
        }

        return new List<Vector2Int>() {startPosition};
    }
}
