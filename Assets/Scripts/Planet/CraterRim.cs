using UnityEngine;

/// <summary>
/// Draws the edge of a crater into the planet: a dark outline, a bright lip and a shadow that fades
/// into the ground, so that a hole reads as broken rock and not as a cut in paper. It only colours:
/// solid pixels stay solid, so the collider does not change.
/// </summary>
public sealed class CraterRim
{
    // World units from the hole.
    private const float OutlineEnd = 0.10f, LipEnd = 0.25f, ShadowEnd = 0.95f;
    private const byte  Far = 255;

    // The alpha runs over this many pixels on each side of a crater's edge instead of jumping, and
    // PlanetSurface.shader draws the edge where it passes one half. A jump showed as a staircase.
    private const float RampPx = 1.5f;

    private static readonly Color Outline = new Color32(20, 16, 46, 255);
    private static readonly Color Shadow  = new Color32(38, 30, 84, 255);
    private static readonly Color Lip     = new Color32(255, 236, 200, 255);

    /// <summary>A removed pixel: invisible, but in the outline's colour. The GPU blends neighbouring
    /// pixels, and the old ground colour showed as a thin light line inside the crater.</summary>
    public static readonly Color32 Hole = new Color32(20, 16, 46, 0);

    private readonly Color32[] _ground;   // the picture without any rim
    private readonly byte[]    _near;     // distance to the nearest hole, 0..254 over the width; Far = none
    private readonly byte      _solidAlpha;
    private readonly bool[]    _dug;      // a dug pixel can keep a trace of alpha, so alpha cannot tell

    /// <summary>How far around a hole the ground changes.</summary>
    public int WidthPx { get; }

    public CraterRim(Color32[] picture, float pixelsPerUnit, int groundAlphaThreshold)
    {
        _ground = (Color32[])picture.Clone();
        _near   = new byte[picture.Length];
        for (int i = 0; i < _near.Length; i++) _near[i] = Far;
        _dug = new bool[picture.Length];
        WidthPx     = Mathf.Max(1, Mathf.CeilToInt(ShadowEnd * pixelsPerUnit));
        _solidAlpha = (byte)Mathf.Min(255, groundAlphaThreshold + 2);
    }

    /// <summary>Removes one pixel that lies this deep inside a hole. False if it was gone already.</summary>
    public bool Dig(Color32[] pixels, int index, float depthPx)
    {
        Color32 hole = Hole;
        float left = (_solidAlpha - 4) * (1f - Mathf.Clamp01(depthPx / RampPx));   // always below solid
        hole.a = (byte)Mathf.Min(pixels[index].a, left);
        pixels[index] = hole;
        if (_dug[index]) return false;
        _dug[index] = true;
        return true;
    }

    /// <summary>Colours one pixel that lies this far from a new hole. Where two holes meet the nearer
    /// one counts.</summary>
    public void Paint(Color32[] pixels, int index, float distancePx)
    {
        byte alpha = pixels[index].a;
        if (_dug[index] || alpha < _solidAlpha) return;   // the glow around the planet has no rim
        int near = Mathf.RoundToInt(Mathf.Max(0f, distancePx) / WidthPx * 254f);
        if (near >= _near[index]) return;
        _near[index] = (byte)near;

        float d      = near / 254f * ShadowEnd;
        Color ground = _ground[index];
        Color c      = Color.Lerp(ground, Shadow, 0.62f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(OutlineEnd, ShadowEnd, d))));
        c            = Color.Lerp(c, Color.Lerp(ground, Lip, 0.45f), 0.8f * (1f - Mathf.InverseLerp(LipEnd - 0.05f, LipEnd + 0.05f, d)));
        c            = Color.Lerp(c, Outline, 1f - Mathf.InverseLerp(OutlineEnd - 0.03f, OutlineEnd + 0.02f, d));

        Color32 result = c;
        result.a = (byte)Mathf.Min(alpha, Mathf.Lerp(_solidAlpha, 255f, distancePx / RampPx));
        pixels[index] = result;
    }
}
