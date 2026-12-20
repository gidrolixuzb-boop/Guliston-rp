using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guliston.World.Streaming
{
    /// <summary>
    /// Chunk ichidagi diqqatga sazovor joy (keyingi bosqichlarda minimap, topshiriqlar,
    /// do'konlar va boshqa tizimlar uchun ishlatiladi).
    /// </summary>
    [Serializable]
    public class PlaceConfig
    {
        public string name;
        public string type;
        public float x;
        public float z;
    }

    /// <summary>
    /// Bitta chunkning JSON konfiguratsiyasi: koordinatasi, prefab manbasi va tarkibi.
    /// </summary>
    [Serializable]
    public class ChunkConfig
    {
        public string id;          // Masalan: "chunk_3_3"
        public int gridX;
        public int gridZ;
        public float originX;      // Chunk pivotining dunyo koordinatasi (tekshirish uchun)
        public float originZ;
        public float centerX;      // Chunk markazi (tekshirish va joylashtirish uchun)
        public float centerZ;
        public string district;    // Hududning inson o'qiydigan nomi
        public bool enabled = true;

        // Yuklash manbalari. sceneName to'ldirilgan bo'lsa, prefabPath emas, sahna yuklanadi.
        public string prefabPath;  // Resources ichidagi yo'l: "World/Chunks/chunk_3_3"
        public string sceneName;   // Build Settings'dagi additive sahna nomi (ixtiyoriy)

        // Chunk prefabiga yig'ilgan modulli prefablar ro'yxati (hujjat va keyingi vositalar uchun).
        public string[] prefabs = new string[0];

        // Chunkdagi joylar ro'yxati (keyingi bosqichlar uchun tayyor ma'lumot).
        public PlaceConfig[] places = new PlaceConfig[0];
    }

    /// <summary>
    /// Assets/Resources/World/guliston_world.json faylining C# modeli.
    /// JsonUtility bilan o'qiladi, shuning uchun barcha maydonlar public va [Serializable].
    /// </summary>
    [Serializable]
    public class ChunkMapConfig
    {
        public string worldName;
        public int version;
        public float worldSizeMeters;
        public float chunkSizeMeters;
        public int gridWidth;
        public int gridHeight;
        public float originX;
        public float originZ;
        public ChunkConfig[] chunks = new ChunkConfig[0];
    }

    /// <summary>
    /// JSON konfiguratsiyani Resources'dan yoki Inspector'dagi TextAsset'dan o'qiydi.
    /// Tashqi paket talab qilmaydi (Unity JsonUtility ishlatiladi).
    /// </summary>
    public static class ChunkMapConfigLoader
    {
        public const string DefaultResourcePath = "World/guliston_world";

        /// <summary>
        /// Konfiguratsiyani yuklaydi. Xato bo'lsa null qaytaradi va error sababini beradi.
        /// </summary>
        public static ChunkMapConfig Load(TextAsset overrideAsset, out string error)
        {
            error = null;

            TextAsset asset = overrideAsset;
            if (asset == null)
            {
                asset = Resources.Load<TextAsset>(DefaultResourcePath);
            }

            if (asset == null)
            {
                error = "Xarita konfiguratsiyasi topilmadi. Resources/" + DefaultResourcePath + ".json faylini qo'shing yoki Inspector'da Map Config Json ni belgilang.";
                return null;
            }

            ChunkMapConfig config;
            try
            {
                config = JsonUtility.FromJson<ChunkMapConfig>(asset.text);
            }
            catch (Exception exception)
            {
                error = "Xarita JSON faylini o'qishda xato: " + exception.Message;
                return null;
            }

            if (config == null)
            {
                error = "Xarita JSON fayli bo'sh yoki noto'g'ri formatda.";
                return null;
            }

            if (config.chunks == null)
            {
                config.chunks = new ChunkConfig[0];
            }

            return config;
        }
    }

    /// <summary>
    /// Konfiguratsiya qiymatlarini ChunkManager hisoblagan to'r bilan solishtiradi.
    /// Xatolar ro'yxati qaytariladi; yuklashni bloklamaydi, faqat ogohlantirish uchun.
    /// </summary>
    public static class ChunkMapConfigValidator
    {
        private const float FloatTolerance = 0.01f;

        public static List<string> Validate(ChunkMapConfig config, WorldGrid grid)
        {
            List<string> issues = new List<string>();

            if (config == null)
            {
                issues.Add("Konfiguratsiya mavjud emas.");
                return issues;
            }

            if (grid == null)
            {
                issues.Add("WorldGrid yaratilmagan.");
                return issues;
            }

            if (!Mathf.Approximately(config.worldSizeMeters, grid.WorldSize) ||
                !Mathf.Approximately(config.chunkSizeMeters, grid.ChunkSize))
            {
                issues.Add("JSON o'lchamlari (" + config.worldSizeMeters + " m / " + config.chunkSizeMeters +
                           " m) Inspector qiymatlaridan (" + grid.WorldSize + " m / " + grid.ChunkSize +
                           " m) farq qiladi. Hisob-kitob uchun Inspector qiymatlari ishlatiladi.");
            }

            if (config.gridWidth != grid.Width || config.gridHeight != grid.Height)
            {
                issues.Add("JSON to'ri (" + config.gridWidth + " x " + config.gridHeight +
                           ") Inspector to'ridan (" + grid.Width + " x " + grid.Height + ") farq qiladi.");
            }

            if (Mathf.Abs(config.originX - grid.Origin.x) > FloatTolerance ||
                Mathf.Abs(config.originZ - grid.Origin.z) > FloatTolerance)
            {
                issues.Add("JSON boshlang'ich nuqtasi (" + config.originX + ", " + config.originZ +
                           ") kutilgan qiymatdan (" + grid.Origin.x + ", " + grid.Origin.z + ") farq qiladi.");
            }

            if (config.chunks.Length != grid.ChunkCount)
            {
                issues.Add("JSON da " + config.chunks.Length + " ta chunk bor, kutilgan: " + grid.ChunkCount + ".");
            }

            HashSet<GridPosition> seen = new HashSet<GridPosition>();
            for (int i = 0; i < config.chunks.Length; i++)
            {
                ChunkConfig chunk = config.chunks[i];
                if (chunk == null)
                {
                    issues.Add("chunks[" + i + "] bo'sh (null).");
                    continue;
                }

                GridPosition position = new GridPosition(chunk.gridX, chunk.gridZ);
                if (!grid.IsInside(position))
                {
                    issues.Add("chunk " + chunk.id + " koordinatasi " + position + " to'r tashqarisida.");
                    continue;
                }

                if (!seen.Add(position))
                {
                    issues.Add("chunk " + position + " bir necha marta takrorlangan.");
                }

                Vector3 expectedOrigin = grid.GetChunkOrigin(position);
                Vector3 expectedCenter = grid.GetChunkCenter(position);

                if (Mathf.Abs(chunk.originX - expectedOrigin.x) > FloatTolerance ||
                    Mathf.Abs(chunk.originZ - expectedOrigin.z) > FloatTolerance)
                {
                    issues.Add(chunk.id + ": origin (" + chunk.originX + ", " + chunk.originZ +
                               ") kutilgan (" + expectedOrigin.x + ", " + expectedOrigin.z + ") emas.");
                }

                if (Mathf.Abs(chunk.centerX - expectedCenter.x) > FloatTolerance ||
                    Mathf.Abs(chunk.centerZ - expectedCenter.z) > FloatTolerance)
                {
                    issues.Add(chunk.id + ": center (" + chunk.centerX + ", " + chunk.centerZ +
                               ") kutilgan (" + expectedCenter.x + ", " + expectedCenter.z + ") emas.");
                }

                if (!string.IsNullOrEmpty(chunk.prefabPath) && !string.IsNullOrEmpty(chunk.sceneName))
                {
                    issues.Add(chunk.id + ": prefabPath va sceneName ikkalasi ham to'ldirilgan. sceneName ustunlik qiladi.");
                }
            }

            return issues;
        }
    }
}
