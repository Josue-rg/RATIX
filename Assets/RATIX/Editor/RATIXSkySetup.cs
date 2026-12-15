using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RATIX
{
    /// <summary>
    /// Paso 6 — cielo de "Distrito Cero" con nubes.
    ///
    /// Cielo: shader de degradado + sol + capa de nubes. Nubes 3D: mallas de
    /// Sculpta (bloques grises → modelo), color por gradiente cálido/frío y
    /// textura procedural de nubes (triplanar). Presets atardecer/anochecer/
    /// amanecer que ajustan sol, relleno, ambiente, niebla, cielo y nubes.
    /// </summary>
    public static class RATIXSkySetup
    {
        private const string SceneName = "ZombieMap_01_DistritoCero";
        private const string MapFolder = "Assets/RATIX/Maps/DistritoCero";
        private const string MeshFolder = MapFolder + "/Meshes";
        private const string TextureFolder = MapFolder + "/Art/Textures/Sky";
        private const string MaterialFolder = MapFolder + "/Art/Materials/Sky";
        private const string CloudTexturePath = TextureFolder + "/T_Cloud_A.png";
        private const string SkyMaterialPath = MaterialFolder + "/M_Sky_RATIX.mat";
        private const string CloudMaterialPath = MaterialFolder + "/M_Cloud_RATIX.mat";
        private const string SkyShader = "Skybox/RATIXSky";
        private const string CloudShader = "RATIX/Cloud";
        private const int CloudTextureSize = 512;

        private sealed class Preset
        {
            public string Name;
            public Vector3 SunEuler;
            public Color SunColor;
            public float SunIntensity;
            public float SunDisk;
            public float SunGlow;
            public Vector3 MoonEuler;
            public Color MoonColor;
            public float MoonIntensity;
            public float MoonDisk;
            public float MoonGlow;
            public float MoonPhase;
            public float StarIntensity;
            public Vector3 FillEuler;
            public Color FillColor;
            public float FillIntensity;
            public Color AmbientSky;
            public Color AmbientEquator;
            public Color AmbientGround;
            public float AmbientIntensity;
            public Color FogColor;
            public float FogDensity;
            public Color SkyTop;
            public Color SkyHorizon;
            public Color SkyGround;
            public Color SkySun;
            public Color SkyCloud;
            public Color SkyCloudShadow;
            public float CloudCoverage;
            public float CloudOpacity;
            public Color CloudTop;
            public Color CloudBottom;
            public Color CloudSun;
            public float CloudWrap;
            public float CloudNoiseScale;
        }

        private static readonly Preset Sunset = new Preset
        {
            Name = "Atardecer",
            SunEuler = new Vector3(8f, 25f, 0f),
            SunColor = new Color(1f, 0.55f, 0.30f),
            SunIntensity = 1.8f,
            SunDisk = 4f,
            SunGlow = 1.6f,
            MoonEuler = new Vector3(24f, 205f, 0f),
            MoonColor = new Color(0.66f, 0.74f, 1f),
            MoonIntensity = 0f,
            MoonDisk = 0f,
            MoonGlow = 0f,
            MoonPhase = 0.22f,
            StarIntensity = 0f,
            FillEuler = new Vector3(30f, 325f, 0f),
            FillColor = new Color(0.35f, 0.42f, 0.65f),
            FillIntensity = 0.90f,
            AmbientSky = new Color(0.62f, 0.46f, 0.44f),
            AmbientEquator = new Color(0.46f, 0.38f, 0.40f),
            AmbientGround = new Color(0.16f, 0.14f, 0.16f),
            AmbientIntensity = 1.40f,
            FogColor = new Color(0.55f, 0.35f, 0.30f),
            FogDensity = 0.004f,
            SkyTop = new Color(0.10f, 0.14f, 0.30f),
            SkyHorizon = new Color(0.95f, 0.45f, 0.22f),
            SkyGround = new Color(0.10f, 0.09f, 0.12f),
            SkySun = new Color(1f, 0.62f, 0.28f),
            SkyCloud = new Color(1f, 0.55f, 0.35f),
            SkyCloudShadow = new Color(0.32f, 0.22f, 0.32f),
            CloudCoverage = 0.55f,
            CloudOpacity = 0.85f,
            CloudTop = new Color(0.95f, 0.55f, 0.42f),
            CloudBottom = new Color(0.36f, 0.26f, 0.38f),
            CloudSun = new Color(1f, 0.60f, 0.30f),
            CloudWrap = 0.35f,
            CloudNoiseScale = 0.16f
        };

        private static readonly Preset Dusk = new Preset
        {
            Name = "Anochecer",
            SunEuler = new Vector3(-10f, 205f, 0f),
            SunColor = new Color(0.45f, 0.55f, 0.90f),
            SunIntensity = 0f,
            SunDisk = 0f,
            SunGlow = 0f,
            MoonEuler = new Vector3(45f, 25f, 0f),
            MoonColor = new Color(0.66f, 0.74f, 1f),
            MoonIntensity = 0.65f,
            MoonDisk = 1.05f,
            MoonGlow = 0.55f,
            MoonPhase = 0f,
            StarIntensity = 1f,
            FillEuler = new Vector3(30f, 325f, 0f),
            FillColor = new Color(0.30f, 0.35f, 0.58f),
            FillIntensity = 0.50f,
            AmbientSky = new Color(0.20f, 0.24f, 0.40f),
            AmbientEquator = new Color(0.12f, 0.15f, 0.28f),
            AmbientGround = new Color(0.05f, 0.05f, 0.09f),
            AmbientIntensity = 1.30f,
            FogColor = new Color(0.14f, 0.16f, 0.28f),
            FogDensity = 0.006f,
            SkyTop = new Color(0.015f, 0.025f, 0.07f),
            SkyHorizon = new Color(0.16f, 0.16f, 0.30f),
            SkyGround = new Color(0.015f, 0.015f, 0.03f),
            SkySun = new Color(0.45f, 0.55f, 0.85f),
            SkyCloud = new Color(0.28f, 0.30f, 0.44f),
            SkyCloudShadow = new Color(0.08f, 0.08f, 0.16f),
            CloudCoverage = 0.50f,
            CloudOpacity = 0.62f,
            CloudTop = new Color(0.30f, 0.32f, 0.48f),
            CloudBottom = new Color(0.08f, 0.09f, 0.16f),
            CloudSun = new Color(0.38f, 0.48f, 0.72f),
            CloudWrap = 0.25f,
            CloudNoiseScale = 0.16f
        };

        private static readonly Preset Dawn = new Preset
        {
            Name = "Amanecer",
            SunEuler = new Vector3(10f, 205f, 0f),
            SunColor = new Color(1f, 0.66f, 0.55f),
            SunIntensity = 1.5f,
            SunDisk = 4f,
            SunGlow = 1.4f,
            MoonEuler = new Vector3(22f, 25f, 0f),
            MoonColor = new Color(0.72f, 0.80f, 1f),
            MoonIntensity = 0.08f,
            MoonDisk = 0.35f,
            MoonGlow = 0.15f,
            MoonPhase = 0.30f,
            StarIntensity = 0.25f,
            FillEuler = new Vector3(30f, 325f, 0f),
            FillColor = new Color(0.45f, 0.50f, 0.75f),
            FillIntensity = 0.75f,
            AmbientSky = new Color(0.55f, 0.50f, 0.64f),
            AmbientEquator = new Color(0.44f, 0.39f, 0.50f),
            AmbientGround = new Color(0.16f, 0.14f, 0.16f),
            AmbientIntensity = 1.30f,
            FogColor = new Color(0.50f, 0.40f, 0.46f),
            FogDensity = 0.004f,
            SkyTop = new Color(0.18f, 0.22f, 0.48f),
            SkyHorizon = new Color(1f, 0.62f, 0.50f),
            SkyGround = new Color(0.10f, 0.09f, 0.12f),
            SkySun = new Color(1f, 0.70f, 0.60f),
            SkyCloud = new Color(1f, 0.70f, 0.70f),
            SkyCloudShadow = new Color(0.40f, 0.32f, 0.46f),
            CloudCoverage = 0.40f,
            CloudOpacity = 0.70f,
            CloudTop = new Color(1f, 0.72f, 0.68f),
            CloudBottom = new Color(0.50f, 0.38f, 0.50f),
            CloudSun = new Color(1f, 0.75f, 0.60f),
            CloudWrap = 0.35f,
            CloudNoiseScale = 0.16f
        };

        [MenuItem("RATIX/Mapas/Cielo/Atardecer (Distrito Cero)", false, 40)]
        public static void BuildSunset() => BuildAndApply(Sunset);

        [MenuItem("RATIX/Mapas/Cielo/Anochecer (Distrito Cero)", false, 41)]
        public static void BuildDusk() => BuildAndApply(Dusk);

        [MenuItem("RATIX/Mapas/Cielo/Amanecer (Distrito Cero)", false, 42)]
        public static void BuildDawn() => BuildAndApply(Dawn);

        private static void BuildAndApply(Preset preset)
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName) { Debug.LogWarning("[RATIX] Abre " + SceneName); return; }

            var root = GameObject.Find(SceneName);
            if (root == null) { Debug.LogWarning("[RATIX] Sin raíz."); return; }

            RATIXMapKit.EnsurePath(TextureFolder);
            RATIXMapKit.EnsurePath(MaterialFolder);

            EnsureCloudTexture();

            var sky = EnsureMaterial(SkyMaterialPath, SkyShader);
            var cloud = EnsureMaterial(CloudMaterialPath, CloudShader);
            if (sky == null || cloud == null) return;

            sky.SetTexture("_CloudTex", AssetDatabase.LoadAssetAtPath<Texture2D>(CloudTexturePath));
            cloud.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>(CloudTexturePath));
            cloud.SetFloat("_NoiseScale", 0.16f);

            EnsureClouds(root.transform, cloud);
            ApplyPreset(root.transform, preset, sky, cloud);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[RATIX] Cielo aplicado: " + preset.Name + ".");
        }

        // ------------------------------------------------------------------
        // Textura de nubes
        // ------------------------------------------------------------------

        private static void EnsureCloudTexture()
        {
            if (File.Exists(Path.GetFullPath(CloudTexturePath))) return;

            var texture = new Texture2D(CloudTextureSize, CloudTextureSize, TextureFormat.RGBA32, true);
            var pixels = new Color32[CloudTextureSize * CloudTextureSize];

            for (int y = 0; y < CloudTextureSize; y++)
            {
                for (int x = 0; x < CloudTextureSize; x++)
                {
                    float u = (x + 0.5f) / CloudTextureSize;
                    float v = (y + 0.5f) / CloudTextureSize;
                    float f = Fbm(u, v, 6, 5, 137);
                    float cloud = Mathf.Clamp01((f - 0.45f) * 3.0f);
                    cloud = Mathf.Pow(cloud, 1.2f);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(cloud * 255f), 0, 255);
                    pixels[y * CloudTextureSize + x] = new Color32(b, b, b, 255);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(Path.GetFullPath(CloudTexturePath), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(CloudTexturePath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(CloudTexturePath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }
        }

        private static float Fbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f;
            float amplitude = 0.55f;
            float norm = 0f;
            int period = basePeriod;

            for (int i = 0; i < octaves; i++)
            {
                sum += amplitude * ValueNoise(u * period, v * period, period, seed + i * 17);
                norm += amplitude;
                amplitude *= 0.5f;
                period *= 2;
            }

            return sum / norm;
        }

        private static float ValueNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = x - x0;
            float fy = y - y0;
            float sx = fx * fx * (3f - 2f * fx);
            float sy = fy * fy * (3f - 2f * fy);

            int xa = Wrap(x0, period);
            int xb = Wrap(x0 + 1, period);
            int ya = Wrap(y0, period);
            int yb = Wrap(y0 + 1, period);

            float v00 = Hash(xa, ya, seed);
            float v10 = Hash(xb, ya, seed);
            float v01 = Hash(xa, yb, seed);
            float v11 = Hash(xb, yb, seed);

            return Mathf.Lerp(Mathf.Lerp(v00, v10, sx), Mathf.Lerp(v01, v11, sx), sy);
        }

        private static int Wrap(int value, int period)
        {
            int r = value % period;
            return r < 0 ? r + period : r;
        }

        private static float Hash(int x, int y, int seed)
        {
            int h = x * 374761393 + y * 668265263 + seed * 144269504;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0x7fffffff) / 2147483647f;
        }

        // ------------------------------------------------------------------
        // Materiales y nubes
        // ------------------------------------------------------------------

        private static Material EnsureMaterial(string path, string shaderName)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("[RATIX] No encuentro el shader " + shaderName);
                return null;
            }

            material = new Material(shader);
            material.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureClouds(Transform root, Material cloudMaterial)
        {
            var existing = root.Find("Sky/Clouds");
            if (existing != null) return;

            var skyGroup = RATIXMapKit.Group(root, "Sky");
            var clouds = RATIXMapKit.Group(skyGroup, "Clouds");

            PlaceCloud(clouds, "Cloud_A", "SM_Cloud_A", new Vector3(-55f, 82f, -15f), 3f, 15f, cloudMaterial);
            PlaceCloud(clouds, "Cloud_B", "SM_Cloud_B", new Vector3(48f, 96f, 28f), 4f, -20f, cloudMaterial);
            PlaceCloud(clouds, "Cloud_C", "SM_Cloud_C", new Vector3(-8f, 108f, -58f), 5f, 40f, cloudMaterial);
            PlaceCloud(clouds, "Cloud_D", "SM_Cloud_A", new Vector3(70f, 78f, -62f), 2.5f, 80f, cloudMaterial);
        }

        private static void PlaceCloud(Transform parent, string name, string meshName, Vector3 position, float scale, float yaw, Material material)
        {
            string path = MeshFolder + "/" + meshName + ".obj";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) { Debug.LogWarning("[RATIX] Falta " + path); return; }

            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer != null)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.SaveAndReimport();
            }

            var filterSource = model.GetComponentInChildren<MeshFilter>(true);
            if (filterSource == null) return;

            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;

            go.GetComponent<MeshFilter>().sharedMesh = filterSource.sharedMesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // ------------------------------------------------------------------
        // Presets
        // ------------------------------------------------------------------

        private static void ApplyPreset(Transform root, Preset preset, Material sky, Material cloud)
        {
            var sun = FindLight(root, "Sun");
            var fill = FindLight(root, "Fill");
            var moon = EnsureMoon(root);

            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(preset.SunEuler);
                sun.color = preset.SunColor;
                sun.intensity = preset.SunIntensity;
                sun.shadows = preset.SunIntensity > 0.05f ? LightShadows.Soft : LightShadows.None;
            }

            if (moon != null)
            {
                moon.transform.rotation = Quaternion.Euler(preset.MoonEuler);
                moon.color = preset.MoonColor;
                moon.intensity = preset.MoonIntensity;
                moon.shadows = preset.MoonIntensity > 0.10f ? LightShadows.Soft : LightShadows.None;
                moon.shadowStrength = 0.65f;
            }

            if (fill != null)
            {
                fill.transform.rotation = Quaternion.Euler(preset.FillEuler);
                fill.color = preset.FillColor;
                fill.intensity = preset.FillIntensity;
                fill.shadows = LightShadows.None;
            }

            Vector3 sunDirection = sun != null ? -sun.transform.forward : new Vector3(0f, 0.2f, -1f);
            Vector3 moonDirection = moon != null ? -moon.transform.forward : new Vector3(0f, 0.5f, 1f);
            Vector3 keyDirection = preset.SunIntensity >= preset.MoonIntensity ? sunDirection : moonDirection;

            sky.SetColor("_TopColor", preset.SkyTop);
            sky.SetColor("_HorizonColor", preset.SkyHorizon);
            sky.SetColor("_GroundColor", preset.SkyGround);
            sky.SetColor("_SunColor", preset.SkySun);
            sky.SetColor("_CloudColor", preset.SkyCloud);
            sky.SetColor("_CloudShadow", preset.SkyCloudShadow);
            sky.SetFloat("_CloudCoverage", preset.CloudCoverage);
            sky.SetFloat("_CloudOpacity", preset.CloudOpacity);
            sky.SetFloat("_CloudScale", 1f);
            sky.SetFloat("_SunGlow", preset.SunGlow);
            sky.SetFloat("_SunDisk", preset.SunDisk);
            sky.SetFloat("_HorizonGlow", 0.6f);
            sky.SetVector("_SunDir", sunDirection);

            sky.SetColor("_MoonColor", preset.MoonColor);
            sky.SetVector("_MoonDir", moonDirection);
            sky.SetFloat("_MoonGlow", preset.MoonGlow);
            sky.SetFloat("_MoonDisk", preset.MoonDisk);
            sky.SetFloat("_MoonSize", 0.042f);
            sky.SetFloat("_MoonPhase", preset.MoonPhase);
            sky.SetFloat("_StarIntensity", preset.StarIntensity);
            sky.SetColor("_StarColor", new Color(0.85f, 0.90f, 1f));

            cloud.SetColor("_TopColor", preset.CloudTop);
            cloud.SetColor("_BottomColor", preset.CloudBottom);
            cloud.SetColor("_SunColor", preset.CloudSun);
            cloud.SetVector("_SunDir", keyDirection);
            cloud.SetFloat("_Wrap", preset.CloudWrap);
            cloud.SetFloat("_NoiseScale", preset.CloudNoiseScale);

            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = preset.AmbientSky;
            RenderSettings.ambientEquatorColor = preset.AmbientEquator;
            RenderSettings.ambientGroundColor = preset.AmbientGround;
            RenderSettings.ambientIntensity = preset.AmbientIntensity;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = preset.FogColor;
            RenderSettings.fogDensity = preset.FogDensity;

            var camera = Object.FindAnyObjectByType<Camera>();
            if (camera != null) camera.clearFlags = CameraClearFlags.Skybox;

            RATIXAtmosphereSetup.ApplyPreset(root, preset.Name, sunDirection, moonDirection,
                preset.SunIntensity, preset.MoonIntensity);

            foreach (var probe in root.GetComponentsInChildren<ReflectionProbe>(true))
                probe.RenderProbe();

            EditorUtility.SetDirty(sky);
            EditorUtility.SetDirty(cloud);
        }

        private static Light EnsureMoon(Transform root)
        {
            var existing = FindLight(root, "Moon");
            if (existing != null) return existing;

            var sun = FindLight(root, "Sun");
            var parent = sun != null ? sun.transform.parent : RATIXMapKit.Group(root, "Lighting");

            var go = new GameObject("Moon");
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(30f, 25f, 0f);

            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.66f, 0.74f, 1f);
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            return light;
        }

        private static Light FindLight(Transform root, string name)
        {
            foreach (var light in root.GetComponentsInChildren<Light>(true))
                if (light.name == name) return light;
            return null;
        }
    }
}






