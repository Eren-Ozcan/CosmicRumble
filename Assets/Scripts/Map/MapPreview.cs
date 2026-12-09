using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws a map's planets, to scale, inside a UI box.</summary>
public static class MapPreview
{
    public static void Build(GameObject parent, MapDefinition map, Vector2 center, Vector2 size)
    {
        Vector2 min = Vector2.one * float.MaxValue, max = -min;
        foreach (var p in map.Planets)
        {
            min = Vector2.Min(min, p.Position - Vector2.one * p.Radius);
            max = Vector2.Max(max, p.Position + Vector2.one * p.Radius);
        }
        Vector2 span  = max - min;
        float   scale = Mathf.Min(size.x / span.x, size.y / span.y);
        Vector2 mid   = (min + max) * 0.5f;

        foreach (var p in map.Planets)
        {
            var go = new GameObject("Planet");
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            var art = MapArt.Planet(p.Art);
            img.sprite = art != null ? art : UiKit.CircleSprite;
            if (art == null) img.color = UiTheme.Blue;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            // The body fills 1024 of the art's 1280 px.
            rt.sizeDelta = Vector2.one * (p.Radius * 2f * scale * (art != null ? 1.25f : 1f));
            rt.anchoredPosition = center + (p.Position - mid) * scale;
        }
    }
}
