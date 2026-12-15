using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RATIX
{
    /// <summary>
    /// Paso 4 — textura de "Distrito Cero".
    ///
    /// - Las piezas hechas en Sculpta no traían UVs y usaban color plano. Se les
    ///   genera una proyección de caja (2 m por repetición) y se guardan como
    ///   mallas `_UV` en `Meshes/UV`.
    /// - Las variantes `M_C_Solid_*` (y contenedores/puertas/ventanas) pasan a
    ///   usar las texturas del proyecto conservando su color base.
    /// - No toca luces, post, geometría, colliders ni posiciones.
    /// </summary>
    public static class RATIXTexturePass
    {
        private const string SceneName = "ZombieMap_01_DistritoCero";
        private const string MeshFolder = "Assets/RATIX/Maps/DistritoCero/Meshes";
        private const string UvFolder = MeshFolder + "/UV";
        private const string MaterialFolder = "Assets/RATIX/Maps/DistritoCero/Art/Materials";
        private const string ColorFolder = MaterialFolder + "/Color";

        [MenuItem("RATIX/Mapas/Texturizar piezas (Distrito Cero)", false, 30)]
        public static void Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName) { Debug.LogWarning("[RATIX] Abre " + SceneName); return; }

            var root = GameObject.Find(SceneName);
            var environment = root != null ? root.transform.Find("Environment") : null;
            var detail = root != null ? root.transform.Find("Detail") : null;
            if (root == null || environment == null || detail == null) { Debug.LogWarning("[RATIX] Faltan grupos."); return; }

            RATIXMapKit.EnsurePath(UvFolder);
            int materials = TexturizeMaterials();
            int meshes = ApplyUvs(root, environment, detail);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[RATIX] Texturas: " + materials + " materiales, " + meshes + " mallas con UV.");
        }

        // ------------------------------------------------------------------
        // Materiales
        // ------------------------------------------------------------------

        private static int TexturizeMaterials()
        {
            int count = 0;

            count += Texturize("M_C_Solid_Concrete", "M_Concrete_Wall", new Color(0.38f, 0.39f, 0.41f));
            count += Texturize("M_C_Solid_Concrete_Light", "M_Concrete_Wall", new Color(0.46f, 0.47f, 0.49f));
            count += Texturize("M_C_Solid_Wood", "M_Wood", new Color(0.42f, 0.29f, 0.18f));
            count += Texturize("M_C_Solid_Wood_Light", "M_Wood", new Color(0.55f, 0.38f, 0.22f));
            count += Texturize("M_C_Solid_Steel", "M_Steel", new Color(0.26f, 0.29f, 0.33f));
            count += Texturize("M_C_Solid_Rust", "M_Steel", new Color(0.42f, 0.28f, 0.20f));
            count += Texturize("M_C_Solid_Barrier", "M_Concrete_Wall", new Color(0.36f, 0.37f, 0.39f));
            count += Texturize("M_C_Solid_Hazard", "M_Concrete_Wall", new Color(0.68f, 0.52f, 0.16f));

            count += Texturize("M_C_Container_Red", "M_Container_Corrugated", new Color(0.48f, 0.22f, 0.20f));
            count += Texturize("M_C_Container_Blue", "M_Container_Corrugated", new Color(0.20f, 0.34f, 0.44f));
            count += Texturize("M_C_Container_Green", "M_Container_Corrugated", new Color(0.26f, 0.38f, 0.29f));
            count += Texturize("M_C_Container_Rust", "M_Container_Corrugated", new Color(0.44f, 0.29f, 0.20f));

            count += Texturize("M_C_Door", "M_Steel", new Color(0.22f, 0.38f, 0.28f));
            count += Texturize("M_C_Window", "M_Steel", new Color(0.26f, 0.34f, 0.40f));

            return count;
        }

        private static int Texturize(string variantName, string sourceName, Color color)
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/" + sourceName + ".mat");
            var variant = AssetDatabase.LoadAssetAtPath<Material>(ColorFolder + "/" + variantName + ".mat");
            if (source == null || variant == null)
            {
                Debug.LogWarning("[RATIX] No puedo texturizar " + variantName);
                return 0;
            }

            variant.CopyPropertiesFromMaterial(source);
            variant.SetColor("_BaseColor", color);
            variant.SetTextureScale("_BaseMap", Vector2.one);
            variant.enableInstancing = true;
            EditorUtility.SetDirty(variant);
            return 1;
        }

        // ------------------------------------------------------------------
        // UVs
        // ------------------------------------------------------------------

        private static int ApplyUvs(GameObject root, Transform environment, Transform detail)
        {
            Transform player = root.transform.Find("Player");
            Transform hud = root.transform.Find("HUD");
            int count = 0;

            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter == null || filter.sharedMesh == null) continue;
                if (player != null && filter.transform.IsChildOf(player)) continue;
                if (hud != null && filter.transform.IsChildOf(hud)) continue;
                if (!(filter.transform.IsChildOf(environment) || filter.transform.IsChildOf(detail))) continue;

                // La reja es alambre: no necesita textura.
                if (filter.name.Equals("Rejas", System.StringComparison.OrdinalIgnoreCase)) continue;

                Mesh source = filter.sharedMesh;
                if (source.uv != null && source.uv.Length == source.vertexCount) continue;

                string sourcePath = AssetDatabase.GetAssetPath(source);
                if (string.IsNullOrEmpty(sourcePath)) continue;

                string baseName = Path.GetFileNameWithoutExtension(sourcePath);
                string uvPath = UvFolder + "/" + baseName + "_UV.asset";
                var uvMesh = AssetDatabase.LoadAssetAtPath<Mesh>(uvPath);

                if (uvMesh == null)
                {
                    uvMesh = BuildUv(source, baseName);
                    if (uvMesh == null) continue;
                    AssetDatabase.CreateAsset(uvMesh, uvPath);
                }

                Undo.RecordObject(filter, "UV de pieza");
                filter.sharedMesh = uvMesh;
                EditorUtility.SetDirty(filter);
                count++;
            }

            return count;
        }

        private static Mesh BuildUv(Mesh source, string baseName)
        {
            var mesh = Object.Instantiate(source);
            mesh.name = baseName + "_UV";

            Vector3[] verts = mesh.vertices;
            Vector3[] normals = mesh.normals;
            if (normals == null || normals.Length != verts.Length)
            {
                mesh.RecalculateNormals();
                normals = mesh.normals;
            }

            var uvs = new Vector2[verts.Length];
            const float scale = 0.5f; // 2 m por repetición de textura

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                Vector3 n = normals[i];

                if (Mathf.Abs(n.x) >= Mathf.Abs(n.y) && Mathf.Abs(n.x) >= Mathf.Abs(n.z))
                    uvs[i] = new Vector2(v.z, v.y) * scale;
                else if (Mathf.Abs(n.y) >= Mathf.Abs(n.z))
                    uvs[i] = new Vector2(v.x, v.z) * scale;
                else
                    uvs[i] = new Vector2(v.x, v.y) * scale;
            }

            mesh.uv = uvs;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
