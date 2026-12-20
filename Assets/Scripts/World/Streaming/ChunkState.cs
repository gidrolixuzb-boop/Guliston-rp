namespace Guliston.World.Streaming
{
    /// <summary>
    /// Bitta chunkning streaming holati.
    /// </summary>
    public enum ChunkState
    {
        /// <summary>Yuklanmagan (xotirada emas yoki poolda).</summary>
        Unloaded = 0,

        /// <summary>Yuklash navbatida turibdi.</summary>
        Queued = 1,

        /// <summary>Hozir yuklanmoqda (prefab, sahna yoki placeholder).</summary>
        Loading = 2,

        /// <summary>To'liq yuklangan va ko'rinadigan holatda.</summary>
        Loaded = 3,

        /// <summary>Bo'shatilmoqda (asosan additive sahna uchun).</summary>
        Unloading = 4,

        /// <summary>Yuklash xato bilan tugadi (ForceRefresh bilan qayta urinish mumkin).</summary>
        Failed = 5
    }
}
