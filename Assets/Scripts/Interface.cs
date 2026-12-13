using System;
using System.Collections.Generic;
using UnityEngine;


/// <summary>
/// Button that activates the ability of each Player (hide, dynamite or weapons)
/// </summary>
[Serializable]
public class AbilityButton : StateButton
{
    private GameManager game;

    public void Setup(GameManager game)
    {
        this.game = game;
        toggle.onValueChanged.AddListener(OnState);
    }

    public void SetButtonText()
    {
        SetText(((Player)game.ActiveCharacter).abilityDisplay);
    }

    public bool ConditionActive
    {
        get
        {
            Player player = (Player)game.ActiveCharacter;
            return player.HasSpecialItem() || player.AbilityActive;
        }
    }

    private void OnState(bool pressed)
    {
        Player player = (Player)game.ActiveCharacter;

        if (pressed)
        {
            switch (player.species)
            {
                case "sawyer":
                    player.Hide();
                    break;

                case "hawkins":
                    player.token.ShowEffectToken("dynamite");
                    player.AbilityActive = true;
                    game.ActivateAccessibleTiles(player.stats.shootingRange);
                    break;

                case "crusherjane":
                    player.token.ShowEffectToken("armed");
                    player.AbilityActive = true;
                    player.RemainingMoves -= 1;
                    break;
            }
        }
        else
        {
            switch (player.species)
            {
                case "sawyer":
                    player.Unhide();
                    game.ActivateAccessibleTiles(player.RemainingMoves);  // can dig again
                    break;

                case "hawkins":
                    player.AbilityActive = false;
                    game.ActivateAccessibleTiles(player.RemainingMoves);
                    break;

                case "crusherjane":
                    player.token.ShowEffectToken("armed", true);
                    player.AbilityActive = false;
                    break;
            }
        }
    }
}


/// <summary>
/// Button that activates the detection of traps
/// </summary>
[Serializable]
public class TrapDetectionButton : StateButton
{
    private GameManager game;

    public void Setup(GameManager game)
    {
        this.game = game;
        toggle.onValueChanged.AddListener(OnState);
    }

    public void SetButtonText()
    {
        SetText("Traps");
    }

    public bool ConditionActive
    {
        get
        {
            PlayerStats stats = ((Player)game.ActiveCharacter).stats;
            return stats.trapDetectionRange > 0 && game.ActiveCharacter.RemainingMoves >= stats.trapDetectionTime;
        }
    }

    private void OnState(bool pressed)
    {
        Player player = (Player)game.ActiveCharacter;

        if (pressed)
        {
            player.DetectTraps(player.stats.trapDetectionRange);
            player.isDetectingTraps = true;
        }
        else
        {
            player.isDetectingTraps = false;
        }
    }
}


/// <summary>
/// Base abstract class defining the buttons of the inventory
/// </summary>
[Serializable]
public abstract class InterfaceButton : GameButton
{
    protected GameManager game;
    protected ItemStats stats;

    protected void SetupButton(GameManager game, ItemStats stats)
    {
        this.game = game;
        this.stats = stats;
        button.onClick.AddListener(OnRelease);
    }

    /// <summary>
    /// Applies the effect of the item
    /// </summary>
    protected abstract void OnRelease();

    protected void ApplyCost(string item)
    {
        Player player = (Player)game.ActiveCharacter;
        player.UpdateInventory(item, -1);
        player.CheckIfOverdose(item);
        player.RemainingMoves -= stats.useTime;
    }

    protected int GetEffectSize(int attribute)
    {
        int effectSize = (int)(stats.effectSize * attribute);
        return Mathf.Clamp(effectSize, stats.minEffect, stats.maxEffect);
    }

    protected void AddEffect(Player player, string attribute, int effectSize)
    {
        ItemEffect effect = new ItemEffect();
        effect.size = effectSize;
        effect.endTurn = game.Turn + stats.effectDuration;
        player.effects[attribute].Add(effect);
        player.token.ShowEffectToken(attribute);
    }
}


/// <summary>
/// Increases life
/// </summary>
[Serializable]
public class JerkyButton : InterfaceButton
{
    public void Setup(GameManager game)
    {
        SetupButton(game, new JerkyStats());
    }

    protected override void OnRelease()
    {
        Player player = (Player)game.ActiveCharacter;
        player.Heal(GetEffectSize(player.stats.naturalHealth));
        player.token.ShowEffectToken("heal");
        player.token.UpdateHealthBar();
        ApplyCost("jerky");
    }
}


/// <summary>
/// Increases movement
/// </summary>
[Serializable]
public class CoffeeButton : InterfaceButton
{
    public void Setup(GameManager game)
    {
        SetupButton(game, new CoffeeStats());
    }

    protected override void OnRelease()
    {
        Player player = (Player)game.ActiveCharacter;
        int effectSize = GetEffectSize(player.stats.naturalMoves);
        player.stats.moves += effectSize;
        player.RemainingMoves += effectSize;
        AddEffect(player, "moves", effectSize);
        ApplyCost("coffee");
    }
}


/// <summary>
/// Increases toughness (armor-like effect)
/// </summary>
[Serializable]
public class TobaccoButton : InterfaceButton
{
    public void Setup(GameManager game)
    {
        SetupButton(game, new TobaccoStats());
    }

    protected override void OnRelease()
    {
        Player player = (Player)game.ActiveCharacter;
        int effectSize = GetEffectSize(player.stats.naturalHealth);
        player.stats.toughness += effectSize;
        AddEffect(player, "toughness", effectSize);
        ApplyCost("tobacco");
    }
}


/// <summary>
/// Increases strength
/// </summary>
[Serializable]
public class WhiskyButton : InterfaceButton
{
    public void Setup(GameManager game)
    {
        SetupButton(game, new WhiskyStats());
    }

    protected override void OnRelease()
    {
        Player player = (Player)game.ActiveCharacter;
        int effectSize = GetEffectSize(player.stats.naturalStrength);
        player.stats.strength += effectSize;
        AddEffect(player, "strength", effectSize);
        ApplyCost("whisky");
    }
}


/// <summary>
/// Revives Sawyer, if dead, or random character from the dead ones, if any
/// </summary>
[Serializable]
public class TalismanButton : InterfaceButton
{
    public void Setup(GameManager game)
    {
        SetupButton(game, new TalismanStats());
    }

    protected override void OnRelease()
    {
        List<Player> deadPlayers = Player.GetAllWithState("dead");
        if (deadPlayers.Count == 0)
        {
            return;
        }

        // if sawyer dead, she is the first to come back
        Player player = deadPlayers[UnityEngine.Random.Range(0, deadPlayers.Count)];
        if (Player.CheckIfDead("sawyer"))
        {
            player = (Player)Player.data[0];
        }

        List<Vector2Int> nearbySpaces = game.dungeon.GetNearbySpaces(
            game.ActiveCharacter.GetPosition(), player.cannotShareTileWith);

        if (nearbySpaces.Count > 0)
        {
            Vector2Int resurrectPosition = nearbySpaces[UnityEngine.Random.Range(0, nearbySpaces.Count)];
            player.Resurrect(game.dungeon.GetTile(resurrectPosition));
            player.token.ShowEffectToken("resurrect");
            ApplyCost("talisman");
        }
    }
}
