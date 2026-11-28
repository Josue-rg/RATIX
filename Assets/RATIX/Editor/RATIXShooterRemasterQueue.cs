using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RATIX
{
    /// <summary>
    /// Cola de remasterizado + horneado de los mapas Shooter. Abre cada escena,
    /// aplica el pase de detalle, prepara la luz y la hornea; cuando termina una,
    /// pasa a la siguiente. Se ejecuta entre frames para no bloquear el editor y
    /// se puede lanzar desde <c>RATIX ▸ Mapas</c>.
    /// </summary>
    public static class RATIXShooterRemasterQueue
    {
        private static readonly string[] Scenes =
        {
            "Assets/RATIX/Maps/Foundry/ShooterMap_01.unity",
            "Assets/RATIX/Maps/Kasbah/ShooterMap_02_Kasbah.unity",
            "Assets/RATIX/Maps/Pier7/ShooterMap_03_Muelle7.unity",
            "Assets/RATIX/Maps/Metro9/ShooterMap_04_Metro9.unity"
        };

        private static int index = -1;
        private static bool waiting;
        private static bool running;

        [MenuItem("RATIX/Mapas/Remaster + hornear mapas Shooter (los 4)", false, 913)]
        public static void StartQueue()
        {
            if (running)
            {
                Debug.LogWarning("[RATIX] La cola de remaster ya está en marcha.");
                return;
            }

            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[RATIX] Sal del Play Mode antes de remasterizar.");
                return;
            }

            running = true;
            index = -1;
            waiting = false;
            EditorApplication.update += Tick;
            Debug.Log("[RATIX] Cola de remaster Shooter iniciada (" + Scenes.Length + " mapas).");
        }

        private static void Tick()
        {
            if (Lightmapping.isRunning) return;

            if (waiting)
            {
                // La escena anterior terminó de hornear: se guarda y se sigue.
                var previous = SceneManager.GetActiveScene();
                if (previous.IsValid() && previous.isLoaded)
                {
                    if (previous.isDirty) EditorSceneManager.SaveScene(previous);
                    Debug.Log("[RATIX] Horneado terminado: " + previous.name);
                }

                waiting = false;
            }

            index++;

            if (index >= Scenes.Length)
            {
                running = false;
                EditorApplication.update -= Tick;
                Debug.Log("[RATIX] Remaster + horneado de los 4 mapas Shooter terminado.");
                return;
            }

            string path = Scenes[index];
            Debug.Log("[RATIX] Remasterizando " + path + "…");

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var definition = Object.FindAnyObjectByType<MapDefinition>();
            if (definition == null)
            {
                Debug.LogWarning("[RATIX] Sin MapDefinition en " + path);
                return;
            }

            var root = definition.transform.root;
            RATIXMapDetail.Apply(root, root.Find("Environment"), definition, RATIXMapDetail.ThemeFor(definition.MapId));
            RATIXLightingTools.PrepareOpenScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Lightmapping.BakeAsync();
            waiting = true;
        }
    }
}
