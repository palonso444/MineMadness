using System;
using System.Collections.Generic;
using UnityEngine;


/// <summary>
/// Button that downgrades a stat
/// </summary>
[Serializable]
public class DowngradeButton : GameButton
{
    /// <summary>
    /// Disabled if player is not alive or if the stat was not upgraded (the real upgrade level is equal to the temp one)
    /// </summary>
    /// <param name="progressionMenu">menu to which the button belongs</param>
    /// <param name="statName">name of the stat that the button downgrades</param>
    /// <returns>true if the button must be disabled, false otherwise</returns>
    public bool IsDisabled(CharacterProgressionMenu progressionMenu, string statName)
    {
        Player player = progressionMenu.player;
        PlayerStats tempStats = progressionMenu.GetCurrentTempStats();
        return !player.IsAlive || player.stats.upgradeTrack[statName] == tempStats.upgradeTrack[statName];
    }
}


/// <summary>
/// Button that upgrades a stat
/// </summary>
[Serializable]
public class UpgradeButton : GameButton
{
    /// <summary>
    /// Disabled if player is not alive or the cost of upgrade is higher than the available group XP
    /// </summary>
    /// <param name="progressionMenu">menu to which the button belongs</param>
    /// <param name="statName">name of the stat that the button upgrades</param>
    /// <returns>true if the button must be disabled, false otherwise</returns>
    public bool IsDisabled(CharacterProgressionMenu progressionMenu, string statName)
    {
        Player player = progressionMenu.player;
        PlayerStats tempStats = progressionMenu.GetCurrentTempStats();
        int nextLevel = tempStats.upgradeTrack[statName] + 1;

        if (!player.IsAlive || player.GetUpgradeCost(statName, nextLevel) > progressionMenu.groupXp)
        {
            return true;
        }

        // trap detection range cannot exceed the number of moves
        return statName == "trap_detection_range" && tempStats.naturalMoves == tempStats.trapDetectionRange;
    }
}


/// <summary>
/// Elements of the menu displaying one of the stats
/// </summary>
[Serializable]
public class StatRow
{
    public string statName;  // natural_strength, natural_health, natural_moves, recovery or trap_detection_range
    public GameLabel valueLabel;
    public GameLabel costLabel;
    public DowngradeButton downgradeButton;
    public UpgradeButton upgradeButton;

    private CharacterProgressionMenu progressionMenu;

    public void Setup(CharacterProgressionMenu progressionMenu)
    {
        this.progressionMenu = progressionMenu;
        downgradeButton.button.onClick.AddListener(OnDowngrade);
        upgradeButton.button.onClick.AddListener(OnUpgrade);
    }

    private void OnDowngrade()
    {
        progressionMenu.Downgrade(statName);
    }

    private void OnUpgrade()
    {
        progressionMenu.Upgrade(statName);
    }
}


/// <summary>
/// Screen shown between levels, where players spend the XP of the group to upgrade their stats. Changes are applied to
/// temporary stats until the next level starts
/// </summary>
[Serializable]
public class CharacterProgressionMenu : GameScreen
{
    public GameLabel groupXpLabel;
    public GameLabel playerNameLabel;
    public GameButton previousButton;
    public GameButton nextButton;
    public GameButton nextLevelButton;
    public CanvasGroup statsPanel;
    public List<StatRow> statRows;

    [NonSerialized] public Player player;  // player currently displayed
    [NonSerialized] public int groupXp;

    private Dictionary<string, PlayerStats> playersTempStats = new Dictionary<string, PlayerStats>();

    public override void Setup(MineMadnessApp app)
    {
        base.Setup(app);
        previousButton.button.onClick.AddListener(SetPreviousPlayer);
        nextButton.button.onClick.AddListener(SetNextPlayer);
        nextLevelButton.button.onClick.AddListener(TriggerNextLevel);

        foreach (StatRow statRow in statRows)
        {
            statRow.Setup(this);
        }
    }

    /// <summary>
    /// Triggered before screen transition starts. Sets the initial conditions of the menu
    /// </summary>
    public override void OnPreEnter()
    {
        GetTempStats();
        groupXp = Player.groupXp;
        // sawyer is always the first character to show up
        player = (Player)Player.data[0];
        DisplayStats();
    }

    /// <summary>
    /// Gets a copy of the current stats of all players to display them in the menu
    /// </summary>
    private void GetTempStats()
    {
        playersTempStats.Clear();
        foreach (Player player in Player.data)
        {
            playersTempStats[player.species] = player.stats.GetCopy();
        }
    }

    /// <summary>
    /// Returns the temporary stats of the displayed player
    /// </summary>
    /// <returns>temporary stats</returns>
    public PlayerStats GetCurrentTempStats()
    {
        return playersTempStats[player.species];
    }

