using UnityEngine;

/// <summary>
/// Replaces the scene's plain coloured squares with procedurally painted pixel art (see PixelArt)
/// when the game starts. Objects are recognised by name; each keeps its exact position and size,
/// so the court layout, walls and goals that GameManager reads from renderer bounds don't change.
/// In the editor (outside Play mode) the scene still shows the simple squares.
/// </summary>
public static class EnvironmentArt
{
    /// <summary>Texture pixels per world unit for the scenery.</summary>
    public const float PixelsPerUnit = 24f;

    public static void Apply()
    {
        var renderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
        foreach (var sr in renderers)
        {
            if (sr.GetComponent<PlayerController>() != null || sr.GetComponent<Tagger>() != null) continue;
            if (TryGetKind(sr.gameObject.name, sr.bounds.size, out ArtKind kind)) Paint(sr, kind);
        }
    }

    private static bool TryGetKind(string name, Vector3 size, out ArtKind kind)
    {
        kind = ArtKind.Grass;
        if (name == "Ground") kind = ArtKind.Grass;
        else if (name == "MainPath") kind = ArtKind.Path;
        else if (name == "SidePath") kind = ArtKind.StartStrip;
        else if (name.StartsWith("HorizontalLine") || name == "CenterLine") kind = ArtKind.Chalk;
        else if (name.EndsWith("Fence")) kind = size.x >= size.y ? ArtKind.FenceH : ArtKind.FenceV;
        else if (name == "HouseBody") kind = ArtKind.HouseWall;
        else if (name == "HouseRoof") kind = ArtKind.Roof;
        else if (name == "HouseDoor") kind = ArtKind.Door;
        else if (name.StartsWith("Window")) kind = ArtKind.Window;
        else if (name == "TreeTrunk") kind = ArtKind.Trunk;
        else if (name == "TreeLeaves") kind = ArtKind.Canopy;
        else if (name.StartsWith("Bush")) kind = ArtKind.Bush;
        else if (name.StartsWith("Rock")) kind = ArtKind.Rock;
        else return false;
        return true;
    }

    private static void Paint(SpriteRenderer sr, ArtKind kind)
    {
        Bounds before = sr.bounds;
        int w = Mathf.Max(1, Mathf.RoundToInt(before.size.x * PixelsPerUnit));
        int h = Mathf.Max(1, Mathf.RoundToInt(before.size.y * PixelsPerUnit));

        PixelCanvas canvas = PixelArt.Paint(kind, w, h, SeedFor(sr.gameObject.name, before.center));
        var pixels = new Color32[w * h];
        for (int i = 0; i < pixels.Length; i++)
        {
            Rgba p = canvas.Px[i];
            pixels[i] = new Color32(p.r, p.g, p.b, p.a);
        }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = "Art_" + sr.gameObject.name,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        tex.SetPixels32(pixels);
        tex.Apply(false, true); // upload and free the CPU copy

        sr.drawMode = SpriteDrawMode.Simple;
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
        sr.color = Color.white;

        // Keep the exact world size and centre the object had before.
        Bounds after = sr.bounds;
        Vector3 s = sr.transform.localScale;
        if (after.size.x > 0f) s.x *= before.size.x / after.size.x;
        if (after.size.y > 0f) s.y *= before.size.y / after.size.y;
        sr.transform.localScale = s;
        Vector3 shift = before.center - sr.bounds.center;
        sr.transform.position += new Vector3(shift.x, shift.y, 0f);
    }

    /// <summary>Stable per-object seed so every run (and the preview tool) paints the same picture.</summary>
    private static int SeedFor(string name, Vector3 center)
    {
        unchecked
        {
            int h = 17;
            foreach (char ch in name) h = h * 31 + ch;
            h = h * 31 + Mathf.RoundToInt(center.x * 10f);
            h = h * 31 + Mathf.RoundToInt(center.y * 10f);
            return h;
        }
    }
}
