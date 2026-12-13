using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;


/// <summary>
/// Base abstract class defining all Tokens that stay on the board for extended periods of time.
/// Instantiated by Tile.PlaceItem()
/// </summary>
public abstract class SolidToken : MonoBehaviour
{
    public string kind;
    public string species;
    public Vector2Int position;  // position (row, column) in the dungeon
    public Character character;  // null if the Token has no associated Character
    public Trap trap;  // null if the Token is not a trap
    public DungeonLayout dungeon;
    public bool persistent;  // persistent Tokens are not destroyed by explosions

    protected SpriteRenderer spriteRenderer;

    private List<string> endedEffectsQueue = new List<string>();  // names of the ended effects waiting to be shown

    /// <summary>
    /// Initializes the Token. Must be called right after adding the component
    /// </summary>
    /// <param name="kind">kind of the Token: player, monster, wall...</param>
    /// <param name="species">species of the Token: sawyer, kobold, granite...</param>
    /// <param name="tile">Tile where the Token is placed</param>
    protected void SetupToken(string kind, string species, Tile tile)
    {
        this.kind = kind;
        this.species = species;
        position = tile.position;
        dungeon = tile.dungeon;
        persistent = kind == "treasure";

        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.sprite = Resources.Load<Sprite>("Tokens/" + species + "token");
    }

    /// <summary>
    /// Checks if the Token has an associated Character (or Trap)
    /// </summary>
    public bool HasCharacter
    {
        get { return character != null || trap != null; }
    }

    /// <summary>
    /// Checks if the associated Character (or Trap) is hidden
    /// </summary>
    public bool IsHidden
    {
        get { return (character != null && character.IsHidden) || (trap != null && trap.hidden); }
    }

    /// <summary>
    /// Changes the transparency of the Token
    /// </summary>
    /// <param name="alpha">transparency, from 0 (invisible) to 1</param>
    public void SetAlpha(float alpha)
    {
        Color color = spriteRenderer.color;
        color.a = alpha;
        spriteRenderer.color = color;
    }

    /// <summary>
    /// Called by Tile.DeleteToken() when a Token is deleted. It is meant to delete Token associated elements
    /// like torches (for walls)
    /// </summary>
    public virtual void OnDeletion()
    {

    }

    /// <summary>
    /// Returns the Tile corresponding to the current position of the Token
    /// </summary>
    /// <returns>current Tile where Token is located</returns>
    public Tile GetCurrentTile()
    {
        return dungeon.GetTile(position);
    }

    /// <summary>
    /// Shows on the Token the FadingToken of the effect modifying the specified character attribute
    /// </summary>
    /// <param name="effect">effect to show</param>
    /// <param name="effectEnds">specifies if the effect ends (red FadingToken) or begins (green FadingToken)</param>
    public void ShowEffectToken(string effect, bool effectEnds = false)
    {
        dungeon.ShowEffect(this, effect, effectEnds);
    }

    /// <summary>
    /// Shows on the Token the FadingToken corresponding to the digging action
    /// </summary>
    public void ShowDigging()
    {
        dungeon.ShowDigging(transform.position);
    }

    /// <summary>
    /// Adds effects that ended to the queue and shows the first of the queue. Effects are shown one after another
    /// </summary>
    /// <param name="effectNames">names of the effects</param>
    public void AddEndedEffectsToQueue(List<string> effectNames)
    {
        endedEffectsQueue.AddRange(effectNames);
        ShowEffectToken(endedEffectsQueue[0], true);
    }

    /// <summary>
    /// Triggered when the FadingToken of an ended effect disappears. Removes the effect from the queue and shows the
    /// next one (if any)
    /// </summary>
    /// <param name="effectName">name of the effect</param>
    public void RemoveEndedEffectFromQueue(string effectName)
    {
        bool removed = endedEffectsQueue.Remove(effectName);
        if (removed && endedEffectsQueue.Count > 0)
        {
            ShowEffectToken(endedEffectsQueue[0], true);
        }
    }

