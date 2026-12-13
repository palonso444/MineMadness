using System.Collections.Generic;
using UnityEngine;


/// <summary>
/// Module to generate ASCII-based blueprints of dungeon rooms.
/// Supports multiple item kinds per position.
/// All positions are Vector2Int(row, column)
/// </summary>
public class Blueprint
{
    // one dictionary per position. Keys are item kinds, values are the items (null if there is no item of that kind)
    public List<List<Dictionary<string, string>>> layout;
    public int yAxis;
    public int xAxis;
    public int area;

    /// <summary>
    /// Creates an empty blueprint of the specified dimensions
    /// </summary>
    /// <param name="yAxis">number of rows</param>
    /// <param name="xAxis">number of columns</param>
    public Blueprint(int yAxis, int xAxis)
    {
        this.yAxis = yAxis;
        this.xAxis = xAxis;
        area = yAxis * xAxis;
        GenerateEmptyLayout();
    }

    /// <summary>
    /// Creates a blueprint from an existing layout (needed when loading a game)
    /// </summary>
    /// <param name="layout">layout of the blueprint</param>
    public Blueprint(List<List<Dictionary<string, string>>> layout)
    {
        this.layout = layout;
        yAxis = layout.Count;
        xAxis = layout[0].Count;
        area = yAxis * xAxis;
    }

    /// <summary>
    /// Creates the dictionary of a position without items
    /// </summary>
    /// <returns>empty position</returns>
    private Dictionary<string, string> GetEmptyPosition()
    {
        return new Dictionary<string, string>()
        {
            {"player", null},
            {"monster", null},
            {"trap", null},
            {"wall", null},
            {"pickable", null},
            {"treasure", null},
            {"exit", null}
        };
    }

    /// <summary>
    /// Gets the distance between two positions
    /// </summary>
    /// <param name="position1">coordinates of position 1</param>
    /// <param name="position2">coordinates of position 2</param>
    /// <returns>distance between the two positions</returns>
    public static int GetDistance(Vector2Int position1, Vector2Int position2)
    {
        return Mathf.Abs(position1.x - position2.x) + Mathf.Abs(position1.y - position2.y);
    }

    /// <summary>
    /// Creates an empty grid of points of the dimensions of the blueprint
    /// </summary>
    private void GenerateEmptyLayout()
    {
        layout = new List<List<Dictionary<string, string>>>();

        for (int y = 0; y < yAxis; y++)
        {
            List<Dictionary<string, string>> row = new List<Dictionary<string, string>>();
            for (int x = 0; x < xAxis; x++)
            {
                row.Add(GetEmptyPosition());
            }
            layout.Add(row);
        }
    }

    /// <summary>
    /// Returns a list of all coordinates of the spots of the grid (y,x)
    /// </summary>
    /// <returns>list of coordinates</returns>
    private List<Vector2Int> GenerateSpotList()
    {
        List<Vector2Int> spots = new List<Vector2Int>();

        for (int y = 0; y < yAxis; y++)
        {
            for (int x = 0; x < xAxis; x++)
            {
                spots.Add(new Vector2Int(y, x));
            }
        }

        return spots;
    }

    /// <summary>
    /// Takes a random spot out of a list of spots
    /// </summary>
    /// <param name="spots">list of spots. The returned spot is removed from it</param>
    /// <returns>random spot</returns>
    private Vector2Int TakeRandomSpot(List<Vector2Int> spots)
    {
        int index = Random.Range(0, spots.Count);
        Vector2Int spot = spots[index];
        spots.RemoveAt(index);
        return spot;
    }

    /// <summary>
    /// Returns the value of the specified position of the grid
    /// </summary>
    /// <param name="position">coordinates of the position whose value must be returned</param>
    /// <returns>contents of the specified position</returns>
    public Dictionary<string, string> GetPosition(Vector2Int position)
    {
        return layout[position.x][position.y];
    }

    /// <summary>
    /// Checks if the passed position has an item
    /// </summary>
    /// <param name="position">coordinates of the position to check</param>
    /// <param name="item">char of the item to check</param>
    /// <returns>true if it has the item, false otherwise</returns>
    public bool HasItem(Vector2Int position, string item)
    {
        return GetPosition(position)[ItemsKinds.GetItemKind(item)] == item;
    }

    /// <summary>
    /// Checks if the passed position has an item of the passed kind
    /// </summary>
    /// <param name="position">coordinates of the position to check</param>
    /// <param name="itemKind">kind of the item to check</param>
    /// <returns>true if it has the item, false otherwise</returns>
    public bool HasItemKind(Vector2Int position, string itemKind)
    {
        return GetPosition(position)[itemKind] != null;
    }

