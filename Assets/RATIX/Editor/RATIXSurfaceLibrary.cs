using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RATIX
{
    /// <summary>
    /// Biblioteca de superficies de los mapas. Genera texturas procedurales
    /// (<b>albedo + normal + metallic/smoothness</b>) y las aplica a los materiales
    /// existentes sin tocar sus colores: la textura aporta el detalle y el color del
    /// material sigue mandando. Todo queda como PNG + .mat en disco (Regla 1).
    ///
    /// Se llama desde <see cref="RATIXMapDetail"/>, no en runtime.
    /// </summary>
    public static class RATIXSurfaceLibrary
    {
        public const string TextureFolder = "Assets/RATIX/Maps/Shared/Textures";
        private const int Size = 512;

        public enum Kind
        {
            None,
            Concrete,
            Panel,
            Metal,
            Rust,
            Wood,
            Tile,
            Asphalt,
            Sand,
            Stone,
            Corrugated,
            Cloth,
            Hazard
        }

        private struct Recipe
        {
            public float bumpScale;
            public float metallic;
            public float smoothness;
            public Vector2 tiling;
        }

        /// <summary>Aplica texturas al material según su nombre. Devuelve true si lo tocó.</summary>
        public static bool Upgrade(Material material)
        {
            if (material == null) return false;

            var kind = KindFromName(material.name);

            // Los materiales del arma, el trazador y los del lobby no se tocan.
            if (kind == Kind.None) return false;
            if (material.name.StartsWith("VM_") || material.name == "M_Tracer") return false;

            string albedo = EnsureSet(kind);
            if (string.IsNullOrEmpty(albedo)) return false;

            var recipe = RecipeFor(kind);
            var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(albedo);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(albedo.Replace("_A.png", "_N.png"));
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(albedo.Replace("_A.png", "_M.png"));

            // La textura multiplica al color: si el color era muy oscuro (pensado
            // para ir sin textura), el resultado se aplasta a negro. Se sube el
            // tono manteniendo el matiz.
            if (material.HasProperty("_BaseColor"))
            {
                var tint = material.GetColor("_BaseColor");
                float luminance = 0.2126f * tint.r + 0.7152f * tint.g + 0.0722f * tint.b;
                if (luminance < 0.42f)
                {
                    float scale = Mathf.Min(2.4f, 0.42f / Mathf.Max(0.06f, luminance));
                    material.SetColor("_BaseColor",
                        new Color(tint.r * scale, tint.g * scale, tint.b * scale, tint.a));
                }
            }

            Vector2 tiling = material.HasProperty("_BaseMap") && material.GetTexture("_BaseMap") != null
                ? material.GetTextureScale("_BaseMap")
                : recipe.tiling;

            material.SetTexture("_BaseMap", baseMap);
            material.SetTextureScale("_BaseMap", tiling);

            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.SetTextureScale("_BumpMap", tiling);
                material.SetFloat("_BumpScale", recipe.bumpScale);
                material.EnableKeyword("_NORMALMAP");
            }

            if (mask != null)
            {
                material.SetTexture("_MetallicGlossMap", mask);
                material.SetTextureScale("_MetallicGlossMap", tiling);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_SmoothnessTextureChannel", 0f);
            }
            else
            {
                material.SetFloat("_Metallic", recipe.metallic);
                material.SetFloat("_Smoothness", recipe.smoothness);
            }

            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return true;
        }

        public static Kind KindFromName(string materialName)
        {
            if (string.IsNullOrEmpty(materialName)) return Kind.None;

            string n = materialName.ToLowerInvariant();

            // Emisivos, cristales y agua se quedan como están.
            if (n.Contains("window") || n.Contains("glass") || n.Contains("lamp") ||
                n.Contains("glow") || n.Contains("sea") || n.Contains("skybox") ||
                n.Contains("target") || n.Contains("tracer")) return Kind.None;

            if (n.Contains("hazard") || n.Contains("warning")) return Kind.Hazard;
            if (n.Contains("container")) return Kind.Corrugated;
            if (n.Contains("rust")) return Kind.Rust;
            if (n.Contains("cloth") || n.Contains("fabric") || n.Contains("rug")) return Kind.Cloth;
            if (n.Contains("sand")) return Kind.Sand;
            if (n.Contains("asphalt")) return Kind.Asphalt;
            if (n.Contains("tile")) return Kind.Tile;
            if (n.Contains("wood") || n.Contains("plank")) return Kind.Wood;
            if (n.Contains("stone") || n.Contains("brick")) return Kind.Stone;
            if (n.Contains("metal") || n.Contains("rail") || n.Contains("steel") || n.Contains("train")) return Kind.Metal;
            if (n.Contains("concrete") || n.Contains("floor") || n.Contains("paving")) return Kind.Concrete;
            if (n.Contains("wall") || n.Contains("warehouse")) return Kind.Panel;

            return Kind.None;
        }

        private static Recipe RecipeFor(Kind kind)
        {
            switch (kind)
            {
                case Kind.Metal: return new Recipe { bumpScale = 0.45f, metallic = 0.85f, smoothness = 0.45f, tiling = new Vector2(4f, 4f) };
                case Kind.Panel: return new Recipe { bumpScale = 0.35f, metallic = 0.15f, smoothness = 0.3f, tiling = new Vector2(3f, 2f) };
                case Kind.Rust: return new Recipe { bumpScale = 0.55f, metallic = 0.35f, smoothness = 0.2f, tiling = new Vector2(3f, 3f) };
                case Kind.Wood: return new Recipe { bumpScale = 0.4f, metallic = 0f, smoothness = 0.22f, tiling = new Vector2(2f, 2f) };
                case Kind.Tile: return new Recipe { bumpScale = 0.18f, metallic = 0f, smoothness = 0.55f, tiling = new Vector2(4f, 4f) };
                case Kind.Asphalt: return new Recipe { bumpScale = 0.5f, metallic = 0f, smoothness = 0.18f, tiling = new Vector2(10f, 10f) };
                case Kind.Sand: return new Recipe { bumpScale = 0.25f, metallic = 0f, smoothness = 0.12f, tiling = new Vector2(12f, 12f) };
                case Kind.Stone: return new Recipe { bumpScale = 0.3f, metallic = 0f, smoothness = 0.2f, tiling = new Vector2(3f, 3f) };
                case Kind.Corrugated: return new Recipe { bumpScale = 0.25f, metallic = 0.7f, smoothness = 0.38f, tiling = new Vector2(2f, 1f) };
                case Kind.Cloth: return new Recipe { bumpScale = 0.25f, metallic = 0f, smoothness = 0.1f, tiling = new Vector2(2f, 2f) };
                case Kind.Hazard: return new Recipe { bumpScale = 0.2f, metallic = 0.2f, smoothness = 0.45f, tiling = new Vector2(2f, 2f) };
                default: return new Recipe { bumpScale = 0.4f, metallic = 0f, smoothness = 0.2f, tiling = new Vector2(8f, 8f) };
            }
        }

        // ------------------------------------------------------------------
        // Generación
        // ------------------------------------------------------------------

        /// <summary>Crea (si falta) el juego de texturas y devuelve la ruta del albedo.</summary>
        public static string EnsureSet(Kind kind)
        {
            if (kind == Kind.None) return null;

            RATIXMapKit.EnsurePath(TextureFolder);

            string albedoPath = AlbedoPath(kind);
            string normalPath = NormalPath(kind);
            string maskPath = MaskPath(kind);

            if (!File.Exists(Path.GetFullPath(albedoPath)) ||
                !File.Exists(Path.GetFullPath(normalPath)) ||
                !File.Exists(Path.GetFullPath(maskPath)))
            {
                BuildSet(kind, albedoPath, normalPath, maskPath);
            }

            return albedoPath;
        }

        private static string AlbedoPath(Kind kind) => TextureFolder + "/T_" + kind + "_A.png";
        private static string NormalPath(Kind kind) => TextureFolder + "/T_" + kind + "_N.png";
        private static string MaskPath(Kind kind) => TextureFolder + "/T_" + kind + "_M.png";

        /// <summary>Rehace todos los juegos de texturas conservando rutas y GUIDs.</summary>
        public static void RegenerateAll()
        {
            RATIXMapKit.EnsurePath(TextureFolder);

            foreach (Kind kind in System.Enum.GetValues(typeof(Kind)))
            {
                if (kind == Kind.None) continue;
                BuildSet(kind, AlbedoPath(kind), NormalPath(kind), MaskPath(kind));
            }

            AssetDatabase.SaveAssets();
        }

        [MenuItem("RATIX/Mapas/Regenerar texturas y materiales", false, 916)]
        public static void RegenerateMenu()
        {
            RegenerateAll();

            string[] folders =
            {
                "Assets/RATIX/Maps/Foundry/Art/Materials",
                "Assets/RATIX/Maps/Kasbah/Art/Materials",
                "Assets/RATIX/Maps/Pier7/Art/Materials",
                "Assets/RATIX/Maps/Metro9/Art/Materials",
                "Assets/RATIX/Maps/Shared/Materials/Detail"
            };

            int count = 0;
            foreach (var folder in folders)
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { folder }))
                {
                    var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    if (material != null && Upgrade(material)) count++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[RATIX] Texturas regeneradas y " + count + " materiales actualizados.");
        }


        private static void BuildSet(Kind kind, string albedoPath, string normalPath, string maskPath)
        {
            var albedo = new Color32[Size * Size];
            var height = new float[Size * Size];
            var metal = new float[Size * Size];
            var smooth = new float[Size * Size];

            switch (kind)
            {
                case Kind.Concrete: Concrete(albedo, height, metal, smooth); break;
                case Kind.Panel: Panel(albedo, height, metal, smooth); break;
                case Kind.Metal: Metal(albedo, height, metal, smooth); break;
                case Kind.Rust: Rust(albedo, height, metal, smooth); break;
                case Kind.Wood: Wood(albedo, height, metal, smooth); break;
                case Kind.Tile: Tile(albedo, height, metal, smooth); break;
                case Kind.Asphalt: Asphalt(albedo, height, metal, smooth); break;
                case Kind.Sand: Sand(albedo, height, metal, smooth); break;
                case Kind.Stone: Stone(albedo, height, metal, smooth); break;
                case Kind.Corrugated: Corrugated(albedo, height, metal, smooth); break;
                case Kind.Cloth: Cloth(albedo, height, metal, smooth); break;
                case Kind.Hazard: Hazard(albedo, height, metal, smooth); break;
            }

            WriteTexture(albedoPath, albedo, true, false);
            WriteNormal(normalPath, height);
            WriteMask(maskPath, metal, smooth);
        }

        private static void Concrete(Color32[] c, float[] h, float[] m, float[] s)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    float blotch = Fbm(u, v, 4, 4, 11);
                    float grain = Fbm(u, v, 96, 96, 5) * 0.5f + 0.5f;
                    float streak = Fbm(u * 12f, v * 2f, 8, 2, 21);

                    float value = 0.38f + blotch * 0.12f + (grain - 0.5f) * 0.06f;

                    // Junta de dilatación cada 1 m (64 px con el tiling por defecto).
                    bool joint = (x % 64 <= 1) || (y % 64 <= 1);
                    if (joint) value *= 0.62f;

                    // Pitting y manchas de humedad.
                    float pit = Hash(x, y, 33);
                    if (pit > 0.985f) value *= 0.55f;
                    if (streak > 0.72f) value *= 0.92f;

                    float grime = Mathf.Clamp01((Fbm(u, v, 3, 3, 71) - 0.55f) * 2.4f);
                    value *= 1f - grime * 0.18f;

                    c[y * Size + x] = Grey(value);
                    h[y * Size + x] = value + (joint ? -0.55f : 0f) + (pit > 0.985f ? -0.35f : 0f);
                    m[y * Size + x] = 0.02f;
                    s[y * Size + x] = Mathf.Lerp(0.12f, 0.3f, grain);
                }
            }
        }

        private static void Panel(Color32[] c, float[] h, float[] m, float[] s)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    int px = x / 128, py = y / 256;
                    float tint = Hash(px, py, 21) * 0.1f - 0.05f;
                    bool seam = (x % 128 <= 2) || (y % 256 <= 2);

                    float grime = Fbm(u, v, 3, 5, 31);
                    float streak = Fbm(u * 10f, v * 2f, 10, 2, 44);
                    float value = 0.46f + tint + (grime - 0.5f) * 0.08f;
                    value *= 1f - Mathf.Clamp01((streak - 0.62f) * 2.5f) * 0.22f;
                    if (seam) value *= 0.62f;

                    // Pintura saltada en los bordes.
                    float chip = Hash(x, y, 57);
                    if (chip > 0.994f) value *= 0.8f;

                    // Tornillos en las esquinas del panel.
                    float bolt = Mathf.Max(0f, 1f - Vector2.Distance(new Vector2(x % 128, y % 256), new Vector2(9f, 9f)) / 4f);
                    float bolt2 = Mathf.Max(0f, 1f - Vector2.Distance(new Vector2(x % 128, y % 256), new Vector2(9f, 247f)) / 4f);
                    float bolts = Mathf.Max(bolt, bolt2);
                    value += bolts * 0.14f;

                    c[y * Size + x] = ToColor32(new Color(value * 0.96f, value * 0.98f, value));
                    h[y * Size + x] = value + bolts * 0.35f + (seam ? -0.5f : 0f);
                    m[y * Size + x] = 0.15f;
                    s[y * Size + x] = Mathf.Lerp(0.22f, 0.38f, grime);
                }
            }
        }

        private static void Metal(Color32[] c, float[] h, float[] m, float[] s)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    float brushed = Mathf.Abs(Mathf.Sin((y + Fbm(u, v, 6, 6, 9) * 9f) * Mathf.PI * 0.55f));
                    float panel = Fbm(u, v, 2, 2, 13);
                    float grime = Fbm(u, v, 3, 3, 41);

                    float value = 0.52f + brushed * 0.07f + panel * 0.08f - grime * 0.05f;

                    // Paneles de 2 m con junta y tornillos.
                    bool seam = (x % 128 <= 1) || (y % 128 <= 1);
                    if (seam) value *= 0.6f;

                    float bolt = Mathf.Max(0f, 1f - Vector2.Distance(new Vector2(x % 128, y % 128), new Vector2(10f, 10f)) / 4f);
                    float bolt2 = Mathf.Max(0f, 1f - Vector2.Distance(new Vector2(x % 128, y % 128), new Vector2(118f, 118f)) / 4f);
                    float bolt3 = Mathf.Max(0f, 1f - Vector2.Distance(new Vector2(x % 128, y % 128), new Vector2(10f, 118f)) / 4f);
                    float bolt4 = Mathf.Max(0f, 1f - Vector2.Distance(new Vector2(x % 128, y % 128), new Vector2(118f, 10f)) / 4f);
                    float bolts = Mathf.Max(Mathf.Max(bolt, bolt2), Mathf.Max(bolt3, bolt4));
                    value += bolts * 0.12f;

                    // Arañazos finos.
                    float scratch = Hash(x / 3, y / 26, 77);
                    if (scratch > 0.992f) value *= 1.18f;

                    c[y * Size + x] = Grey(value);
                    h[y * Size + x] = value + bolts * 0.4f + (seam ? -0.6f : 0f);
                    m[y * Size + x] = 0.35f;
                    s[y * Size + x] = Mathf.Clamp01(0.45f - grime * 0.12f + scratch * 0.1f);
                }
            }
        }

        private static void Rust(Color32[] c, float[] h, float[] m, float[] s)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    float patch = Fbm(u, v, 5, 5, 3);
                    float drip = Fbm(u * 24f, v * 3f, 24, 3, 17);
                    float rustAmount = Mathf.Clamp01((patch - 0.45f) * 2.2f);
                    rustAmount = Mathf.Clamp01(rustAmount + Mathf.Clamp01((drip - 0.6f) * 2f) * 0.5f);

                    Color steel = new Color(0.32f, 0.33f, 0.34f);
                    Color oxide = new Color(0.44f, 0.24f, 0.12f);
                    Color darkOxide = new Color(0.3f, 0.16f, 0.09f);
                    Color tint = Color.Lerp(steel, oxide, rustAmount);
                    tint = Color.Lerp(tint, darkOxide, Mathf.Clamp01((patch - 0.7f) * 3f));

                    float grain = Hash(x, y, 9) * 0.12f;
                    c[y * Size + x] = ToColor32(tint * (0.9f + grain));
                    h[y * Size + x] = rustAmount * 0.6f + Fbm(u, v, 48, 48, 23) * 0.4f;
                    m[y * Size + x] = Mathf.Lerp(0.6f, 0.15f, rustAmount);
                    s[y * Size + x] = Mathf.Lerp(0.4f, 0.1f, rustAmount);
                }
            }
        }

        private static void Wood(Color32[] c, float[] h, float[] m, float[] s)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    int plank = y / 64;
                    float offset = (plank % 2) * 40f;
                    float grain = Mathf.Sin((x + offset) * 0.35f + Fbm(u * 4f, v * 2f, 8, 4, plank + 5) * 8f);
                    float noise = Fbm(u, v, 10, 30, 31);
                    float value = 0.6f + grain * 0.035f + (noise - 0.5f) * 0.08f;
                    bool seam = y % 64 <= 1;
                    if (seam) value *= 0.5f;

                    // Nudos.
                    float knot = Mathf.Max(0f, 1f - Vector2.Distance(
                        new Vector2((x + offset) % 512f, y % 64f),
                        new Vector2(150f + (plank % 3) * 90f, 32f)) / 9f);
                    value *= 1f - knot * 0.25f;

                    c[y * Size + x] = ToColor32(new Color(value, value * 0.96f, value * 0.9f));
                    h[y * Size + x] = value + (seam ? -0.5f : 0f) + knot * 0.15f;
                    m[y * Size + x] = 0f;
                    s[y * Size + x] = Mathf.Lerp(0.1f, 0.3f, noise);
                }
            }
        }

        private static void Tile(Color32[] c, float[] h, float[] m, float[] s)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int tx = x / 128, ty = y / 128;
                    float tint = Hash(tx, ty, 12) * 0.14f - 0.07f;
                    bool grout = (x % 128 <= 3) || (y % 128 <= 3);
                    float grime = Fbm(x / (float)Size, y / (float)Size, 6, 6, 51);

                    float value = grout
                        ? 0.44f + grime * 0.08f
                        : 0.62f + tint + (grime - 0.5f) * 0.08f;

                    c[y * Size + x] = Grey(value);
                    h[y * Size + x] = grout ? -0.6f : value;
                    m[y * Size + x] = 0f;
                    s[y * Size + x] = grout ? 0.15f : 0.6f;
                }
            }
        }

        private static void Asphalt(Color32[] c, float[] h, float[] m, float[] s)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    float aggregate = Fbm(u, v, 128, 128, 7);
                    float patch = Fbm(u, v, 4, 4, 27);
                    float value = 0.22f + aggregate * 0.18f + patch * 0.05f;

                    // Grietas.
                    float crack = Mathf.Abs(Fbm(u * 2f, v * 2f, 16, 16, 63) - 0.5f);
                    if (crack < 0.012f) value *= 0.45f;

                    // Manchas de aceite.
                    float oil = Mathf.Clamp01((Fbm(u, v, 3, 3, 91) - 0.62f) * 3f);
                    value *= 1f - oil * 0.3f;

                    c[y * Size + x] = Grey(value);
                    h[y * Size + x] = value;
                    m[y * Size + x] = 0f;
                    s[y * Size + x] = Mathf.Lerp(0.08f, 0.22f, oil);
                }
            }
        }

        private static void Sand(Color32[] c, float[] h, float[] m, float[] s)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    float ripple = Mathf.Sin((y + Mathf.Sin(x * 0.035f) * 16f) * Mathf.PI * 2f / 96f);
                    float grain = Fbm(u, v, 150, 150, 13);
                    float value = 0.62f + ripple * 0.045f + (grain - 0.5f) * 0.1f;

                    float pebble = Hash(x / 2, y / 2, 5);
                    if (pebble > 0.993f) value *= 0.82f;

                    c[y * Size + x] = ToColor32(new Color(value, value * 0.95f, value * 0.84f));
                    h[y * Size + x] = value + ripple * 0.08f;
                    m[y * Size + x] = 0f;
                    s[y * Size + x] = 0.12f;
                }
            }
        }

        private static void Stone(Color32[] c, float[] h, float[] m, float[] s)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int row = y / 72;
                    float offset = (row % 2) * 48f;
                    int bx = Mathf.FloorToInt((x + offset) / 96f);
                    float tint = Hash(bx, row, 8) * 0.18f - 0.09f;
                    bool mortar = (y % 72 <= 4) || ((x + (int)offset) % 96 <= 4);

                    float weather = Fbm(x / (float)Size, y / (float)Size, 8, 8, 37);
                    float value = mortar
                        ? 0.36f + weather * 0.08f
                        : 0.56f + tint + (weather - 0.5f) * 0.14f;

                    // Musgo/ humedad en las juntas.
                    float moss = mortar ? Mathf.Clamp01((Fbm(x / (float)Size, y / (float)Size, 5, 5, 88) - 0.58f) * 3f) : 0f;

                    Color col = new Color(value, value * 0.98f, value * 0.95f);
                    col = Color.Lerp(col, new Color(0.24f, 0.3f, 0.18f), moss * 0.4f);

                    c[y * Size + x] = ToColor32(col);
                    h[y * Size + x] = mortar ? -0.45f : value;
                    m[y * Size + x] = 0f;
                    s[y * Size + x] = mortar ? 0.12f : 0.22f;
                }
            }
        }

        private static void Corrugated(Color32[] c, float[] h, float[] m, float[] s)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    // Nervio trapezoidal: tramo plano + borde marcado (no una ola).
                    float raw = Mathf.Sin(x * Mathf.PI * 2f / 32f);
                    float rib = Mathf.Clamp(raw * 3.2f, -1f, 1f);
                    float shade = 0.56f + rib * 0.09f;
                    float rust = Mathf.Clamp01((Fbm(x / (float)Size, y / (float)Size, 4, 4, 61) - 0.55f) * 2.5f);
                    float bottom = Mathf.Clamp01((96f - y) / 96f) * 0.35f;
                    rust = Mathf.Clamp01(rust + bottom);

                    Color metal = new Color(shade, shade, shade);
                    Color oxide = new Color(0.42f, 0.24f, 0.13f);
                    Color col = Color.Lerp(metal, oxide, rust * 0.75f);

                    c[y * Size + x] = ToColor32(col);
                    h[y * Size + x] = rib * 0.35f + 0.5f;
                    m[y * Size + x] = Mathf.Lerp(0.75f, 0.2f, rust);
                    s[y * Size + x] = Mathf.Lerp(0.4f, 0.12f, rust);
                }
            }
        }

        private static void Cloth(Color32[] c, float[] h, float[] m, float[] s)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float weave = Mathf.Sin(x * Mathf.PI * 0.45f) * Mathf.Sin(y * Mathf.PI * 0.45f);
                    float fiber = Fbm(x / (float)Size, y / (float)Size, 64, 64, 19);
                    float value = 0.62f + weave * 0.03f + (fiber - 0.5f) * 0.1f;

                    c[y * Size + x] = Grey(value);
                    h[y * Size + x] = value + weave * 0.06f;
                    m[y * Size + x] = 0f;
                    s[y * Size + x] = 0.1f;
                }
            }
        }

        private static void Hazard(Color32[] c, float[] h, float[] m, float[] s)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float diagonal = ((x + y) % 128) / 128f;
                    bool yellow = diagonal < 0.5f;
                    float dirt = Fbm(x / (float)Size, y / (float)Size, 6, 6, 43);
                    float chip = Hash(x / 2, y / 2, 71);

                    Color col = yellow ? new Color(0.82f, 0.62f, 0.14f) : new Color(0.09f, 0.09f, 0.1f);
                    if (chip > 0.985f) col = new Color(0.3f, 0.3f, 0.3f);
                    col *= 0.85f + dirt * 0.2f;

                    c[y * Size + x] = ToColor32(col);
                    h[y * Size + x] = chip > 0.985f ? -0.4f : 0.5f;
                    m[y * Size + x] = 0.25f;
                    s[y * Size + x] = 0.45f;
                }
            }
        }

        // ------------------------------------------------------------------
        // Ruido periódico (tileable) y escritura
        // ------------------------------------------------------------------

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 144269;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7FFFFFFF) / (float)0x7FFFFFFF;
            }
        }

        private static float Noise(float u, float v, int periodX, int periodY, int seed)
        {
            float x = u * periodX;
            float y = v * periodY;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            int x1 = (x0 + 1) % periodX, y1 = (y0 + 1) % periodY;
            x0 = ((x0 % periodX) + periodX) % periodX;
            y0 = ((y0 % periodY) + periodY) % periodY;

            float a = Hash(x0, y0, seed);
            float b = Hash(x1, y0, seed);
            float c = Hash(x0, y1, seed);
            float d = Hash(x1, y1, seed);

            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float Fbm(float u, float v, int periodX, int periodY, int seed)
        {
            float sum = 0f;
            float amplitude = 0.55f;
            float total = 0f;

            for (int i = 0; i < 4; i++)
            {
                sum += Noise(u, v, periodX << i, periodY << i, seed + i * 7) * amplitude;
                total += amplitude;
                amplitude *= 0.5f;
            }

            return sum / total;
        }

        private static Color32 Grey(float value)
        {
            byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);
            return new Color32(b, b, b, 255);
        }

        private static Color32 ToColor32(Color color)
        {
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(color.r * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(color.g * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(color.b * 255f), 0, 255),
                255);
        }

        private static void WriteTexture(string path, Color32[] pixels, bool linear, bool normal)
        {
            WriteTexture(path, pixels, linear, normal, false);
        }

        private static void WriteTexture(string path, Color32[] pixels, bool linear, bool normal, bool mask)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true);
            texture.SetPixels32(pixels);
            texture.Apply();

            File.WriteAllBytes(Path.GetFullPath(path), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal && !mask;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = Size;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }

        private static void WriteNormal(string path, float[] height)
        {
            var pixels = new Color32[Size * Size];
            const float strength = 1.35f;

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float hL = height[y * Size + Mathf.Max(0, x - 1)];
                    float hR = height[y * Size + Mathf.Min(Size - 1, x + 1)];
                    float hD = height[Mathf.Max(0, y - 1) * Size + x];
                    float hU = height[Mathf.Min(Size - 1, y + 1) * Size + x];

                    float dx = (hR - hL) * strength;
                    float dy = (hU - hD) * strength;
                    var n = new Vector3(-dx, -dy, 1f).normalized;

                    pixels[y * Size + x] = new Color32(
                        (byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f),
                        255);
                }
            }

            WriteTexture(path, pixels, true, true, true);
        }

        private static void WriteMask(string path, float[] metal, float[] smooth)
        {
            var pixels = new Color32[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(metal[i] * 255f), 0, 255);
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(smooth[i] * 255f), 0, 255);
                pixels[i] = new Color32(r, r, r, a);
            }

            WriteTexture(path, pixels, true, false, true);
        }
    }
}
