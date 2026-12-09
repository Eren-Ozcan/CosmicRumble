using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Puts the chosen map into the match scene. Runs on sceneLoaded, after every Awake and before
/// every Start, so spawning (GameInitializer, NetworkPlayerSpawner) already sees the final
/// planets. The planet in the scene is the template: extra planets are copies of it with
/// another place, size and sprite.
///
/// Online the server's choice wins: TurnManager carries it in a NetworkVariable and calls
/// Apply on the clients. Planet names are the same on every machine, because
/// DestructiblePlanet.StableIndex sorts by name.
/// </summary>
public static class MatchMap
{
    /// <summary>Index in MapCatalog.All of the map that is in the scene now.</summary>
    public static int CurrentIndex { get; private set; }

    /// <summary>Radius of the solid body in the 1280 px planet art, in sprite units (512 px, 100 px per unit).</summary>
    const float ArtRadius = 5.12f;

    static GameObject _scenePlanet;
    static readonly List<GameObject> _built = new List<GameObject>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneNames.Game) return;

        _built.Clear();
        _scenePlanet = null;
        CurrentIndex = 0;

        var source = Object.FindFirstObjectByType<GravitySource>();
        if (source == null)
        {
            Debug.LogError("[MatchMap] No planet in the match scene, the map cannot be built.");
            return;
        }
        _scenePlanet = source.transform.root.gameObject;
        Apply(MapCatalog.IndexOf(LobbyData.MapName));
    }

    public static void Apply(int index)
    {
        if (_scenePlanet == null) return;
        if (index < 0 || index >= MapCatalog.All.Length) index = 0;
        LobbyData.MapName = MapCatalog.All[index].Id;   // a client that becomes host keeps the map
        if (index == CurrentIndex) return;
        CurrentIndex = index;

        foreach (var go in _built)
        {
            if (go == null) continue;
            go.SetActive(false);
            Object.Destroy(go);
        }
        _built.Clear();

        var map = MapCatalog.All[index];
        _scenePlanet.SetActive(false);
        if (map.UsesScenePlanet)
        {
            _scenePlanet.SetActive(true);
        }
        else
        {
            for (int i = 0; i < map.Planets.Length; i++)
                _built.Add(BuildPlanet(map.Planets[i], i));
        }
        Physics2D.SyncTransforms();
        // A client gets the server's map after its own GravityManager may have started.
        if (GravityManager.Instance != null) GravityManager.Instance.RefreshStrategy();
        Debug.Log($"[MatchMap] {map.Id}: {(map.UsesScenePlanet ? 1 : map.Planets.Length)} planet(s)");
    }

    static GameObject BuildPlanet(PlanetSpec spec, int index)
    {
        // The template is inactive here, so the copy wakes up only after it is set up.
        var root = Object.Instantiate(_scenePlanet);
        root.name = "MapPlanet_" + index;

        var body   = root.GetComponentInChildren<DestructiblePlanet>(true);
        var source = root.GetComponentInChildren<GravitySource>(true);

        body.name = "Planet_" + index;
        body.physicsDownsampleFactor = 4;   // several planets are prepared at once
        var art = MapArt.Planet(spec.Art);
        if (art != null) body.GetComponent<SpriteRenderer>().sprite = art;

        source.name          = "Gravity_" + index;
        source.gravityRadius = spec.GravityRadius;

        float scale = spec.Radius / ArtRadius;
        root.transform.localScale = new Vector3(scale, scale, 1f);
        root.transform.position  += (Vector3)spec.Position - body.transform.position;

        root.SetActive(true);
        body.Prepare();   // spawning needs the finished collider in this frame
        return root;
    }
}
