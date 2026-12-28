using System.IO;
using UnityEditor;
using UnityEngine;

public struct BakedSlabTextures
{
    public Texture2D AlbedoMap;
    public Texture2D NormalMap;
    public Texture2D StoneMaskMap;
}

public static class BossArenaSlabTextureBaker
{
    private const string AlbedoPath = "Assets/Materials/Arena/Arena_RitualSlabAlbedo.png";
    private const string NormalPath = "Assets/Materials/Arena/Arena_RitualSlabNormal.png";
    private const string StoneMaskPath = "Assets/Materials/Arena/ArenaSlabStoneMask.png";
    private const float TwoPi = 6.28318530718f;

    public static BakedSlabTextures BakeAllSlabTextures(SlabFractureData data, int resolution)
    {
        int size = resolution;
        if (size < 256)
        {
            size = 256;
        }

        int pixelCount = size * size;
        Color32[] albedoPixels = new Color32[pixelCount];
        Color32[] maskPixels = new Color32[pixelCount];
        float[] heightField = new float[pixelCount];

        float worldExtent = data.SlabRadius * 2.0f;
        float pixelWorldSize = worldExtent / size;
        float aaMargin = pixelWorldSize * 1.25f;

        Color stoneLight = new Color(0.45f, 0.47f, 0.52f, 1f);
        Color stoneMid = new Color(0.36f, 0.385f, 0.435f, 1f);
        Color stoneDark = new Color(0.27f, 0.295f, 0.345f, 1f);
        Color soilCrackColor = new Color(0.055f, 0.055f, 0.068f, 1f);
        Color sootColor = new Color(0.115f, 0.11f, 0.13f, 1f);
        Color chipHighlightColor = new Color(0.58f, 0.60f, 0.64f, 1f);

        for (int py = 0; py < size; py++)
        {
            float v = (py + 0.5f) / size;
            float z = (v - 0.5f) * worldExtent;

            for (int px = 0; px < size; px++)
            {
                float u = (px + 0.5f) / size;
                float x = (u - 0.5f) * worldExtent;
                int idx = (py * size) + px;

                float r = Mathf.Sqrt((x * x) + (z * z));
                float ang = Mathf.Atan2(z, x);
                if (ang < 0f)
                {
                    ang = ang + TwoPi;
                }

                float stoneMargin = ArenaSlabFractureLayout.EvaluateStoneMargin(data, x, z);

                float crackInterior;
                float crackDepth;
                float chipRim;
                float creviceStain;
                ArenaSlabFractureLayout.EvaluateCrackField(
                    data,
                    x,
                    z,
                    out crackInterior,
                    out crackDepth,
                    out chipRim,
                    out creviceStain
                );

                // Crisp fine-grained ancient granite patina (less soft cloudiness, sharper mineral stone texture)
                float nBroad = ValueNoise2D(x * 0.28f, z * 0.28f, 11);
                float nMed = ValueNoise2D(x * 1.15f, z * 1.15f, 37);
                float nFine = ValueNoise2D(x * 3.80f, z * 3.80f, 79);
                float nGrit = ValueNoise2D(x * 10.50f, z * 10.50f, 131);
                float stoneGrain = (nBroad * 0.30f) + (nMed * 0.32f) + (nFine * 0.24f) + (nGrit * 0.14f);

                // Cool-slate weathered temple stone with slight darkening toward the damp outer cavern edge
                float outerDamp = SmoothStep(data.SlabRadius * 0.58f, data.SlabRadius, r) * 0.18f;
                Color baseStone;
                if (stoneGrain < 0.5f)
                {
                    baseStone = Color.Lerp(stoneDark, stoneMid, stoneGrain * 2.0f);
                }
                else
                {
                    baseStone = Color.Lerp(stoneMid, stoneLight, (stoneGrain - 0.5f) * 2.0f);
                }
                baseStone = Color.Lerp(baseStone, stoneDark, outerDamp);

                // Faint ancient carved concentric masonry joints (aged temple floor blocks)
                float masonryGroove = EvaluateAncientMasonryGroove(r, ang, nMed);
                baseStone = Color.Lerp(baseStone, stoneDark * 0.62f, masonryGroove * 0.45f);

                // Earthy crater dirt & soot bleed right around the violently blown-out inner cliff and root paths
                float craterWeather = 1.0f - SmoothStep(0.0f, 2.35f + (nBroad * 1.15f), Mathf.Max(0f, stoneMargin));
                float rootProximity = EvaluateRootStainProximity(r, ang, data.RootAnglesRad, nMed);
                float dirtStain = Mathf.Clamp01((craterWeather * 0.72f) + (rootProximity * 0.38f) + (creviceStain * 0.36f));
                baseStone = Color.Lerp(baseStone, sootColor, dirtStain * 0.68f);

                // Subtle pale sheared-granite bevel highlight along freshly fractured crack lips & crater edge
                float craterEdgeLip = (1.0f - SmoothStep(0.02f, 0.24f, Mathf.Max(0f, stoneMargin))) * SmoothStep(-0.02f, 0.04f, stoneMargin);
                float totalChip = Mathf.Clamp01((chipRim * 0.72f) + (craterEdgeLip * 0.55f)) * (1.0f - crackInterior);
                baseStone = Color.Lerp(baseStone, chipHighlightColor, totalChip * 0.42f);

                // Sharp jagged crack chasm interior (dark shadowed crevice dropping toward soil)
                float crackDarken = Mathf.Clamp01(crackInterior * (0.68f + (crackDepth * 0.42f)));
                Color finalCol = Color.Lerp(baseStone, soilCrackColor, crackDarken);

                albedoPixels[idx] = new Color32(
                    ToByte(finalCol.r),
                    ToByte(finalCol.g),
                    ToByte(finalCol.b),
                    255
                );

                // Procedural heightfield for crisp tangent-space Normal Map lighting across every crack & stone grain
                float h = ((stoneGrain - 0.5f) * 0.14f)
                    - (masonryGroove * 0.16f)
                    + (totalChip * 0.13f)
                    - (crackInterior * (0.55f + (crackDepth * 0.75f)));
                if (stoneMargin < 0.12f)
                {
                    float rimDrop = 1.0f - SmoothStep(-0.04f, 0.12f, stoneMargin);
                    h = h - (rimDrop * 0.45f);
                }
                heightField[idx] = h;

                // Sigil stone mask: R = intact stone (0 inside blown-out crater & severed cleanly across cracks), G = fractured edge glint
                float craterStone = SmoothStep(-aaMargin, aaMargin, stoneMargin);
                float crackSever = Mathf.Clamp01(crackInterior * Mathf.Clamp01(crackDepth * 1.45f));
                float intactStone = craterStone * (1.0f - crackSever);

                float craterRimGlow = 0f;
                if (stoneMargin > -0.04f && stoneMargin < 0.34f)
                {
                    float edgeU = 1.0f - Mathf.Clamp01(stoneMargin / 0.34f);
                    craterRimGlow = edgeU * edgeU * craterStone;
                }
                float crackLipGlow = Mathf.Clamp01(chipRim * crackDepth * 0.85f) * craterStone;
                float edgeGlint = Mathf.Max(craterRimGlow, crackLipGlow);

                maskPixels[idx] = new Color32(
                    ToByte(intactStone),
                    ToByte(edgeGlint),
                    0,
                    255
                );
            }
        }

        Color32[] normalPixels = BuildNormalMapPixels(heightField, size, 4.2f);

        BakedSlabTextures result = new BakedSlabTextures();
        result.AlbedoMap = SavePngTexture(AlbedoPath, size, albedoPixels, true, false, TextureImporterCompression.CompressedHQ, 8);
        result.NormalMap = SavePngTexture(NormalPath, size, normalPixels, false, true, TextureImporterCompression.CompressedHQ, 8);
        result.StoneMaskMap = SavePngTexture(StoneMaskPath, size, maskPixels, false, false, TextureImporterCompression.Uncompressed, 8);
        return result;
    }

