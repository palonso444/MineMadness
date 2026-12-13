using System;
using UnityEngine;
using UnityEngine.UI;


// These classes are not components. They group the elements of each screen, so they can be assigned in the Inspector of
// MineMadnessApp, which is the one in charge of switching between screens


/// <summary>
/// Base abstract class defining the screens of the app
/// </summary>
[Serializable]
public abstract class GameScreen
{
    public CanvasGroup panel;

    protected MineMadnessApp app;

    /// <summary>
    /// Sets the actions of the buttons of the screen. Called once, when the app starts
    /// </summary>
    /// <param name="app">instance of the MineMadnessApp</param>
    public virtual void Setup(MineMadnessApp app)
    {
        this.app = app;
    }

    /// <summary>
    /// Triggered before screen transition starts. Updates the contents of the screen
    /// </summary>
    public virtual void OnPreEnter()
    {

    }
}


[Serializable]
public class LoadingScreen : GameScreen
{

}


[Serializable]
public class MainMenu : GameScreen
{
    public Button newGameButton;
    public GameButton continueOrLoadButton;
    public Button howToPlayButton;
    public Button optionsButton;
    public Button quitButton;

    public override void Setup(MineMadnessApp app)
    {
        base.Setup(app);
        newGameButton.onClick.AddListener(OnNewGame);
        continueOrLoadButton.button.onClick.AddListener(app.ContinueGameOrLoad);
        howToPlayButton.onClick.AddListener(OnHowToPlay);
        optionsButton.onClick.AddListener(app.ShowOptions);
        quitButton.onClick.AddListener(Application.Quit);
    }

    public override void OnPreEnter()
    {
        continueOrLoadButton.SetText(app.ongoingGame ? "Continue game" : "Load game");
        continueOrLoadButton.SetDisabled(!app.ongoingGame && !app.savedGame);
    }

    private void OnNewGame()
    {
        app.ShowScreen(app.newGameConfig);
    }

    private void OnHowToPlay()
    {
        app.ShowScreen(app.howToPlay);
    }
}


[Serializable]
public class HowToPlay : GameScreen
{
    public Button mainMenuButton;
    public ScrollRect scroll;

    public override void Setup(MineMadnessApp app)
    {
        base.Setup(app);
        mainMenuButton.onClick.AddListener(app.ShowMainMenu);
    }

    public override void OnPreEnter()
    {
        scroll.verticalNormalizedPosition = 1;  // start reading from the top
    }
}


/// <summary>
/// Base abstract class defining the common elements of the options screens
/// </summary>
[Serializable]
public abstract class OptionsScreen : GameScreen
{
    public GameButton musicButton;
    public GameButton flickeringTorchesButton;

    public override void Setup(MineMadnessApp app)
    {
        base.Setup(app);
        musicButton.button.onClick.AddListener(OnMusic);
        flickeringTorchesButton.button.onClick.AddListener(OnFlickeringTorches);
    }

    public override void OnPreEnter()
    {
        musicButton.SetText(app.MusicOn ? "Music OFF" : "Music ON");
        flickeringTorchesButton.SetText(app.flickeringTorchesOn ? "Flickering torches OFF" : "Flickering torches ON");
    }

    private void OnMusic()
    {
        app.MusicOn = !app.MusicOn;
        OnPreEnter();
    }

    private void OnFlickeringTorches()
    {
        app.flickeringTorchesOn = !app.flickeringTorchesOn;
        OnPreEnter();
    }
}


[Serializable]
public class OutGameOptions : OptionsScreen
{
    public Button mainMenuButton;

    public override void Setup(MineMadnessApp app)
    {
        base.Setup(app);
        mainMenuButton.onClick.AddListener(app.ShowMainMenu);
    }
}


[Serializable]
public class InGameOptions : OptionsScreen
{
    public Button continueButton;

    public override void Setup(MineMadnessApp app)
    {
        base.Setup(app);
        continueButton.onClick.AddListener(app.ContinueGameOrLoad);
    }
}


[Serializable]
public class NewGameConfig : GameScreen
{
    public Button startButton;
    public GameButton gameModeButton;
    public Button mainMenuButton;
    public GameLabel newGameInfo;

    public override void Setup(MineMadnessApp app)
    {
        base.Setup(app);
        startButton.onClick.AddListener(app.StartNewGame);
        gameModeButton.button.onClick.AddListener(OnGameMode);
        mainMenuButton.onClick.AddListener(app.ShowMainMenu);
    }

    public override void OnPreEnter()
    {
        gameModeButton.SetText(app.gameModeNormal ? "Mode: NORMAL" : "Mode: HARDCORE");
    }

    private void OnGameMode()
    {
        app.gameModeNormal = !app.gameModeNormal;
        OnPreEnter();

        if (app.gameModeNormal)
        {
            newGameInfo.SetText("Mode NORMAL: saved game is preserved if characters are killed");
        }
        else
        {
            newGameInfo.SetText("Mode HARDCORE: saved game is erased if characters are killed");
        }
    }
}


[Serializable]
public class GameOver : GameScreen
{
    public GameLabel messageLabel;
    public GameLabel levelLabel;
    public Button mainMenuButton;

    public override void Setup(MineMadnessApp app)
    {
        base.Setup(app);
        mainMenuButton.onClick.AddListener(app.ShowMainMenu);
    }

    /// <summary>
    /// Sets the information displayed on the screen
    /// </summary>
    /// <param name="message">reason why game over</param>
    /// <param name="level">level reached</param>
    public void SetMessage(string message, int level)
    {
        messageLabel.SetText(message + "\nThat's a game over");
        levelLabel.SetText("You have reached a depth of " + level * 30 + " feet");
    }
}
