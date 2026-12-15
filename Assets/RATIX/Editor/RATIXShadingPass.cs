using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RATIX
{
    /// <summary>
    /// Paso 5 — materiales/shading de "Distrito Cero".
    ///
    /// Define qué es mate (hormigón, madera, asfalto), qué brilla (pintura,
    /// cristales) y qué refleja (acero, contenedores, rejas). Añade dos sondas de
    /// reflexión en tiempo real (exterior y almacén) para que los metales
    /// reflejen el entorno. No toca geometría, colores base ni luces.
    /// </summary>
    public static class RATIXShadingPass
    {
        private const string SceneName = "ZombieMap_01_DistritoCero";
        private const string ColorFolder = "Assets/RATIX/Maps/DistritoCero/Art/Materials/Color";
        private const string MaterialFolder = "Assets/RATIX/Maps/DistritoCero/Art/Materials";

        [MenuItem("RATIX/Mapas/Shading (Distrito Cero)", false, 31)]
        public static void Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName) { Debug.LogWarning("[RATIX] Abre " + SceneName); return; }

            int materials = ApplyShading();
            int probes = EnsureProbes();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[RATIX] Shading: " + materials + " materiales, " + probes + " sondas de reflexión.");
        }

        private static int ApplyShading()
        {
            int count = 0;

            // Mate: hormigón, asfalto, madera.
            count += Set("M_C_Floor_Asphalt", 0f, 0.30f);
            count += Set("M_C_Floor_Concrete", 0f, 0.18f);
            count += Set("M_C_Wall_Perimeter", 0f, 0.10f);
            count += Set("M_C_Wall_Patio", 0f, 0.10f);
            count += Set("M_C_Wall_Street", 0f, 0.10f);
            count += Set("M_C_Wall_Roof", 0f, 0.08f);
            count += Set("M_C_Solid_Concrete", 0f, 0.12f);
            count += Set("M_C_Solid_Concrete_Light", 0f, 0.14f);
            count += Set("M_C_Solid_Wood", 0f, 0.20f);
            count += Set("M_C_Solid_Wood_Light", 0f, 0.22f);
            count += Set("M_C_Solid_Barrier", 0f, 0.15f);

            // Pintura / paneles: poco reflejo.
            count += Set("M_C_Panel_Warehouse", 0.15f, 0.30f);
            count += Set("M_C_Panel_West", 0.10f, 0.28f);
            count += Set("M_C_Hazard", 0.10f, 0.35f);
            count += Set("M_C_Solid_Hazard", 0.05f, 0.32f);
            count += Set("M_C_Door", 0.40f, 0.40f);

            // Acero: refleja.
            count += Set("M_C_Steel", 0.80f, 0.50f);
            count += Set("M_C_Steel_Dark", 0.70f, 0.42f);
            count += Set("M_C_Trim", 0.70f, 0.45f);
            count += Set("M_C_Solid_Steel", 0.80f, 0.50f);
            count += Set("M_C_Solid_Rust", 0.35f, 0.25f);
            count += Set("M_C_Window", 0.70f, 0.55f);

            // Contenedores pintados: metal con brillo medio.
            count += Set("M_C_Container_Red", 0.65f, 0.45f);
            count += Set("M_C_Container_Blue", 0.65f, 0.45f);
            count += Set("M_C_Container_Green", 0.65f, 0.45f);
            count += Set("M_C_Container_Rust", 0.55f, 0.35f);

            // Reja de alambre: metal pulido.
            var reja = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/M_Reja_Malla.mat");
            if (reja != null)
            {
                reja.SetFloat("_Metallic", 0.85f);
                reja.SetFloat("_Smoothness", 0.60f);
                EditorUtility.SetDirty(reja);
                count++;
            }

            return count;
        }

        private static int Set(string materialName, float metallic, float smoothness)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ColorFolder + "/" + materialName + ".mat");
            if (material == null)
            {
                Debug.LogWarning("[RATIX] Falta " + materialName);
                return 0;
            }

            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return 1;
        }

        private static int EnsureProbes()
        {
            var root = GameObject.Find(SceneName);
            if (root == null) return 0;

            var existing = root.transform.Find("ReflectionProbes");
            if (existing != null) return existing.childCount;

            var parent = new GameObject("ReflectionProbes").transform;
            parent.SetParent(root.transform, false);

            // Exterior: plaza, calles y azoteas.
            CreateProbe(parent, "Probe_Outdoor", new Vector3(0f, 8f, 0f), new Vector3(90f, 30f, 70f), 1, 128);

            // Almacén: interiores metálicos.
            CreateProbe(parent, "Probe_Warehouse", new Vector3(-10f, 4f, 18f), new Vector3(60f, 8f, 14f), 2, 128);

            return 2;
        }

        private static void CreateProbe(Transform parent, string name, Vector3 position, Vector3 size, int importance, int resolution)
        {
            var go = new GameObject(name, typeof(ReflectionProbe));
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var probe = go.GetComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.resolution = resolution;
            probe.hdr = true;
            probe.boxProjection = true;
            probe.size = size;
            probe.center = Vector3.zero;
            probe.blendDistance = 2f;
            probe.importance = importance;
            probe.intensity = 1f;
            probe.nearClipPlane = 0.3f;
            probe.farClipPlane = 250f;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = ~0;
            probe.RenderProbe();
        }
    }
}
