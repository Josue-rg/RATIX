using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace RATIX
{
    /// <summary>
    /// Blockout del mapa Zombi "Distrito Cero" (Paso 1: solo bloques grises).
    ///
    /// Zonas conectadas en bucle, con alturas para resguardarse:
    /// - Patio Sur: spawn de supervivientes, muro bajo con dos puertas, plataforma
    ///   de vigilancia con rampa.
    /// - Plaza Central: plataforma elevada con dos rampas y coberturas.
    /// - Almacén: nave cerrada con dos puertas por lado, entreplanta y escaleras.
    /// - Calle Este: contenedores en zigzag, pasarela elevada con dos escaleras.
    /// - Edificio Oeste: dos plantas, escalera interior, azotea por rampa exterior.
    /// - Callejón Norte: spawn de infectados detrás del almacén.
    ///
    /// La escena, los materiales y el jugador quedan en disco y se editan en el
    /// Inspector (Reglas 1-3). Este menú solo automatiza el montaje inicial.
    /// </summary>
    public static class RATIXDistritoCeroBuilder
    {
        private const string MapFolder = "Assets/RATIX/Maps/DistritoCero";
        private const string MaterialFolder = MapFolder + "/Art/Materials";
        private const string ScenePath = MapFolder + "/ZombieMap_01_DistritoCero.unity";
        private const string SceneName = "ZombieMap_01_DistritoCero";

        // Arena en metros.
        private const float HX = 40f;
        private const float HZ = 30f;
        private const float WallH = 7f;
        private const float T = 0.6f;

        private static Material MFloor;
        private static Material MWall;
        private static Material MCover;

        [MenuItem("RATIX/Mapas/Construir blockout (Distrito Cero)", false, 20)]
        public static void Build()
        {
            if (EditorSceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveOpenScenes();

            RATIXMapKit.EnsurePath(MaterialFolder);
            EnsureMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject(SceneName).transform;
            var environment = RATIXMapKit.Group(root, "Environment");

            BuildGround(environment);
            BuildPerimeter(environment);
            BuildPatioSur(environment);
            BuildPlaza(environment);
            BuildWarehouse(environment);
            BuildNorthAlley(environment);
            BuildEastStreet(environment);
            BuildWestBuilding(environment);

            BuildLighting(RATIXMapKit.Group(root, "Lighting"));

            MapDefinition definition = BuildGameplay(root);

            RATIXMapKit.Polish(environment);
            RATIXMapKit.SpawnPlayer(definition);
            RATIXMapKit.BuildHud();
            RATIXMapDetail.EnsurePauseMenu(root);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            RATIXMapKit.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Selection.activeGameObject = definition.gameObject;
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.FrameSelected();
                SceneView.lastActiveSceneView.ShowNotification(new GUIContent("Blockout Distrito Cero construido"));
            }

            Debug.Log("[RATIX] Blockout Distrito Cero construido en " + ScenePath);
        }

        [MenuItem("RATIX/Mapas/Abrir blockout (Distrito Cero)", false, 21)]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        // ------------------------------------------------------------------
        // Materiales
        // ------------------------------------------------------------------

        private static void EnsureMaterials()
        {
            MFloor = EnsureMaterial("M_Block_Floor", new Color(0.34f, 0.35f, 0.37f));
            MWall = EnsureMaterial("M_Block_Wall", new Color(0.56f, 0.57f, 0.59f));
            MCover = EnsureMaterial("M_Block_Cover", new Color(0.44f, 0.45f, 0.47f));
        }

        private static Material EnsureMaterial(string fileName, Color color)
        {
            string path = MaterialFolder + "/" + fileName + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Lit");

            if (material == null)
            {
                if (shader == null)
                {
                    Debug.LogError("[RATIX] No encuentro el shader URP/Lit.");
                    return null;
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.08f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        // ------------------------------------------------------------------
        // Suelo y perímetro
        // ------------------------------------------------------------------

        private static void BuildGround(Transform environment)
        {
            var ground = RATIXMapKit.Group(environment, "Ground");
            Box(ground, "Floor", 0f, -0.5f, 0f, HX * 2f, 1f, HZ * 2f, MFloor);
        }

        private static void BuildPerimeter(Transform environment)
        {
            var wall = RATIXMapKit.Group(environment, "Perimeter");

            Box(wall, "WallNorth", 0f, WallH * 0.5f, HZ, HX * 2f + T, WallH, T, MWall);
            Box(wall, "WallSouth", 0f, WallH * 0.5f, -HZ, HX * 2f + T, WallH, T, MWall);
            Box(wall, "WallEast", HX, WallH * 0.5f, 0f, T, WallH, HZ * 2f, MWall);
            Box(wall, "WallWest", -HX, WallH * 0.5f, 0f, T, WallH, HZ * 2f, MWall);
        }

        // ------------------------------------------------------------------
        // Patio Sur (spawn de supervivientes)
        // ------------------------------------------------------------------

        private static void BuildPatioSur(Transform environment)
        {
            var patio = RATIXMapKit.Group(environment, "PatioSur");

            // Muro bajo con dos puertas hacia la plaza.
            RATIXMapKit.WallWithOpenings(patio, "NorthWall", true, -12f, -20f, 20f, 0f, 3.2f, T, MWall,
                new RATIXMapKit.Opening(-8f, 4f, 0f, 2.6f),
                new RATIXMapKit.Opening(8f, 4f, 0f, 2.6f));

            // Puerta a la calle este.
            RATIXMapKit.WallWithOpenings(patio, "EastWall", false, 20f, -30f, -12f, 0f, 3.2f, T, MWall,
                new RATIXMapKit.Opening(-21f, 4f, 0f, 2.6f));

            // Plataforma de vigilancia maciza (1,8 m) con rampa.
            Box(patio, "WatchDeck", -29f, 0.9f, -25f, 10f, 1.8f, 6f, MCover);
            Ramp(patio, "WatchRamp", -29f, -17f, 0f, -22f, 1.8f, 3f, MCover);

            // Coberturas lejos de los spawns.
            Crate(patio, "CrateA", -16f, -15f, 2.4f, 1.2f, 1.2f);
            Crate(patio, "CrateB", 16f, -15f, 2.4f, 1.2f, 1.2f);
            Crate(patio, "CrateC", -2f, -14.5f, 2f, 1.3f, 1.6f);
            Crate(patio, "CrateD", 2f, -14.5f, 2f, 1.3f, 1.6f);
        }

        // ------------------------------------------------------------------
        // Plaza Central
        // ------------------------------------------------------------------

        private static void BuildPlaza(Transform environment)
        {
            var plaza = RATIXMapKit.Group(environment, "Plaza");

            // Plataforma central maciza (2,2 m) con dos rampas opuestas.
            Box(plaza, "Platform", 0f, 1.1f, 0f, 10f, 2.2f, 8f, MWall);

            Ramp(plaza, "RampSouth", 0f, -9f, 0f, -4f, 2.2f, 3.5f, MFloor);
            Ramp(plaza, "RampNorth", 0f, 9f, 0f, 4f, 2.2f, 3.5f, MFloor);

            Crate(plaza, "CoverA", -13f, -8f, 3f, 1.2f, 1.6f);
            Crate(plaza, "CoverB", 13f, -8f, 3f, 1.2f, 1.6f);
            Crate(plaza, "CoverC", -13f, 8f, 3f, 1.2f, 1.6f);
            Crate(plaza, "CoverD", 13f, 8f, 3f, 1.2f, 1.6f);
            Crate(plaza, "CoverE", -17f, 0f, 1.4f, 1.2f, 4f);
            Crate(plaza, "CoverF", 17f, 0f, 1.4f, 1.2f, 4f);
        }

        // ------------------------------------------------------------------
        // Almacén Norte
        // ------------------------------------------------------------------

        private static void BuildWarehouse(Transform environment)
        {
            var warehouse = RATIXMapKit.Group(environment, "Warehouse");

            // Muro sur con dos puertas desde la plaza.
            RATIXMapKit.WallWithOpenings(warehouse, "SouthWall", true, 12f, -40f, 20f, 0f, 6f, T, MWall,
                new RATIXMapKit.Opening(-8f, 4f, 0f, 2.6f),
                new RATIXMapKit.Opening(8f, 4f, 0f, 2.6f));

            // Muro norte con dos puertas al callejón.
            RATIXMapKit.WallWithOpenings(warehouse, "NorthWall", true, 24f, -40f, 20f, 0f, 6f, T, MWall,
                new RATIXMapKit.Opening(-6f, 4f, 0f, 2.6f),
                new RATIXMapKit.Opening(6f, 4f, 0f, 2.6f));

            // Puerta lateral a la calle este.
            RATIXMapKit.WallWithOpenings(warehouse, "EastWall", false, 20f, 12f, 24f, 0f, 6f, T, MWall,
                new RATIXMapKit.Opening(19f, 4f, 0f, 2.6f));

            // Cubierta con claraboya central (x -6..6, z 15..21).
            Plinth(warehouse, "RoofSouth", -40f, 20f, 12f, 15f, 6.25f, MWall);
            Plinth(warehouse, "RoofNorth", -40f, 20f, 21f, 24f, 6.25f, MWall);
            Plinth(warehouse, "RoofWest", -40f, -6f, 15f, 21f, 6.25f, MWall);
            Plinth(warehouse, "RoofEast", 6f, 20f, 15f, 21f, 6.25f, MWall);

            // Pilares de cubierta.
            Box(warehouse, "ColumnA", -30f, 2.875f, 18f, 0.8f, 5.75f, 0.8f, MWall);
            Box(warehouse, "ColumnB", -10f, 2.875f, 18f, 0.8f, 5.75f, 0.8f, MWall);
            Box(warehouse, "ColumnC", 10f, 2.875f, 18f, 0.8f, 5.75f, 0.8f, MWall);

            // Entreplanta (3 m) a lo largo del muro norte.
            Plinth(warehouse, "Mezzanine", -40f, 20f, 19f, 24f, 3f, MCover);
            Box(warehouse, "MezzSupportA", -20f, 1.25f, 21.5f, 0.8f, 2.5f, 0.8f, MCover);
            Box(warehouse, "MezzSupportB", 0f, 1.25f, 21.5f, 0.8f, 2.5f, 0.8f, MCover);

            // Pretil de la entreplanta con huecos de escalera.
            RATIXMapKit.WallAlongX(warehouse, "MezzParapet", 19f, -40f, 20f, 3.5f, 1f, 0.25f, MWall,
                new Vector2(-32f, -28f), new Vector2(12f, 16f));

            RATIXMapKit.Stairs(warehouse, "StairsEast", new Vector3(14f, 0f, 13f), new Vector3(14f, 3f, 19f),
                3f, 15, MCover);
            RATIXMapKit.Stairs(warehouse, "StairsWest", new Vector3(-30f, 0f, 13f), new Vector3(-30f, 3f, 19f),
                3f, 15, MCover);

            Crate(warehouse, "CrateA", -16f, 15.5f, 2f, 1.4f, 2f);
            Crate(warehouse, "CrateB", -24f, 15.5f, 2f, 1.4f, 2f);
            Crate(warehouse, "CrateC", 16f, 15.5f, 2f, 1.4f, 2f);
        }

        // ------------------------------------------------------------------
        // Callejón Norte (spawn de infectados)
        // ------------------------------------------------------------------

        private static void BuildNorthAlley(Transform environment)
        {
            var alley = RATIXMapKit.Group(environment, "NorthAlley");
            Crate(alley, "CrateA", -14f, 26.5f, 2.2f, 1.2f, 2.2f);
            Crate(alley, "CrateB", 14f, 26.5f, 2.2f, 1.2f, 2.2f);
        }

        // ------------------------------------------------------------------
        // Calle Este
        // ------------------------------------------------------------------

        private static void BuildEastStreet(Transform environment)
        {
            var street = RATIXMapKit.Group(environment, "EastStreet");

            // Muro oeste de la calle: plaza (abajo) y callejón norte (arriba).
            RATIXMapKit.WallWithOpenings(street, "PlazaWall", false, 20f, -12f, 12f, 0f, 5f, T, MWall,
                new RATIXMapKit.Opening(-5f, 4f, 0f, 2.6f),
                new RATIXMapKit.Opening(6f, 4f, 0f, 2.6f));

            RATIXMapKit.WallWithOpenings(street, "AlleyWall", false, 20f, 24f, 30f, 0f, 5f, T, MWall,
                new RATIXMapKit.Opening(27f, 4f, 0f, 2.6f));

            // Contenedores en zigzag: pasillos y cobertura alta.
            Container(street, "ContainerA1", 25f, -18f);
            Container(street, "ContainerA2", 25f, -6f);
            Container(street, "ContainerA3", 25f, 6f);
            Container(street, "ContainerA4", 25f, 18f);
            Container(street, "ContainerB1", 31f, -12f);
            Container(street, "ContainerB2", 31f, 0f);
            Container(street, "ContainerB3", 31f, 12f);

            // Pasarela elevada (3,2 m) con dos escaleras.
            Plinth(street, "Catwalk", 35.2f, 39.4f, -20f, 20f, 3.2f, MCover);
            for (int i = 0; i < 5; i++)
            {
                float z = -18f + i * 8f;
                Box(street, "CatwalkPost" + i, 37.3f, 1.5f, z, 0.5f, 3f, 0.5f, MCover);
            }

            Box(street, "CatwalkParapet", 35.2f, 3.7f, 0f, 0.25f, 1f, 40f, MWall);

            RATIXMapKit.Stairs(street, "StairsSouth", new Vector3(37.3f, 0f, -26f), new Vector3(37.3f, 3.2f, -20f),
                3f, 16, MCover);
            RATIXMapKit.Stairs(street, "StairsNorth", new Vector3(37.3f, 0f, 26f), new Vector3(37.3f, 3.2f, 20f),
                3f, 16, MCover);

            Crate(street, "BarrierA", 28f, -24f, 3f, 1.1f, 0.8f);
            Crate(street, "BarrierB", 28f, 24f, 3f, 1.1f, 0.8f);
            Crate(street, "BarrierC", 34f, -6f, 0.8f, 1.1f, 3f);
            Crate(street, "BarrierD", 34f, 6f, 0.8f, 1.1f, 3f);
        }

        // ------------------------------------------------------------------
        // Edificio Oeste
        // ------------------------------------------------------------------

        private static void BuildWestBuilding(Transform environment)
        {
            var building = RATIXMapKit.Group(environment, "WestBuilding");

            // Fachada este: dos puertas y dos ventanas hacia la plaza.
            RATIXMapKit.WallWithOpenings(building, "EastWall", false, -20f, -12f, 12f, 0f, 5f, 0.5f, MWall,
                new RATIXMapKit.Opening(-10f, 2f, 1f, 3f),
                new RATIXMapKit.Opening(-4f, 4f, 0f, 2.6f),
                new RATIXMapKit.Opening(2f, 2f, 1f, 3f),
                new RATIXMapKit.Opening(8f, 4f, 0f, 2.6f));

            // Fachada sur: puerta al patio.
            RATIXMapKit.WallWithOpenings(building, "SouthWall", true, -12f, -40f, -20f, 0f, 5f, 0.5f, MWall,
                new RATIXMapKit.Opening(-28.5f, 3f, 0f, 2.6f));

            // Planta superior (2,6 m) en la mitad norte.
            Plinth(building, "UpperFloor", -40f, -24f, 0f, 12f, 2.6f, MCover);
            Box(building, "UpperSupportA", -38f, 1.05f, 6f, 0.5f, 2.1f, 0.5f, MCover);
            Box(building, "UpperSupportB", -30f, 1.05f, 6f, 0.5f, 2.1f, 0.5f, MCover);
            Box(building, "UpperSupportC", -24.5f, 1.05f, 6f, 0.5f, 2.1f, 0.5f, MCover);

            RATIXMapKit.Stairs(building, "Stairs", new Vector3(-30f, 0f, -8f), new Vector3(-30f, 2.6f, 0f),
                3f, 13, MCover);

            // Tabique de planta baja.
            RATIXMapKit.WallWithOpenings(building, "RoomWall", true, 4f, -40f, -24f, 0f, 2.35f, 0.3f, MWall,
                new RATIXMapKit.Opening(-36f, 3f, 0f, 2.2f));

            // Azotea (5,2 m) y pretiles.
            Plinth(building, "Roof", -40f, -20f, -12f, 12f, 5.2f, MWall);
            RATIXMapKit.WallAlongX(building, "ParapetSouth", -12f, -40f, -20f, 5.7f, 1f, 0.3f, MCover,
                new Vector2(-25.5f, -22.5f));
            Box(building, "ParapetEast", -20f, 5.7f, 0f, 0.3f, 1f, 24f, MCover);

            // Rampa exterior al tejado, desde el patio.
            Ramp(building, "RoofRamp", -24f, -21f, 0f, -12f, 5.2f, 3f, MCover);
            Box(building, "RampPostA", -24f, 0.665f, -18f, 0.4f, 1.33f, 0.4f, MCover);
            Box(building, "RampPostB", -24f, 1.535f, -15f, 0.4f, 3.07f, 0.4f, MCover);

            Crate(building, "CrateA", -34f, 8f, 2f, 1.2f, 2f);
            Crate(building, "CrateB", -30f, -4f, 2f, 1.2f, 2f);
        }

        // ------------------------------------------------------------------
        // Iluminación de blockout
        // ------------------------------------------------------------------

        private static void BuildLighting(Transform parent)
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(parent, false);
            sunGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;

            // Relleno sin sombras: deja leer los interiores del blockout.
            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(parent, false);
            fillGo.transform.rotation = Quaternion.Euler(35f, 145f, 0f);

            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.78f, 0.84f, 1f);
            fill.intensity = 0.55f;
            fill.shadows = LightShadows.None;

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.58f, 0.6f, 0.64f);
            RenderSettings.fog = false;
        }

        // ------------------------------------------------------------------
        // Gameplay: MapDefinition y spawns
        // ------------------------------------------------------------------

        private static MapDefinition BuildGameplay(Transform root)
        {
            var gameplay = RATIXMapKit.Group(root, "Gameplay");

            var definitionGo = new GameObject("MapDefinition");
            definitionGo.transform.SetParent(gameplay, false);
            var definition = definitionGo.AddComponent<MapDefinition>();

            var spawns = RATIXMapKit.Group(gameplay, "Spawns");
            var teamA = RATIXMapKit.Group(spawns, "TeamA");
            var teamB = RATIXMapKit.Group(spawns, "TeamB");

            var list = new List<SpawnPoint>();

            for (int i = 0; i < 6; i++)
            {
                float x = -5f + i * 2f;
                list.Add(MakeSpawn(teamA, "Survivor" + (i + 1), new Vector3(x, 0.1f, -22.5f), 0f,
                    SpawnPoint.Team.A, i, i == 2));
                list.Add(MakeSpawn(teamA, "Survivor" + (i + 7), new Vector3(x, 0.1f, -25.5f), 0f,
                    SpawnPoint.Team.A, i + 6, false));
            }

            for (int i = 0; i < 6; i++)
            {
                float x = -5f + i * 2f;
                list.Add(MakeSpawn(teamB, "Infected" + (i + 1), new Vector3(x, 0.1f, 25.5f), 180f,
                    SpawnPoint.Team.B, i, false));
                list.Add(MakeSpawn(teamB, "Infected" + (i + 7), new Vector3(x, 0.1f, 28.5f), 180f,
                    SpawnPoint.Team.B, i + 6, i == 2));
            }

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("mapId").stringValue = "zombie_distrito_cero";
            serialized.FindProperty("nameKey").stringValue = "value.distrito_cero";
            serialized.FindProperty("displayName").stringValue = "District Zero";
            serialized.FindProperty("mode").enumValueIndex = (int)MapDefinition.GameMode.Zombie;
            serialized.FindProperty("teams").intValue = 2;
            serialized.FindProperty("recommendedPlayers").intValue = 12;
            serialized.FindProperty("roundSeconds").floatValue = 600f;
            serialized.FindProperty("sceneName").stringValue = SceneName;
            serialized.FindProperty("arenaSize").vector3Value = new Vector3(HX * 2f, 12f, HZ * 2f);

            var array = serialized.FindProperty("spawnPoints");
            array.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = list[i];

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        private static SpawnPoint MakeSpawn(Transform parent, string name, Vector3 position, float yaw,
            SpawnPoint.Team team, int slot, bool primary)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var point = go.AddComponent<SpawnPoint>();
            var serialized = new SerializedObject(point);
            serialized.FindProperty("team").enumValueIndex = (int)team;
            serialized.FindProperty("slot").intValue = slot;
            serialized.FindProperty("primary").boolValue = primary;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return point;
        }

        // ------------------------------------------------------------------
        // Utilidades de geometría
        // ------------------------------------------------------------------

        private static GameObject Box(Transform parent, string name, float x, float y, float z,
            float sx, float sy, float sz, Material material, bool collider = true, Quaternion? rotation = null)
        {
            return RATIXMapKit.Box(parent, name, new Vector3(x, y, z), new Vector3(sx, sy, sz),
                material, collider, rotation);
        }

        /// <summary>Losa maciza con la cara superior en <paramref name="top"/>.</summary>
        private static void Plinth(Transform parent, string name, float x0, float x1, float z0, float z1,
            float top, Material material, float thickness = 0.5f)
        {
            Box(parent, name, (x0 + x1) * 0.5f, top - thickness * 0.5f, (z0 + z1) * 0.5f,
                x1 - x0, thickness, z1 - z0, material);
        }

        /// <summary>Rampa maciza: la cara superior va de (x,z0,y0) a (x,z1,y1).</summary>
        private static void Ramp(Transform parent, string name, float x, float z0, float y0,
            float z1, float y1, float width, Material material)
        {
            const float thickness = 0.4f;

            var from = new Vector3(x, y0, z0);
            var to = new Vector3(x, y1, z1);
            Vector3 delta = to - from;
            if (delta.sqrMagnitude < 0.001f) return;

            Quaternion rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            Vector3 center = (from + to) * 0.5f - rotation * Vector3.up * (thickness * 0.5f);

            RATIXMapKit.Box(parent, name, center, new Vector3(width, thickness, delta.magnitude),
                material, true, rotation);
        }

        private static void Crate(Transform parent, string name, float x, float z, float w, float h, float d)
        {
            Box(parent, name, x, h * 0.5f, z, w, h, d, MCover);
        }

        private static void Container(Transform parent, string name, float x, float z)
        {
            Box(parent, name, x, 1.3f, z, 2.5f, 2.6f, 6f, MCover);
        }
    }
}
