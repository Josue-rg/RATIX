using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RATIX
{
    /// <summary>
    /// Hace sólido todo lo visible de "Distrito Cero" sin cambiar nada visual:
    /// - Añade collider a cada renderer que no tenga (detalles, remates, vigas,
    ///   zócalos, franjas, etc.).
    /// - Ajusta los colliders de caja que se quedaron pequeños respecto a la malla
    ///   (contenedores).
    /// - Marcos de puerta: MeshCollider (deja el vano libre).
    /// - Marcos de ventana: collider de caja que cierra el hueco (invisible).
    /// - Lucernario: cristal invisible que cierra el hueco de la cubierta.
    /// No toca el jugador, el HUD ni ningún material o geometría.
    /// </summary>
    public static class RATIXSolidify
    {
        private const string SceneName = "ZombieMap_01_DistritoCero";

        [MenuItem("RATIX/Mapas/Hacer todo sólido (Distrito Cero)", false, 28)]
        public static void Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName) { Debug.LogWarning("[RATIX] Abre " + SceneName); return; }

            var root = GameObject.Find(SceneName);
            if (root == null) { Debug.LogWarning("[RATIX] Sin raíz."); return; }

            Transform player = root.transform.Find("Player");
            Transform hud = root.transform.Find("HUD");
            var report = new StringBuilder();
            int added = 0, resized = 0, frames = 0, windows = 0, glass = 0;

            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer == null) continue;
                if (player != null && renderer.transform.IsChildOf(player)) continue;
                if (hud != null && renderer.transform.IsChildOf(hud)) continue;

                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                Mesh mesh = filter.sharedMesh;
                Bounds bounds = mesh.bounds;

                // Marcos de puerta: anillo sólido, vano libre.
                if (renderer.name.StartsWith("DoorFrame"))
                {
                    if (renderer.GetComponent<Collider>() == null)
                    {
                        var meshCollider = renderer.gameObject.AddComponent<MeshCollider>();
                        meshCollider.sharedMesh = mesh;
                        meshCollider.convex = false;
                        frames++;
                        report.AppendLine("MARCO " + renderer.name + " MeshCollider");
                    }
                    continue;
                }

                // Marcos de ventana: caja que cierra el hueco (cristal invisible).
                if (renderer.name.StartsWith("WindowFrame"))
                {
                    if (renderer.GetComponent<Collider>() == null)
                    {
                        var box = renderer.gameObject.AddComponent<BoxCollider>();
                        box.center = bounds.center;
                        box.size = bounds.size;
                        windows++;
                        report.AppendLine("VENTANA " + renderer.name + " collider " + bounds.size.ToString("0.00"));
                    }
                    continue;
                }

                var existing = renderer.GetComponent<Collider>();

                if (existing == null)
                {
                    var box = renderer.gameObject.AddComponent<BoxCollider>();
                    box.center = bounds.center;
                    box.size = bounds.size;
                    added++;
                    continue;
                }

                if (existing is BoxCollider existingBox)
                {
                    Vector3 scale = renderer.transform.lossyScale;
                    Vector3 meshWorld = Vector3.Scale(bounds.size, scale);
                    Vector3 boxWorld = Vector3.Scale(existingBox.size, scale);

                    if (meshWorld.x > boxWorld.x + 0.01f ||
                        meshWorld.y > boxWorld.y + 0.01f ||
                        meshWorld.z > boxWorld.z + 0.01f)
                    {
                        existingBox.center = bounds.center;
                        existingBox.size = bounds.size;
                        resized++;
                        report.AppendLine("AGRANDADO " + renderer.name + " " + boxWorld.ToString("0.00") + " -> " + meshWorld.ToString("0.00"));
                    }
                }
            }

            // Cristal invisible del lucernario (x -6..6, z 15..21, cubierta 6,25).
            if (root.transform.Find("Environment/Warehouse/SkylightGlass") == null)
            {
                var glassGo = new GameObject("SkylightGlass", typeof(BoxCollider));
                glassGo.transform.SetParent(root.transform.Find("Environment/Warehouse"), false);
                glassGo.transform.position = new Vector3(0f, 6.25f, 18f);
                var glassCollider = glassGo.GetComponent<BoxCollider>();
                glassCollider.size = new Vector3(12f, 0.1f, 6f);
                glassCollider.center = Vector3.zero;
                glass++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[RATIX] Todo sólido: " + added + " colliders nuevos, " + resized +
                      " agrandados, " + frames + " marcos, " + windows + " ventanas, " + glass + " cristal de lucernario.\n" + report);
        }
    }
}
