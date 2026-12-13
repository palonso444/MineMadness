using UnityEngine;


/// <summary>
/// Class defining Traps
/// </summary>
public class Trap
{
    public GameManager game;
    public string symbol = "!";
    public string kind = "trap";
    public string species = "trap";
    public bool hidden = true;
    public SolidToken token;  // initialized in Tile.PlaceItem()
    public TrapStats stats = new TrapStats();

    public Trap(GameManager game)
    {
        this.game = game;
    }

    /// <summary>
    /// Unhides the Trap
    /// </summary>
    public void Unhide()
    {
        token.SetAlpha(1);  // changes transparency
        hidden = false;
    }

    /// <summary>
    /// Method controlling the logic of what happens when a trap is stepped on
    /// </summary>
    /// <param name="player">Player stepping on the trap</param>
    public void ShowAndDamage(Player player)
    {
        Unhide();
        int damage = stats.CalculateDamage(game.level);
        damage = player.ApplyToughness(damage);

        if (player.IsHidden)
        {
            player.Unhide();
        }

        player.stats.health -= damage;
        player.token.ShowDamage();
        token.ShowEffectToken("trap", true);  // red
        player.token.UpdateHealthBar();

        if (player.stats.health <= 0)
        {
            player.KillCharacter(token.GetCurrentTile());
        }
    }
}
