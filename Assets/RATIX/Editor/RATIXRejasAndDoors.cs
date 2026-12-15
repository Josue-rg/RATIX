using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RATIX
{
    /// <summary>
    /// Dos ajustes puntuales de "Distrito Cero":
    /// 1. Convierte los objetos renombrados "Rejas" en mallas de alambre cuadradas
    ///    plateadas, visibles pero con colisión fina para no poder atravesarlas.
    /// 2. Baja las dos puertas altas de la plaza (z = -5 y 6) a 4,20 m, igual que
    ///    el resto de puertas. No toca el portón del patio ni los demás vanos.
    /// </summary>
    public static class RATIXRejasAndDoors
    {
        private const string SceneName = "ZombieMap_01_DistritoCero";
        private const string MeshFolder = "Assets/RATIX/Maps/DistritoCero/Meshes";
        private const string MaterialFolder = "Assets/RATIX/Maps/DistritoCero/Art/Materials";
        private const float DoorHeight = 4.2f;

        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        private static Material MReja;

        [MenuItem("RATIX/Mapas/Rejas y puertas altas (Distrito Cero)", false, 27)]
        public static void Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName) { Debug.LogWarning("[RATIX] Abre " + SceneName); return; }

            var root = GameObject.Find(SceneName);
            var environment = root != null ? root.transform.Find("Environment") : null;
            if (environment == null) { Debug.LogWarning("[RATIX] Sin Environment."); return; }

            EnsureMaterial();
            LoadMeshes();

            int rejas = ReplaceRejas(root.transform);
            int doors = AlignTallDoors(root.transform, environment);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[RATIX] Rejas de malla: " + rejas + ". Puertas altas ajustadas: " + doors + ".");
        }

        // ------------------------------------------------------------------
        // Rejas
        // ------------------------------------------------------------------

        private static int ReplaceRejas(Transform root)
        {
            int count = 0;

            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.Equals("Rejas", System.StringComparison.OrdinalIgnoreCase)) continue;

                var renderer = t.GetComponent<MeshRenderer>();
                var filter = t.GetComponent<MeshFilter>();
                if (renderer == null || filter == null) continue;

                Bounds bounds = renderer.bounds;
                Vector3 size = bounds.size;
                string meshName = size.z > 20f ? "SM_Reja_30x206"
                    : size.y > 3f ? "SM_Reja_12x445"
                    : "SM_Reja_6x200";

                if (!Meshes.TryGetValue(meshName, out var mesh) || mesh == null) continue;
                Vector3 meshSize = mesh.bounds.size;

                Undo.RecordObject(filter, "Reja de malla");
                filter.sharedMesh = mesh;

                Undo.RecordObject(renderer, "Reja de malla");
                renderer.sharedMaterial = MReja;

                Undo.RecordObject(t, "Reja de malla");
                t.localScale = new Vector3(1f, size.y / meshSize.y, size.z / meshSize.z);

                var collider = t.GetComponent<BoxCollider>();
                if (collider == null) collider = t.gameObject.AddComponent<BoxCollider>();
                Undo.RecordObject(collider, "Reja de malla");
                collider.size = new Vector3(0.06f, meshSize.y, meshSize.z);
                collider.center = Vector3.zero;

                EditorUtility.SetDirty(t);
                EditorUtility.SetDirty(renderer);
                EditorUtility.SetDirty(filter);
                EditorUtility.SetDirty(collider);

                count++;
                Debug.Log("[RATIX] Reja: " + t.name + " " + size.ToString("0.00") + " => " + meshName);
            }

            return count;
        }

        // ------------------------------------------------------------------
        // Puertas altas
        // ------------------------------------------------------------------

        private static int AlignTallDoors(Transform root, Transform environment)
        {
            int count = 0;

            foreach (string headName in new[] { "PlazaWall_Head1", "PlazaWall_Head2" })
            {
                var head = environment.Find("EastStreet/" + headName);
                if (head == null) continue;

                var renderer = head.GetComponent<MeshRenderer>();
                if (renderer == null) continue;

                Bounds bounds = renderer.bounds;
                float top = bounds.max.y;
                if (top <= DoorHeight + 0.05f) continue;

                Undo.RecordObject(head, "Bajar puerta alta");
                var scale = head.localScale;
                scale.y = top - DoorHeight;
                head.localScale = scale;

                var position = head.position;
                position.y = DoorHeight + scale.y * 0.5f;
                head.position = position;

                EditorUtility.SetDirty(head);
                count++;
                Debug.Log("[RATIX] Dintel " + headName + ": hueco " + (DoorHeight).ToString("0.00") + " (antes " + bounds.min.y.ToString("0.00") + ")");
            }

            foreach (string frameName in new[] { "DoorFrame_20_-5", "DoorFrame_20_6" })
            {
                var frame = FindDeep(root, frameName);
                if (frame == null) continue;

                Undo.RecordObject(frame, "Bajar puerta alta");
                var scale = frame.localScale;
                scale.y = DoorHeight / 2.6f;
                frame.localScale = scale;

                var position = frame.position;
                position.y = 0f;
                frame.position = position;

                EditorUtility.SetDirty(frame);
                count++;
                Debug.Log("[RATIX] Marco " + frameName + " ajustado a " + DoorHeight.ToString("0.00") + " m");
            }

            return count;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        // ------------------------------------------------------------------
        // Materiales y mallas
        // ------------------------------------------------------------------

        private static void EnsureMaterial()
        {
            string path = MaterialFolder + "/M_Reja_Malla.mat";
            MReja = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (MReja == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                MReja = new Material(shader);
                AssetDatabase.CreateAsset(MReja, path);
            }

            MReja.SetColor("_BaseColor", new Color(0.58f, 0.61f, 0.65f));
            MReja.SetFloat("_Metallic", 0.85f);
            MReja.SetFloat("_Smoothness", 0.55f);
            MReja.enableInstancing = true;
            EditorUtility.SetDirty(MReja);
        }

        private static void LoadMeshes()
        {
            if (Meshes.Count > 0) return;
            foreach (var guid in AssetDatabase.FindAssets("", new[] { MeshFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".obj") || !path.Contains("SM_Reja_")) continue;

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var filter = model != null ? model.GetComponentInChildren<MeshFilter>(true) : null;
                if (filter != null && filter.sharedMesh != null)
                    Meshes[Path.GetFileNameWithoutExtension(path)] = filter.sharedMesh;
            }
        }
    }
}
