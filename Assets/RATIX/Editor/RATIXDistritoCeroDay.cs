using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RATIX.EditorTools
{
    /// <summary>
    /// Crea la variante iluminada (Día) de Distrito Cero sin tocar el original:
    /// - Copia la escena a ZombieMap_02_DistritoCeroDia.unity.
    /// - Duplica los materiales de cielo, nubes, haces, niebla y el perfil de
    ///   postproceso para que la versión Día tenga sus propios valores.
    /// - Genera la miniatura distrito_cero_dia.png.
    /// - Añade la segunda carta a los carruseles de mapa del Lobby (Crear sala y
    ///   Ajustes de la sala) y la escena a Build Settings.
    ///
    /// Menú: RATIX ▸ Mapas ▸ Distrito Cero ▸ Crear/actualizar versión Día.
    /// </summary>
    public static class RATIXDistritoCeroDay
    {
        private const string SourceSceneName = "ZombieMap_01_DistritoCero";
        private const string DaySceneName = "ZombieMap_02_DistritoCeroDia";
        private const string MapFolder = "Assets/RATIX/Maps/DistritoCero";
        private const string SourceScenePath = MapFolder + "/" + SourceSceneName + ".unity";
        private const string DayScenePath = MapFolder + "/" + DaySceneName + ".unity";
        private const string LobbyScenePath = "Assets/RATIX/Scenes/Lobby.unity";

        private const string SkySource = MapFolder + "/Art/Materials/Sky/M_Sky_RATIX.mat";
        private const string SkyDay = MapFolder + "/Art/Materials/Sky/M_Sky_RATIX_Dia.mat";
        private const string CloudSource = MapFolder + "/Art/Materials/Sky/M_Cloud_RATIX.mat";
        private const string CloudDay = MapFolder + "/Art/Materials/Sky/M_Cloud_RATIX_Dia.mat";
        private const string ShaftSource = MapFolder + "/Art/Materials/Atmosphere/M_LightShaft.mat";
        private const string ShaftDay = MapFolder + "/Art/Materials/Atmosphere/M_LightShaft_Dia.mat";
        private const string MistSource = MapFolder + "/Art/Materials/Atmosphere/M_Particle_Mist.mat";
        private const string MistDay = MapFolder + "/Art/Materials/Atmosphere/M_Particle_Mist_Dia.mat";
        private const string CloudTexturePath = MapFolder + "/Art/Textures/Sky/T_Cloud_A.png";
        private const string ProfileDay = MapFolder + "/Art/PostFX/DistritoCero_Global_Dia.asset";
        private const string ThumbDay = "Assets/RATIX/UI/MapThumbs/distrito_cero_dia.png";

        private const string SourceNameKey = "value.distrito_cero";
        private const string DayNameKey = "value.distrito_cero_dia";
        private const string SourceSelectionName = "distrito_cero";
        private const string DaySelectionName = "distrito_cero_dia";

        private const string RootName = "ZombieMap_01_DistritoCero";
        private const int ThumbSize = 384;

        [MenuItem("RATIX/Mapas/Distrito Cero/Crear o actualizar versión Día", false, 60)]
        public static void Build()
        {
            // Guarda la escena activa (normalmente Lobby) para no perder cambios.
            var active = SceneManager.GetActiveScene();
            if (active.isDirty && !string.IsNullOrEmpty(active.path)) EditorSceneManager.SaveScene(active);

            EditorSceneManager.OpenScene(SourceScenePath, OpenSceneMode.Single);

            var sky = EnsureMaterialCopy(SkySource, SkyDay);
            var cloud = EnsureMaterialCopy(CloudSource, CloudDay);
            var shaft = EnsureMaterialCopy(ShaftSource, ShaftDay);
            var mist = EnsureMaterialCopy(MistSource, MistDay);
            var profile = EnsureDayProfile();
            if (sky == null || cloud == null || shaft == null || mist == null || profile == null)
            {
                Debug.LogError("[RATIX] No se pudieron preparar los materiales de la versión Día.");
                return;
            }

            // Copia limpia de la escena original.
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(DayScenePath) != null)
                AssetDatabase.DeleteAsset(DayScenePath);
            if (!AssetDatabase.CopyAsset(SourceScenePath, DayScenePath))
            {
                Debug.LogError("[RATIX] No se pudo copiar la escena a " + DayScenePath);
                return;
            }
            AssetDatabase.ImportAsset(DayScenePath, ImportAssetOptions.ForceUpdate);

            var dayScene = EditorSceneManager.OpenScene(DayScenePath, OpenSceneMode.Single);
            var root = GameObject.Find(RootName);
            if (root == null)
            {
                Debug.LogError("[RATIX] No encuentro la raíz " + RootName + " en la copia.");
                return;
            }

            ApplyDayLighting(root.transform, sky, cloud, shaft, mist, profile);
            ApplyDayMapDefinition();

            foreach (var probe in root.GetComponentsInChildren<ReflectionProbe>(true))
            {
                probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                probe.RenderProbe();
            }

            EditorSceneManager.MarkSceneDirty(dayScene);
            EditorSceneManager.SaveScene(dayScene);

            var sprite = RenderDayThumbnail();
            EnsureBuildSettings();

            // Lobby: segunda carta en los carruseles de mapa (Crear sala y Ajustes del hall).
            var lobby = EditorSceneManager.OpenScene(LobbyScenePath, OpenSceneMode.Single);
            WireLobby(sprite);
            EditorSceneManager.MarkSceneDirty(lobby);
            EditorSceneManager.SaveScene(lobby);

            AssetDatabase.SaveAssets();
            Debug.Log("[RATIX] Versión Día lista: " + DayScenePath + " + carta en el Lobby.");
        }

        // ------------------------------------------------------------------
        // Materiales y perfil propios de la versión Día
        // ------------------------------------------------------------------

        private static Material EnsureMaterialCopy(string sourcePath, string destPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(destPath);
            if (existing != null) return existing;

            if (!AssetDatabase.CopyAsset(sourcePath, destPath))
            {
                Debug.LogError("[RATIX] No se pudo copiar " + sourcePath + " → " + destPath);
                return null;
            }

            AssetDatabase.ImportAsset(destPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Material>(destPath);
        }

        private static VolumeProfile EnsureDayProfile()
        {
            RATIXMapKit.EnsurePath(MapFolder + "/Art/PostFX");

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfileDay);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfileDay);
            }

            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.30f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.95f, 0.88f));
            bloom.highQualityFiltering.Override(false);

            if (!profile.TryGet(out Tonemapping tonemapping)) tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet(out ColorAdjustments color)) color = profile.Add<ColorAdjustments>(true);
            color.active = true;
            color.postExposure.Override(0.10f);
            color.contrast.Override(4f);
            color.saturation.Override(8f);

            if (!profile.TryGet(out Vignette vignette)) vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.intensity.Override(0.10f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(Color.black);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        // ------------------------------------------------------------------
        // Iluminación / cielo / atmósfera de día
        // ------------------------------------------------------------------

        private static void ApplyDayLighting(Transform root, Material sky, Material cloud, Material shaft, Material mist, VolumeProfile profile)
        {
            var sun = FindLight(root, "Sun");
            var fill = FindLight(root, "Fill");
            var moon = FindLight(root, "Moon");

            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(52f, 35f, 0f);
                sun.color = new Color(1f, 0.96f, 0.88f);
                sun.intensity = 2.1f;
                sun.shadows = LightShadows.Soft;
            }

            if (fill != null)
            {
                fill.transform.rotation = Quaternion.Euler(40f, 215f, 0f);
                fill.color = new Color(0.55f, 0.68f, 0.95f);
                fill.intensity = 0.8f;
                fill.shadows = LightShadows.None;
            }

            if (moon != null)
            {
                moon.intensity = 0f;
                moon.shadows = LightShadows.None;
            }

            Vector3 sunDirection = sun != null ? -sun.transform.forward : new Vector3(-0.35f, 0.79f, -0.50f);
            Vector3 moonDirection = moon != null ? -moon.transform.forward : -sunDirection;

            // Cielo diurno despejado con nubes blancas.
            sky.SetTexture("_CloudTex", AssetDatabase.LoadAssetAtPath<Texture2D>(CloudTexturePath));
            sky.SetColor("_TopColor", new Color(0.16f, 0.42f, 0.82f));
            sky.SetColor("_HorizonColor", new Color(0.66f, 0.82f, 0.95f));
            sky.SetColor("_GroundColor", new Color(0.26f, 0.31f, 0.38f));
            sky.SetColor("_SunColor", new Color(1f, 0.95f, 0.82f));
            sky.SetFloat("_SunDisk", 3.5f);
            sky.SetFloat("_SunGlow", 1.0f);
            sky.SetFloat("_HorizonGlow", 0.35f);
            sky.SetVector("_SunDir", sunDirection);
            sky.SetColor("_MoonColor", new Color(0.72f, 0.80f, 1f));
            sky.SetVector("_MoonDir", moonDirection);
            sky.SetFloat("_MoonGlow", 0f);
            sky.SetFloat("_MoonDisk", 0f);
            sky.SetFloat("_MoonPhase", 0f);
            sky.SetFloat("_StarIntensity", 0f);
            sky.SetColor("_StarColor", new Color(0.85f, 0.90f, 1f));
            sky.SetColor("_CloudColor", new Color(1f, 0.98f, 0.95f));
            sky.SetColor("_CloudShadow", new Color(0.62f, 0.70f, 0.82f));
            sky.SetFloat("_CloudCoverage", 0.40f);
            sky.SetFloat("_CloudOpacity", 0.80f);
            sky.SetFloat("_CloudScale", 1f);
            sky.SetFloat("_CloudSpeed", 0.002f);
            EditorUtility.SetDirty(sky);

            cloud.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>(CloudTexturePath));
            cloud.SetColor("_TopColor", new Color(1f, 0.99f, 0.96f));
            cloud.SetColor("_BottomColor", new Color(0.62f, 0.70f, 0.84f));
            cloud.SetColor("_SunColor", new Color(1f, 0.94f, 0.80f));
            cloud.SetVector("_SunDir", sunDirection);
            cloud.SetFloat("_Wrap", 0.50f);
            cloud.SetFloat("_NoiseScale", 0.16f);
            EditorUtility.SetDirty(cloud);

            shaft.SetColor("_Color", new Color(1f, 0.94f, 0.82f));
            shaft.SetFloat("_Intensity", 0.26f);
            EditorUtility.SetDirty(shaft);

            mist.SetColor("_BaseColor", new Color(0.90f, 0.94f, 1f, 0.80f));
            mist.SetColor("_Color", new Color(0.90f, 0.94f, 1f, 0.80f));
            EditorUtility.SetDirty(mist);

            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.70f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.56f, 0.64f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.24f, 0.22f);
            RenderSettings.ambientIntensity = 1.55f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.66f, 0.78f, 0.90f);
            RenderSettings.fogDensity = 0.0016f;

            // Nubes 3D.
            var clouds = root.Find("Sky/Clouds");
            if (clouds != null)
            {
                foreach (Transform c in clouds)
                {
                    var renderer = c.GetComponent<MeshRenderer>();
                    if (renderer != null) renderer.sharedMaterial = cloud;
                }
            }

            // Postproceso.
            var volume = root.GetComponentInChildren<Volume>(true);
            if (volume != null) volume.sharedProfile = profile;

            // Haces de luz: solo la claraboya, orientada con el sol alto.
            var shafts = root.Find("Atmosphere/LightShafts");
            if (shafts != null)
            {
                Vector3 travel = (-sunDirection).normalized;
                foreach (Transform s in shafts)
                {
                    bool isSkylight = s.name.Contains("Skylight");
                    s.gameObject.SetActive(isSkylight);
                    var renderer = s.GetComponent<MeshRenderer>();
                    if (renderer != null) renderer.sharedMaterial = shaft;
                    if (isSkylight)
                    {
                        Vector3 direction = (travel + new Vector3(0f, -1.5f, 0f)).normalized;
                        s.rotation = Quaternion.FromToRotation(Vector3.down, direction);
                    }
                }
            }

            // Niebla baja con material propio.
            var groundMist = root.Find("Atmosphere/GroundMist");
            if (groundMist != null)
            {
                var renderer = groundMist.GetComponent<ParticleSystemRenderer>();
                if (renderer != null) renderer.sharedMaterial = mist;
            }
        }

        private static void ApplyDayMapDefinition()
        {
            var mapDefinition = Object.FindAnyObjectByType<MapDefinition>(FindObjectsInactive.Include);
            if (mapDefinition == null) return;

            var so = new SerializedObject(mapDefinition);
            SetString(so, "mapId", "zombie_distrito_cero_dia");
            SetString(so, "nameKey", DayNameKey);
            SetString(so, "displayName", "District Zero · Day");
            SetString(so, "sceneName", DaySceneName);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(SerializedObject so, string property, string value)
        {
            var p = so.FindProperty(property);
            if (p != null) p.stringValue = value;
        }

        private static Light FindLight(Transform root, string name)
        {
            foreach (var light in root.GetComponentsInChildren<Light>(true))
                if (light.name == name) return light;
            return null;
        }

        // ------------------------------------------------------------------
        // Miniatura (384×384)
        // ------------------------------------------------------------------

        private static Sprite RenderDayThumbnail()
        {
            var go = new GameObject("TempDayThumbCamera");
            go.hideFlags = HideFlags.HideAndDontSave;

            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 600f;
            cam.allowHDR = true;
            go.transform.position = new Vector3(0f, 32f, -72f);
            go.transform.LookAt(new Vector3(0f, 14f, 14f));

            var rt = new RenderTexture(ThumbSize, ThumbSize, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;

            var tex = new Texture2D(ThumbSize, ThumbSize, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, ThumbSize, ThumbSize), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            var fullPath = Path.GetFullPath(ThumbDay);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());

            Object.DestroyImmediate(tex);
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);

            AssetDatabase.ImportAsset(ThumbDay, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(ThumbDay) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = false;
                importer.maxTextureSize = 512;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
            else
            {
                Debug.LogWarning("[RATIX] No se pudo configurar el importador de " + ThumbDay);
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ThumbDay);
            if (sprite == null)
            {
                AssetDatabase.ImportAsset(ThumbDay, ImportAssetOptions.ForceUpdate);
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ThumbDay);
            }
            return sprite;
        }

        // ------------------------------------------------------------------
        // Build Settings + Lobby
        // ------------------------------------------------------------------

        private static void EnsureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int index = scenes.FindIndex(s => s.path == DayScenePath);
            if (index < 0) scenes.Add(new EditorBuildSettingsScene(DayScenePath, true));
            else scenes[index] = new EditorBuildSettingsScene(DayScenePath, true);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void WireLobby(Sprite daySprite)
        {
            int wired = 0;
            foreach (var launcher in Object.FindObjectsByType<MapLauncher>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var launcherSo = new SerializedObject(launcher);
                var sceneNames = launcherSo.FindProperty("sceneNames");
                var nameKeys = launcherSo.FindProperty("nameKeys");
                var carousel = launcherSo.FindProperty("carousel").objectReferenceValue as Carousel3D;
                if (sceneNames == null || carousel == null || !ContainsString(sceneNames, SourceSceneName)) continue;

                var carouselSo = new SerializedObject(carousel);
                var cards = carouselSo.FindProperty("cards");
                var groups = carouselSo.FindProperty("groups");
                if (cards == null || cards.arraySize == 0) continue;

                var card0 = cards.GetArrayElementAtIndex(0).objectReferenceValue as RectTransform;
                if (card0 == null) continue;

                var parent = card0.parent;
                var existingCard1 = parent.Find("Card1") as RectTransform;
                RectTransform card1 = existingCard1;

                if (card1 == null)
                {
                    var clone = Object.Instantiate(card0.gameObject, parent, false);
                    clone.name = "Card1";
                    card1 = clone.GetComponent<RectTransform>();
                    float spacing = carouselSo.FindProperty("spacing") != null ? carouselSo.FindProperty("spacing").floatValue : 118f;
                    card1.anchoredPosition = card0.anchoredPosition + new Vector2(spacing, 0f);
                    card1.SetSiblingIndex(card0.GetSiblingIndex() + 1);
                }

                var photo = card1.Find("photo");
                if (photo != null && daySprite != null)
                {
                    var image = photo.GetComponent<Image>();
                    if (image != null)
                    {
                        image.sprite = daySprite;
                        EditorUtility.SetDirty(image);
                    }
                }

                cards.arraySize = 2;
                cards.GetArrayElementAtIndex(0).objectReferenceValue = card0;
                cards.GetArrayElementAtIndex(1).objectReferenceValue = card1;

                if (groups != null)
                {
                    groups.arraySize = 2;
                    groups.GetArrayElementAtIndex(0).objectReferenceValue = card0.GetComponent<CanvasGroup>();
                    groups.GetArrayElementAtIndex(1).objectReferenceValue = card1.GetComponent<CanvasGroup>();
                }

                var selectionNames = carouselSo.FindProperty("selectionNames");
                if (selectionNames != null)
                {
                    selectionNames.arraySize = 2;
                    selectionNames.GetArrayElementAtIndex(0).stringValue = SourceSelectionName;
                    selectionNames.GetArrayElementAtIndex(1).stringValue = DaySelectionName;
                }

                carouselSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(carousel);

                // Escenas y claves del lanzador, en el mismo orden que las cartas.
                List<string> scenes = ReadStrings(sceneNames);
                List<string> keys = nameKeys != null ? ReadStrings(nameKeys) : new List<string>();
                if (!scenes.Contains(DaySceneName)) scenes.Add(DaySceneName);
                if (!keys.Contains(DayNameKey)) keys.Add(DayNameKey);
                WriteStrings(sceneNames, scenes);
                if (nameKeys != null) WriteStrings(nameKeys, keys);

                launcherSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(launcher);
                wired++;
            }

            Debug.Log("[RATIX] Carruseles de mapa actualizados con la versión Día: " + wired);
        }

        private static bool ContainsString(SerializedProperty array, string value)
        {
            for (int i = 0; i < array.arraySize; i++)
                if (array.GetArrayElementAtIndex(i).stringValue == value) return true;
            return false;
        }

        private static List<string> ReadStrings(SerializedProperty array)
        {
            var list = new List<string>();
            for (int i = 0; i < array.arraySize; i++) list.Add(array.GetArrayElementAtIndex(i).stringValue);
            return list;
        }

        private static void WriteStrings(SerializedProperty array, List<string> values)
        {
            array.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) array.GetArrayElementAtIndex(i).stringValue = values[i];
        }
    }
}
