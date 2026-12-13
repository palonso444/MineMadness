using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;


/// <summary>
/// Manages the logic of torch placement and flickering. The darkness covering the dungeon is the Global Light 2D of the
/// scene: the lower its intensity, the darker the dungeon. Each torch has its own Light 2D
/// </summary>
public class DarknessManager : MonoBehaviour
{
    public DungeonLayout dungeon;
    public float flickerRatio = 15;  // times per second torches flicker
    public float minTorchIntensity = 0.5f;
    public float maxTorchIntensity = 0.74f;

    // Keys are wall positions, values are lists with the relative positions of all torches attached to that wall.
    // Examples of relative positions: (-1, 0) -> up, (1, 0) -> down, (0, -1) -> left, (0, 1) -> right
    public Dictionary<Vector2Int, List<Vector2Int>> torchesDict;

    private List<Light2D> torchLights = new List<Light2D>();
    private Coroutine flickeringTorches;

    /// <summary>
    /// Enables the flickering of torches (if activated in the options menu)
    /// </summary>
    public void EnableDarkness()
    {
        DisableFlickering();

        if (MineMadnessApp.instance.flickeringTorchesOn)
        {
            flickeringTorches = StartCoroutine(FlickerTorches());
        }
        else
        {
            ChangeTorchIntensities();
        }
    }

    /// <summary>
    /// Stops the flickering of torches
    /// </summary>
    public void DisableFlickering()
    {
        if (flickeringTorches != null)
        {
            StopCoroutine(flickeringTorches);
            flickeringTorches = null;
        }
    }

    /// <summary>
    /// Coroutine changing the intensity of the torches several times per second
    /// </summary>
    private IEnumerator FlickerTorches()
    {
        while (true)
        {
            ChangeTorchIntensities();
            yield return new WaitForSeconds(1 / flickerRatio);
        }
    }

    /// <summary>
    /// Sets a random intensity to each one of the torches
    /// </summary>
    private void ChangeTorchIntensities()
    {
        foreach (Light2D torchLight in torchLights)
        {
            torchLight.intensity = Random.Range(minTorchIntensity, maxTorchIntensity);
        }
    }

    /// <summary>
    /// Sets up the torchesDict. Torches are randomly attached to the sides of the walls that are next to a free tile
    /// </summary>
    private void SetupTorchesDict()
    {
        List<string> wallKind = new List<string>() {"wall"};

        // keys are wall positions, values are nearby positions without walls
        Dictionary<Vector2Int, List<Vector2Int>> allTorchesDict = new Dictionary<Vector2Int, List<Vector2Int>>();
        foreach (Vector2Int wallPosition in dungeon.ScanTiles(wallKind))
        {
            List<Vector2Int> freePositions = dungeon.GetNearbySpaces(wallPosition, wallKind);
            if (freePositions.Count > 0)
            {
                allTorchesDict[wallPosition] = freePositions;
            }
        }

        if (allTorchesDict.Count == 0)
        {
            return;
        }

        torchesDict = new Dictionary<Vector2Int, List<Vector2Int>>();
        int torchNumber = dungeon.stats.GetTorchNumber();

        for (int i = 0; i < torchNumber && allTorchesDict.Count > 0; i++)
        {
            List<Vector2Int> wallPositions = new List<Vector2Int>(allTorchesDict.Keys);
            Vector2Int wallPosition = wallPositions[Random.Range(0, wallPositions.Count)];
            List<Vector2Int> freePositions = allTorchesDict[wallPosition];
            Vector2Int freePosition = freePositions[Random.Range(0, freePositions.Count)];

            if (!torchesDict.ContainsKey(wallPosition))
            {
                torchesDict[wallPosition] = new List<Vector2Int>();
            }
            torchesDict[wallPosition].Add(DungeonLayout.GetRelativePosition(wallPosition, freePosition));

            freePositions.Remove(freePosition);
            if (freePositions.Count == 0)
            {
                allTorchesDict.Remove(wallPosition);
            }
        }
    }

    /// <summary>
    /// Sets up the torchesDict (if not loaded from a saved game) and places torches depending on wall positions
    /// (torches are always attached to walls)
    /// </summary>
    /// <param name="sizeModifier">modifier to apply to the original size of the torch (from 0 to 1, 1 being the size of
    /// the Tile)</param>
    public void PlaceTorches(float sizeModifier)
    {
        if (torchesDict == null)
        {
            SetupTorchesDict();
        }
        if (torchesDict == null)  // there are no walls where torches can be attached
        {
            return;
        }

        foreach (Vector2Int wallPosition in torchesDict.Keys)
        {
            foreach (Vector2Int relativePosition in torchesDict[wallPosition])
            {
                SceneryToken torch = dungeon.GetTile(wallPosition).PlaceItem("light", "torch");

                // torches are next to the side of the wall facing the free tile. Their base points to that tile.
                // relativePosition is (row, column): rows increase downwards, so the sign of y is inverted
                Vector3 direction = new Vector3(relativePosition.y, -relativePosition.x, 0);
                float distanceToCenter = (1 - sizeModifier) / 2;
                torch.transform.position += direction * distanceToCenter;
                torch.transform.rotation = Quaternion.LookRotation(Vector3.forward, -direction);
                torch.transform.localScale = Vector3.one * sizeModifier;

                torchLights.Add(torch.GetComponent<Light2D>());
            }
        }
    }

    /// <summary>
    /// Forgets a torch that is about to be deleted
    /// </summary>
    /// <param name="torch">torch to remove</param>
    public void RemoveTorch(SceneryToken torch)
    {
        torchLights.Remove(torch.GetComponent<Light2D>());
    }
}