    /// <summary>
    /// Empties the queue of ended effects
    /// </summary>
    public void ClearEndedEffectsQueue()
    {
        endedEffectsQueue.Clear();
    }
}


/// <summary>
/// Class defining Tokens without associated Character: walls, torches, pickables, treasures and traps
/// </summary>
public class SceneryToken : SolidToken
{
    /// <summary>
    /// Initializes the Token. Must be called right after adding the component
    /// </summary>
    /// <param name="kind">kind of the Token: wall, pickable...</param>
    /// <param name="species">species of the Token: granite, coffee...</param>
    /// <param name="tile">Tile where the Token is placed</param>
    /// <param name="trap">Trap associated to the Token (if any)</param>
    public void Setup(string kind, string species, Tile tile, Trap trap)
    {
        SetupToken(kind, species, tile);
        this.trap = trap;

        if (trap != null && trap.hidden)
        {
            SetAlpha(0);
        }
    }

    /// <summary>
    /// Deletes the torches attached to the walls
    /// </summary>
    public override void OnDeletion()
    {
        if (kind == "wall")
        {
            Tile tile = GetCurrentTile();
            while (tile.HasToken("light"))
            {
                tile.DeleteToken(tile.GetToken("light"));
            }
        }
        else if (kind == "light")
        {
            dungeon.dm.RemoveTorch(this);
        }
    }
}


/// <summary>
/// Base abstract class defining all Tokens with associated Character. It represents all the aspects related
/// to their physical representation on the board (picture, position, health bar (if applicable)) and movement.
/// </summary>
public abstract class CharacterToken : SolidToken
{
    private const int RestingOrder = 10;  // sorting order of the Token when it is not moving
    private const int MovingOrder = 11;  // moving Tokens are displayed on top of the rest

    public int steps = 0;  // keeps track of steps moved during sliding

    protected Vector2Int startPosition;
    protected List<Vector2Int> path;  // positions left to reach the end of the movement

    /// <summary>
    /// Initializes the Token. Must be called right after adding the component
    /// </summary>
    /// <param name="character">Character associated to the Token</param>
    /// <param name="tile">Tile where the Token is placed</param>
    public virtual void Setup(Character character, Tile tile)
    {
        SetupToken(character.kind, character.species, tile);
        this.character = character;
    }

    /// <summary>
    /// Placeholder. MonsterTokens do not have selection circle but this method is called in GameManager
    /// </summary>
    public virtual void SelectToken()
    {

    }

    /// <summary>
    /// Placeholder. MonsterTokens do not have selection circle but this method is called in GameManager
    /// </summary>
    public virtual void UnselectToken()
    {

    }

    /// <summary>
    /// Placeholder. MonsterTokens do not have health bar
    /// </summary>
    public virtual void UpdateHealthBar()
    {

    }

    /// <summary>
    /// Skips the rest of the moves (if any)
    /// </summary>
    public void SkipMoves()
    {
        steps = 0;
        character.RemainingMoves = 0;
    }

    /// <summary>
    /// Updates all necessary parameters when a CharacterToken lands on a new Tile
    /// </summary>
    /// <param name="tile">Tile in which the Token has landed</param>
    protected void UpdateTokenOnTile(Tile tile)
    {
        tile.SetToken(this);
        position = tile.position;
        transform.position = tile.transform.position;
        GetComponent<SortingGroup>().sortingOrder = RestingOrder;
        dungeon.movingToken = null;
        path = null;
    }

    /// <summary>
    /// Checks if movement can be initiated (presence of hidden Monsters) and, if so, initializes
    /// movement of the CharacterToken
    /// </summary>
    /// <param name="path">list of coordinates that mark the path that the CharacterToken will follow. The first one
    /// is the current position</param>
    /// <param name="onStepCompleted">method called every time that the token completes a step. It receives the Tile
    /// reached and must decide if the movement continues</param>
    public void Slide(List<Vector2Int> path, Action<Tile> onStepCompleted)
    {
        this.path = path.GetRange(1, path.Count - 1);
        Tile nextTile = TakeNextTile();

        // this check must be done here and also at the end of each step. See OnMoveCompleted()
        if (character.kind == "player" && nextTile.HasToken("monster"))  // monster is hidden here
        {
            this.path = null;
            FallInAmbush(nextTile, GetCurrentTile());
        }
        else
        {
            dungeon.movingToken = this;
            startPosition = path[0];
            GetComponent<SortingGroup>().sortingOrder = MovingOrder;
            GetCurrentTile().RemoveToken(this);
            dungeon.DisableAllTiles();
            StartCoroutine(SlideOneStep(nextTile, onStepCompleted));
        }
    }

