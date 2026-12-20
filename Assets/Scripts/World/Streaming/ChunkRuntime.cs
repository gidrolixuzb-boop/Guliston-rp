using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guliston.World.Streaming
{
    /// <summary>
    /// Bitta chunkning ish vaqtidagi holati. ChunkManager uni yaratadi va yangilaydi.
    /// Boshqa tizimlar (UI, minimap, spawner) bu ma'lumotni o'qishi mumkin.
    /// </summary>
    public sealed class ChunkRuntime
    {
        /// <summary>JSON konfiguratsiyasidagi chunk ma'lumoti.</summary>
        public ChunkConfig Config { get; internal set; }

        /// <summary>To'rdagi koordinata.</summary>
        public GridPosition GridPosition { get; internal set; }

        /// <summary>Massivdagi indeks (z * Width + x).</summary>
        public int Index { get; internal set; }

        /// <summary>Joriy streaming holati.</summary>
        public ChunkState State { get; internal set; }

        /// <summary>Prefab yoki placeholder uchun yaratilgan ildiz obyekt.</summary>
        public GameObject Instance { get; internal set; }

        /// <summary>Sahna rejimida yuklangan additive sahna.</summary>
        public Scene LoadedScene { get; internal set; }

        /// <summary>Sahna rejimi ishlatilganmi?</summary>
        public bool HasLoadedScene { get; internal set; }

        /// <summary>Obyekt pooldan olinganmi?</summary>
        public bool IsFromPool { get; internal set; }

        /// <summary>Pool kaliti: prefab yo'li yoki placeholder kaliti.</summary>
        public string PoolKey { get; internal set; }

        /// <summary>Kontent manbasi: "Prefab", "Placeholder", "Scene" yoki "-".</summary>
        public string SourceLabel { get; internal set; }

        /// <summary>Oxirgi xato matni (agar mavjud bo'lsa).</summary>
        public string LastError { get; internal set; }

        /// <summary>Yuklash tugagach darhol bo'shatish kerakmi (o'yinchi boshqa chunkka o'tib ketgan).</summary>
        public bool CancelRequested { get; internal set; }

        /// <summary>Chunk necha marta yuklangan.</summary>
        public int LoadCount { get; internal set; }

        /// <summary>Chunk necha marta bo'shatilgan.</summary>
        public int UnloadCount { get; internal set; }

        /// <summary>Konfiguratsiyada chunk yoqilganmi? (enabled = false bo'lsa hech qachon yuklanmaydi.)</summary>
        public bool Enabled
        {
            get { return Config == null || Config.enabled; }
        }

        /// <summary>Chunk hozir to'liq yuklanganmi?</summary>
        public bool IsLoaded
        {
            get { return State == ChunkState.Loaded; }
        }

        /// <summary>Chunk ustida amal bajarilmoqdami?</summary>
        public bool IsBusy
        {
            get { return State == ChunkState.Loading || State == ChunkState.Unloading; }
        }

        public ChunkRuntime()
        {
            // Standart qiymatlar: hech qanday tashqi holatga tayanmaymiz.
            State = ChunkState.Unloaded;
            SourceLabel = "-";
            PoolKey = null;
            LastError = null;
            LoadedScene = default(Scene);
            HasLoadedScene = false;
            IsFromPool = false;
            CancelRequested = false;
        }
    }
}
