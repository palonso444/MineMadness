using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;


/// <summary>
/// Class defining each one of the Tiles of the DungeonLayout grid
/// </summary>
public class Tile : MonoBehaviour, IPointerClickHandler
{
    private const float DisabledAlpha = 1.0f;
    private const float EnabledAlpha = 0.85f;  // enabled tiles let see the background color

    public SpriteRenderer background;
    public SpriteRenderer floor;
    public Color trapCheckedColor = new Color(0.2f, 1.0f, 0.2f);
    public Color trapNotCheckedColor = new Color(0.0f, 0.0f, 1.0f);
    public float doubleClickInterval = 0.5f;  // max time in seconds between double clicks

    [HideInInspector] public Vector2Int position;  // position (row, column) in the dungeon
    [HideInInspector] public string kind;
    [HideInInspector] public DungeonLayout dungeon;

    // Tokens placed on the Tile, classified by kind
    private Dictionary<string, List<SolidToken>> tokens = new Dictionary<string, List<SolidToken>>()
    {
        {"player", new List<SolidToken>()},
        {"monster", new List<SolidToken>()},
        {"trap", new List<SolidToken>()},
        {"wall", new List<SolidToken>()},
        {"pickable", new List<SolidToken>()},
        {"treasure", new List<SolidToken>()},
        {"light", new List<SolidToken>()}
    };

    private float firstClickTime = -1;  // negative if there was no first click
    private bool disabled = true;
    private bool trapChecked = false;

    /// <summary>
    /// Disabled tiles cannot be clicked. Sets right alpha values of the Tile
    /// </summary>
    public bool Disabled
    {
        get
        {
            return disabled;
        }
        set
        {
            disabled = value;
            Color color = floor.color;
            color.a = disabled ? DisabledAlpha : EnabledAlpha;
            floor.color = color;
        }
    }

    /// <summary>
    /// States if players already looked for traps in the Tile. Sets right background color of the Tile
    /// </summary>
    public bool TrapChecked
    {
        get
        {
            return trapChecked;
        }
        set
        {
            trapChecked = value;
            background.color = trapChecked ? trapCheckedColor : trapNotCheckedColor;
        }
    }

    /// <summary>
    /// Initializes the Tile. Must be called right after instantiating it
    /// </summary>
    /// <param name="position">position (row, column) in the dungeon</param>
    /// <param name="kind">kind of the tile: floor or exit</param>
    /// <param name="dungeon">dungeon to which the Tile belongs</param>
    public void Setup(Vector2Int position, string kind, DungeonLayout dungeon)
    {
        this.position = position;
        this.kind = kind;
        this.dungeon = dungeon;
        name = "Tile " + position;
        floor.sprite = Resources.Load<Sprite>("Backgrounds/" + kind + "background");
        Disabled = true;
        TrapChecked = false;
    }

    /// <summary>
    /// Adds the specified Token to the Tile
    /// </summary>
    /// <param name="token">Token to set</param>
    public void SetToken(SolidToken token)
    {
        tokens[token.kind].Add(token);
    }

    /// <summary>
    /// Returns the Token of the specified kind
    /// </summary>
    /// <param name="tokenKind">kind of the Token</param>
    /// <returns>Token of the specified kind</returns>
    public SolidToken GetToken(string tokenKind)
    {
        return tokens[tokenKind][0];
    }

    /// <summary>
    /// Removes the specified Token from the Tile
    /// </summary>
    /// <param name="token">Token to remove</param>
    public void RemoveToken(SolidToken token)
    {
        tokens[token.kind].Remove(token);
    }

    /// <summary>
    /// Completely erases the Token from the game
    /// </summary>
    /// <param name="token">Token to delete</param>
    public void DeleteToken(SolidToken token)
    {
        RemoveToken(token);
        if (token.character != null)
        {
            token.character.token = null;
        }

        token.OnDeletion();
        Destroy(token.gameObject);
    }

    /// <summary>
    /// Clears the Tile of all its Tokens, except the persistent ones
    /// </summary>
    private void DeleteAllTokens()
    {
        foreach (List<SolidToken> tokenList in tokens.Values)
        {
            // iterates over a copy because DeleteToken() modifies the original list
            foreach (SolidToken token in new List<SolidToken>(tokenList))
            {
                if (!token.persistent)
                {
                    DeleteToken(token);
                }
            }
        }
    }