    /// <summary>
    /// Takes the next position out of the path
    /// </summary>
    /// <returns>Tile in the next position</returns>
    protected Tile TakeNextTile()
    {
        Tile nextTile = dungeon.GetTile(path[0]);
        path.RemoveAt(0);
        return nextTile;
    }

    /// <summary>
    /// Coroutine that slides the CharacterToken one step
    /// </summary>
    /// <param name="nextTile">next Tile on the path</param>
    /// <param name="onStepCompleted">method called once the step is completed</param>
    protected IEnumerator SlideOneStep(Tile nextTile, Action<Tile> onStepCompleted)
    {
        Vector3 origin = transform.position;
        Vector3 destination = nextTile.transform.position;
        float elapsedTime = 0;

        while (elapsedTime < character.stepDuration)
        {
            float progress = ApplyTransition(character.stepTransition, elapsedTime / character.stepDuration);
            transform.position = Vector3.LerpUnclamped(origin, destination, progress);
            yield return null;
            elapsedTime += Time.deltaTime;
        }

        transform.position = destination;
        onStepCompleted(nextTile);
    }

    /// <summary>
    /// Modifies the progress of a step so each Character has its own kind of movement (walk, stomp, glide...)
    /// </summary>
    /// <param name="transition">kind of movement</param>
    /// <param name="progress">progress of the step, from 0 to 1</param>
    /// <returns>modified progress. It may be slightly lower than 0 or higher than 1 in elastic movements</returns>
    private static float ApplyTransition(string transition, float progress)
    {
        switch (transition)
        {
            case "linear":
                return progress;

            case "in_out_quad":
                if (progress < 0.5f)
                {
                    return 2 * progress * progress;
                }
                return 1 - 2 * (1 - progress) * (1 - progress);

            case "in_quart":
                return Mathf.Pow(progress, 4);

            case "in_out_elastic":
                float period = 0.45f;
                float time = progress * 2 - 1;
                float wave = Mathf.Sin((time - period / 4) * 2 * Mathf.PI / period);
                if (time < 0)
                {
                    return -0.5f * Mathf.Pow(2, 10 * time) * wave;
                }
                return 0.5f * Mathf.Pow(2, -10 * time) * wave + 1;

            default:
                throw new ArgumentException("Invalid transition " + transition);
        }
    }

    /// <summary>
    /// Called when a step of a CharacterToken in its turn is completed. Applies in-movement events (falling in traps,
    /// attacks from hidden monsters, etc.) and continues movement if applicable
    /// </summary>
    /// <param name="currentTile">current Tile in which the CharacterToken is located</param>
    public void OnMoveCompleted(Tile currentTile)
    {
        steps += 1;

        // invisible MonsterTokens hide while moving
        if (character.invisible && !character.IsHidden)
        {
            ((Penumbra)character).HideIfPlayerInRange(character.GetStats().moves, currentTile.position);
        }

        if (character.kind == "player" && currentTile.HasToken("trap"))
        {
            UpdateTokenOnTile(currentTile);
            ((Player)character).FallInTrap(currentTile);
            SkipMoves();
        }
        else if (path.Count > 0)
        {
            Tile nextTile = TakeNextTile();

            // this check must be done here and also at the beginning of the move. See Slide()
            if (character.kind == "player" && nextTile.HasToken("monster"))  // monster is hidden here
            {
                UpdateTokenOnTile(currentTile);
                FallInAmbush(nextTile, currentTile);
            }
            else
            {
                StartCoroutine(SlideOneStep(nextTile, OnMoveCompleted));
            }
        }
        else
        {
            UpdateTokenOnTile(currentTile);
            character.ActOnTile(currentTile);

            if (character.kind == "monster")
            {
                Monster monster = (Monster)character;
                if (monster.CanRetreat)
                {
                    monster.Retreat();
                }
                else
                {
                    // monsters move only once per turn
                    SkipMoves();
                }
            }
            else
            {
                currentTile.TrapChecked = true;  // stepping on a tile also checks for traps
                // subtract steps from remaining moves and ready to move again
                int completedSteps = steps;
                steps = 0;
                character.RemainingMoves -= completedSteps;
            }
        }
    }

