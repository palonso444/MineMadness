using System;
using TMPro;
using UnityEngine.UI;


// These classes are not components. They group the elements of each widget, so they can be assigned in the Inspector


/// <summary>
/// Button with text
/// </summary>
[Serializable]
public class GameButton
{
    public Button button;
    public TMP_Text label;

    public void SetText(string text)
    {
        label.text = text;
    }

    public virtual void SetDisabled(bool disabled)
    {
        button.interactable = !disabled;
        label.alpha = disabled ? 0.3f : 1;
    }
}


/// <summary>
/// Button with text that stays pressed until it is clicked again
/// </summary>
[Serializable]
public class StateButton
{
    public Toggle toggle;
    public TMP_Text label;

    public void SetText(string text)
    {
        label.text = text;
    }

    public void SetDisabled(bool disabled)
    {
        toggle.interactable = !disabled;
        label.alpha = disabled ? 0.3f : 1;
    }

    /// <summary>
    /// Presses or releases the button without triggering its action
    /// </summary>
    /// <param name="pressed">true to press it, false to release it</param>
    public void SetPressed(bool pressed)
    {
        toggle.SetIsOnWithoutNotify(pressed);
    }
}


/// <summary>
/// Text of the interface
/// </summary>
[Serializable]
public class GameLabel
{
    public TMP_Text label;

    public void SetText(string text)
    {
        label.text = text;
    }
}
