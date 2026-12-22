using UnityEngine;

/// <summary>
/// Makes a character easy to find in a match: a soft light behind the body, so that dark clothes
/// do not sink into dark space, and a gold arrow over the name tag while it is this character's turn.
/// The body sprite itself is not touched (no outline; its colour belongs to ShieldSkill).
/// Created by <see cref="CharacterNameTag"/>, so every character with a name has one.
/// </summary>
[DefaultExecutionOrder(201)]   // after the camera and the tags, see CharacterNameTag
public class CharacterHighlight : MonoBehaviour
{
    // World units.
    const float LightSize = 3.4f, ArrowSize = 0.42f, TagHeight = 1.23f, ArrowGap = 0.46f, BobHeight = 0.07f;
    // Above the space backdrop, below the planets and the characters (order 0).
    const int   LightOrder = -10, ArrowOrder = 20;

    static Sprite s_arrow;

    GravityBody    _body;
    SpriteRenderer _light, _arrow;

    void Awake()
    {
        _body  = GetComponent<GravityBody>();
        _light = Child("BodyLight", UiKit.GlowSprite, LightSize, LightOrder);
        _arrow = Child("TurnArrow", ArrowSprite(), ArrowSize, ArrowOrder);
        _arrow.color   = UiTheme.Gold;
        _arrow.enabled = false;
        SetLight(false);
    }

    /// <summary>True while the arrow marks this character as the one whose turn it is.</summary>
    public bool IsMarked => _arrow != null && _arrow.enabled;

    void LateUpdate()
    {
        var  turns = TurnManager.Instance;
        bool turn  = _body != null && turns != null && !turns.IsGameOver && turns.CurrentCharacter == _body;
        if (turn != _arrow.enabled)
        {
            _arrow.enabled = turn;
            SetLight(turn);
        }
        if (!turn) return;

        // Upright on the screen like the name tag, and on the far side of it: above a character that
        // stands, below one that hangs upside down.
        Quaternion view = WorldTagOrientation.Current;
        Vector3    up   = view * Vector3.up;
        bool   standing = Vector3.Dot(transform.up, up) >= 0f;
        float  distance = ArrowGap + Mathf.Sin(Time.unscaledTime * 4f) * BobHeight;
        _arrow.transform.SetPositionAndRotation(
            transform.TransformPoint(0f, TagHeight, 0f) + up * (standing ? distance : -distance),
            standing ? view : view * Quaternion.Euler(0f, 0f, 180f));
    }

    void SetLight(bool turn)
    {
        Color c = UiTheme.IceBlue;
        c.a = turn ? 0.42f : 0.28f;
        _light.color = c;
    }

    SpriteRenderer Child(string childName, Sprite sprite, float size, int order)
    {
        var go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * (size / sprite.bounds.size.x);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite       = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    /// <summary>A triangle that points down, with soft edges.</summary>
    static Sprite ArrowSprite()
    {
        if (s_arrow != null) return s_arrow;
        const int n = 64;
        var tex    = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float half = (y - 8f) / 44f * 26f;                      // half width of the triangle at this height
            float side = half - Mathf.Abs(x + 0.5f - n * 0.5f);
            float top  = 52f - y;
            float a    = Mathf.Clamp01(Mathf.Min(side, top) * 0.6f);
            pixels[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        s_arrow = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n, 0, SpriteMeshType.FullRect);
        return s_arrow;
    }
}