    /// <summary>
    /// Handles the attack of a hidden monster found on the path of a Player
    /// </summary>
    /// <param name="monsterTile">Tile where the hidden monster is</param>
    /// <param name="currentTile">Tile where the Player is</param>
    private void FallInAmbush(Tile monsterTile, Tile currentTile)
    {
        // one attack
        ((Monster)monsterTile.GetToken("monster").character).FightOnTile(currentTile);
        if (character.state == "dead")
        {
            dungeon.game.ActivateNextCharacter();
        }
    }

    /// <summary>
    /// Shows on the Token the FadingToken corresponding to damage
    /// </summary>
    public void ShowDamage()
    {
        dungeon.ShowDamage(transform.position);
    }
}


/// <summary>
/// Class defining Tokens representing Players
/// </summary>
public class PlayerToken : CharacterToken
{
    private GameObject selectionCircle;
    private Transform greenBar;

    public override void Setup(Character character, Tile tile)
    {
        base.Setup(character, tile);
        selectionCircle = transform.Find("SelectionCircle").gameObject;
        greenBar = transform.Find("HealthBar/GreenBar");
        UpdateHealthBar();
    }

    /// <summary>
    /// Displays the selection circle around the selected Token
    /// </summary>
    public override void SelectToken()
    {
        selectionCircle.SetActive(true);
    }

    /// <summary>
    /// Removes the selection circle from the Token
    /// </summary>
    public override void UnselectToken()
    {
        selectionCircle.SetActive(false);
    }

    /// <summary>
    /// Changes the length of the green part of the health bar depending on the current health of the Player
    /// </summary>
    public override void UpdateHealthBar()
    {
        PlayerStats stats = ((Player)character).stats;
        float percentHealth = Mathf.Clamp01((float)stats.health / stats.naturalHealth);
        greenBar.localScale = new Vector3(percentHealth, 1, 1);
    }
}


/// <summary>
/// Class defining Tokens representing Monsters
/// </summary>
public class MonsterToken : CharacterToken
{
    /// <summary>
    /// Called when a step of a MonsterToken dodging a dynamite is completed
    /// </summary>
    /// <param name="currentTile">current Tile in which the MonsterToken is located</param>
    public void OnDodgeCompleted(Tile currentTile)
    {
        if (path.Count > 0)
        {
            StartCoroutine(SlideOneStep(TakeNextTile(), OnDodgeCompleted));
        }
        else
        {
            Tile startTile = dungeon.GetTile(startPosition);
            UpdateTokenOnTile(currentTile);
            startTile.DynamiteExplode();

            // the player that threw the dynamite waits until the dodge is completed. See Hawkins.ThrowDynamite()
            dungeon.game.ActiveCharacter.RemainingMoves -= 1;
        }
    }

    /// <summary>
    /// Called when a step of a MonsterToken retreating after an attack is completed
    /// </summary>
    /// <param name="currentTile">current Tile in which the MonsterToken is located</param>
    public void OnRetreatCompleted(Tile currentTile)
    {
        if (character.invisible && !character.IsHidden)
        {
            character.Hide();
        }

        if (path.Count > 0)
        {
            StartCoroutine(SlideOneStep(TakeNextTile(), OnRetreatCompleted));
        }
        else
        {
            UpdateTokenOnTile(currentTile);
            SkipMoves();  // after retreat, monster cannot do anything else
        }
    }
}
