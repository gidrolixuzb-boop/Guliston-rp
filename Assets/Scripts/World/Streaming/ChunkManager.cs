using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guliston.World.Streaming
{
    /// <summary>
    /// 3 km x 3 km dunyoni 500 m x 500 m chunklarga bo'lib streaming qiladigan boshqaruvchi.
    ///
    /// Asosiy vazifalar:
    ///  - O'yinchi turgan chunk va ko'rinish radiusidagi chunklarni yuklash.
    ///  - Radiusdan chiqqan chunklarni bo'shatish (poolga qaytarish yoki sah nani unload qilish).
    ///  - Yuklashlarni kadr bo'yicha cheklash va async bajarish.
    ///
    /// Manbalar (ustuvorlik tartibida):
    ///  1. sceneName to'ldirilgan bo'lsa -> additive sahna (SceneManager, tashqi paketsiz).
    ///  2. prefabPath to'ldirilgan bo'lsa -> Resources.LoadAsync orqali prefab.
    ///  3. Prefab topilmasa va generatePlaceholderWhenMissing = true bo'lsa -> placeholder.
    ///
    /// Chunk prefabining pivot nuqtasi chunk burchagida (origin) bo'lishi kerak.
    /// Sahna rejimida obyektlar dunyo koordinatasida (absolyut) joylashtirilgan bo'lishi kerak.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/World/Chunk Manager")]
    public sealed class ChunkManager : MonoBehaviour
    {
        public const string ChunksContainerName = "[Chunks]";
        public const string PoolContainerName = "[ChunkPool]";

        // ---------------------------------------------------------------------
        // Inspector sozlamalari
        // ---------------------------------------------------------------------

        [Header("Xarita (World)")]
        [Tooltip("Dunyo ildizi. Bo'sh bo'lsa, ChunkManager joylashgan obyekt ishlatiladi. Masshtab 1 bo'lishi tavsiya etiladi.")]
        [SerializeField] private Transform worldRoot;

        [Tooltip("Dunyo tomonining uzunligi (metr). Guliston uchun 3000.")]
        [SerializeField, Min(100f)] private float worldSizeMeters = 3000f;

        [Tooltip("Bitta chunk tomonining uzunligi (metr). 3000 / 500 = 6 x 6 = 36 chunk.")]
        [SerializeField, Min(50f)] private float chunkSizeMeters = 500f;

        [Tooltip("JSON konfiguratsiya fayli. Bo'sh bo'lsa Resources/World/guliston_world ishlatiladi.")]
        [SerializeField] private TextAsset mapConfigJson;

        [Header("Streaming")]
        [Tooltip("Kuzatiladigan obyekt (o'yinchi, transport yoki kamera). Bo'sh bo'lsa 'Player' tegi yoki MainCamera qidiriladi.")]
        [SerializeField] private Transform player;

        [Tooltip("Ko'rinish radiusi (metr). Chunk o'lchamiga yuqoriga yaxlitlanadi: 800 m / 500 m = 2 halqa.")]
        [SerializeField, Min(0f)] private float viewDistanceMeters = 800f;

        [Tooltip("Qo'shimcha halqa: chunk radiusdan chiqqach ham shu halqa ichida qolsa yuklangan turadi. 0 = darhol bo'shatish.")]
        [SerializeField, Min(0)] private int unloadMarginChunks = 0;

        [Tooltip("Yoqilgan bo'lsa Resources.LoadAsync va LoadSceneAsync ishlatiladi. O'chirilganda yuklash sinxron bo'ladi.")]
        [SerializeField] private bool useAsyncLoading = true;

        [Tooltip("Bir vaqtda bajarilishi mumkin bo'lgan yuklashlar soni.")]
        [SerializeField, Range(1, 8)] private int maxConcurrentLoads = 4;

        [Tooltip("Bir kadrda navbatdan boshlanishi mumkin bo'lgan yuklashlar soni.")]
        [SerializeField, Range(1, 9)] private int maxLoadsStartedPerFrame = 2;

        [Tooltip("Bo'shatilgan prefab/placeholder ildizlarini pool orqali qayta ishlatish.")]
        [SerializeField] private bool useObjectPooling = true;

        [Tooltip("Har bir prefab (pool kaliti) uchun poolda saqlanadigan maksimal obyekt soni.")]
        [SerializeField, Range(0, 16)] private int maxPooledPerVariant = 3;

        [Tooltip("Prefab topilmasa, oddiy yer usti kubigini placeholder sifatida yaratish.")]
        [SerializeField] private bool generatePlaceholderWhenMissing = true;

        [Tooltip("Chunk yuklanganda/bo'shatilganda Console'ga qisqa log yozish.")]
        [SerializeField] private bool logChunkEvents = false;

        [Header("Debug")]
        [Tooltip("Play rejimida ekranning chap yuqori burchagida streaming panelini ko'rsatish.")]
        [SerializeField] private bool showDebugOverlay = true;

        [Tooltip("Scene view'da chunk chegaralari va holatlarini Gizmos orqali ko'rsatish.")]
        [SerializeField] private bool drawDebugGizmos = true;

        [Tooltip("Debug panelining ekrandagi boshlang'ich nuqtasi (piksel).")]
        [SerializeField] private Vector2 debugOverlayPosition = new Vector2(12f, 12f);

        [Tooltip("Debug xaritasidagi bitta katakning o'lchami (piksel).")]
        [SerializeField, Range(8, 24)] private int debugCellSize = 18;

        // ---------------------------------------------------------------------
        // Ish vaqti maydonlari
        // ---------------------------------------------------------------------

        private ChunkMapConfig _config;
        private WorldGrid _grid;
        private readonly List<ChunkRuntime> _chunks = new List<ChunkRuntime>();
        private readonly Queue<int> _loadQueue = new Queue<int>();

        private Transform _chunksRoot;
        private Transform _poolRoot;
        private ChunkPool _pool;
        private PlaceholderChunkFactory _placeholderFactory;

        private bool _initialized;
        private bool _quitting;
        private bool _hasCurrentChunk;
        private bool _needsRefresh;
        private bool _loggedMissingPlayer;
        private GridPosition _currentChunk;
        private int _activeLoads;

        // Debug uslublari (faqat OnGUI ichida yaratiladi).
        private GUIStyle _debugTitleStyle;
        private GUIStyle _debugLabelStyle;
        private GUIStyle _debugSmallStyle;
        private bool _debugStylesReady;

        // ---------------------------------------------------------------------
        // Ochiq API (keyingi bosqichlar uchun)
        // ---------------------------------------------------------------------

        /// <summary>Barcha chunklarning ish vaqti ro'yxati (faqat o'qish uchun).</summary>
        public IReadOnlyList<ChunkRuntime> Chunks
        {
            get { return _chunks; }
        }

        /// <summary>Joriy WorldGrid (tayyor bo'lmasa null).</summary>
        public WorldGrid Grid
        {
            get { return _grid; }
        }

        /// <summary>Yuklangan xarita konfiguratsiyasi.</summary>
        public ChunkMapConfig Config
        {
            get { return _config; }
        }

        /// <summary>Streaming tizimi ishga tushganmi?</summary>
        public bool IsInitialized
        {
            get { return _initialized; }
        }

        /// <summary>O'yinchi turgan (yoki eng yaqin) chunk koordinatasi.</summary>
        public GridPosition CurrentChunk
        {
            get { return _currentChunk; }
        }

        /// <summary>O'yinchi turgan chunkning runtime ma'lumoti.</summary>
        public ChunkRuntime CurrentChunkRuntime
        {
            get
            {
                if (!_initialized || !_hasCurrentChunk)
                {
                    return null;
                }

                return _chunks[_grid.ToIndex(_currentChunk)];
            }
        }

        /// <summary>Metrdagi ko'rinish radiusidan hisoblangan halqalar soni.</summary>
        public int ViewRadiusChunks
        {
            get
            {
                if (_grid == null)
                {
                    return 0;
                }

                return Mathf.Max(0, Mathf.CeilToInt(viewDistanceMeters / _grid.ChunkSize));
            }
        }

        /// <summary>Chunk qaysi halqadan keyin bo'shatiladi.</summary>
        public int UnloadRadiusChunks
        {
            get { return ViewRadiusChunks + Mathf.Max(0, unloadMarginChunks); }
        }

        public int LoadedChunkCount { get { return CountChunksInState(ChunkState.Loaded); } }
        public int QueuedChunkCount { get { return CountChunksInState(ChunkState.Queued); } }
        public int LoadingChunkCount { get { return CountChunksInState(ChunkState.Loading); } }
        public int UnloadingChunkCount { get { return CountChunksInState(ChunkState.Unloading); } }
        public int FailedChunkCount { get { return CountChunksInState(ChunkState.Failed); } }
        public int ActiveLoadCount { get { return _activeLoads; } }
        public int PooledChunkCount { get { return _pool != null ? _pool.TotalPooled : 0; } }

        /// <summary>Chunk yuklanganda chaqiriladi (prefab, placeholder yoki sahna).</summary>
        public event Action<ChunkRuntime> ChunkLoaded;

        /// <summary>Chunk bo'shatilganda chaqiriladi.</summary>
        public event Action<ChunkRuntime> ChunkUnloaded;

        /// <summary>
        /// Streaming hozir kuzatayotgan transform (odatda Player yoki mashina).
        /// 4-bosqich: VehicleStreamingAnchor mashinada o'yinchi bo'lganda targetni vaqtincha mashinaga almashtiradi.
        /// </summary>
        public Transform StreamingTarget
        {
            get { return player; }
        }

        /// <summary>
        /// O'yinchi havolasini almashtiradi. Keyingi kadrda streaming qayta hisoblanadi.
        /// </summary>
        public void SetPlayer(Transform newPlayer)
        {
            player = newPlayer;
            _hasCurrentChunk = false;
            _needsRefresh = true;
            if (newPlayer == null)
            {
                _loggedMissingPlayer = false;
            }
        }

        /// <summary>
        /// Streaming holatini darhol qayta hisoblaydi va xatoga uchragan chunklarni qayta yuklashga urinadi.
        /// </summary>
        public void ForceRefresh()
        {
            if (!_initialized)
            {
                return;
            }

            if (player == null)
            {
                _hasCurrentChunk = false;
                _needsRefresh = true;
                return;
            }

            RefreshForPlayer(true, true);
        }

        /// <summary>To'rdagi koordinata bo'yicha chunk runtime ma'lumotini qaytaradi.</summary>
        public bool TryGetChunk(GridPosition position, out ChunkRuntime chunk)
        {
            if (!_initialized || _grid == null || !_grid.IsInside(position))
            {
                chunk = null;
                return false;
            }

            chunk = _chunks[_grid.ToIndex(position)];
            return true;
        }

        /// <summary>Dunyo koordinatasi qaysi chunkka tegishli ekanini qaytaradi (xarita tashqarisida null).</summary>
        public ChunkRuntime GetChunkAtWorldPosition(Vector3 worldPosition)
        {
            if (!_initialized)
            {
                return null;
            }

            Vector3 localPosition = worldRoot.InverseTransformPoint(worldPosition);
            GridPosition position = _grid.WorldToChunk(localPosition);
            if (!_grid.IsInside(position))
            {
                return null;
            }

            return _chunks[_grid.ToIndex(position)];
        }

        /// <summary>Dunyo koordinatasi yuklangan chunk ichidami? (Spawn va teleport oldidan tekshirish uchun.)</summary>
        public bool IsWorldPositionLoaded(Vector3 worldPosition)
        {
            ChunkRuntime chunk = GetChunkAtWorldPosition(worldPosition);
            return chunk != null && chunk.IsLoaded;
        }

        // ---------------------------------------------------------------------
        // Unity hayotiy sikli
        // ---------------------------------------------------------------------

        private void Awake()
        {
            InitializeStreaming();
        }

        private void Start()
        {
            if (!_initialized)
            {
                InitializeStreaming();
            }

            TryResolvePlayer();
            RefreshForPlayer(true, true);
        }

        private void Update()
        {
            if (!_initialized)
            {
                return;
            }

            if (player == null)
            {
                if (!TryResolvePlayer())
                {
                    return;
                }

                _hasCurrentChunk = false;
            }

            Vector3 localPosition = worldRoot.InverseTransformPoint(player.position);
            GridPosition playerGrid = _grid.Clamp(_grid.WorldToChunk(localPosition));

            if (!_hasCurrentChunk || playerGrid != _currentChunk)
            {
                _currentChunk = playerGrid;
                _hasCurrentChunk = true;
                _needsRefresh = true;
            }

            if (_needsRefresh)
            {
                _needsRefresh = false;
                RefreshChunks(false);
            }

            ProcessLoadQueue();
        }

        private void OnApplicationQuit()
        {
            _quitting = true;
        }

        private void OnDestroy()
        {
            if (!_initialized)
            {
                return;
            }

            _initialized = false;
            StopAllCoroutines();
            _activeLoads = 0;
            _loadQueue.Clear();

            for (int i = 0; i < _chunks.Count; i++)
            {
                ChunkRuntime chunk = _chunks[i];

                if (chunk.Instance != null)
                {
                    Destroy(chunk.Instance);
                    chunk.Instance = null;
                }

                if (chunk.HasLoadedScene && chunk.LoadedScene.IsValid() && chunk.LoadedScene.isLoaded && !_quitting)
                {
                    SceneManager.UnloadSceneAsync(chunk.LoadedScene);
                }

                chunk.HasLoadedScene = false;
                chunk.LoadedScene = default(Scene);
                chunk.State = ChunkState.Unloaded;
            }

            if (_pool != null)
            {
                _pool.Clear();
            }

            if (_placeholderFactory != null)
            {
                _placeholderFactory.Dispose();
                _placeholderFactory = null;
            }

            _chunks.Clear();
            _hasCurrentChunk = false;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            SanitizeSettings();
        }
#endif

        // ---------------------------------------------------------------------
        // Ishga tushirish
        // ---------------------------------------------------------------------

        private void SanitizeSettings()
        {
            worldSizeMeters = Mathf.Max(100f, worldSizeMeters);
            chunkSizeMeters = Mathf.Clamp(chunkSizeMeters, 50f, worldSizeMeters);
            viewDistanceMeters = Mathf.Max(0f, viewDistanceMeters);
            unloadMarginChunks = Mathf.Max(0, unloadMarginChunks);
            maxConcurrentLoads = Mathf.Clamp(maxConcurrentLoads, 1, 8);
            maxLoadsStartedPerFrame = Mathf.Clamp(maxLoadsStartedPerFrame, 1, 9);
            maxPooledPerVariant = Mathf.Clamp(maxPooledPerVariant, 0, 16);
            debugCellSize = Mathf.Clamp(debugCellSize, 8, 24);
        }

        private void InitializeStreaming()
        {
            if (_initialized)
            {
                return;
            }

            SanitizeSettings();
            worldRoot = worldRoot != null ? worldRoot : transform;
            _grid = new WorldGrid(worldSizeMeters, chunkSizeMeters);

            // Dunyo o'lchami chunk o'lchamiga to'liq bo'linmasa, ogohlantiramiz.
            float remainder = Mathf.Abs(worldSizeMeters % chunkSizeMeters);
            if (remainder > 0.001f && Mathf.Abs(remainder - chunkSizeMeters) > 0.001f)
            {
                Debug.LogWarning("[ChunkManager] Dunyo o'lchami (" + worldSizeMeters + " m) chunk o'lchamiga (" +
                                 chunkSizeMeters + " m) to'liq bo'linmaydi. To'r " + _grid.Width + " x " + _grid.Height +
                                 " katakni qoplaydi va chetda ortiqcha maydon qoladi.");
            }

            if (worldRoot != transform && (worldRoot.localScale - Vector3.one).sqrMagnitude > 0.0001f)
            {
                Debug.LogWarning("[ChunkManager] worldRoot masshtabi 1 emas. Prefab va placeholder o'lchamlari noto'g'ri ko'rinishi mumkin.");
            }

            string configError;
            _config = ChunkMapConfigLoader.Load(mapConfigJson, out configError);
            if (_config == null)
            {
                Debug.LogWarning("[ChunkManager] " + configError + " Bo'sh konfiguratsiya bilan davom etamiz: barcha chunklar placeholder bo'ladi.");
                _config = CreateEmptyConfig();
            }

            if (string.IsNullOrEmpty(_config.worldName))
            {
                _config.worldName = "Guliston";
            }

            List<string> issues = ChunkMapConfigValidator.Validate(_config, _grid);
            for (int i = 0; i < issues.Count; i++)
            {
                Debug.LogWarning("[ChunkManager] Konfiguratsiya: " + issues[i]);
            }

            _chunksRoot = EnsureContainer(ChunksContainerName, worldRoot);
            _poolRoot = EnsureContainer(PoolContainerName, worldRoot);

            _pool = new ChunkPool(_poolRoot, useObjectPooling ? maxPooledPerVariant : 0);
            _placeholderFactory = new PlaceholderChunkFactory();

            BuildRuntimes();

            _initialized = true;

            Debug.Log("[ChunkManager] Tayyor: " + _config.worldName + " | " + _grid.WorldSize + " m x " +
                      _grid.WorldSize + " m | chunk " + _grid.ChunkSize + " m | to'r " + _grid.Width + " x " +
                      _grid.Height + " (" + _grid.ChunkCount + " chunk) | ko'rinish " + viewDistanceMeters +
                      " m = " + ViewRadiusChunks + " halqa.");
        }

        private ChunkMapConfig CreateEmptyConfig()
        {
            ChunkMapConfig config = new ChunkMapConfig();
            config.worldName = "Guliston";
            config.version = 1;
            config.worldSizeMeters = _grid.WorldSize;
            config.chunkSizeMeters = _grid.ChunkSize;
            config.gridWidth = _grid.Width;
            config.gridHeight = _grid.Height;
            config.originX = _grid.Origin.x;
            config.originZ = _grid.Origin.z;
            config.chunks = new ChunkConfig[0];
            return config;
        }

        private static Transform EnsureContainer(string containerName, Transform parent)
        {
            Transform existing = parent.Find(containerName);
            if (existing != null)
            {
                existing.localPosition = Vector3.zero;
                existing.localRotation = Quaternion.identity;
                existing.localScale = Vector3.one;
                return existing;
            }

            GameObject container = new GameObject(containerName);
            container.transform.SetParent(parent, false);
            container.transform.localPosition = Vector3.zero;
            container.transform.localRotation = Quaternion.identity;
            container.transform.localScale = Vector3.one;
            return container.transform;
        }

        private void BuildRuntimes()
        {
            _chunks.Clear();

            for (int i = 0; i < _grid.ChunkCount; i++)
            {
                ChunkRuntime runtime = new ChunkRuntime();
                runtime.Index = i;
                runtime.GridPosition = _grid.FromIndex(i);
                runtime.State = ChunkState.Unloaded;
                _chunks.Add(runtime);
            }

            if (_config.chunks != null)
            {
                for (int i = 0; i < _config.chunks.Length; i++)
                {
                    ChunkConfig chunkConfig = _config.chunks[i];
                    if (chunkConfig == null)
                    {
                        continue;
                    }

                    GridPosition position = new GridPosition(chunkConfig.gridX, chunkConfig.gridZ);
                    if (!_grid.IsInside(position))
                    {
                        continue; // Validator allaqachon ogohlantirgan.
                    }

                    ChunkRuntime runtime = _chunks[_grid.ToIndex(position)];
                    if (runtime.Config != null)
                    {
                        continue; // Takroriy yozuv; birinchisi qoladi.
                    }

                    NormalizeChunkConfig(chunkConfig, position);
                    runtime.Config = chunkConfig;
                }
            }

            // Konfiguratsiyada yo'q chunklar uchun ham runtime yozuvi bo'lishi shart.
            for (int i = 0; i < _chunks.Count; i++)
            {
                ChunkRuntime runtime = _chunks[i];
                if (runtime.Config == null)
                {
                    runtime.Config = CreateFallbackChunkConfig(runtime.GridPosition);
                }
            }
        }

        private static void NormalizeChunkConfig(ChunkConfig chunkConfig, GridPosition position)
        {
            if (string.IsNullOrEmpty(chunkConfig.id))
            {
                chunkConfig.id = BuildChunkId(position);
            }

            chunkConfig.prefabPath = chunkConfig.prefabPath != null ? chunkConfig.prefabPath.Trim() : string.Empty;
            chunkConfig.sceneName = chunkConfig.sceneName != null ? chunkConfig.sceneName.Trim() : string.Empty;

            if (chunkConfig.district == null)
            {
                chunkConfig.district = string.Empty;
            }

            if (chunkConfig.prefabs == null)
            {
                chunkConfig.prefabs = new string[0];
            }

            if (chunkConfig.places == null)
            {
                chunkConfig.places = new PlaceConfig[0];
            }
        }

        private ChunkConfig CreateFallbackChunkConfig(GridPosition position)
        {
            ChunkConfig chunkConfig = new ChunkConfig();
            chunkConfig.id = BuildChunkId(position);
            chunkConfig.gridX = position.X;
            chunkConfig.gridZ = position.Z;

            Vector3 origin = _grid.GetChunkOrigin(position);
            Vector3 center = _grid.GetChunkCenter(position);
            chunkConfig.originX = origin.x;
            chunkConfig.originZ = origin.z;
            chunkConfig.centerX = center.x;
            chunkConfig.centerZ = center.z;

            chunkConfig.district = string.Empty;
            chunkConfig.enabled = true;
            chunkConfig.prefabPath = string.Empty;
            chunkConfig.sceneName = string.Empty;
            chunkConfig.prefabs = new string[0];
            chunkConfig.places = new PlaceConfig[0];
            return chunkConfig;
        }

        private static string BuildChunkId(GridPosition position)
        {
            return "chunk_" + position.X + "_" + position.Z;
        }

        private bool TryResolvePlayer()
        {
            if (player != null)
            {
                return true;
            }

            GameObject candidate = null;

            // Standart "Player" tegi bo'lmasa, UnityException chiqmasligi uchun try/catch.
            try
            {
                candidate = GameObject.FindGameObjectWithTag("Player");
            }
            catch (Exception)
            {
                candidate = null;
            }

            if (candidate == null)
            {
                Camera mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    candidate = mainCamera.gameObject;
                }
            }

            if (candidate != null)
            {
                player = candidate.transform;
                _loggedMissingPlayer = false;
                Debug.Log("[ChunkManager] Player avtomatik topildi: '" + candidate.name + "' (Player tegi yoki MainCamera).");
                return true;
            }

            if (!_loggedMissingPlayer)
            {
                _loggedMissingPlayer = true;
                Debug.LogWarning("[ChunkManager] Player topilmadi. Inspector'dagi Player maydoniga obyekt bering yoki 'Player' tegini qo'llang.");
            }

            return false;
        }

        // ---------------------------------------------------------------------
        // Streaming mantiqasi
        // ---------------------------------------------------------------------

        private void RefreshForPlayer(bool force, bool resetFailed)
        {
            if (!_initialized || player == null)
            {
                return;
            }

            Vector3 localPosition = worldRoot.InverseTransformPoint(player.position);
            GridPosition playerGrid = _grid.Clamp(_grid.WorldToChunk(localPosition));
            bool changed = !_hasCurrentChunk || playerGrid != _currentChunk;

            _currentChunk = playerGrid;
            _hasCurrentChunk = true;

            if (force || changed)
            {
                RefreshChunks(resetFailed);
            }
        }

        /// <summary>
        /// Joriy chunk atrofidagi kerakli chunklarni navbatga qo'yadi va ortiqchalarini bo'shatadi.
        /// Yuklash radiusi: Chebyshev masofasi &lt;= ViewRadiusChunks.
        /// Saqlash radiusi: Chebyshev masofasi &lt;= UnloadRadiusChunks.
        /// </summary>
        private void RefreshChunks(bool resetFailed)
        {
            if (!_initialized || !_hasCurrentChunk)
            {
                return;
            }

            int loadRing = ViewRadiusChunks;
            int unloadRing = UnloadRadiusChunks;

            for (int i = 0; i < _chunks.Count; i++)
            {
                ChunkRuntime chunk = _chunks[i];
                int distance = _grid.ChebyshevDistance(_currentChunk, chunk.GridPosition);
                bool wantLoaded = chunk.Enabled && distance <= loadRing;
                bool mayStayLoaded = chunk.Enabled && distance <= unloadRing;

                switch (chunk.State)
                {
                    case ChunkState.Unloaded:
                        if (wantLoaded)
                        {
                            EnqueueChunk(chunk);
                        }
                        break;

                    case ChunkState.Failed:
                        if (wantLoaded && resetFailed)
                        {
                            chunk.LastError = null;
                            chunk.State = ChunkState.Unloaded;
                            EnqueueChunk(chunk);
                        }
                        break;

                    case ChunkState.Queued:
                        // Navbatda turgan chunk endi radiusdan tashqarida bo'lsa, navbatdan tushadi.
                        if (!wantLoaded)
                        {
                            chunk.State = ChunkState.Unloaded;
                        }
                        break;

                    case ChunkState.Loading:
                        // Yuklanayotgan chunk saqlash radiusidan chiqsa, tugagach darhol bo'shatiladi.
                        if (!mayStayLoaded)
                        {
                            chunk.CancelRequested = true;
                        }
                        else if (wantLoaded)
                        {
                            // O'yinchi yuklash davomida qaytib keldi: bekor qilishni olib tashlaymiz.
                            chunk.CancelRequested = false;
                        }
                        break;

                    case ChunkState.Loaded:
                        if (!mayStayLoaded)
                        {
                            BeginUnload(chunk, true);
                        }
                        break;

                    case ChunkState.Unloading:
                        // Sahna bo'shatilishi tugashini kutamiz.
                        break;
                }
            }
        }

        private void EnqueueChunk(ChunkRuntime chunk)
        {
            if (chunk == null || chunk.State != ChunkState.Unloaded)
            {
                return;
            }

            chunk.State = ChunkState.Queued;
            chunk.CancelRequested = false;
            _loadQueue.Enqueue(chunk.Index);
        }

        private void ProcessLoadQueue()
        {
            int started = 0;
            int safety = _loadQueue.Count;

            while (_loadQueue.Count > 0 &&
                   started < maxLoadsStartedPerFrame &&
                   _activeLoads < maxConcurrentLoads &&
                   safety-- > 0)
            {
                ChunkRuntime chunk = _chunks[_loadQueue.Dequeue()];

                // Navbatdagi eski (bekor qilingan) yozuvlarni o'tkazib yuboramiz.
                if (chunk.State != ChunkState.Queued)
                {
                    continue;
                }

                if (!chunk.Enabled || !_hasCurrentChunk)
                {
                    chunk.State = ChunkState.Unloaded;
                    continue;
                }

                int distance = _grid.ChebyshevDistance(_currentChunk, chunk.GridPosition);
                if (distance > ViewRadiusChunks)
                {
                    chunk.State = ChunkState.Unloaded;
                    continue;
                }

                StartLoad(chunk);
                started++;
            }
        }

        private void StartLoad(ChunkRuntime chunk)
        {
            chunk.State = ChunkState.Loading;
            chunk.CancelRequested = false;
            chunk.LastError = null;
            _activeLoads++;
            StartCoroutine(LoadChunkRoutine(chunk));
        }

        /// <summary>
        /// Bitta chunkni yuklaydi: sahna yoki prefab (async), zaxira sifatida placeholder.
        /// Coroutine tugagach holat Loaded yoki Failed bo'ladi.
        /// </summary>
        private IEnumerator LoadChunkRoutine(ChunkRuntime chunk)
        {
            ChunkConfig chunkConfig = chunk.Config;
            string sceneName = chunkConfig.sceneName != null ? chunkConfig.sceneName.Trim() : string.Empty;
            string prefabPath = chunkConfig.prefabPath != null ? chunkConfig.prefabPath.Trim() : string.Empty;

            GameObject instance = null;
            string poolKey = null;
            string source = "-";
            string error = null;
            bool fromPool = false;
            bool hasScene = false;
            Scene loadedScene = default(Scene);

            if (!string.IsNullOrEmpty(sceneName))
            {
                // --- 1-variant: additive sahna ---
                source = "Scene";

                if (!Application.CanStreamedLevelBeLoaded(sceneName))
                {
                    error = "Sahna Build Settings ro'yxatida topilmadi: " + sceneName;
                }
                else
                {
                    AsyncOperation operation = null;
                    try
                    {
                        operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                    }
                    catch (Exception exception)
                    {
                        error = "Sahna yuklanmadi (" + sceneName + "): " + exception.Message;
                    }

                    if (operation != null)
                    {
                        while (!operation.isDone)
                        {
                            yield return null;
                        }

                        Scene scene = SceneManager.GetSceneByName(sceneName);
                        if (!scene.IsValid() || !scene.isLoaded)
                        {
                            scene = SceneManager.GetSceneByPath(sceneName);
                        }

                        if (scene.IsValid() && scene.isLoaded)
                        {
                            loadedScene = scene;
                            hasScene = true;
                        }
                        else
                        {
                            error = "Sahna yuklandi, lekin sahnani topib bo'lmadi: " + sceneName;
                        }
                    }
                    else if (error == null)
                    {
                        error = "Sahna yuklash so'rovi yaratilmadi: " + sceneName;
                    }
                }
            }
            else
            {
                // --- 2-variant: Resources prefab (async yoki sinxron) ---
                GameObject prefab = null;

                if (!string.IsNullOrEmpty(prefabPath))
                {
                    source = "Prefab";

                    if (useAsyncLoading)
                    {
                        ResourceRequest request = Resources.LoadAsync<GameObject>(prefabPath);
                        if (request != null)
                        {
                            yield return request;
                            prefab = request.asset as GameObject;
                        }
                    }
                    else
                    {
                        prefab = Resources.Load<GameObject>(prefabPath);
                    }
                }

                if (prefab != null)
                {
                    poolKey = prefabPath;

                    if (useObjectPooling && _pool.TryRent(poolKey, _chunksRoot, out instance))
                    {
                        fromPool = true;
                    }
                    else
                    {
                        instance = Instantiate(prefab, _chunksRoot, false);
                        fromPool = false;
                    }

                    PreparePrefabInstance(instance, chunk);
                }
                else
                {
                    error = string.IsNullOrEmpty(prefabPath)
                        ? "prefabPath bo'sh."
                        : "Resources/" + prefabPath + " prefab topilmadi.";

                    // --- 3-variant: placeholder ---
                    if (generatePlaceholderWhenMissing)
                    {
                        source = "Placeholder";
                        error = null;
                        poolKey = PlaceholderChunkFactory.PoolKey;

                        if (useObjectPooling && _pool.TryRent(poolKey, _chunksRoot, out instance))
                        {
                            fromPool = true;
                        }
                        else
                        {
                            instance = _placeholderFactory.Create(chunkConfig.id);
                            instance.transform.SetParent(_chunksRoot, false);
                            fromPool = false;
                        }

                        PreparePlaceholderInstance(instance, chunk);
                    }
                }
            }

            // Yuklash tugadi: faol yuklashlar hisoblagichini kamaytiramiz.
            _activeLoads = Mathf.Max(0, _activeLoads - 1);

            if (!string.IsNullOrEmpty(error))
            {
                chunk.LastError = error;
                chunk.SourceLabel = "-";
                chunk.State = ChunkState.Failed;
                Debug.LogWarning("[ChunkManager] " + chunkConfig.id + ": " + error);
                yield break;
            }

            // Kontentni chunk yozuviga biriktiramiz.
            chunk.Instance = instance;
            chunk.HasLoadedScene = hasScene;
            chunk.LoadedScene = loadedScene;
            chunk.PoolKey = poolKey;
            chunk.IsFromPool = fromPool;
            chunk.SourceLabel = source;
            chunk.LoadCount++;
            chunk.State = ChunkState.Loaded;

            bool cancelled = chunk.CancelRequested;
            chunk.CancelRequested = false;

            if (logChunkEvents)
            {
                Debug.Log("[ChunkManager] Yuklandi: " + chunkConfig.id + " (" + source + ")");
            }

            if (cancelled)
            {
                // Yuklash davomida o'yinchi uzoqlashib ketgan: darhol bo'shatamiz.
                BeginUnload(chunk, false);
                yield break;
            }

            if (ChunkLoaded != null)
            {
                ChunkLoaded(chunk);
            }

            // Event ichida o'yinchi ko'chirilgan bo'lishi mumkin: holatni tekshiramiz.
            if (!IsWithinUnloadRange(chunk))
            {
                BeginUnload(chunk, true);
            }
        }

        private void PreparePrefabInstance(GameObject instance, ChunkRuntime chunk)
        {
            instance.transform.SetParent(_chunksRoot, false);
            instance.transform.localPosition = _grid.GetChunkOrigin(chunk.GridPosition);
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            instance.SetActive(true);
        }

        private void PreparePlaceholderInstance(GameObject instance, ChunkRuntime chunk)
        {
            float seam = Mathf.Min(PlaceholderChunkFactory.SeamWidth, chunkSizeMeters * 0.05f);
            float thickness = PlaceholderChunkFactory.SlabThickness;
            Vector3 origin = _grid.GetChunkOrigin(chunk.GridPosition);

            instance.name = chunk.Config.id + " (Placeholder)";
            instance.transform.SetParent(_chunksRoot, false);
            // Plitaning yuqori yuzasi y = 0 da bo'lishi uchun markazini yarim qalinlikka pastga tushiramiz.
            instance.transform.localPosition = origin + new Vector3(
                chunkSizeMeters * 0.5f,
                -thickness * 0.5f,
                chunkSizeMeters * 0.5f);
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = new Vector3(
                Mathf.Max(1f, chunkSizeMeters - seam),
                thickness,
                Mathf.Max(1f, chunkSizeMeters - seam));

            _placeholderFactory.ApplyVisual(instance, chunk.GridPosition);
            instance.SetActive(true);
        }

        /// <summary>
        /// Chunkni bo'shatadi. Prefab/placeholder poolga qaytadi yoki yo'q qilinadi;
        /// additive sahna esa UnloadSceneAsync orqali yopiladi.
        /// </summary>
        private void BeginUnload(ChunkRuntime chunk, bool notify)
        {
            if (chunk == null)
            {
                return;
            }

            switch (chunk.State)
            {
                case ChunkState.Loaded:
                    if (chunk.HasLoadedScene)
                    {
                        chunk.State = ChunkState.Unloading;
                        chunk.CancelRequested = false;
                        StartCoroutine(UnloadSceneRoutine(chunk, notify));
                        return;
                    }

                    GameObject instance = chunk.Instance;
                    string poolKey = chunk.PoolKey;
                    bool fromPool = chunk.IsFromPool;

                    chunk.Instance = null;
                    chunk.IsFromPool = false;
                    chunk.PoolKey = null;
                    chunk.SourceLabel = "-";

                    if (instance != null)
                    {
                        if (useObjectPooling && fromPool)
                        {
                            _pool.Return(poolKey, instance);
                        }
                        else
                        {
                            Destroy(instance);
                        }
                    }

                    chunk.State = ChunkState.Unloaded;
                    chunk.UnloadCount++;
                    _needsRefresh = true;

                    if (logChunkEvents)
                    {
                        Debug.Log("[ChunkManager] Bo'shatildi: " + chunk.Config.id);
                    }

                    if (notify && ChunkUnloaded != null)
                    {
                        ChunkUnloaded(chunk);
                    }
                    break;

                case ChunkState.Loading:
                    // Yuklash tugagach LoadChunkRoutine o'zi bo'shatadi.
                    chunk.CancelRequested = true;
                    break;

                case ChunkState.Queued:
                    chunk.State = ChunkState.Unloaded;
                    break;
            }
        }

        private IEnumerator UnloadSceneRoutine(ChunkRuntime chunk, bool notify)
        {
            Scene scene = chunk.LoadedScene;

            if (scene.IsValid() && scene.isLoaded)
            {
                AsyncOperation operation = SceneManager.UnloadSceneAsync(scene);
                if (operation != null)
                {
                    while (!operation.isDone)
                    {
                        yield return null;
                    }
                }
            }

            chunk.LoadedScene = default(Scene);
            chunk.HasLoadedScene = false;
            chunk.SourceLabel = "-";
            chunk.PoolKey = null;
            chunk.Instance = null;
            chunk.State = ChunkState.Unloaded;
            chunk.UnloadCount++;
            _needsRefresh = true;

            if (logChunkEvents)
            {
                Debug.Log("[ChunkManager] Sahna bo'shatildi: " + chunk.Config.id);
            }

            if (notify && ChunkUnloaded != null)
            {
                ChunkUnloaded(chunk);
            }
        }

        private bool IsWithinUnloadRange(ChunkRuntime chunk)
        {
            if (!_initialized || !_hasCurrentChunk || chunk == null || !chunk.Enabled)
            {
                return false;
            }

            return _grid.ChebyshevDistance(_currentChunk, chunk.GridPosition) <= UnloadRadiusChunks;
        }

        private int CountChunksInState(ChunkState state)
        {
            int count = 0;
            for (int i = 0; i < _chunks.Count; i++)
            {
                if (_chunks[i].State == state)
                {
                    count++;
                }
            }

            return count;
        }

        // ---------------------------------------------------------------------
        // Debug: OnGUI paneli
        // ---------------------------------------------------------------------

        private void EnsureDebugStyles()
        {
            if (_debugStylesReady)
            {
                return;
            }

            _debugTitleStyle = new GUIStyle(GUI.skin.label);
            _debugTitleStyle.fontSize = 14;
            _debugTitleStyle.fontStyle = FontStyle.Bold;
            _debugTitleStyle.normal.textColor = new Color(1f, 0.92f, 0.70f, 1f);

            _debugLabelStyle = new GUIStyle(GUI.skin.label);
            _debugLabelStyle.fontSize = 12;
            _debugLabelStyle.wordWrap = false;
            _debugLabelStyle.clipping = TextClipping.Clip;
            _debugLabelStyle.normal.textColor = Color.white;

            _debugSmallStyle = new GUIStyle(GUI.skin.label);
            _debugSmallStyle.fontSize = 10;
            _debugSmallStyle.wordWrap = false;
            _debugSmallStyle.clipping = TextClipping.Clip;
            _debugSmallStyle.normal.textColor = Color.white;

            _debugStylesReady = true;
        }

        private void OnGUI()
        {
            if (!showDebugOverlay || !_initialized || _grid == null)
            {
                return;
            }

            EnsureDebugStyles();

            float gridWidth = _grid.Width * debugCellSize;
            float gridHeight = _grid.Height * debugCellSize;
            float panelWidth = Mathf.Max(440f, gridWidth + 28f);
            float panelHeight = 183f + gridHeight;
            float panelX = debugOverlayPosition.x;
            float panelY = debugOverlayPosition.y;

            // Panel foni.
            Color previousColor = GUI.color;
            Color previousBackground = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.06f, 0.08f, 0.10f, 0.94f);
            GUI.Box(new Rect(panelX, panelY, panelWidth, panelHeight), GUIContent.none);
            GUI.backgroundColor = previousBackground;

            float x = panelX + 12f;
            float labelWidth = panelWidth - 24f;
            float y = panelY + 8f;

            string currentCellText = "-";
            string currentStateText = "-";
            if (_hasCurrentChunk)
            {
                currentCellText = _currentChunk.ToString();
                ChunkRuntime currentRuntime = _chunks[_grid.ToIndex(_currentChunk)];
                currentStateText = currentRuntime.State.ToString();
            }

            GUI.Label(new Rect(x, y, labelWidth, 22f), "GULISTON RP | Chunk Streaming (Debug)", _debugTitleStyle);
            y += 24f;

            GUI.Label(new Rect(x, y, labelWidth, 18f),
                "Xarita: " + worldSizeMeters.ToString("0") + " x " + worldSizeMeters.ToString("0") + " m | Chunk: " +
                chunkSizeMeters.ToString("0") + " m | To'r: " + _grid.Width + " x " + _grid.Height + " (" + _grid.ChunkCount + ")",
                _debugLabelStyle);
            y += 19f;

            GUI.Label(new Rect(x, y, labelWidth, 18f),
                "Player chunk: " + currentCellText + " | Holat: " + currentStateText,
                _debugLabelStyle);
            y += 19f;

            GUI.Label(new Rect(x, y, labelWidth, 18f),
                "Ko'rinish: " + viewDistanceMeters.ToString("0") + " m -> " + ViewRadiusChunks + " halqa | Bo'shatish: " +
                UnloadRadiusChunks + " halqa",
                _debugLabelStyle);
            y += 19f;

            GUI.Label(new Rect(x, y, labelWidth, 18f),
                "Yuklangan: " + LoadedChunkCount + " | Navbatda: " + QueuedChunkCount + " | Yuklanmoqda: " + LoadingChunkCount,
                _debugLabelStyle);
            y += 19f;

            GUI.Label(new Rect(x, y, labelWidth, 18f),
                "Bo'shatilmoqda: " + UnloadingChunkCount + " | Xato: " + FailedChunkCount + " | Pool: " + PooledChunkCount +
                " ta | Faol yuklash: " + _activeLoads + "/" + maxConcurrentLoads,
                _debugLabelStyle);
            y += 21f;

            // Mini-xarita: yuqori qator shimol (gz = Height - 1), chap ustun g'arb (gx = 0).
            float gridX = panelX + 12f;
            float gridY = y;

            for (int gz = 0; gz < _grid.Height; gz++)
            {
                for (int gx = 0; gx < _grid.Width; gx++)
                {
                    GridPosition position = new GridPosition(gx, gz);
                    ChunkRuntime runtime = _chunks[_grid.ToIndex(position)];
                    Color cellColor = GetStateColor(runtime.State);

                    if (!runtime.Enabled)
                    {
                        cellColor = new Color(0.12f, 0.12f, 0.14f, 1f);
                    }

                    float cellX = gridX + gx * debugCellSize;
                    float cellY = gridY + (_grid.Height - 1 - gz) * debugCellSize;

                    GUI.color = cellColor;
                    GUI.DrawTexture(new Rect(cellX + 1f, cellY + 1f, debugCellSize - 2f, debugCellSize - 2f), Texture2D.whiteTexture);
                }
            }

            GUI.color = previousColor;

            if (_hasCurrentChunk)
            {
                float currentX = gridX + _currentChunk.X * debugCellSize;
                float currentY = gridY + (_grid.Height - 1 - _currentChunk.Z) * debugCellSize;
                DrawCellBorder(new Rect(currentX, currentY, debugCellSize, debugCellSize), Color.white, 2f);
            }

            // Legenda: 3 ta ustun, 2 qator.
            y = gridY + gridHeight + 10f;
            float itemWidth = (panelWidth - 24f) / 3f;

            DrawLegendEntry(x, y, GetStateColor(ChunkState.Loaded), "Yuklangan", itemWidth);
            DrawLegendEntry(x + itemWidth, y, GetStateColor(ChunkState.Queued), "Navbatda", itemWidth);
            DrawLegendEntry(x + itemWidth * 2f, y, GetStateColor(ChunkState.Loading), "Yuklanmoqda", itemWidth);

            y += 18f;
            DrawLegendEntry(x, y, GetStateColor(ChunkState.Unloading), "Bo'shatilmoqda", itemWidth);
            DrawLegendEntry(x + itemWidth, y, GetStateColor(ChunkState.Failed), "Xato", itemWidth);
            DrawLegendEntry(x + itemWidth * 2f, y, GetStateColor(ChunkState.Unloaded), "Yuklanmagan", itemWidth);

            GUI.color = previousColor;
        }

        private static void DrawCellBorder(Rect cell, Color color, float thickness)
        {
            Color previousColor = GUI.color;
            GUI.color = color;

            GUI.DrawTexture(new Rect(cell.x, cell.y, cell.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cell.x, cell.yMax - thickness, cell.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cell.x, cell.y, thickness, cell.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cell.xMax - thickness, cell.y, thickness, cell.height), Texture2D.whiteTexture);

            GUI.color = previousColor;
        }

        private void DrawLegendEntry(float x, float y, Color color, string label, float itemWidth)
        {
            Color previousColor = GUI.color;

            GUI.color = new Color(color.r, color.g, color.b, 1f);
            GUI.DrawTexture(new Rect(x, y + 4f, 10f, 10f), Texture2D.whiteTexture);
            GUI.color = previousColor;

            GUI.Label(new Rect(x + 14f, y, itemWidth - 16f, 16f), label, _debugSmallStyle);
        }

        private static Color GetStateColor(ChunkState state)
        {
            switch (state)
            {
                case ChunkState.Loaded:
                    return new Color(0.20f, 0.78f, 0.38f, 1f);
                case ChunkState.Queued:
                    return new Color(0.95f, 0.65f, 0.15f, 1f);
                case ChunkState.Loading:
                    return new Color(0.98f, 0.88f, 0.22f, 1f);
                case ChunkState.Unloading:
                    return new Color(0.90f, 0.32f, 0.28f, 1f);
                case ChunkState.Failed:
                    return new Color(0.85f, 0.25f, 0.75f, 1f);
                default:
                    return new Color(0.35f, 0.38f, 0.42f, 1f);
            }
        }

        // ---------------------------------------------------------------------
        // Debug: Scene view Gizmos
        // ---------------------------------------------------------------------

        private void OnDrawGizmos()
        {
            if (!drawDebugGizmos)
            {
                return;
            }

            Transform root = worldRoot != null ? worldRoot : transform;
            WorldGrid previewGrid = (_initialized && _grid != null) ? _grid : CreatePreviewGrid();
            if (previewGrid == null)
            {
                return;
            }

            Color previousColor = Gizmos.color;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = root.localToWorldMatrix;

            bool playing = Application.isPlaying && _initialized;

            for (int i = 0; i < previewGrid.ChunkCount; i++)
            {
                GridPosition position = previewGrid.FromIndex(i);
                Vector3 origin = previewGrid.GetChunkOrigin(position);
                Vector3 center = new Vector3(
                    origin.x + previewGrid.ChunkSize * 0.5f,
                    0.20f,
                    origin.z + previewGrid.ChunkSize * 0.5f);
                Vector3 size = new Vector3(
                    Mathf.Max(1f, previewGrid.ChunkSize - 4f),
                    0.20f,
                    Mathf.Max(1f, previewGrid.ChunkSize - 4f));

                if (playing && i < _chunks.Count)
                {
                    Gizmos.color = GetStateColor(_chunks[i].State);
                }
                else
                {
                    Gizmos.color = new Color(1f, 1f, 1f, 0.35f);
                }

                Gizmos.DrawWireCube(center, size);
            }

            if (playing && _hasCurrentChunk)
            {
                // Joriy chunk oq rangda.
                Vector3 currentOrigin = previewGrid.GetChunkOrigin(_currentChunk);
                Gizmos.color = Color.white;
                Gizmos.DrawWireCube(
                    new Vector3(currentOrigin.x + previewGrid.ChunkSize * 0.5f, 0.30f, currentOrigin.z + previewGrid.ChunkSize * 0.5f),
                    new Vector3(Mathf.Max(1f, previewGrid.ChunkSize - 10f), 0.30f, Mathf.Max(1f, previewGrid.ChunkSize - 10f)));

                // Yuklash radiusi chegarasi (to'rtburchak).
                int ring = ViewRadiusChunks;
                GridPosition minCell = previewGrid.Clamp(new GridPosition(_currentChunk.X - ring, _currentChunk.Z - ring));
                GridPosition maxCell = previewGrid.Clamp(new GridPosition(_currentChunk.X + ring, _currentChunk.Z + ring));
                Vector3 min = previewGrid.GetChunkOrigin(minCell);
                Vector3 max = previewGrid.GetChunkOrigin(maxCell) + new Vector3(previewGrid.ChunkSize, 0f, previewGrid.ChunkSize);
                float lineY = 0.45f;

                Gizmos.color = new Color(0.20f, 0.85f, 1f, 0.95f);
                Gizmos.DrawLine(new Vector3(min.x, lineY, min.z), new Vector3(max.x, lineY, min.z));
                Gizmos.DrawLine(new Vector3(max.x, lineY, min.z), new Vector3(max.x, lineY, max.z));
                Gizmos.DrawLine(new Vector3(max.x, lineY, max.z), new Vector3(min.x, lineY, max.z));
                Gizmos.DrawLine(new Vector3(min.x, lineY, max.z), new Vector3(min.x, lineY, min.z));
            }

            Gizmos.color = previousColor;
            Gizmos.matrix = previousMatrix;
        }

        private WorldGrid CreatePreviewGrid()
        {
            float size = Mathf.Max(100f, worldSizeMeters);
            float chunk = Mathf.Clamp(chunkSizeMeters, 50f, size);
            return new WorldGrid(size, chunk);
        }
    }
}