    private static float EvaluateAncientMasonryGroove(float r, float ang, float noiseVal)
    {
        // Two subtle concentric sanctuary masonry ring joints at r = 12.2m and r = 18.0m
        float ringA = 1.0f - SmoothStep(0.015f, 0.065f, Mathf.Abs(r - 12.2f));
        float ringB = 1.0f - SmoothStep(0.015f, 0.065f, Mathf.Abs(r - 18.0f));
        float ringGroove = Mathf.Max(ringA, ringB);

        // Staggered radial stone block joints outside r = 8.5m
        float radialGroove = 0f;
        if (r > 8.5f && r < 22.1f)
        {
            float divisions = 12f;
            float offset = 0f;
            if (r > 12.2f && r <= 18.0f)
            {
                divisions = 18f;
                offset = 0.5f;
            }
            else if (r > 18.0f)
            {
                divisions = 24f;
                offset = 0.25f;
            }

            float sectorCoord = ((ang / TwoPi) * divisions) + offset;
            float distToSeam = Mathf.Abs(sectorCoord - Mathf.Round(sectorCoord));
            float worldDistToSeam = (distToSeam / divisions) * TwoPi * r;
            radialGroove = 1.0f - SmoothStep(0.012f, 0.055f, worldDistToSeam);
        }

        // Weathered wear fades masonry joints unevenly so they look centuries old
        float wearMask = 0.45f + (noiseVal * 0.55f);
        return Mathf.Max(ringGroove, radialGroove * 0.72f) * wearMask;
    }

