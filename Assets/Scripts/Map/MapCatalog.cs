using UnityEngine;

/// <summary>One planet of a map, in world units.</summary>
public readonly struct PlanetSpec
{
    public readonly Vector2 Position;
    public readonly float   Radius;
    public readonly float   GravityRadius;
    public readonly int     Art;   // MapArt.planets index

    public PlanetSpec(float x, float y, float radius, float gravityRadius, int art)
    {
        Position      = new Vector2(x, y);
        Radius        = radius;
        GravityRadius = gravityRadius;
        Art           = art;
    }
}

public sealed class MapDefinition
{
    public readonly string       Id;
    public readonly string       Name;      // localization key
    /// <summary>The planet placed in the scene is used as it is; Planets only feeds the preview.</summary>
    public readonly bool         UsesScenePlanet;
    public readonly PlanetSpec[] Planets;

    public MapDefinition(string id, string name, bool usesScenePlanet, params PlanetSpec[] planets)
    {
        Id = id; Name = name; UsesScenePlanet = usesScenePlanet; Planets = planets;
    }
}

/// <summary>
/// Planet layouts of the match maps (docs/VISION.md, "map variety"). Radii and distances were
/// chosen with a shot simulation (muzzle speed 18, planet gravity 20): from a random spot, a
/// shot can reach the opponent in about 80% of the cases on the two multi-planet maps.
/// </summary>
public static class MapCatalog
{
    public const string ArenaId = "CosmicArena";
    public const string TwinId  = "TwinWorlds";
    public const string TripleId = "TripleOrbit";

    public static readonly MapDefinition[] All =
    {
        new MapDefinition(ArenaId, "Cosmic Arena", true,
            new PlanetSpec(0f, 0f, 20.5f, 41.4f, 0)),

        new MapDefinition(TwinId, "Twin Worlds", false,
            new PlanetSpec(-10f, 0f, 7f, 18f, 1),
            new PlanetSpec( 10f, 0f, 7f, 18f, 2)),

        // The small moon in the middle bends the shots that cross it. Its gravity radius is below
        // SpawnPositioning.SpawnPlanetMinShare of the others, so nobody spawns on it.
        new MapDefinition(TripleId, "Triple Orbit", false,
            new PlanetSpec(-8f, -4.4f, 5f, 12f, 0),
            new PlanetSpec( 8f, -4.4f, 5f, 12f, 1),
            new PlanetSpec( 0f,  8.8f, 5f, 12f, 2),
            new PlanetSpec( 0f,  0f, 1.6f, 5f, 2)),
    };

    /// <summary>Index of a map id; unknown ids fall back to the first map.</summary>
    public static int IndexOf(string id)
    {
        for (int i = 0; i < All.Length; i++)
            if (All[i].Id == id) return i;
        return 0;
    }

    public static string RandomId() => All[Random.Range(0, All.Length)].Id;
}