    /// <summary>
    /// Checks if the Tile has a Token with associated character of any kind: Monster, Player or Trap
    /// </summary>
    public bool HasCharacter
    {
        get
        {
            foreach (List<SolidToken> tokenList in tokens.Values)
            {
                foreach (SolidToken token in tokenList)
                {
                    if (token.HasCharacter)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }

    /// <summary>
    /// Checks if all characters of the Tile are hidden
    /// </summary>
    /// <param name="excludeKind">kind of Token to exclude from the check</param>
    /// <returns>true if all characters are hidden, false otherwise</returns>
    public bool HasAllCharactersHidden(string excludeKind = null)
    {
        foreach (string tokenKind in tokens.Keys)
        {
            if (tokenKind == excludeKind)
            {
                continue;
            }
            foreach (SolidToken token in tokens[tokenKind])
            {
                if (token.HasCharacter && !token.IsHidden)
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>
    /// Checks if the Tile has a Token of the specified kind and species (optional)
    /// </summary>
    /// <param name="tokenKind">kind to check</param>
    /// <param name="tokenSpecies">species to check (optional)</param>
    /// <returns>true if the Tile has a Token of the specified kind and species, false otherwise</returns>
    public bool HasToken(string tokenKind, string tokenSpecies = null)
    {
        foreach (SolidToken token in tokens[tokenKind])
        {
            if (tokenSpecies == null || token.species == tokenSpecies)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Checks if the Tile has at least one Token of any of the specified kinds
    /// </summary>
    /// <param name="tokenKinds">kinds to check</param>
    /// <returns>true if the Tile has any of them, false otherwise</returns>
    public bool HasAnyToken(List<string> tokenKinds)
    {
        foreach (string tokenKind in tokenKinds)
        {
            if (HasToken(tokenKind))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Places a Token with associated Character on the Tile
    /// </summary>
    /// <param name="tokenKind">kind of the token to be placed</param>
    /// <param name="tokenSpecies">species of the token to be placed</param>
    /// <param name="character">character associated with the token</param>
    public void PlaceItem(string tokenKind, string tokenSpecies, Character character)
    {
        CharacterToken token;

        if (tokenKind == "player")
        {
            GameObject tokenObject = Instantiate(dungeon.playerTokenPrefab, transform.position, Quaternion.identity,
                                                 dungeon.transform);
            token = tokenObject.AddComponent<PlayerToken>();
        }
        else
        {
            GameObject tokenObject = Instantiate(dungeon.monsterTokenPrefab, transform.position, Quaternion.identity,
                                                 dungeon.transform);
            token = tokenObject.AddComponent<MonsterToken>();
        }

        token.name = tokenSpecies;
        token.Setup(character, this);
        character.token = token;
        SetToken(token);
    }

    /// <summary>
    /// Places a Token without associated Character on the Tile
    /// </summary>
    /// <param name="tokenKind">kind of the token to be placed</param>
    /// <param name="tokenSpecies">species of the token to be placed</param>
    /// <param name="trap">trap associated with the token (if any)</param>
    /// <returns>the placed Token</returns>
    public SceneryToken PlaceItem(string tokenKind, string tokenSpecies, Trap trap = null)
    {
        GameObject prefab = dungeon.sceneryTokenPrefab;
        if (tokenKind == "wall")
        {
            prefab = dungeon.wallTokenPrefab;
        }
        else if (tokenKind == "light")
        {
            prefab = dungeon.torchTokenPrefab;
        }

        GameObject tokenObject = Instantiate(prefab, transform.position, Quaternion.identity, dungeon.transform);
        SceneryToken token = tokenObject.AddComponent<SceneryToken>();
        token.name = tokenSpecies;
        token.Setup(tokenKind, tokenSpecies, this, trap);
        if (trap != null)
        {
            trap.token = token;
        }
        SetToken(token);
        return token;
    }

    /// <summary>
    /// Checks if the Tile fulfills the requirements to be activated
    /// </summary>
    /// <param name="activePlayer">current active Player of the game</param>
    /// <returns>true if the Tile has to be activated, false otherwise</returns>
    public bool CheckIfEnable(Player activePlayer)
    {
        if (HasToken("player"))
        {
            return CheckWithPlayerToken(activePlayer);
        }
        if (HasToken("wall"))
        {
            return CheckWithWallToken(activePlayer);
        }

        // monsters have preference over traps
        if (HasToken("monster") && !GetToken("monster").IsHidden)
        {
            return CheckWithMonsterToken(activePlayer);
        }
        if (HasToken("trap") && !GetToken("trap").IsHidden)
        {
            return CheckWithTrapToken(activePlayer);
        }

        if (activePlayer.UsingDynamite)
        {
            return CheckIfInShootingRange(activePlayer);
        }

        // if characters are hidden will give connexion so no need to check within "CheckWith" methods
        return dungeon.CheckIfConnexion(activePlayer.GetPosition(), position, activePlayer.blockedBy,
                                        activePlayer.RemainingMoves);
    }

    /// <summary>
    /// Checks if the active Player can throw a dynamite to the Tile
    /// </summary>
    /// <param name="activePlayer">current active Player of the game</param>
    /// <returns>true if the Tile is in range, false otherwise</returns>
    private bool CheckIfInShootingRange(Player activePlayer)
    {
        return dungeon.CheckIfConnexion(activePlayer.GetPosition(), position, activePlayer.GetShootingObstacles(),
                                        activePlayer.stats.shootingRange);
    }

    /// <summary>
    /// Checks if a Tile having a Token of kind "monster" fulfills the requirements to be activated
    /// </summary>
    /// <param name="activePlayer">current active Player of the game</param>
    /// <returns>true if the Tile has to be activated, false otherwise</returns>
    private bool CheckWithMonsterToken(Player activePlayer)
    {
        if (activePlayer.UsingDynamite)
        {
            return CheckIfInShootingRange(activePlayer);
        }

        if (DungeonLayout.AreNearby(position, activePlayer.GetPosition()))
        {
            return activePlayer.CanFight(GetToken("monster").species);
        }

        return false;
    }

    /// <summary>
    /// Checks if a Tile having a Token of kind "wall" fulfills the requirements to be activated
    /// </summary>
    /// <param name="activePlayer">current active Player of the game</param>
    /// <returns>true if the Tile has to be activated, false otherwise</returns>
    private bool CheckWithWallToken(Player activePlayer)
    {
        if (activePlayer.UsingDynamite)
        {
            return CheckIfInShootingRange(activePlayer) && !HasToken("wall", "rock");
        }

        if (DungeonLayout.AreNearby(position, activePlayer.GetPosition()) && !activePlayer.IsHidden)
        {
            return activePlayer.CanDig(GetToken("wall").species);
        }

        return false;
    }

    /// <summary>
    /// Checks if a Tile having a Token of kind "player" fulfills the requirements to be activated
    /// </summary>
    /// <param name="activePlayer">current active Player of the game</param>
    /// <returns>true if the Tile has to be activated, false otherwise</returns>
    private bool CheckWithPlayerToken(Player activePlayer)
    {
        Character character = GetToken("player").character;

        if (activePlayer.UsingDynamite)
        {
            return false;
        }
        if (character == activePlayer)
        {
            return true;
        }

        return character.HasMovesLeft || Monster.AllDead();
    }

    /// <summary>
    /// Checks if a Tile having a visible Token of kind "trap" fulfills the requirements to be activated
    /// </summary>
    /// <param name="activePlayer">current active Player of the game</param>
    /// <returns>true if the Tile has to be activated, false otherwise</returns>
    private bool CheckWithTrapToken(Player activePlayer)
    {
        if (activePlayer.UsingDynamite)
        {
            return CheckIfInShootingRange(activePlayer);
        }

        return DungeonLayout.AreNearby(position, activePlayer.GetPosition());
    }

    /// <summary>
    /// Called by the EventSystem when the Tile is clicked
    /// </summary>
    /// <param name="eventData">data of the click</param>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!disabled)
        {
            OnRelease();
        }
    }

    /// <summary>
    /// Handles the logic when an enabled Tile is clicked
    /// </summary>
    private void OnRelease()
    {
        Player player = (Player)dungeon.game.ActiveCharacter;

        if (HasToken("player"))
        {
            if (GetToken("player") == player.token)
            {
                if (firstClickTime >= 0 && Time.time - firstClickTime < doubleClickInterval)
                {
                    firstClickTime = -1;
                    player.PerformPassiveAction();
                    player.token.SkipMoves();  // one passive action per turn
                }
                else
                {
                    firstClickTime = Time.time;
                }
            }
            else
            {
                dungeon.game.SwitchCharacter(GetToken("player").character);
            }
        }
        else if (player.UsingDynamite)
        {
            ((Hawkins)player).ThrowDynamite(this);
        }
        else if (CheckIfPlayerCanMove(player))
        {
            dungeon.game.DisableLowerInterface(true);
            List<Vector2Int> path = dungeon.FindShortestPath(player.GetPosition(), position, player.blockedBy);
            player.token.Slide(path, player.token.OnMoveCompleted);
        }
        else
        {
            player.ActOnTile(this);
        }
    }

    /// <summary>
    /// Checks if a Player can move to the Tile. Hidden monsters and traps do not prevent Players from moving, as they
    /// do not know that they are there
    /// </summary>
    /// <param name="player">Player that wants to move to the Tile</param>
    /// <returns>true if the Player can move to the Tile, false if must act on it (fight, dig, disarm...)</returns>
    private bool CheckIfPlayerCanMove(Player player)
    {
        if (!HasAnyToken(player.cannotShareTileWith) && !HasToken("trap"))
        {
            return true;
        }

        return HasCharacter && HasAllCharactersHidden();
    }

    /// <summary>
    /// Handles the logic upon a dynamite fall on the Tile
    /// </summary>
    public void DynamiteFall()
    {
        if (HasToken("monster"))
        {
            MonsterToken monsterToken = (MonsterToken)GetToken("monster");
            Monster monster = (Monster)monsterToken.character;
            List<Vector2Int> path = monster.GetPathToTarget(monster.FindRandomTarget(monster.stats.dodgingMoves));

            if (path.Count > 1 && monster.CheckIfDodges())
            {
                monsterToken.Slide(path, monsterToken.OnDodgeCompleted);
                return;
            }
        }

        DynamiteExplode();
    }

    /// <summary>
    /// Handles the logic and the consequences of a dynamite explosion
    /// </summary>
    public void DynamiteExplode()
    {
        while (HasToken("monster"))
        {
            GetToken("monster").character.KillCharacter(this);
        }
        DeleteAllTokens();  // delete everything (pickables, walls, traps...) but treasures

        PlaceItem("wall", "rock");
        dungeon.ShowExplosion(transform.position);
    }
}