    private static float EvaluateRootStainProximity(float r, float ang, float[] roots, float noiseVal)
    {
        if (roots == null || r < 3.0f)
        {
            return 0f;
        }

        float best = 0f;
        for (int i = 0; i < roots.Length; i++)
        {
            float dAng = Mathf.Abs(ShortestAngleDelta(ang, roots[i]));
            float perpDist = dAng * r;
            float width = 1.15f + (noiseVal * 0.75f);
            if (perpDist < width)
            {
                float t = 1.0f - (perpDist / width);
                float radialFade = 1.0f - SmoothStep(11.0f, 22.0f, r);
                float val = t * t * (0.45f + (radialFade * 0.55f));
                if (val > best)
                {
                    best = val;
                }
            }
        }
        return best;
    }

    private static Color32[] BuildNormalMapPixels(float[] heightField, int size, float strength)
    {
        Color32[] pixels = new Color32[size * size];

        for (int py = 0; py < size; py++)
        {
            int pyDown = Mathf.Max(0, py - 1);
            int pyUp = Mathf.Min(size - 1, py + 1);

            for (int px = 0; px < size; px++)
            {
                int pxLeft = Mathf.Max(0, px - 1);
                int pxRight = Mathf.Min(size - 1, px + 1);

                float hL = heightField[(py * size) + pxLeft];
                float hR = heightField[(py * size) + pxRight];
                float hD = heightField[(pyDown * size) + px];
                float hU = heightField[(pyUp * size) + px];

                float dx = (hR - hL) * strength;
                float dy = (hU - hD) * strength;

                Vector3 n = new Vector3(-dx, -dy, 1.0f).normalized;
                pixels[(py * size) + px] = new Color32(
                    ToByte((n.x * 0.5f) + 0.5f),
                    ToByte((n.y * 0.5f) + 0.5f),
                    ToByte((n.z * 0.5f) + 0.5f),
                    255
                );
            }
        }

        return pixels;
    }

    private static Texture2D SavePngTexture(
        string assetPath,
        int size,
        Color32[] pixels,
        bool isSRGB,
        bool isNormalMap,
        TextureImporterCompression compression,
        int anisoLevel)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, !isSRGB);
        tex.SetPixels32(pixels);
        tex.Apply(false, false);
        byte[] pngBytes = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);

        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string fullPath = Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
        string dir = Path.GetDirectoryName(fullPath);
        if (string.IsNullOrEmpty(dir) == false && Directory.Exists(dir) == false)
        {
            Directory.CreateDirectory(dir);
        }

        File.WriteAllBytes(fullPath, pngBytes);
        AssetDatabase.Refresh();

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            if (isNormalMap == true)
            {
                importer.textureType = TextureImporterType.NormalMap;
            }
            else
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = isSRGB;
            }

            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.anisoLevel = anisoLevel;
            importer.textureCompression = compression;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    private static float ValueNoise2D(float x, float z, int seed)
    {
        int ix = Mathf.FloorToInt(x);
        int iz = Mathf.FloorToInt(z);
        float fx = x - ix;
        float fz = z - iz;

        float ux = fx * fx * (3.0f - (2.0f * fx));
        float uz = fz * fz * (3.0f - (2.0f * fz));

        float a = HashGrid(ix, iz, seed);
        float b = HashGrid(ix + 1, iz, seed);
        float c = HashGrid(ix, iz + 1, seed);
        float d = HashGrid(ix + 1, iz + 1, seed);

        float top = Mathf.Lerp(a, b, ux);
        float bot = Mathf.Lerp(c, d, ux);
        return Mathf.Lerp(top, bot, uz);
    }

    private static float HashGrid(int x, int z, int seed)
    {
        float dot = (x * 127.1f) + (z * 311.7f) + (seed * 74.7f);
        float s = Mathf.Sin(dot) * 43758.5453123f;
        return s - Mathf.Floor(s);
    }

    private static float ShortestAngleDelta(float a, float b)
    {
        float diff = (a - b) % TwoPi;
        if (diff > Mathf.PI)
        {
            diff = diff - TwoPi;
        }
        if (diff < -Mathf.PI)
        {
            diff = diff + TwoPi;
        }
        return diff;
    }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
        return t * t * (3f - (2f * t));
    }

    private static byte ToByte(float val)
    {
        return (byte)Mathf.Clamp(Mathf.RoundToInt(val * 255f), 0, 255);
    }
}
