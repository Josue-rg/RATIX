using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace RATIX
{
    /// <summary>
    /// Paso 8 — aire de "Distrito Cero".
    ///
    /// Detalles atmosféricos: niebla baja, humo de chimeneas, vapor de tuberías,
    /// polvo en suspensión, lluvia opcional y haces de luz volumétricos que
    /// siguen al sol o a la luna. Añade un volumen global de post-proceso
    /// (bloom, tonemapping ACES, contraste y viñeta).
    /// </summary>
    public static class RATIXAtmosphereSetup
    {
        private const string SceneName = "ZombieMap_01_DistritoCero";
        private const string MapFolder = "Assets/RATIX/Maps/DistritoCero";
        private const string TextureFolder = MapFolder + "/Art/Textures/Atmosphere";
        private const string MaterialFolder = MapFolder + "/Art/Materials/Atmosphere";
        private const string MeshFolder = MapFolder + "/Meshes";
        private const string PostFolder = MapFolder + "/Art/PostFX";
        private const string PostProfilePath = PostFolder + "/DistritoCero_Global.asset";

        private const string MistTexture = TextureFolder + "/T_Mist_Soft.png";
        private const string SmokeTexture = TextureFolder + "/T_Smoke_Blob.png";
        private const string StreakTexture = TextureFolder + "/T_Rain_Streak.png";
        private const string DustTexture = TextureFolder + "/T_Dust_Mote.png";
        private const string CloudTexture = MapFolder + "/Art/Textures/Sky/T_Cloud_A.png";

        private const string MistMaterial = MaterialFolder + "/M_Particle_Mist.mat";
        private const string SmokeMaterial = MaterialFolder + "/M_Particle_Smoke.mat";
        private const string SteamMaterial = MaterialFolder + "/M_Particle_Steam.mat";
        private const string DustMaterial = MaterialFolder + "/M_Particle_Dust.mat";
        private const string RainMaterial = MaterialFolder + "/M_Particle_Rain.mat";
        private const string ShaftMaterial = MaterialFolder + "/M_LightShaft.mat";
        private const string ColorMaterialFolder = MapFolder + "/Art/Materials/Color";
        private const string BulbMaterial = MaterialFolder + "/M_Lamp_Bulb.mat";

        [MenuItem("RATIX/Mapas/Aire/Construir atmósfera (Distrito Cero)", false, 50)]
        public static void Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName) { Debug.LogWarning("[RATIX] Abre " + SceneName); return; }

            var root = GameObject.Find(SceneName);
            if (root == null) { Debug.LogWarning("[RATIX] Sin raíz."); return; }

            RATIXMapKit.EnsurePath(TextureFolder);
            RATIXMapKit.EnsurePath(MaterialFolder);
            RATIXMapKit.EnsurePath(PostFolder);

            EnsureTextures();
            var mist = EnsureParticleMaterial(MistMaterial, MistTexture, false);
            var smoke = EnsureParticleMaterial(SmokeMaterial, SmokeTexture, false);
            var steam = EnsureParticleMaterial(SteamMaterial, MistTexture, false);
            var dust = EnsureParticleMaterial(DustMaterial, DustTexture, true);
            var rain = EnsureParticleMaterial(RainMaterial, StreakTexture, false);
            var shaft = EnsureShaftMaterial();

            var previous = root.transform.Find("Atmosphere");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);

            var atmosphere = RATIXMapKit.Group(root.transform, "Atmosphere");
            BuildMist(atmosphere, mist);
            BuildSmoke(atmosphere, smoke);
            BuildSteam(atmosphere, steam);
            BuildDust(atmosphere, dust);
            BuildRain(atmosphere, rain);
            BuildShafts(atmosphere, shaft);
            BuildPracticalLights(atmosphere);
            BuildPostFX(atmosphere);

            ApplyFromCurrent(root.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[RATIX] Atmósfera construida: niebla, humo, vapor, polvo, lluvia (apagada), haces y post-proceso.");
        }

        [MenuItem("RATIX/Mapas/Aire/Lluvia ON (Distrito Cero)", false, 51)]
        public static void RainOn() => SetRain(true);

        [MenuItem("RATIX/Mapas/Aire/Lluvia OFF (Distrito Cero)", false, 52)]
        public static void RainOff() => SetRain(false);

        private static void SetRain(bool active)
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName) { Debug.LogWarning("[RATIX] Abre " + SceneName); return; }

            var root = GameObject.Find(SceneName);
            var rain = root != null ? root.transform.Find("Atmosphere/Rain") : null;
            if (rain == null)
            {
                Debug.LogWarning("[RATIX] Construye la atmósfera primero.");
                return;
            }

            rain.gameObject.SetActive(active);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[RATIX] Lluvia " + (active ? "encendida" : "apagada") + ".");
        }

        // ------------------------------------------------------------------
        // Texturas
        // ------------------------------------------------------------------

        private static void EnsureTextures()
        {
            EnsureTexture(MistTexture, 128, (u, v) =>
            {
                float r = Mathf.Clamp01(Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f);
                float a = Mathf.Pow(1f - r, 2.2f);
                return new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            });

            EnsureTexture(SmokeTexture, 256, (u, v) =>
            {
                float r = Mathf.Clamp01(Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f);
                float n = NoiseFbm(u, v, 4, 4, 91);
                float a = Mathf.Clamp01(Mathf.Pow(1f - r, 1.7f) * (0.40f + 0.85f * n) - 0.06f);
                byte c = (byte)Mathf.RoundToInt(238f);
                return new Color32(c, c, c, (byte)Mathf.RoundToInt(a * 255f));
            });

            EnsureTexture(StreakTexture, 64, (u, v) =>
            {
                float horizontal = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(u - 0.5f) * 2f), 1.6f);
                float taper = 0.55f + 0.45f * Mathf.Sin(v * Mathf.PI);
                float a = horizontal * taper;
                return new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }, 32, 128);

            EnsureTexture(DustTexture, 64, (u, v) =>
            {
                float r = Mathf.Clamp01(Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f);
                float a = Mathf.Pow(1f - r, 3f);
                return new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            });
        }

        private static void EnsureTexture(string path, int size, System.Func<float, float, Color32> pixel,
            int width = 0, int height = 0)
        {
            if (File.Exists(Path.GetFullPath(path))) return;

            int w = width > 0 ? width : size;
            int h = height > 0 ? height : size;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    pixels[y * w + x] = pixel((x + 0.5f) / w, (y + 0.5f) / h);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(Path.GetFullPath(path), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 256;
                importer.SaveAndReimport();
            }
        }

        private static float NoiseFbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f;
            float amplitude = 0.55f;
            float norm = 0f;
            int period = basePeriod;

            for (int i = 0; i < octaves; i++)
            {
                sum += amplitude * NoiseValue(u * period, v * period, period, seed + i * 17);
                norm += amplitude;
                amplitude *= 0.5f;
                period *= 2;
            }

            return sum / norm;
        }

        private static float NoiseValue(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = x - x0;
            float fy = y - y0;
            float sx = fx * fx * (3f - 2f * fx);
            float sy = fy * fy * (3f - 2f * fy);

            int xa = WrapInt(x0, period);
            int xb = WrapInt(x0 + 1, period);
            int ya = WrapInt(y0, period);
            int yb = WrapInt(y0 + 1, period);

            return Mathf.Lerp(
                Mathf.Lerp(HashInt(xa, ya, seed), HashInt(xb, ya, seed), sx),
                Mathf.Lerp(HashInt(xa, yb, seed), HashInt(xb, yb, seed), sx),
                sy);
        }

        private static int WrapInt(int value, int period)
        {
            int r = value % period;
            return r < 0 ? r + period : r;
        }

        private static float HashInt(int x, int y, int seed)
        {
            int h = x * 374761393 + y * 668265263 + seed * 144269504;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0x7fffffff) / 2147483647f;
        }

        // ------------------------------------------------------------------
        // Materiales
        // ------------------------------------------------------------------

        private static Material EnsureParticleMaterial(string path, string texturePath, bool additive)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            material.SetTexture("_BaseMap", texture);
            material.SetTexture("_MainTex", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_Color", Color.white);

            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)(additive ? BlendMode.One : BlendMode.SrcAlpha));
                material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
                material.SetFloat("_ZWrite", 0f);
                material.SetFloat("_AlphaClip", 0f);
                material.SetFloat("_Cull", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetShaderPassEnabled("DepthOnly", false);
                material.SetShaderPassEnabled("ShadowCaster", false);
            }

            material.renderQueue = (int)RenderQueue.Transparent;
            material.enableInstancing = false;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material EnsureShaftMaterial()
        {
            var shader = Shader.Find("RATIX/LightShaft");
            if (shader == null)
            {
                Debug.LogError("[RATIX] Falta el shader RATIX/LightShaft");
                return null;
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(ShaftMaterial);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, ShaftMaterial);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            material.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>(CloudTexture));
            material.SetColor("_Color", new Color(1f, 0.82f, 0.60f));
            material.SetFloat("_Intensity", 0.45f);
            material.SetFloat("_NoiseScale", 1.4f);
            material.SetFloat("_NoiseSpeed", 0.08f);
            material.SetFloat("_EdgePower", 1.6f);
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        // ------------------------------------------------------------------
        // Partículas
        // ------------------------------------------------------------------

        private static ParticleSystem NewSystem(Transform parent, string name, Vector3 position, Material material)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.gravityModifier = 0f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.minParticleSize = 0f;
            renderer.maxParticleSize = 1f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private static void SetLifetime(ParticleSystem ps, float min, float max)
        {
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(min, max);
        }

        private static void SetAlphaOverLife(ParticleSystem ps, float peak, float mid)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(peak, 0.18f),
                    new GradientAlphaKey(mid, 0.65f),
                    new GradientAlphaKey(0f, 1f)
                });

            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static void BuildMist(Transform parent, Material material)
        {
            var ps = NewSystem(parent, "GroundMist", new Vector3(0f, 1.1f, 0f), material);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(16f, 24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(4.5f, 8.5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 130;
            main.startColor = Color.white;

            var emission = ps.emission;
            emission.rateOverTime = 8f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(88f, 2f, 64f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f, 0.02f);
            velocity.z = new ParticleSystem.MinMaxCurve(0.06f, 0.30f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.65f), new Keyframe(0.45f, 1f), new Keyframe(1f, 1.35f)));

            SetAlphaOverLife(ps, 0.07f, 0.04f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.12f;
            noise.scrollSpeed = 0.03f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Low;
        }

        private static void BuildSmoke(Transform parent, Material material)
        {
            CreateVentSmoke(parent, "Smoke_VentA", new Vector3(-24f, 6.5f, 20f), material, 0.30f);
            CreateVentSmoke(parent, "Smoke_VentB", new Vector3(8f, 6.5f, 22f), material, 0.24f);
        }

        private static void CreateVentSmoke(Transform parent, string name, Vector3 position, Material material, float alpha)
        {
            var ps = NewSystem(parent, name, position, material);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 45;
            main.startColor = new Color(0.55f, 0.54f, 0.56f);

            var emission = ps.emission;
            emission.rateOverTime = 5f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.28f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.10f, 0.35f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.10f, 0.35f);

            SetAlphaOverLife(ps, alpha, alpha * 0.55f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.4f), new Keyframe(0.5f, 1f), new Keyframe(1f, 1.6f)));

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.45f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.08f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Low;
        }

        private static void BuildSteam(Transform parent, Material material)
        {
            CreateSteam(parent, "Steam_PipeWest", new Vector3(-36f, 5.5f, 6f), material, 0.9f);
            CreateSteam(parent, "Steam_Alley", new Vector3(2f, 0.5f, 22.2f), material, 1f);
        }

        private static void CreateSteam(Transform parent, string name, Vector3 position, Material material, float strength)
        {
            var ps = NewSystem(parent, name, position, material);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f * strength, 1.8f * strength);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.3f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 36;
            main.startColor = new Color(0.86f, 0.89f, 0.92f);

            var emission = ps.emission;
            emission.rateOverTime = 8f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 7f;
            shape.radius = 0.15f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.25f);

            SetAlphaOverLife(ps, 0.34f, 0.15f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.35f), new Keyframe(0.55f, 1f), new Keyframe(1f, 1.5f)));

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.12f;
            noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Low;
        }

        private static void BuildDust(Transform parent, Material material)
        {
            var ps = NewSystem(parent, "DustMotes", new Vector3(0f, 3.4f, 8f), material);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 16f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            main.startColor = new Color(1f, 0.88f, 0.68f);
            main.maxParticles = 200;

            var emission = ps.emission;
            emission.rateOverTime = 26f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(52f, 7f, 38f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.12f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.01f, 0.03f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.03f, 0.10f);

            SetAlphaOverLife(ps, 0.55f, 0.30f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.15f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.05f;
            noise.quality = ParticleSystemNoiseQuality.Low;
        }

        private static void BuildRain(Transform parent, Material material)
        {
            var ps = NewSystem(parent, "Rain", new Vector3(0f, 14f, 0f), material);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(22f, 28f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.10f);
            main.startColor = new Color(0.72f, 0.80f, 0.95f);
            main.maxParticles = 1500;
            main.gravityModifier = 1.5f;

            var emission = ps.emission;
            emission.rateOverTime = 1100f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(96f, 24f, 76f);

            SetAlphaOverLife(ps, 0.55f, 0.40f);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.6f;
            renderer.velocityScale = 0.03f;
            renderer.sortMode = ParticleSystemSortMode.None;

            ps.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------
        // Haces de luz y post-proceso
        // ------------------------------------------------------------------

        private static void BuildShafts(Transform atmosphere, Material material)
        {
            var group = RATIXMapKit.Group(atmosphere, "LightShafts");
            var mesh = EnsureShaftMesh();

            CreateShaft(group, "Shaft_Skylight", new Vector3(0f, 6.2f, 18f), mesh, material, 6.2f, 2.4f);
            CreateShaft(group, "Shaft_SouthW", new Vector3(-8f, 3.55f, 12.2f), mesh, material, 7.5f, 1.5f);
            CreateShaft(group, "Shaft_SouthE", new Vector3(8f, 3.55f, 12.2f), mesh, material, 7.5f, 1.5f);
            CreateShaft(group, "Shaft_NorthW", new Vector3(-6f, 2.7f, 23.8f), mesh, material, 7.5f, 1.7f);
            CreateShaft(group, "Shaft_NorthE", new Vector3(6f, 2.7f, 23.8f), mesh, material, 7.5f, 1.7f);
        }

        private static Mesh EnsureShaftMesh()
        {
            string path = MeshFolder + "/SM_LightShaft.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;

            const int segments = 24;
            const int rings = 8;
            var vertices = new Vector3[(rings + 1) * (segments + 1)];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[rings * segments * 6];

            int v = 0;
            for (int ring = 0; ring <= rings; ring++)
            {
                float t = ring / (float)rings;
                float y = -Mathf.Lerp(0.02f, 1f, t);
                float radius = Mathf.Pow(Mathf.Lerp(0.02f, 1f, t), 0.75f);

                for (int seg = 0; seg <= segments; seg++)
                {
                    float angle = seg / (float)segments * Mathf.PI * 2f;
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);
                    vertices[v] = new Vector3(cos * radius, y, sin * radius);
                    normals[v] = new Vector3(cos, 0f, sin).normalized;
                    uvs[v] = new Vector2(seg / (float)segments, t);
                    v++;
                }
            }

            int index = 0;
            for (int ring = 0; ring < rings; ring++)
            {
                for (int seg = 0; seg < segments; seg++)
                {
                    int a = ring * (segments + 1) + seg;
                    int b = a + segments + 1;
                    triangles[index++] = a;
                    triangles[index++] = b;
                    triangles[index++] = a + 1;
                    triangles[index++] = a + 1;
                    triangles[index++] = b;
                    triangles[index++] = b + 1;
                }
            }

            mesh = new Mesh { name = "SM_LightShaft" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void CreateShaft(Transform parent, string name, Vector3 apex, Mesh mesh, Material material, float length, float radius)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = apex;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.down, Vector3.down);
            go.transform.localScale = new Vector3(radius, length, radius);

            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // ------------------------------------------------------------------
        // Luminarias prácticas
        // ------------------------------------------------------------------

        private static void BuildPracticalLights(Transform atmosphere)
        {
            var group = RATIXMapKit.Group(atmosphere, "PracticalLights");
            var steel = AssetDatabase.LoadAssetAtPath<Material>(ColorMaterialFolder + "/M_C_Steel.mat");
            var bulb = EnsureBulbMaterial();

            CreateLamp(group, "Lamp_WarehouseA", new Vector3(-28f, 4.9f, 18f), steel, bulb, 7f, 26f);
            CreateLamp(group, "Lamp_WarehouseB", new Vector3(-8f, 4.9f, 18f), steel, bulb, 7f, 26f);
            CreateLamp(group, "Lamp_WarehouseC", new Vector3(12f, 4.9f, 18f), steel, bulb, 7f, 26f);
            CreateLamp(group, "Lamp_West", new Vector3(-30f, 3.6f, 2f), steel, bulb, 4.5f, 14f);
            CreateLamp(group, "Lamp_Patio", new Vector3(-20f, 3.4f, -21f), steel, bulb, 4.5f, 15f, true);
            CreateLamp(group, "Lamp_Plaza", new Vector3(14f, 3.6f, -3f), steel, bulb, 4.5f, 16f, true);
            CreateLamp(group, "Lamp_Alley", new Vector3(-2f, 3.6f, 27f), steel, bulb, 4f, 14f, true);
        }

        private static void CreateLamp(Transform parent, string name, Vector3 position, Material shadeMaterial,
            Material bulbMaterial, float intensity, float range, bool withPole = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.84f, 0.64f);
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.Auto;

            if (withPole)
            {
                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = name + "_Pole";
                Object.DestroyImmediate(pole.GetComponent<Collider>());
                pole.transform.SetParent(go.transform, false);
                pole.transform.localPosition = new Vector3(0f, -position.y * 0.5f, 0f);
                pole.transform.localScale = new Vector3(0.06f, position.y * 0.5f, 0.06f);
                var poleRenderer = pole.GetComponent<Renderer>();
                if (shadeMaterial != null) poleRenderer.sharedMaterial = shadeMaterial;
                poleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            var shade = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shade.name = name + "_Shade";
            Object.DestroyImmediate(shade.GetComponent<Collider>());
            shade.transform.SetParent(go.transform, false);
            shade.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            shade.transform.localScale = new Vector3(0.55f, 0.06f, 0.55f);
            var shadeRenderer = shade.GetComponent<Renderer>();
            if (shadeMaterial != null) shadeRenderer.sharedMaterial = shadeMaterial;
            shadeRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = name + "_Bulb";
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.transform.SetParent(go.transform, false);
            bulb.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            bulb.transform.localScale = Vector3.one * 0.18f;
            var bulbRenderer = bulb.GetComponent<Renderer>();
            if (bulbMaterial != null) bulbRenderer.sharedMaterial = bulbMaterial;
            bulbRenderer.shadowCastingMode = ShadowCastingMode.Off;
            bulbRenderer.receiveShadows = false;
        }

        private static Material EnsureBulbMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = AssetDatabase.LoadAssetAtPath<Material>(BulbMaterial);

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, BulbMaterial);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", new Color(1f, 0.86f, 0.64f));
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.25f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(1f, 0.68f, 0.32f) * 4f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void BuildPostFX(Transform atmosphere)
        {
            RATIXMapKit.EnsurePath(PostFolder);

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PostProfilePath);
            }

            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(new Color(1f, 0.86f, 0.72f));
            bloom.highQualityFiltering.Override(false);

            if (!profile.TryGet(out Tonemapping tonemapping)) tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet(out ColorAdjustments color)) color = profile.Add<ColorAdjustments>(true);
            color.active = true;
            color.postExposure.Override(0.12f);
            color.contrast.Override(4f);
            color.saturation.Override(7f);

            if (!profile.TryGet(out Vignette vignette)) vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.intensity.Override(0.16f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(Color.black);

            var go = new GameObject("PostFX");
            go.transform.SetParent(atmosphere, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;

            EditorUtility.SetDirty(profile);
        }

        // ------------------------------------------------------------------
        // Sincronización con el horario
        // ------------------------------------------------------------------

        /// <summary>Ajusta haces, niebla y bloom al preset de cielo activo.</summary>
        public static void ApplyPreset(Transform root, string presetName, Vector3 sunDirection, Vector3 moonDirection,
            float sunIntensity, float moonIntensity)
        {
            var atmosphere = root.Find("Atmosphere");
            if (atmosphere == null) return;

            bool night = sunIntensity < 0.05f;
            Vector3 lightDirection = night ? moonDirection : sunDirection;
            Vector3 travel = -lightDirection;
            if (travel.sqrMagnitude < 0.01f) travel = Vector3.down;
            travel.Normalize();

            var shafts = atmosphere.Find("LightShafts");
            if (shafts != null)
            {
                foreach (Transform shaft in shafts)
                {
                    bool isNorth = shaft.name.Contains("North");
                    bool isSouth = shaft.name.Contains("South");
                    bool isSkylight = shaft.name.Contains("Skylight");
                    bool active = isSkylight
                        || (presetName == "Atardecer" && isSouth)
                        || (presetName == "Amanecer" && isNorth);

                    shaft.gameObject.SetActive(active);
                    if (!active) continue;

                    Vector3 bias = isSkylight ? new Vector3(0f, -1.5f, 0f) : new Vector3(0f, -0.12f, 0f);
                    Vector3 direction = (travel + bias).normalized;
                    shaft.rotation = Quaternion.FromToRotation(Vector3.down, direction);
                }
            }

            var shaftMaterial = AssetDatabase.LoadAssetAtPath<Material>(ShaftMaterial);
            if (shaftMaterial != null)
            {
                Color shaftColor = presetName == "Anochecer"
                    ? new Color(0.62f, 0.72f, 1f)
                    : presetName == "Amanecer"
                        ? new Color(1f, 0.86f, 0.72f)
                        : new Color(1f, 0.82f, 0.60f);

                float intensity = presetName == "Anochecer" ? 0.20f : presetName == "Amanecer" ? 0.30f : 0.34f;
                shaftMaterial.SetColor("_Color", shaftColor);
                shaftMaterial.SetFloat("_Intensity", intensity);
                EditorUtility.SetDirty(shaftMaterial);
            }

            var mistMaterial = AssetDatabase.LoadAssetAtPath<Material>(MistMaterial);
            if (mistMaterial != null)
            {
                Color mist = presetName == "Anochecer"
                    ? new Color(0.50f, 0.60f, 0.85f)
                    : presetName == "Amanecer"
                        ? new Color(0.88f, 0.74f, 0.80f)
                        : new Color(0.85f, 0.63f, 0.50f);

                mistMaterial.SetColor("_BaseColor", mist);
                EditorUtility.SetDirty(mistMaterial);
            }

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
            if (profile != null && profile.TryGet(out Bloom bloom))
            {
                float value = presetName == "Anochecer" ? 0.30f : presetName == "Amanecer" ? 0.40f : 0.45f;
                bloom.intensity.Override(value);
                EditorUtility.SetDirty(profile);
            }
        }

        private static void ApplyFromCurrent(Transform root)
        {
            var sun = FindLight(root, "Sun");
            var moon = FindLight(root, "Moon");
            if (sun == null) return;

            Vector3 sunDirection = -sun.transform.forward;
            Vector3 moonDirection = moon != null ? -moon.transform.forward : sunDirection;
            string preset = sun.intensity < 0.05f ? "Anochecer" : (moon != null && moon.intensity > 0.05f ? "Amanecer" : "Atardecer");

            ApplyPreset(root, preset, sunDirection, moonDirection, sun.intensity, moon != null ? moon.intensity : 0f);
        }

        private static Light FindLight(Transform root, string name)
        {
            foreach (var light in root.GetComponentsInChildren<Light>(true))
                if (light.name == name) return light;
            return null;
        }
    }
}



