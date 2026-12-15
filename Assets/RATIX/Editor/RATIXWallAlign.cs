using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RATIX
{
    /// <summary>
    /// Alineación de precisión de las paredes de "Distrito Cero".
    ///
    /// Solo ajusta ALTURAS y remates: no mueve paredes en X/Z, no cambia vanos,
    /// no añade ni borra geometría de diseño. Cada grupo conserva la altura que
    /// el autor le dio, normalizada a un remate común:
    /// - Exteriores (perímetro, patio, plaza, pretiles de azotea): 10,7 m.
    /// - Almacén: 6,0 m · Callejón: 6,4 m · Edificio oeste: 5,0 m.
    /// - Pretil de entreplanta: 4,0 m · Pretiles del catwalk: 4,7 m.
    /// Los dinteles de puerta crecen hacia arriba: el hueco del vano no cambia.
    /// </summary>
    public static class RATIXWallAlign
    {
        private const string SceneName = "ZombieMap_01_DistritoCero";

        [MenuItem("RATIX/Mapas/Alinear paredes (Distrito Cero)", false, 26)]
        public static void Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName) { Debug.LogWarning("[RATIX] Abre " + SceneName); return; }

            var root = GameObject.Find(SceneName);
            var environment = root != null ? root.transform.Find("Environment") : null;
            var detail = root != null ? root.transform.Find("Detail") : null;
            if (environment == null) { Debug.LogWarning("[RATIX] Sin Environment."); return; }

            var report = new StringBuilder();
            int walls = 0, caps = 0;

            foreach (var renderer in environment.GetComponentsInChildren<MeshRenderer>(true))
            {
                string name = renderer.name;
                if (!name.Contains("Wall") && !name.Contains("Parapet")) continue;
                if (name.Contains("_Sill")) continue;

                Transform wall = renderer.transform;
                string zone = wall.parent != null ? wall.parent.name : string.Empty;
                float target = TargetFor(zone, name);
                if (target <= 0f) continue;

                Bounds bounds = renderer.bounds;
                bool isHead = name.Contains("_Head");
                float bottom = isHead || bounds.min.y > 0.05f ? bounds.min.y : 0f;
                if (target <= bottom + 0.1f) continue;

                float oldTop = bounds.max.y;
                if (Mathf.Abs(oldTop - target) < 0.005f) continue;

                var scale = wall.localScale;
                scale.y = target - bottom;

                Undo.RecordObject(wall, "Alinear pared");
                wall.localScale = scale;
                var position = wall.position;
                position.y = bottom + scale.y * 0.5f;
                wall.position = position;
                EditorUtility.SetDirty(wall);

                walls++;
                report.AppendLine("PARED " + zone + "/" + name + ": " + oldTop.ToString("0.00") + " -> " + target.ToString("0.00") +
                                  " (base " + bottom.ToString("0.00") + ")");

                // El remate acompaña a la pared. Los dinteles no tienen remate propio.
                if (detail != null && !isHead)
                {
                    var cap = detail.Find(zone)?.Find(name + "_Cap");
                    if (cap != null)
                    {
                        Undo.RecordObject(cap, "Alinear remate");
                        var capPosition = cap.position;
                        capPosition.y = target + 0.045f;
                        cap.position = capPosition;
                        EditorUtility.SetDirty(cap);
                        caps++;
                    }
                }
            }

            // Remate huérfano del pretil antiguo del catwalk (se partió en dos).
            var orphan = detail != null ? detail.Find("EastStreet/CatwalkParapet_Cap") : null;
            if (orphan != null)
            {
                Undo.DestroyObjectImmediate(orphan.gameObject);
                report.AppendLine("REMAte huérfano eliminado: CatwalkParapet_Cap");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[RATIX] Alineación de paredes: " + walls + " paredes, " + caps + " remates.\n" + report);
        }

        private static float TargetFor(string zone, string name)
        {
            switch (zone)
            {
                case "Perimeter":
                case "PatioSur":
                case "RoofDetail":
                    return 10.7f;

                case "EastStreet":
                    if (name.StartsWith("PlazaWall")) return 10.7f;
                    if (name.StartsWith("AlleyWall")) return 6.4f;
                    if (name.StartsWith("CatwalkParapet")) return 4.7f;
                    return 0f;

                case "Warehouse":
                    if (name.StartsWith("MezzParapet")) return 4f;
                    return 6f;

                case "WestBuilding":
                    if (name.StartsWith("Parapet")) return 10.7f;
                    if (name.StartsWith("RoomWall")) return 2.35f;
                    return 5f;
            }

            return 0f;
        }
    }
}
