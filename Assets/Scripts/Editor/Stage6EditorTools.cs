#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guliston.EditorTools
{
    /// <summary>
    /// 6-bosqich uchun Unity Editor yordamchi vositalari.
    /// Play rejimida ishlatilmaydi; faqat Editor'da menyu orqali chaqiriladi.
    /// </summary>
    public static class Stage6EditorTools
    {
        [MenuItem("Guliston/Tools/Build Test Scene", false, 10)]
        public static void BuildTestScene()
        {
            string path = BuildTestSceneSilent();
            EditorUtility.DisplayDialog("Guliston RP",
                "Sinov sahnasi yaratildi:\n" + path + "\n\nPlay bosib tekshiring.", "OK");
        }

        /// <summary>Headless/batchmode CI uchun dialogsiz test sahnasi yaratadi.</summary>
        public static string BuildTestSceneSilent()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject worldRoot = new GameObject("World");
            CreateGround(worldRoot.transform);

            CreateChunkGrid(worldRoot.transform);

            Location[] locations = new Location[]
            {
                new Location("Markaziy bozor", new Vector3(0f, 0f, 0f), new Vector3(80f, 8f, 60f), new Color(0.8f, 0.6f, 0.2f)),
                new Location("Gulistanland bog'i", new Vector3(-120f, 0f, -120f), new Vector3(90f, 6f, 90f), new Color(0.2f, 0.7f, 0.3f)),
                new Location("Hokimiyat", new Vector3(-220f, 0f, 80f), new Vector3(50f, 25f, 40f), new Color(0.7f, 0.7f, 0.75f)),
                new Location("Shifoxona", new Vector3(260f, 0f, -180f), new Vector3(60f, 16f, 45f), new Color(0.9f, 0.9f, 0.95f)),
                new Location("Zapravka", new Vector3(420f, 0f, 260f), new Vector3(55f, 10f, 40f), new Color(0.9f, 0.8f, 0.1f)),
                new Location("Avtosalon", new Vector3(-360f, 0f, -260f), new Vector3(70f, 14f, 50f), new Color(0.2f, 0.4f, 0.9f)),
                new Location("Minimarket", new Vector3(150f, 0f, 220f), new Vector3(35f, 12f, 30f), new Color(0.9f, 0.3f, 0.2f)),
            };

            foreach (Location location in locations)
            {
                CreateLocation(worldRoot.transform, location);
            }

            CreateRoads(worldRoot.transform, locations);

            CreateLighting(worldRoot.transform);
            CreateCamera();

            string folder = "Assets/Scenes/Test";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                {
                    AssetDatabase.CreateFolder("Assets", "Scenes");
                }

                AssetDatabase.CreateFolder("Assets/Scenes", "Test");
            }

            string path = folder + "/Guliston_Test.unity";
            EditorSceneManager.SaveScene(newScene, path);
            AssetDatabase.Refresh();
            return path;
        }

        [MenuItem("Guliston/Optimization/Mark Selected Static", false, 20)]
        public static void MarkSelectedStatic()
        {
            foreach (GameObject selected in Selection.gameObjects)
            {
                SetStaticRecursive(selected);
            }

            Debug.Log("[Guliston] Tanlangan obyektlar static qilindi.");
        }

        [MenuItem("Guliston/Optimization/Setup LOD Groups (Selected)", false, 21)]
        public static void SetupLodGroups()
        {
            foreach (GameObject selected in Selection.gameObjects)
            {
                Renderer[] renderers = selected.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                {
                    continue;
                }

                LODGroup group = selected.GetComponent<LODGroup>();
                if (group == null)
                {
                    group = selected.AddComponent<LODGroup>();
                }

                LOD[] lods = new LOD[3];
                lods[0] = new LOD(0.6f, renderers);
                lods[1] = new LOD(0.3f, renderers);
                lods[2] = new LOD(0.05f, new Renderer[0]);
                group.SetLODs(lods);
                group.RecalculateBounds();
            }

            Debug.Log("[Guliston] LOD Group sozlandi. Real LOD uchun alohida mesh darajalari kerak.");
        }

        [MenuItem("Guliston/Optimization/Enable GPU Instancing (Selected)", false, 22)]
        public static void EnableGpuInstancing()
        {
            int changed = 0;
            foreach (GameObject selected in Selection.gameObjects)
            {
                Renderer[] renderers = selected.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer renderer in renderers)
                {
                    if (renderer.sharedMaterial != null)
                    {
                        renderer.sharedMaterial.enableInstancing = true;
                        changed++;
                    }
                }
            }

            Debug.Log("[Guliston] GPU Instancing yoqildi: " + changed + " material.");
        }

        private struct Location
        {
            public string Name;
            public Vector3 Position;
            public Vector3 Size;
            public Color Color;

            public Location(string name, Vector3 position, Vector3 size, Color color)
            {
                Name = name;
                Position = position;
                Size = size;
                Color = color;
            }
        }

        private static void CreateGround(Transform parent)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(parent, false);
            ground.transform.localScale = new Vector3(300f, 1f, 300f);
            ground.transform.position = Vector3.zero;

            Renderer renderer = ground.GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null)
            {
                renderer.sharedMaterial.color = new Color(0.35f, 0.45f, 0.3f);
            }
        }

        private static void CreateChunkGrid(Transform parent)
        {
            GameObject gridRoot = new GameObject("ChunkGrid");
            gridRoot.transform.SetParent(parent, false);

            for (int gx = 0; gx < 6; gx++)
            {
                for (int gz = 0; gz < 6; gz++)
                {
                    float x = -1500f + gx * 500f + 250f;
                    float z = -1500f + gz * 500f + 250f;

                    GameObject chunk = new GameObject("chunk_" + gx + "_" + gz);
                    chunk.transform.SetParent(gridRoot.transform, false);
                    chunk.transform.position = new Vector3(x, 0f, z);

                    GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    marker.name = "ChunkMarker";
                    marker.transform.SetParent(chunk.transform, false);
                    marker.transform.localScale = new Vector3(4f, 0.5f, 4f);
                    marker.transform.position = new Vector3(x, 0.25f, z);

                    Renderer renderer = marker.GetComponent<Renderer>();
                    if (renderer != null && renderer.sharedMaterial != null)
                    {
                        renderer.sharedMaterial.color = new Color(0.75f, 0.75f, 0.75f);
                    }
                }
            }
        }

        private static void CreateLocation(Transform parent, Location location)
        {
            GameObject building = GameObject.CreatePrimitive(PrimitiveType.Cube);
            building.name = location.Name;
            building.transform.SetParent(parent, false);
            building.transform.position = location.Position + new Vector3(0f, location.Size.y * 0.5f, 0f);
            building.transform.localScale = location.Size;

            Renderer renderer = building.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                if (shader != null)
                {
                    Material material = new Material(shader);
                    material.color = location.Color;
                    renderer.sharedMaterial = material;
                }
                else if (renderer.sharedMaterial != null)
                {
                    renderer.sharedMaterial.color = location.Color;
                }
            }
        }

        private static void CreateRoads(Transform parent, Location[] locations)
        {
            GameObject roads = new GameObject("Roads");
            roads.transform.SetParent(parent, false);

            foreach (Location location in locations)
            {
                Vector3 start = Vector3.zero;
                Vector3 end = location.Position;
                Vector3 center = (start + end) * 0.5f;
                Vector3 direction = end - start;
                float length = direction.magnitude;
                if (length < 1f)
                {
                    continue;
                }

                GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
                road.name = "Road_" + location.Name;
                road.transform.SetParent(roads.transform, false);
                road.transform.position = center + new Vector3(0f, 0.15f, 0f);
                road.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                road.transform.localScale = new Vector3(8f, 0.3f, length);

                Renderer renderer = road.GetComponent<Renderer>();
                if (renderer != null && renderer.sharedMaterial != null)
                {
                    renderer.sharedMaterial.color = new Color(0.25f, 0.25f, 0.25f);
                }
            }
        }

        private static void CreateLighting(Transform parent)
        {
            GameObject lightObject = new GameObject("Directional Light");
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 80f, -120f);
            cameraObject.transform.rotation = Quaternion.Euler(35f, 0f, 0f);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 60f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 2000f;
        }

        private static void SetStaticRecursive(GameObject root)
        {
            if (root == null)
            {
                return;
            }

            GameObjectUtility.SetStaticEditorFlags(root,
                StaticEditorFlags.ContributeGI |
                StaticEditorFlags.OccluderStatic |
                StaticEditorFlags.OccludeeStatic |
                StaticEditorFlags.BatchingStatic);

            foreach (Transform child in root.transform)
            {
                SetStaticRecursive(child.gameObject);
            }
        }
    }
}
#endif