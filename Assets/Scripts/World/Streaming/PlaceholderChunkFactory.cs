using UnityEngine;

namespace Guliston.World.Streaming
{
    /// <summary>
    /// Haqiqiy chunk prefablari hali tayyor bo'lmaganda ishlatiladigan oddiy yer usti kubigi.
    /// Play rejimida streamingni darhol sinab ko'rish imkonini beradi.
    /// Ishlab chiqarishda prefablar paydo bo'lgach, bu zaxira varianti ishlatilmaydi.
    /// </summary>
    public sealed class PlaceholderChunkFactory
    {
        /// <summary>Placeholder chunklar uchun pool kaliti.</summary>
        public const string PoolKey = "__placeholder_chunk__";

        /// <summary>Yer usti plitasining qalinligi (metr).</summary>
        public const float SlabThickness = 0.5f;

        /// <summary>Qo'shni chunklar orasidagi ko'rinadigan tirqish (metr).</summary>
        public const float SeamWidth = 2f;

        private static readonly Color[] Palette =
        {
            new Color(0.72f, 0.68f, 0.55f, 1f), // Qumli ohang
            new Color(0.58f, 0.63f, 0.50f, 1f)  // Yashilroq ohang
        };

        private readonly Material[] _materials = new Material[Palette.Length];

        public PlaceholderChunkFactory()
        {
            Shader shader = FindAvailableShader();
            for (int i = 0; i < Palette.Length; i++)
            {
                _materials[i] = CreateMaterial(shader, Palette[i], i);
            }
        }

        /// <summary>Yangi placeholder kubigini yaratadi.</summary>
        public GameObject Create(string id)
        {
            GameObject instance = GameObject.CreatePrimitive(PrimitiveType.Cube);
            instance.name = id;
            return instance;
        }

        /// <summary>Placeholder obyektiga rang beradi (parity bo'yicha ikki xil ohang).</summary>
        public void ApplyVisual(GameObject instance, GridPosition gridPosition)
        {
            if (instance == null)
            {
                return;
            }

            MeshRenderer meshRenderer = instance.GetComponent<MeshRenderer>();
            if (meshRenderer == null)
            {
                return;
            }

            int materialIndex = Mathf.Abs(gridPosition.X + gridPosition.Z) % _materials.Length;
            Material material = _materials[materialIndex];
            if (material != null)
            {
                meshRenderer.sharedMaterial = material;
            }
        }

        /// <summary>Yaratilgan runtime materiallarni tozalaydi.</summary>
        public void Dispose()
        {
            for (int i = 0; i < _materials.Length; i++)
            {
                if (_materials[i] != null)
                {
                    UnityEngine.Object.Destroy(_materials[i]);
                    _materials[i] = null;
                }
            }
        }

        private static Shader FindAvailableShader()
        {
            // URP loyihasida birinchi navbatda URP Lit ishlatiladi.
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            return shader;
        }

        private static Material CreateMaterial(Shader shader, Color color, int index)
        {
            if (shader == null)
            {
                return null;
            }

            Material material = new Material(shader);
            material.name = "PlaceholderChunk_" + index;

            // URP "Base Color", Built-in RP esa "_Color" xususiyatidan foydalanadi.
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0.05f);
            }

            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", 0.05f);
            }

            return material;
        }
    }
}
