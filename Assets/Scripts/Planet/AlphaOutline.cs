// Assets/Scripts/Planet/AlphaOutline.cs
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Traces the outlines of the opaque area of a pixel buffer at full resolution.
///
/// It replaces Sprite.Create(generateFallbackPhysicsShape: true) for terrain that changes during a
/// match. That call examines the whole texture and froze the game for 45-90 ms per explosion on a
/// 1280x1280 planet. Shrinking the texture first made it cheaper but moved the collider away from
/// the art. This one walks only along the edges, so it is both faster and closer to the art.
/// </summary>
public class AlphaOutline
{
    // Rows between two searches for a new outline. Anything lower than this many pixels is missed,
    // which is fine: such crumbs are dropped by MinArea anyway.
    const int RowStep = 4;

    // Outlines that enclose fewer pixels than this are left out.
    const float MinArea = 36f;

    readonly int _w, _h;
    readonly byte[] _seen;          // left edges already walked in this pass
    byte _pass;
    readonly List<Vector2Int> _corners = new List<Vector2Int>(4096);
    readonly Stack<Vector2Int> _ranges = new Stack<Vector2Int>();
    bool[] _keep = new bool[4096];

    public AlphaOutline(int width, int height)
    {
        _w = width;
        _h = height;
        _seen = new byte[width * height];
    }

    /// <summary>
    /// Fills <paramref name="paths"/> with closed outlines in pixel coordinates (0,0 is the lower
    /// left corner of the first pixel). Holes come out as outlines of their own.
    /// </summary>
    /// <param name="tolerance">How far, in pixels, a simplified outline may leave the real edge.</param>
    public void Trace(Color32[] pixels, int minAlpha, float tolerance, List<Vector2[]> paths)
    {
        paths.Clear();
        if (++_pass == 0)
        {
            System.Array.Clear(_seen, 0, _seen.Length);
            _pass = 1;
        }

        for (int y = 0; y < _h; y += RowStep)
        {
            int row = y * _w;
            bool before = false;
            for (int x = 0; x < _w; x++)
            {
                bool solid = pixels[row + x].a >= minAlpha;
                if (solid && !before && _seen[row + x] != _pass)
                {
                    Walk(pixels, minAlpha, x, y);
                    if (Mathf.Abs(Area()) >= MinArea)
                    {
                        var path = Simplify(tolerance);
                        if (path.Length >= 3) paths.Add(path);
                    }
                }
                before = solid;
            }
        }
    }

    bool Solid(Color32[] pixels, int minAlpha, int x, int y)
        => x >= 0 && y >= 0 && x < _w && y < _h && pixels[y * _w + x].a >= minAlpha;

    /// <summary>Follows one edge with the solid side on the right and stores every turn.</summary>
    void Walk(Color32[] pixels, int minAlpha, int startX, int startY)
    {
        _corners.Clear();
        int x = startX, y = startY, dir = 0;   // 0 up, 1 right, 2 down, 3 left
        do
        {
            switch (dir)
            {
                case 0: _seen[y * _w + x] = _pass; y++; break;
                case 1: x++; break;
                case 2: y--; break;
                default: x--; break;
            }

            bool left, right;   // the two pixels ahead of the new corner
            switch (dir)
            {
                case 0:  left = Solid(pixels, minAlpha, x - 1, y);     right = Solid(pixels, minAlpha, x, y);         break;
                case 1:  left = Solid(pixels, minAlpha, x, y);         right = Solid(pixels, minAlpha, x, y - 1);     break;
                case 2:  left = Solid(pixels, minAlpha, x, y - 1);     right = Solid(pixels, minAlpha, x - 1, y - 1); break;
                default: left = Solid(pixels, minAlpha, x - 1, y - 1); right = Solid(pixels, minAlpha, x - 1, y);     break;
            }

            int turned = !right ? (dir + 1) & 3 : left ? (dir + 3) & 3 : dir;
            if (turned != dir) _corners.Add(new Vector2Int(x, y));
            dir = turned;
        }
        while (x != startX || y != startY || dir != 0);
    }

    float Area()
    {
        long twice = 0;
        for (int i = 0, j = _corners.Count - 1; i < _corners.Count; j = i++)
            twice += (long)_corners[j].x * _corners[i].y - (long)_corners[i].x * _corners[j].y;
        return twice * 0.5f;
    }

    /// <summary>Douglas-Peucker on the closed loop, split at the corner farthest from the first.</summary>
    Vector2[] Simplify(float tolerance)
    {
        int n = _corners.Count;
        if (_keep.Length < n) _keep = new bool[n * 2];
        System.Array.Clear(_keep, 0, n);

        int far = 0;
        long best = -1;
        for (int i = 1; i < n; i++)
        {
            long dx = _corners[i].x - _corners[0].x, dy = _corners[i].y - _corners[0].y;
            long d = dx * dx + dy * dy;
            if (d > best) { best = d; far = i; }
        }

        _keep[0] = _keep[far] = true;
        _ranges.Clear();
        _ranges.Push(new Vector2Int(0, far));
        _ranges.Push(new Vector2Int(far, n));   // n stands for the first corner again
        int kept = 2;
        while (_ranges.Count > 0)
        {
            var range = _ranges.Pop();
            Vector2 a = _corners[range.x], b = _corners[range.y % n];
            Vector2 ab = b - a;
            float length = ab.magnitude;
            float worst = tolerance;
            int at = -1;
            for (int i = range.x + 1; i < range.y; i++)
            {
                float px = _corners[i].x - a.x, py = _corners[i].y - a.y;
                float d = length > 0f ? Mathf.Abs(ab.x * py - ab.y * px) / length : Mathf.Sqrt(px * px + py * py);
                if (d > worst) { worst = d; at = i; }
            }
            if (at < 0) continue;
            _keep[at] = true;
            kept++;
            _ranges.Push(new Vector2Int(range.x, at));
            _ranges.Push(new Vector2Int(at, range.y));
        }

        var path = new Vector2[kept];
        for (int i = 0, k = 0; i < n; i++)
            if (_keep[i]) path[k++] = _corners[i];
        return path;
    }
}