    /// <summary>
    /// Returns true if there are no items in the given position
    /// </summary>
    /// <param name="position">coordinates of the position</param>
    /// <returns>true if the position is free, false otherwise</returns>
    public bool PositionIsFree(Vector2Int position)
    {
        foreach (string value in GetPosition(position).Values)
        {
            if (value != null)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Places the specified item at the specified position of the map. Overwrites position if not free.
    /// </summary>
    /// <param name="item">item to place</param>
    /// <param name="position">coordinates of the position where to place the item</param>
    public void PlaceItem(string item, Vector2Int position)
    {
        GetPosition(position)[ItemsKinds.GetItemKind(item)] = item;
    }

    /// <summary>
    /// Places a given number of items in the map. Does not overwrite occupied positions. Items not possible to place
    /// are skipped
    /// </summary>
    /// <param name="item">item to place</param>
    /// <param name="numberOfItems">number of items to place</param>
    public void PlaceItems(string item, int numberOfItems = 1)
    {
        List<Vector2Int> availableSpots = GenerateSpotList();

        for (int i = 0; i < numberOfItems; i++)
        {
            while (availableSpots.Count > 0)
            {
                Vector2Int spot = TakeRandomSpot(availableSpots);
                if (PositionIsFree(spot))
                {
                    PlaceItem(item, spot);
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Places items grouped between a minimum and maximum distance. Items not possible to place between specified
    /// distances are skipped.
    /// </summary>
    /// <param name="items">list containing the items to place grouped</param>
    /// <param name="minDist">minimum distance to be kept between ALL items</param>
    /// <param name="maxDist">maximum distance to be kept between items. If lower than minDist, minDist is used</param>
    /// <param name="scatter">if set to true, maxDist is required only to one of the items placed, resulting in a more
    /// scattered positioning but guarantees that all items are placed in most of the cases.</param>
    public void PlaceItemsAsGroup(List<string> items, int minDist, int maxDist = 0, bool scatter = true)
    {
        Queue<string> itemsToPlace = new Queue<string>(items);
        List<Vector2Int> availableSpots = GenerateSpotList();
        List<Vector2Int> placedPositions = new List<Vector2Int>();

        Vector2Int firstPosition = TakeRandomSpot(availableSpots);
        PlaceItem(itemsToPlace.Dequeue(), firstPosition);
        placedPositions.Add(firstPosition);

        maxDist = Mathf.Max(minDist, maxDist);

        while (availableSpots.Count > 0 && itemsToPlace.Count > 0)
        {
            Vector2Int candPosition = TakeRandomSpot(availableSpots);

            bool tooClose = false;
            int positionsInRange = 0;
            foreach (Vector2Int position in placedPositions)
            {
                int distance = GetDistance(candPosition, position);
                if (distance < minDist)
                {
                    tooClose = true;
                }
                if (distance <= maxDist)
                {
                    positionsInRange += 1;
                }
            }

            if (tooClose)
            {
                continue;
            }

            int requiredInRange = scatter ? 1 : placedPositions.Count;
            if (positionsInRange < requiredInRange)
            {
                continue;
            }

            placedPositions.Add(candPosition);
            PlaceItem(itemsToPlace.Dequeue(), candPosition);
        }
    }

    /// <summary>
    /// Places a given number of items in the map in the same position as other items. It places one item of each type
    /// at the time to avoid placing all the items of a type in a row. Does not overwrite positions occupied by items
    /// placed by this same method. Items not possible to place are skipped
    /// </summary>
    /// <param name="numbersOfItems">dictionary containing the items as keys and the number of items to place as
    /// values</param>
    /// <param name="onTopKind">kind of the items on top of which the new ones are placed</param>
    /// <param name="skip">list of items of onTopKind on which nothing should be placed</param>
    /// <returns>dictionary with the number of items placed</returns>
    public Dictionary<string, int> PlaceItemsOnTopShuffled(Dictionary<string, int> numbersOfItems, string onTopKind,
                                                           List<string> skip)
    {
        List<Vector2Int> availableSpots = GenerateSpotList();
        Dictionary<string, int> placedItems = new Dictionary<string, int>();
        int totalItems = 0;

        foreach (string item in numbersOfItems.Keys)
        {
            placedItems[item] = 0;
            totalItems += numbersOfItems[item];
        }

        for (int i = 0; i < totalItems; i++)
        {
            foreach (string item in numbersOfItems.Keys)
            {
                if (placedItems[item] >= numbersOfItems[item])
                {
                    continue;
                }

                while (availableSpots.Count > 0)
                {
                    Vector2Int spot = TakeRandomSpot(availableSpots);

                    if (HasItemKind(spot, onTopKind)
                        && !HasItemKind(spot, ItemsKinds.GetItemKind(item))
                        && !skip.Contains(GetPosition(spot)[onTopKind]))
                    {
                        PlaceItem(item, spot);
                        placedItems[item] += 1;
                        break;
                    }
                }
            }
        }

        return placedItems;
    }
}
