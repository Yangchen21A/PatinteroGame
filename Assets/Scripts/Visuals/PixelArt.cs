// Procedural pixel-art painter for the scenery (grass, paths, fences, bahay kubo, trees, bushes, rocks).
//
// Plain C# with no UnityEngine dependency so it can also be compiled outside Unity to render
// preview images. EnvironmentArt turns the result into textures/sprites at runtime.
// Written in C# 5 syntax on purpose (the preview tool compiles it with an old compiler).
// Row 0 of every canvas is the BOTTOM row, as in Unity textures.

using System;

public struct Rgba
{
    public byte r, g, b, a;

    public Rgba(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }

    public static Rgba Hex(int rgb) { return new Rgba((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }

    public Rgba WithAlpha(byte alpha) { return new Rgba(r, g, b, alpha); }

    public static readonly Rgba Clear = new Rgba(0, 0, 0, 0);
}

public sealed class PixelCanvas
{
    public readonly int W, H;
    public readonly Rgba[] Px;

    public PixelCanvas(int w, int h) { W = w; H = h; Px = new Rgba[w * h]; }

    public bool In(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H; }
    public void Set(int x, int y, Rgba c) { if (In(x, y)) Px[y * W + x] = c; }
    public Rgba Get(int x, int y) { return In(x, y) ? Px[y * W + x] : Rgba.Clear; }
    public bool Opaque(int x, int y) { return In(x, y) && Px[y * W + x].a > 0; }

    public void Fill(Rgba c) { for (int i = 0; i < Px.Length; i++) Px[i] = c; }

    public void Rect(int x0, int y0, int w, int h, Rgba c)
    {
        for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++) Set(x, y, c);
    }
}

public enum ArtKind { Grass, Path, StartStrip, Chalk, FenceH, FenceV, HouseWall, Roof, Door, Window, Trunk, Canopy, Bush, Rock }

public static class PixelArt
{
    // ---------------- Palettes ----------------
    static readonly Rgba[] GrassPal = { Rgba.Hex(0x2f7a37), Rgba.Hex(0x3c8e3f), Rgba.Hex(0x4aa047), Rgba.Hex(0x5cb352), Rgba.Hex(0x77c562) };
    static readonly Rgba[] PathPal = { Rgba.Hex(0x9c7650), Rgba.Hex(0xb58d62), Rgba.Hex(0xc6a173), Rgba.Hex(0xd6b688), Rgba.Hex(0xe6cfa5) };
    static readonly Rgba[] EarthPal = { Rgba.Hex(0x4e3624), Rgba.Hex(0x654631), Rgba.Hex(0x77553b), Rgba.Hex(0x8a6647), Rgba.Hex(0xa07c58) };
    static readonly Rgba[] WoodPal = { Rgba.Hex(0x3b2416), Rgba.Hex(0x5c3b22), Rgba.Hex(0x7a5030), Rgba.Hex(0x93663e), Rgba.Hex(0xae8152) };
    static readonly Rgba[] BambooPal = { Rgba.Hex(0x8f7546), Rgba.Hex(0xb89c63), Rgba.Hex(0xd2b77c), Rgba.Hex(0xe3cc94), Rgba.Hex(0xf0deae) };
    static readonly Rgba[] ThatchPal = { Rgba.Hex(0x5a3f1e), Rgba.Hex(0x7a5a2a), Rgba.Hex(0x9a7539), Rgba.Hex(0xb08a4a), Rgba.Hex(0xc9a55e) };
    static readonly Rgba[] LeafPal = { Rgba.Hex(0x173d22), Rgba.Hex(0x245a2c), Rgba.Hex(0x2f7535), Rgba.Hex(0x429143), Rgba.Hex(0x62ad52), Rgba.Hex(0x8acb67) };
    static readonly Rgba[] BushPal = { Rgba.Hex(0x163a25), Rgba.Hex(0x1f5530), Rgba.Hex(0x2b6e3a), Rgba.Hex(0x3b884a), Rgba.Hex(0x58a35c), Rgba.Hex(0x7fc072) };
    static readonly Rgba[] RockPal = { Rgba.Hex(0x34343c), Rgba.Hex(0x55555f), Rgba.Hex(0x707079), Rgba.Hex(0x8d8d95), Rgba.Hex(0xafafb5), Rgba.Hex(0xcfcfd3) };
    static readonly Rgba[] CapizPal = { Rgba.Hex(0xcfc3a3), Rgba.Hex(0xe4dabd), Rgba.Hex(0xf4eedb) };

