using UnityEngine;

/// <summary>Planet sprites used by the maps and the menu (Resources/Maps/MapArt).</summary>
public class MapArt : ScriptableObject
{
    [Tooltip("Indexed by MapCatalog.PlanetSpec.art: 0 mint, 1 red, 2 violet. All 1280 px with a 512 px solid radius.")]
    public Sprite[] planets;

    static MapArt _instance;

    static MapArt Instance
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<MapArt>("Maps/MapArt");
            return _instance;
        }
    }

    /// <summary>Planet sprite by index, or null when the asset is missing.</summary>
    public static Sprite Planet(int index)
    {
        var art = Instance;
        if (art == null || art.planets == null || index < 0 || index >= art.planets.Length) return null;
        return art.planets[index];
    }
}