    /// <summary>
    /// Upgrades the stat value, updates the temporary upgrade track and applies XP cost
    /// </summary>
    /// <param name="statName">name of the stat to upgrade</param>
    public void Upgrade(string statName)
    {
        PlayerStats tempStats = GetCurrentTempStats();
        ChangeStat(tempStats, statName, 1);
        tempStats.upgradeTrack[statName] += 1;
        groupXp -= player.GetUpgradeCost(statName, tempStats.upgradeTrack[statName]);

        DisplayStats();
    }

    /// <summary>
    /// Downgrades the stat value, updates the temporary upgrade track and reverts XP cost
    /// </summary>
    /// <param name="statName">name of the stat to downgrade</param>
    public void Downgrade(string statName)
    {
        PlayerStats tempStats = GetCurrentTempStats();
        ChangeStat(tempStats, statName, -1);
        groupXp += player.GetUpgradeCost(statName, tempStats.upgradeTrack[statName]);
        tempStats.upgradeTrack[statName] -= 1;

        // trap detection range cannot exceed the number of moves
        if (tempStats.trapDetectionRange > tempStats.naturalMoves)
        {
            Downgrade("trap_detection_range");
        }

        DisplayStats();
    }

    /// <summary>
    /// Increases or decreases a stat by one interval
    /// </summary>
    /// <param name="stats">stats to modify</param>
    /// <param name="statName">name of the stat</param>
    /// <param name="direction">1 to increase the stat, -1 to decrease it</param>
    private void ChangeStat(PlayerStats stats, string statName, int direction)
    {
        switch (statName)
        {
            case "natural_strength":
                stats.naturalStrength += direction * Player.UpgradeIntervalInt;
                break;
            case "natural_health":
                stats.naturalHealth += direction * Player.UpgradeIntervalInt;
                break;
            case "natural_moves":
                stats.naturalMoves += direction * Player.UpgradeIntervalInt;
                break;
            case "recovery":
                stats.recovery += direction * Player.UpgradeIntervalDouble;
                break;
            case "trap_detection_range":
                stats.trapDetectionRange += direction * Player.UpgradeIntervalInt;
                break;
            default:
                throw new ArgumentException("Invalid stat '" + statName + "'");
        }
    }

    /// <summary>
    /// Returns the text displayed for the value of a stat
    /// </summary>
    /// <param name="stats">stats to display</param>
    /// <param name="statName">name of the stat</param>
    /// <returns>value of the stat</returns>
    private string GetStatText(PlayerStats stats, string statName)
    {
        switch (statName)
        {
            case "natural_strength":
                return stats.naturalStrength.ToString();
            case "natural_health":
                return stats.naturalHealth.ToString();
            case "natural_moves":
                return stats.naturalMoves.ToString();
            case "recovery":
                return ((int)(stats.recovery * 100)).ToString();
            case "trap_detection_range":
                return stats.trapDetectionRange.ToString();
            default:
                throw new ArgumentException("Invalid stat '" + statName + "'");
        }
    }

    /// <summary>
    /// Sets the previous player in player order
    /// </summary>
    private void SetPreviousPlayer()
    {
        int index = Player.data.IndexOf(player);
        if (index == 0)
        {
            index = Player.data.Count;
        }
        player = (Player)Player.data[index - 1];
        DisplayStats();
    }

    /// <summary>
    /// Sets next player in player order
    /// </summary>
    private void SetNextPlayer()
    {
        int index = Player.data.IndexOf(player);
        if (index == Player.data.Count - 1)
        {
            index = -1;
        }
        player = (Player)Player.data[index + 1];
        DisplayStats();
    }

    /// <summary>
    /// Displays the name, stats and upgrade costs of the selected player. Enables or disables the upgrade and downgrade
    /// buttons
    /// </summary>
    private void DisplayStats()
    {
        PlayerStats tempStats = GetCurrentTempStats();

        groupXpLabel.SetText("Total group XP: " + groupXp);
        playerNameLabel.SetText(player.IsAlive ? player.name : player.name + " (dead)");
        statsPanel.alpha = player.IsAlive ? 1 : 0.5f;

        foreach (StatRow statRow in statRows)
        {
            int upgradeCost = player.GetUpgradeCost(statRow.statName, tempStats.upgradeTrack[statRow.statName] + 1);
            statRow.valueLabel.SetText(GetStatText(tempStats, statRow.statName));
            statRow.costLabel.SetText(upgradeCost.ToString());
            statRow.downgradeButton.SetDisabled(statRow.downgradeButton.IsDisabled(this, statRow.statName));
            statRow.upgradeButton.SetDisabled(statRow.upgradeButton.IsDisabled(this, statRow.statName));
        }
    }

    /// <summary>
    /// Transfers the temporary stats to real stats and starts the next level
    /// </summary>
    private void TriggerNextLevel()
    {
        Player.groupXp = groupXp;
        foreach (Player player in Player.data)
        {
            player.stats = playersTempStats[player.species];
        }
        app.StartNextLevel();
    }
}