    // ---------------- Noise helpers ----------------
    static uint Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)seed * 374761393u + (uint)x * 668265263u + (uint)y * 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }
    }

    /// <summary>Deterministic random value in [0,1) for a pixel.</summary>
    static float Rand(int x, int y, int seed) { return (Hash(x, y, seed) & 0xFFFFFF) / 16777216f; }

    /// <summary>Smooth value noise in [0,1); larger cell = bigger blobs.</summary>
    static float Noise(float x, float y, float cell, int seed)
    {
        float fx = x / cell, fy = y / cell;
        int ix = (int)Math.Floor(fx), iy = (int)Math.Floor(fy);
        float tx = fx - ix, ty = fy - iy;
        tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
        float a = Rand(ix, iy, seed), b = Rand(ix + 1, iy, seed), c = Rand(ix, iy + 1, seed), d = Rand(ix + 1, iy + 1, seed);
        return (a + (b - a) * tx) * (1 - ty) + (c + (d - c) * tx) * ty;
    }

    // 4x4 ordered dither so shading bands break up in a pixel-art way.
    static readonly float[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    static float Dither(int x, int y) { return (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f - 0.5f; }

    static Rgba Pick(Rgba[] pal, float v, int x, int y, float ditherAmount)
    {
        v += Dither(x, y) * ditherAmount / pal.Length;
        int i = (int)Math.Floor(v * pal.Length);
        if (i < 0) i = 0; if (i >= pal.Length) i = pal.Length - 1;
        return pal[i];
    }

    // ---------------- Entry point ----------------
    public static PixelCanvas Paint(ArtKind kind, int w, int h, int seed)
    {
        var c = new PixelCanvas(Math.Max(1, w), Math.Max(1, h));
        switch (kind)
        {
            case ArtKind.Grass: Grass(c, seed); break;
            case ArtKind.Path: Ground(c, seed, PathPal, true); break;
            case ArtKind.StartStrip: Ground(c, seed, EarthPal, false); break;
            case ArtKind.Chalk: Chalk(c, seed); break;
            case ArtKind.FenceH: Fence(c, seed, true); break;
            case ArtKind.FenceV: Fence(c, seed, false); break;
            case ArtKind.HouseWall: HouseWall(c, seed); break;
            case ArtKind.Roof: Roof(c, seed); break;
            case ArtKind.Door: Door(c, seed); break;
            case ArtKind.Window: Window(c, seed); break;
            case ArtKind.Trunk: Trunk(c, seed); break;
            case ArtKind.Canopy: Foliage(c, seed, LeafPal, false); break;
            case ArtKind.Bush: Foliage(c, seed, BushPal, true); break;
            case ArtKind.Rock: Rock(c, seed); break;
        }
        return c;
    }

    // ---------------- Ground ----------------
    static void Grass(PixelCanvas c, int seed)
    {
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                // Big soft patches of lighter/darker grass plus fine speckle.
                float v = 0.25f + 0.45f * Noise(x, y, 22f, seed) + 0.2f * Noise(x, y, 6f, seed + 1) + 0.12f * (Rand(x, y, seed + 2) - 0.5f);
                c.Set(x, y, Pick(GrassPal, v, x, y, 0.8f));
            }

        // Grass tufts: a small "v" of light blades over a dark root.
        int tufts = c.W * c.H / 90;
        for (int i = 0; i < tufts; i++)
        {
            int x = (int)(Rand(i, 0, seed + 3) * c.W), y = (int)(Rand(i, 1, seed + 3) * c.H);
            c.Set(x, y, GrassPal[0]);
            c.Set(x - 1, y + 1, GrassPal[4]);
            c.Set(x + 1, y + 1, GrassPal[4]);
            c.Set(x, y + 1, GrassPal[3]);
        }

        // A few tiny flowers.
        Rgba[] petals = { Rgba.Hex(0xfff6d8), Rgba.Hex(0xffd84a), Rgba.Hex(0xf59ac1) };
        int flowers = c.W * c.H / 900;
        for (int i = 0; i < flowers; i++)
        {
            int x = (int)(Rand(i, 7, seed + 4) * c.W), y = (int)(Rand(i, 8, seed + 4) * c.H);
            Rgba p = petals[(int)(Rand(i, 9, seed + 4) * petals.Length) % petals.Length];
            c.Set(x - 1, y, p); c.Set(x + 1, y, p); c.Set(x, y - 1, p); c.Set(x, y + 1, p);
            c.Set(x, y, Rgba.Hex(0xe0a020));
        }
    }

    static void Ground(PixelCanvas c, int seed, Rgba[] pal, bool raggedEdges)
    {
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                float v = 0.3f + 0.35f * Noise(x, y, 10f, seed) + 0.25f * (Rand(x, y, seed + 1) - 0.5f);
                c.Set(x, y, Pick(pal, v, x, y, 0.6f));
            }

        // Pebbles: a light dot with a dark shadow pixel under it.
        int pebbles = c.W * c.H / 60;
        for (int i = 0; i < pebbles; i++)
        {
            int x = (int)(Rand(i, 0, seed + 5) * c.W), y = (int)(Rand(i, 1, seed + 5) * c.H);
            c.Set(x, y, pal[4]);
            c.Set(x, y - 1, pal[0]);
        }

        if (raggedEdges)
        {
            // Ragged edges so the grass shows through irregularly.
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    int edge = Math.Min(Math.Min(x, c.W - 1 - x), Math.Min(y, c.H - 1 - y));
                    if (edge == 0 && Rand(x, y, seed + 6) < 0.55f) c.Set(x, y, Rgba.Clear);
                    else if (edge == 1 && Rand(x, y, seed + 7) < 0.15f) c.Set(x, y, Rgba.Clear);
                }
        }
        else
        {
            // Packed earth start strip: darker rim.
            for (int x = 0; x < c.W; x++) { c.Set(x, 0, pal[0]); c.Set(x, c.H - 1, pal[1]); }
        }
    }

    static void Chalk(PixelCanvas c, int seed)
    {
        Rgba white = Rgba.Hex(0xf6f5ec), grey = Rgba.Hex(0xd9d8cc);
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                float r = Rand(x, y, seed);
                Rgba p = r < 0.18f ? grey : white;
                byte a = (byte)(r > 0.95f ? 140 : 255); // a few worn, see-through pixels
                c.Set(x, y, p.WithAlpha(a));
            }
    }

    // ---------------- Fence ----------------
    static void Fence(PixelCanvas c, int seed, bool horizontal)
    {
        int len = horizontal ? c.W : c.H, thick = horizontal ? c.H : c.W;
        int postEvery = 24; // one post per world unit at the default 24 px/unit
        for (int i = 0; i < len; i++)
            for (int j = 0; j < thick; j++)
            {
                int x = horizontal ? i : j, y = horizontal ? j : i;
                // Rail: lighter on the top/left edge, darker on the bottom/right edge, wood grain noise.
                float v = 0.45f + 0.25f * (Noise(i, j * 6, 7f, seed) - 0.5f);
                if (j == thick - 1) v += 0.25f;
                if (j == 0) v -= 0.3f;
                Rgba p = Pick(WoodPal, v, x, y, 0.5f);

                // Posts: darker blocks with a highlight stripe.
                int k = i % postEvery;
                if (k < 3)
                {
                    p = k == 0 ? WoodPal[3] : WoodPal[1];
                    if (j == 0) p = WoodPal[0];
                }
                c.Set(x, y, p);
            }
    }

    // ---------------- Bahay kubo ----------------
    static void HouseWall(PixelCanvas c, int seed)
    {
        // Sawali: woven bamboo strips in a basket pattern.
        const int cell = 4;
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                int cx = x / cell, cy = y / cell;
                bool horiz = ((cx + cy) & 1) == 0;
                int along = horiz ? x % cell : y % cell, across = horiz ? y % cell : x % cell;
                float v = 0.55f + 0.15f * (Rand(cx, cy, seed) - 0.5f);
                if (across == 0) v -= 0.35f;        // gap between strips
                else if (across == 1) v += 0.2f;    // lit edge of strip
                if (along == 0) v -= 0.1f;
                c.Set(x, y, Pick(BambooPal, v, x, y, 0.3f));
            }

        // Bamboo corner posts and beams.
        int post = Math.Max(3, c.W / 36);
        Pole(c, 0, 0, post, c.H, false);
        Pole(c, c.W - post, 0, post, c.H, false);
        Pole(c, 0, 0, c.W, Math.Max(2, post - 1), true);
        Pole(c, 0, c.H - post, c.W, post, true);
    }

    static void Pole(PixelCanvas c, int x0, int y0, int w, int h, bool horizontal)
    {
        int thick = horizontal ? h : w;
        for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
            {
                int j = horizontal ? y - y0 : x - x0;
                int i = horizontal ? x - x0 : y - y0;
                Rgba p = j == 0 ? WoodPal[1] : j == thick - 1 ? WoodPal[1] : j == 1 ? BambooPal[2] : BambooPal[1];
                if (i % 14 == 0) p = BambooPal[0]; // bamboo node
                c.Set(x, y, p);
            }
    }

    static void Roof(PixelCanvas c, int seed)
    {
        // Nipa thatch: layered rows of hanging strands, trapezoid shape, ragged bottom.
        int layer = Math.Max(5, c.H / 4);
        for (int y = 0; y < c.H; y++)
        {
            float t = (float)y / Math.Max(1, c.H - 1);          // 0 bottom .. 1 top
            int inset = (int)(t * c.W * 0.1f);
            for (int x = inset; x < c.W - inset; x++)
            {
                int inLayer = y % layer;                        // 0 = bottom of a layer
                float strand = Noise(x, 0, 1.6f, seed + y / layer);
                float v = 0.35f + 0.45f * strand + 0.3f * ((float)inLayer / layer);
                if (inLayer == 0) v -= 0.35f;                   // shadow under each layer
                c.Set(x, y, Pick(ThatchPal, v, x, y, 0.4f));
            }
        }

        // Ridge along the top.
        for (int x = (int)(c.W * 0.1f); x < c.W - (int)(c.W * 0.1f); x++)
        {
            c.Set(x, c.H - 1, ThatchPal[0]);
            c.Set(x, c.H - 2, ThatchPal[1]);
        }

        // Ragged strand ends along the bottom edge.
        for (int x = 0; x < c.W; x++)
        {
            int cut = (int)(Rand(x, 0, seed + 9) * 3);
            for (int y = 0; y < cut; y++) c.Set(x, y, Rgba.Clear);
            c.Set(x, cut, ThatchPal[0]);
        }
    }

    static void Door(PixelCanvas c, int seed)
    {
        c.Fill(WoodPal[0]);
        int frame = Math.Max(2, c.W / 12);
        int plank = Math.Max(3, (c.W - frame * 2) / 4);
        for (int y = 0; y < c.H - frame; y++)
            for (int x = frame; x < c.W - frame; x++)
            {
                int px = (x - frame) % plank;
                float v = 0.5f + 0.25f * (Noise(x * 4, y, 6f, seed) - 0.5f);
                if (px == 0) v = 0.1f;            // gap between planks
                else if (px == 1) v += 0.2f;      // lit plank edge
                c.Set(x, y, Pick(WoodPal, v, x, y, 0.4f));
            }

        // Cross braces.
        int b1 = c.H / 4, b2 = c.H * 3 / 5;
        for (int x = frame; x < c.W - frame; x++)
        {
            c.Set(x, b1, WoodPal[1]); c.Set(x, b1 + 1, WoodPal[3]);
            c.Set(x, b2, WoodPal[1]); c.Set(x, b2 + 1, WoodPal[3]);
        }

        // Handle.
        int hx = c.W - frame - 3, hy = c.H * 2 / 5;
        c.Set(hx, hy, Rgba.Hex(0xf0c040)); c.Set(hx, hy + 1, Rgba.Hex(0xfff0a0)); c.Set(hx, hy - 1, Rgba.Hex(0xa07010));
    }

    static void Window(PixelCanvas c, int seed)
    {
        // Capiz-shell window: dark wooden frame, grid of pearly panes.
        c.Fill(WoodPal[1]);
        int frame = Math.Max(2, c.W / 10);
        const int pane = 4;
        for (int y = frame; y < c.H - frame; y++)
            for (int x = frame; x < c.W - frame; x++)
            {
                int gx = (x - frame) % pane, gy = (y - frame) % pane;
                Rgba p;
                if (gx == 0 || gy == 0) p = WoodPal[2];
                else
                {
                    float v = 0.55f + 0.35f * ((float)(y - frame) / (c.H - frame * 2)) + 0.2f * (Rand(x, y, seed) - 0.5f);
                    if (gx == 1 && gy == pane - 1) v += 0.4f; // glint in each pane
                    p = Pick(CapizPal, v, x, y, 0.3f);
                }
                c.Set(x, y, p);
            }
        // Sill highlight and shadow.
        for (int x = 0; x < c.W; x++) { c.Set(x, 0, WoodPal[0]); c.Set(x, c.H - 1, WoodPal[3]); }
        int mid = c.W / 2;
        for (int y = frame; y < c.H - frame; y++) c.Set(mid, y, WoodPal[1]);
    }

    // ---------------- Trees, bushes, rocks ----------------
    static void Trunk(PixelCanvas c, int seed)
    {
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                float side = (float)x / Math.Max(1, c.W - 1);       // light from the left
                float v = 0.75f - 0.55f * side + 0.2f * (Noise(x * 3, y, 4f, seed) - 0.5f);
                c.Set(x, y, Pick(WoodPal, v, x, y, 0.6f));
            }
        // Rounded silhouette: knock out the outer corners and flare the roots.
        for (int y = 0; y < c.H; y++)
        {
            c.Set(0, y, y < 2 ? WoodPal[1] : Rgba.Clear);
            c.Set(c.W - 1, y, y < 2 ? WoodPal[0] : Rgba.Clear);
        }
        for (int y = 0; y < c.H; y++)
        {
            if (c.Opaque(1, y)) c.Set(1, y, WoodPal[1]);
            if (c.Opaque(c.W - 2, y)) c.Set(c.W - 2, y, WoodPal[0]);
        }
    }

    /// <summary>Round clumpy foliage (tree canopy or bush) shaded from the top-left with an outline.</summary>
    static void Foliage(PixelCanvas c, int seed, Rgba[] pal, bool flatBottom)
    {
        // Silhouette = a big ellipse plus bumps around its rim.
        int bumps = 7;
        double[] bx = new double[bumps + 1], by = new double[bumps + 1], br = new double[bumps + 1];
        bx[0] = 0.5; by[0] = flatBottom ? 0.42 : 0.5; br[0] = flatBottom ? 0.36 : 0.38;
        for (int i = 1; i <= bumps; i++)
        {
            double ang = (i - 1) * Math.PI * 2 / bumps + Rand(i, 0, seed) * 0.6;
            double rr = 0.26 + Rand(i, 1, seed) * 0.04;
            bx[i] = 0.5 + Math.Cos(ang) * rr;
            by[i] = by[0] + Math.Sin(ang) * rr * (flatBottom ? 0.9 : 1.0);
            br[i] = 0.17 + Rand(i, 2, seed) * 0.05;
            if (flatBottom && by[i] < by[0]) { by[i] = Math.Max(by[i], 0.24); }
        }

        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                double u = (x + 0.5) / c.W, v = (y + 0.5) / c.H;
                int hit = -1; double best = 9;
                for (int i = 0; i <= bumps; i++)
                {
                    double dx = (u - bx[i]) / br[i], dy = (v - by[i]) / br[i];
                    double d = dx * dx + dy * dy;
                    if (d <= 1 && d < best) { best = d; hit = i; }
                }
                if (flatBottom && v < 0.06) hit = -1;
                if (hit < 0) continue;

                // Overall light from the top-left plus each clump's own little highlight.
                double gx = (u - 0.5) / 0.5, gy = (v - 0.5) / 0.5;
                double global = 0.5 - 0.3 * gx + 0.35 * gy;
                double lx = (u - bx[hit]) / br[hit], ly = (v - by[hit]) / br[hit];
                double local = 0.5 - 0.35 * lx + 0.35 * ly;
                double shade = 0.55 * global + 0.45 * local + 0.15 * (Rand(x, y, seed + 3) - 0.5);
                // Leave pal[0] for the outline.
                Rgba p = Pick(pal, (float)(0.17 + 0.83 * Clamp01(shade)), x, y, 0.9f);
                if (p.r == pal[0].r && p.g == pal[0].g && p.b == pal[0].b) p = pal[1];
                c.Set(x, y, p);
            }

        Outline(c, pal[0]);
    }

    static void Rock(PixelCanvas c, int seed)
    {
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                double u = (x + 0.5) / c.W * 2 - 1, v = (y + 0.5) / c.H * 2 - 1;
                // Flatter bottom, lumpy top.
                double top = 0.95 - 0.12 * Noise(x, 0, 4f, seed);
                if (v > 0) v /= top; else v /= 1.0;
                double d = u * u + v * v * (v < 0 ? 1.6 : 1.0);
                if (d > 1) continue;
                double shade = 0.5 - 0.35 * u + 0.4 * v - 0.25 * d + 0.12 * (Rand(x, y, seed) - 0.5);
                Rgba p = Pick(RockPal, (float)(0.17 + 0.83 * Clamp01(shade)), x, y, 0.8f);
                if (p.r == RockPal[0].r) p = RockPal[1];
                c.Set(x, y, p);
            }

        // A small crack.
        int cx = c.W / 2 + (int)((Rand(0, 0, seed + 1) - 0.5) * c.W * 0.3), cy = c.H / 2;
        for (int i = 0; i < Math.Max(2, c.H / 4); i++)
            if (c.Opaque(cx + (i & 1), cy - i)) c.Set(cx + (i & 1), cy - i, RockPal[1]);

        Outline(c, RockPal[0]);
    }

    /// <summary>Darkens every opaque pixel that touches a transparent one (or the canvas edge).</summary>
    static void Outline(PixelCanvas c, Rgba color)
    {
        var edge = new bool[c.W * c.H];
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
                if (c.Opaque(x, y) && (!c.Opaque(x - 1, y) || !c.Opaque(x + 1, y) || !c.Opaque(x, y - 1) || !c.Opaque(x, y + 1)))
                    edge[y * c.W + x] = true;
        for (int i = 0; i < edge.Length; i++) if (edge[i]) c.Px[i] = color;
    }

    static double Clamp01(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
}
