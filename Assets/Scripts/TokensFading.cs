using System.Collections;
using UnityEngine;


/// <summary>
/// Base abstract class defining all Tokens that fade in and out without remaining on the board.
/// Instantiated by the DungeonLayout
/// </summary>
public abstract class FadingToken : MonoBehaviour
{
    protected float finalOpacity;
    protected float duration;  // duration in seconds of the fading in. Fading out lasts the same
    protected SpriteRenderer spriteRenderer;

    /// <summary>
    /// Starts the fading (in and out) of the FadingToken
    /// </summary>
    protected void Fade()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        StartCoroutine(FadeInAndOut());
    }

    /// <summary>
    /// Coroutine handling the fading (in and out) of the FadingToken
    /// </summary>
    private IEnumerator FadeInAndOut()
    {
        yield return ChangeOpacity(0, finalOpacity);
        yield return ChangeOpacity(finalOpacity, 0);
        OnFadeOutCompleted();
        Destroy(gameObject);
    }

    /// <summary>
    /// Coroutine changing progressively the opacity of the FadingToken
    /// </summary>
    /// <param name="startOpacity">initial opacity</param>
    /// <param name="endOpacity">final opacity</param>
    private IEnumerator ChangeOpacity(float startOpacity, float endOpacity)
    {
        float elapsedTime = 0;
        Color color = spriteRenderer.color;

        while (elapsedTime < duration)
        {
            color.a = Mathf.Lerp(startOpacity, endOpacity, elapsedTime / duration);
            spriteRenderer.color = color;
            yield return null;
            elapsedTime += Time.deltaTime;
        }

        color.a = endOpacity;
        spriteRenderer.color = color;
    }

    /// <summary>
    /// Triggered when the fading out is completed
    /// </summary>
    protected virtual void OnFadeOutCompleted()
    {

    }
}


/// <summary>
/// Class defining the FadingTokens representing damage
/// </summary>
public class DamageToken : FadingToken
{
    private DungeonLayout dungeon;

    public void Setup(DungeonLayout dungeon)
    {
        this.dungeon = dungeon;
        finalOpacity = 0.25f;
        duration = 0.2f;
        Fade();
    }

    /// <summary>
    /// Removes the token from the active damage tokens of the DungeonLayout
    /// </summary>
    protected override void OnFadeOutCompleted()
    {
        dungeon.RemoveDamageToken(this);
    }
}


/// <summary>
/// Class defining the FadingTokens representing digging
/// </summary>
public class DiggingToken : FadingToken
{
    public void Setup()
    {
        finalOpacity = 0.7f;
        duration = 0.2f;
        Fade();
    }
}


/// <summary>
/// Class defining the FadingTokens representing explosions
/// </summary>
public class ExplosionToken : FadingToken
{
    private float lightDuration = 0.3f;

    /// <summary>
    /// Shows the explosion
    /// </summary>
    /// <param name="showLight">states if the explosion illuminates its surroundings</param>
    public void Setup(bool showLight)
    {
        finalOpacity = 0.7f;
        duration = 0.2f;

        GameObject explosionLight = transform.Find("Light").gameObject;
        explosionLight.SetActive(showLight);
        Destroy(explosionLight, lightDuration);

        Fade();
    }
}


/// <summary>
/// Class defining the FadingTokens representing effects on Character attributes (moves, strength, etc.)
/// </summary>
public class EffectToken : FadingToken
{
    private string effect;
    private bool effectEnds;
    private SolidToken solidToken;

    /// <summary>
    /// Shows the effect
    /// </summary>
    /// <param name="effect">name of the effect</param>
    /// <param name="solidToken">SolidToken upon which the FadingToken acts</param>
    /// <param name="effectEnds">determines if effect starts or ends</param>
    public void Setup(string effect, SolidToken solidToken, bool effectEnds)
    {
        this.effect = effect;
        this.solidToken = solidToken;
        this.effectEnds = effectEnds;
        finalOpacity = 1;
        duration = 0.6f;

        string color = effectEnds ? "red" : "green";
        GetComponent<SpriteRenderer>().sprite =
            Resources.Load<Sprite>("Fadingtokens/" + effect + "_effect_" + color + "_token");

        Fade();
    }

    /// <summary>
    /// Removes the effect from the queue of effects of the SolidToken (if it still exists)
    /// </summary>
    protected override void OnFadeOutCompleted()
    {
        if (solidToken != null && effectEnds)
        {
            solidToken.RemoveEndedEffectFromQueue(effect);
        }
    }
}
