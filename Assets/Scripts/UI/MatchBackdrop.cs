using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Space behind the planets in a match: the menu's deep violet instead of one flat colour, soft
/// nebula glows and stars. Placed in the world (not on the camera), so moving and turning the
/// camera is visible against it. Purely visual, no colliders.
/// </summary>
public static class MatchBackdrop
{
    const int   Seed        = 731;
    const int   StarCount   = 900;
    const int   NebulaCount = 14;
    const float Extent      = 75f;    // beyond DeathBoundary (52) plus half a screen
    const int   Order       = -1000;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneNames.Game) return;
        var cam = Camera.main;
        if (cam != null)
        {
            var bg = UiTheme.BgSpaceMid;
            cam.backgroundColor = new Color(bg.r, bg.g, bg.b, 1f);
        }

        // A private generator keeps UnityEngine.Random untouched for gameplay code.
        var rng  = new System.Random(Seed);
        var root = new GameObject("MatchBackdrop").transform;

        for (int i = 0; i < NebulaCount; i++)
        {
            Color c = Color.Lerp(UiTheme.BgSpaceTop, i % 3 == 0 ? UiTheme.MenuGradBot : UiTheme.Blue, 0.35f);
            c.a = Range(rng, 0.25f, 0.45f);
            Add(root, UiKit.GlowSprite, rng, c, Range(rng, 28f, 60f), Order);
        }
        for (int i = 0; i < StarCount; i++)
        {
            Color c = Color.Lerp(Color.white, UiTheme.IceBlue, Range(rng, 0f, 1f));
            c.a = Range(rng, 0.35f, 0.95f);
            Add(root, UiKit.CircleSprite, rng, c, Range(rng, 0.04f, 0.13f), Order + 1);
        }
    }

    static void Add(Transform root, Sprite sprite, System.Random rng, Color color, float size, int order)
    {
        var go = new GameObject("Dot");
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(Range(rng, -Extent, Extent), Range(rng, -Extent, Extent), 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite       = sprite;
        sr.color        = color;
        sr.sortingOrder = order;
        go.transform.localScale = Vector3.one * (size / sprite.bounds.size.x);
    }

    static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
}
