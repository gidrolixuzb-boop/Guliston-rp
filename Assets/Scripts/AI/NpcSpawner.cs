using System.Collections.Generic;
using UnityEngine;
using Guliston.Player;

namespace Guliston.AI
{
    /// <summary>
    /// O'yinchi atrofida fuqarolar va qidiruv yulduziga qarab politsiya NPC larini yaratib turadi.
    /// Prefab berilmasa, vaqtinchalik odam silueti (placeholder) yaratadi; real FBX/Mixamo prefab ulansa o'sha ishlatiladi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/AI/NPC Spawner")]
    public sealed class NpcSpawner : MonoBehaviour
    {
        [Header("O'yinchi va prefablar")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private GameObject[] civilianPrefabs = new GameObject[0];
        [SerializeField] private GameObject[] policePrefabs = new GameObject[0];

        [Header("Son va masofa")]
        [SerializeField, Range(0, 40)] private int maxCivilians = 14;
        [SerializeField, Range(0, 12)] private int maxPolicePerStar = 2;
        [SerializeField, Min(10f)] private float spawnMinRadius = 22f;
        [SerializeField, Min(15f)] private float spawnMaxRadius = 65f;
        [SerializeField, Min(30f)] private float despawnRadius = 95f;
        [SerializeField, Min(0.5f)] private float spawnIntervalSeconds = 2.0f;

        private readonly List<GameObject> _civilians = new List<GameObject>();
        private readonly List<GameObject> _police = new List<GameObject>();
        private float _nextSpawnTime;

        private void Start()
        {
            if (playerTransform == null)
            {
                PlayerController pc = FindObjectOfType<PlayerController>();
                if (pc != null)
                {
                    playerTransform = pc.transform;
                }
            }
        }

        private void Update()
        {
            if (playerTransform == null)
            {
                return;
            }

            CleanupList(_civilians);
            CleanupList(_police);

            if (Time.time < _nextSpawnTime)
            {
                return;
            }

            _nextSpawnTime = Time.time + spawnIntervalSeconds;

            if (_civilians.Count < maxCivilians)
            {
                GameObject npc = SpawnOne(civilianPrefabs, NpcRole.Civilian, new Color(0.22f, 0.34f, 0.55f));
                if (npc != null)
                {
                    _civilians.Add(npc);
                }
            }

            int stars = WantedSystem.Instance != null ? WantedSystem.Instance.Stars : 0;
            int desiredPolice = Mathf.Min(12, stars * maxPolicePerStar);
            if (_police.Count < desiredPolice)
            {
                GameObject cop = SpawnOne(policePrefabs, NpcRole.Police, new Color(0.08f, 0.14f, 0.32f));
                if (cop != null)
                {
                    _police.Add(cop);
                }
            }
        }

        private GameObject SpawnOne(GameObject[] prefabs, NpcRole role, Color placeholderColor)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radius = Random.Range(spawnMinRadius, spawnMaxRadius);
            Vector3 pos = playerTransform.position + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            pos.y = playerTransform.position.y;

            GameObject go;
            if (prefabs != null && prefabs.Length > 0)
            {
                GameObject prefab = prefabs[Random.Range(0, prefabs.Length)];
                go = prefab != null
                    ? Instantiate(prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform)
                    : CreatePlaceholderNpc(pos, role, placeholderColor);
            }
            else
            {
                go = CreatePlaceholderNpc(pos, role, placeholderColor);
            }

            NpcHealth health = go.GetComponent<NpcHealth>();
            if (health == null)
            {
                health = go.AddComponent<NpcHealth>();
            }

            NpcController controller = go.GetComponent<NpcController>();
            if (controller == null)
            {
                controller = go.AddComponent<NpcController>();
            }

            controller.Role = role;
            return go;
        }

        private GameObject CreatePlaceholderNpc(Vector3 pos, NpcRole role, Color jacketColor)
        {
            GameObject root = new GameObject("NPC_" + role);
            root.transform.SetParent(transform, false);
            root.transform.position = pos;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.height = 1.8f;
            col.radius = 0.35f;
            col.center = new Vector3(0f, 0.9f, 0f);

            // Real FBX model ulanmaguncha odam silueti.
            CreatePart(root.transform, PrimitiveType.Capsule, "Body", new Vector3(0f, 1.0f, 0f), new Vector3(0.45f, 0.55f, 0.32f), jacketColor);
            CreatePart(root.transform, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.62f, 0f), new Vector3(0.28f, 0.30f, 0.28f), new Color(0.86f, 0.72f, 0.60f));
            CreatePart(root.transform, PrimitiveType.Cylinder, "Legs", new Vector3(0f, 0.38f, 0f), new Vector3(0.36f, 0.38f, 0.26f), new Color(0.14f, 0.17f, 0.24f));
            return root;
        }

        private static void CreatePart(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = scale;

            Collider col = part.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
            }

            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                if (shader != null)
                {
                    Material mat = new Material(shader);
                    mat.color = color;
                    renderer.sharedMaterial = mat;
                }
            }
        }

        private void CleanupList(List<GameObject> list)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                GameObject npc = list[i];
                if (npc == null)
                {
                    list.RemoveAt(i);
                    continue;
                }

                float d = Vector3.Distance(playerTransform.position, npc.transform.position);
                if (d > despawnRadius)
                {
                    Destroy(npc);
                    list.RemoveAt(i);
                }
            }
        }
    }
}
