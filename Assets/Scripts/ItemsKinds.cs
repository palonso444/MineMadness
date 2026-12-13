using System.Collections.Generic;


/// <summary>
/// This dictionary is for the use of the Blueprint class
/// </summary>
public static class ItemsKinds
{
    private static Dictionary<string, string> itemsKinds = new Dictionary<string, string>()
    {
        {"%", "player"},
        {"?", "player"},
        {"&", "player"},
        {"K", "monster"},
        {"L", "monster"},
        {"B", "monster"},
        {"H", "monster"},
        {"G", "monster"},
        {"R", "monster"},
        {"O", "monster"},
        {"N", "monster"},
        {"Y", "monster"},
        {"S", "monster"},
        {"W", "monster"},
        {"D", "monster"},
        {"P", "monster"},
        {"V", "monster"},
        {"A", "monster"},
        {"C", "monster"},
        {"#", "wall"},
        {"{", "wall"},
        {"*", "wall"},
        {"p", "pickable"},
        {"x", "pickable"},
        {"j", "pickable"},
        {"c", "pickable"},
        {"l", "pickable"},
        {"w", "pickable"},
        {"t", "pickable"},
        {"h", "pickable"},
        {"d", "pickable"},
        {"o", "treasure"},
        {"!", "trap"},
        {" ", "exit"}
    };

    public static string GetItemKind(string item)
    {
        return itemsKinds[item];
    }
}
