using System.Collections.Generic;
using UnityEngine;
using Guliston.Player;
using Guliston.World.Streaming;

namespace Guliston.Vehicles
{
    /// <summary>
    /// Mashinani chunk streaming bilan bog'laydi (4-bosqich).
    ///
    /// Vazifalari:
    ///  - Mashina qaysi chunkka tegishli ekanini aniqlash (CurrentChunk).
    ///  - Chunk bo'shatilganda mashina holatini saqlash (yoqilg'i, HP, pozitsiya, rotatsiya) va
    ///    mashinani yashirish; chunk qayta yuklanganda holatni tiklash.
    ///  - Mashina chunk prefabi ichida bo'lsa, Start da uni doimiy ildizga (ChunkManager transformi)
    ///    ko'chirish: shunda chunk bo'shatilganda mashina o'yinchi ostida o'chib qolmaydi va
    ///    holatni anchor o'zi boshqaradi.
    ///  - Haydovchi yoki yo'lovchi o'tirganda ChunkManager targetini mashinaga almashtirish
    ///    (streaming mashina ortidan boradi); chiqishda oldingi target (Player) tiklanadi.
    ///
    /// ChunkManager ga o'zgartirish: faqat o'qish uchun StreamingTarget property qo'shilgan.
    /// Qolgan ish mavjud ChunkLoaded / ChunkUnloaded eventlari va SetPlayer() orqali bajariladi.
    ///
    /// Saqlangan holatlar statik lug'atda, vehicleId bo'yicha turadi va domen qayta yuklanishida tozalanadi.
    /// Har bir mashina prefabiga noyob vehicleId yozish tavsiya etiladi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Vehicles/Vehicle Streaming Anchor")]
    public sealed class VehicleStreamingAnchor : MonoBehaviour
    {
        private struct SavedState
        {
            public float Fuel;
            public float Health;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        /// <summary>Saqlash tizimi (5-bosqich) uchun mashina holatining tashqi nusxasi.</summary>
        public struct VehicleSaveState
        {
            public string VehicleId;
            public float Fuel;
            public float Health;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        [Header("Identifikatsiya")]
        [Tooltip("Har bir mashina uchun noyob ID. Bo'sh bo'lsa, nom va boshlang'ich mahalliy koordinatadan avtomatik yasaladi.")]
        [SerializeField] private string vehicleId = "";

        [Header("Streaming")]
        [Tooltip("Chunk prefabi ichidagi mashinani Start da doimiy ildizga ko'chirish (chunk unload uni o'chirmasin).")]
        [SerializeField] private bool autoDetachFromChunkParent = true;

        [Tooltip("Ob'ekt o'chirilganda (OnDisable) holatni saqlash.")]
        [SerializeField] private bool saveStateOnDisable = true;

        [Tooltip("Saqlangan holat (yoqilg'i, HP, pozitsiya/rotatsiya) bo'lsa, qayta yoqilganda tiklash.")]
        [SerializeField] private bool restoreSavedState = true;

        [Tooltip("Mashinada haydovchi yoki yo'lovchi bo'lganda ChunkManager targetini mashinaga almashtirish.")]
        [SerializeField] private bool followVehicleWhenOccupied = true;

        [Tooltip("Chunk yuklanishi/bo'shatilishi haqida Console'ga log yozish.")]
        [SerializeField] private bool logEvents = false;

        private static readonly Dictionary<string, SavedState> SavedStates = new Dictionary<string, SavedState>();
        private static readonly Dictionary<string, VehicleStreamingAnchor> Registry = new Dictionary<string, VehicleStreamingAnchor>();

        private VehicleController _controller;
        private VehicleEnterExit _enterExit;
        private Rigidbody _body;
        private ChunkManager _chunkManager;
        private string _runtimeId;
        private bool _started;
        private bool _subscribed;
        private bool _isDuplicate;
        private bool _hiddenByStreaming;
        private bool _needsRestore;
        private bool _wasOccupied;
        private Transform _previousStreamingTarget;
        private float _findRetryTimer;

        /// <summary>Saqlangan holatlar lug'ati (test/debug uchun).</summary>
        public static int SavedStateCount
        {
            get { return SavedStates.Count; }
        }

        /// <summary>Mashinaning noyob ID si.</summary>
        public string VehicleId
        {
            get
            {
                EnsureId();
                return _runtimeId;
            }
        }

        /// <summary>Mashina hozir tegishli bo'lgan chunk. ChunkManager yo'q bo'lsa (-1, -1).</summary>
        public GridPosition CurrentChunk
        {
            get
            {
                if (_chunkManager == null)
                {
                    return new GridPosition(-1, -1);
                }

                ChunkRuntime chunk = _chunkManager.GetChunkAtWorldPosition(transform.position);
                return chunk != null ? chunk.GridPosition : new GridPosition(-1, -1);
            }
        }

        /// <summary>Mashina chunk bo'shatilishi sababli vaqtincha yashiringanmi?</summary>
        public bool IsHiddenByStreaming
        {
            get { return _hiddenByStreaming; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticStateOnLoad()
        {
            SavedStates.Clear();
            Registry.Clear();
        }

        /// <summary>Barcha saqlangan holatlarni tozalaydi (yangi o'yin yoki testlar uchun).</summary>
        public static void ClearSavedStates()
        {
            SavedStates.Clear();
        }

        /// <summary>
        /// Ro'yxatdagi barcha anchorlarning joriy holatini (yoqilg'i, HP, pozitsiya, rotatsiya)
        /// SavedStates lug'atiga yozadi. SaveSystem.Save() boshida chaqiriladi.
        /// </summary>
        public static void SaveAllActive()
        {
            List<VehicleStreamingAnchor> anchors = new List<VehicleStreamingAnchor>(Registry.Values);
            for (int i = 0; i < anchors.Count; i++)
            {
                VehicleStreamingAnchor anchor = anchors[i];
                if (anchor != null)
                {
                    anchor.SaveStateNow();
                }
            }
        }

        /// <summary>SavedStates lug'atidagi barcha holatlarni ro'yxat sifatida qaytaradi (nusxa).</summary>
        public static List<VehicleSaveState> ExportStates()
        {
            List<VehicleSaveState> result = new List<VehicleSaveState>(SavedStates.Count);
            foreach (KeyValuePair<string, SavedState> pair in SavedStates)
            {
                SavedState saved = pair.Value;
                VehicleSaveState state = new VehicleSaveState();
                state.VehicleId = pair.Key;
                state.Fuel = saved.Fuel;
                state.Health = saved.Health;
                state.Position = saved.Position;
                state.Rotation = saved.Rotation;
                result.Add(state);
            }

            return result;
        }

        /// <summary>
        /// Lug'atni berilgan holatlar bilan almashtiradi (saqlashdan yuklash).
        /// Faol (yashirin bo'lmagan) anchorlar holatni darhol qo'llaydi; chunk ichida yashiringan
        /// mashinalar chunk qayta yuklanganda tiklaydi.
        /// </summary>
        public static void ImportStates(IList<VehicleSaveState> states)
        {
            SavedStates.Clear();
            if (states != null)
            {
                for (int i = 0; i < states.Count; i++)
                {
                    VehicleSaveState state = states[i];
                    if (string.IsNullOrEmpty(state.VehicleId))
                    {
                        continue;
                    }

                    SavedState saved;
                    saved.Fuel = state.Fuel;
                    saved.Health = state.Health;
                    saved.Position = state.Position;
                    saved.Rotation = state.Rotation;
                    SavedStates[state.VehicleId] = saved;
                }
            }

            List<VehicleStreamingAnchor> anchors = new List<VehicleStreamingAnchor>(Registry.Values);
            for (int i = 0; i < anchors.Count; i++)
            {
                VehicleStreamingAnchor anchor = anchors[i];
                if (anchor != null && !anchor.IsHiddenByStreaming)
                {
                    anchor.RestoreStateIfAvailable();
                }
            }
        }

        private void Awake()
        {
            _controller = GetComponent<VehicleController>();
            _enterExit = GetComponent<VehicleEnterExit>();
            _body = GetComponent<Rigidbody>();
            EnsureId();
        }

        private void OnEnable()
        {
            // Haqiqiy tiklash Update/Start da bajariladi: chunk prefabi joyiga qo'yilguncha kutamiz.
            _needsRestore = true;
        }

        private void Start()
        {
            if (_isDuplicate)
            {
                return;
            }

            // Bir xil ID bilan ikkinchi nusxa paydo bo'lsa (masalan, chunk prefabi qaytadan yaratilsa),
            // birinchi tirik anchor mashinani boshqarishda davom etadi; bu nusxa o'chiriladi.
            VehicleStreamingAnchor existing;
            if (Registry.TryGetValue(_runtimeId, out existing) && existing != null && !ReferenceEquals(existing, this))
            {
                _isDuplicate = true;
                Destroy(gameObject);
                return;
            }

            Registry[_runtimeId] = this;
            _started = true;
            _chunkManager = FindObjectOfType<ChunkManager>();
            BindChunkManager();
        }

        /// <summary>
        /// ChunkManager ni qo'lda ulash (masalan, Bootstrap uni runtime'da yaratganda).
        /// </summary>
        public void SetChunkManager(ChunkManager manager)
        {
            if (manager == _chunkManager)
            {
                return;
            }

            UnbindChunkManager();
            _chunkManager = manager;

            if (_started)
            {
                BindChunkManager();
            }
        }

        private void Update()
        {
            if (_isDuplicate)
            {
                return;
            }

            // ChunkManager keyinroq yaratilgan bo'lsa, sekundiga bir marta qidiramiz (har kadrda emas).
            if (_chunkManager == null)
            {
                _findRetryTimer -= Time.deltaTime;
                if (_findRetryTimer <= 0f)
                {
                    _findRetryTimer = 1f;
                    ChunkManager found = FindObjectOfType<ChunkManager>();
                    if (found != null)
                    {
                        _chunkManager = found;
                        BindChunkManager();
                    }
                }
            }

            if (_needsRestore)
            {
                TryRestoreState();
            }

            if (followVehicleWhenOccupied)
            {
                UpdateStreamingTarget();
            }
        }

        private void OnDisable()
        {
            if (!_started || _isDuplicate || !saveStateOnDisable)
            {
                return;
            }

            SaveStateNow();
        }

        private void OnDestroy()
        {
            if (_isDuplicate || _runtimeId == null)
            {
                return;
            }

            VehicleStreamingAnchor registered;
            if (Registry.TryGetValue(_runtimeId, out registered) && ReferenceEquals(registered, this))
            {
                Registry.Remove(_runtimeId);
            }

            UnbindChunkManager();
        }

        private void BindChunkManager()
        {
            if (_chunkManager == null)
            {
                return;
            }

            if (autoDetachFromChunkParent && IsInsideChunkContainer(transform))
            {
                // Chunk prefabi ichidan doimiy ildizga ko'chiramiz (dunyo pozitsiyasi saqlanadi).
                transform.SetParent(_chunkManager.transform, true);
            }

            if (!_subscribed)
            {
                _chunkManager.ChunkUnloaded += HandleChunkUnloaded;
                _chunkManager.ChunkLoaded += HandleChunkLoaded;
                _subscribed = true;
            }

            _wasOccupied = _enterExit != null && _enterExit.HasAnyOccupant;
            _findRetryTimer = 0f;
        }

        private void UnbindChunkManager()
        {
            if (_subscribed && _chunkManager != null)
            {
                _chunkManager.ChunkUnloaded -= HandleChunkUnloaded;
                _chunkManager.ChunkLoaded -= HandleChunkLoaded;
            }

            _subscribed = false;
        }

        /// <summary>
        /// Joriy holatni (yoqilg'i, HP, dunyo pozitsiyasi va rotatsiyasi) saqlaydi.
        /// Chunk bo'shatilganda avtomatik chaqiriladi; save tizimi ham chaqirishi mumkin.
        /// </summary>
        public void SaveStateNow()
        {
            EnsureId();

            SavedState state;
            state.Fuel = _controller != null ? _controller.CurrentFuel : 0f;
            state.Health = _controller != null ? _controller.CurrentHealth : 0f;
            state.Position = transform.position;
            state.Rotation = transform.rotation;
            SavedStates[_runtimeId] = state;
        }

        /// <summary>
        /// Saqlangan holat bo'lsa, uni qo'llaydi va lug'atdan o'chiradi. Qo'llangan bo'lsa true.
        /// </summary>
        public bool RestoreStateIfAvailable()
        {
            return TryRestoreState();
        }

        private bool TryRestoreState()
        {
            _needsRestore = false;

            if (!restoreSavedState)
            {
                return false;
            }

            EnsureId();

            SavedState state;
            if (!SavedStates.TryGetValue(_runtimeId, out state))
            {
                return false;
            }

            SavedStates.Remove(_runtimeId);

            transform.SetPositionAndRotation(state.Position, state.Rotation);

            if (_body != null)
            {
                _body.velocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }

            if (_controller != null)
            {
                _controller.RestoreState(state.Fuel, state.Health);
            }

            if (logEvents)
            {
                Debug.Log("[VehicleStreamingAnchor] Holat tiklandi: " + _runtimeId + " @ " + state.Position);
            }

            return true;
        }

        private void HandleChunkUnloaded(ChunkRuntime chunk)
        {
            if (_isDuplicate || _hiddenByStreaming || chunk == null || _chunkManager == null)
            {
                return;
            }

            // O'yinchi ichkarida bo'lsa, mashina unga ergashadi va yashirilmaydi.
            if (_enterExit != null && _enterExit.HasAnyOccupant)
            {
                return;
            }

            if (!IsVehicleInChunk(chunk))
            {
                return;
            }

            SaveStateNow();
            _hiddenByStreaming = true;

            if (logEvents)
            {
                Debug.Log("[VehicleStreamingAnchor] Chunk bo'shatildi, mashina yashirildi: " + _runtimeId + " (" + chunk.Config.id + ")");
            }

            gameObject.SetActive(false);
        }

        private void HandleChunkLoaded(ChunkRuntime chunk)
        {
            if (_isDuplicate || !_hiddenByStreaming || chunk == null || _chunkManager == null)
            {
                return;
            }

            if (!IsVehicleInChunk(chunk))
            {
                return;
            }

            _hiddenByStreaming = false;

            if (logEvents)
            {
                Debug.Log("[VehicleStreamingAnchor] Chunk yuklandi, mashina qaytarildi: " + _runtimeId + " (" + chunk.Config.id + ")");
            }

            // OnEnable _needsRestore = true qiladi; holat keyingi Update da tiklanadi.
            gameObject.SetActive(true);
        }

        private void UpdateStreamingTarget()
        {
            if (_chunkManager == null || _enterExit == null)
            {
                return;
            }

            bool occupied = _enterExit.HasAnyOccupant;
            if (occupied == _wasOccupied)
            {
                return;
            }

            if (occupied)
            {
                _previousStreamingTarget = _chunkManager.StreamingTarget;
                _chunkManager.SetPlayer(transform);
            }
            else
            {
                Transform restore = _previousStreamingTarget;
                _previousStreamingTarget = null;

                if (restore == null)
                {
                    PlayerController player = FindObjectOfType<PlayerController>();
                    if (player != null)
                    {
                        restore = player.transform;
                    }
                }

                if (restore != null)
                {
                    _chunkManager.SetPlayer(restore);
                }
            }

            _wasOccupied = occupied;
        }

        private bool IsVehicleInChunk(ChunkRuntime chunk)
        {
            if (_chunkManager == null || chunk == null)
            {
                return false;
            }

            ChunkRuntime vehicleChunk = _chunkManager.GetChunkAtWorldPosition(transform.position);
            return vehicleChunk != null && vehicleChunk.GridPosition == chunk.GridPosition;
        }

        private static bool IsInsideChunkContainer(Transform target)
        {
            Transform current = target;
            while (current != null)
            {
                if (current.name == ChunkManager.ChunksContainerName)
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        private void EnsureId()
        {
            if (!string.IsNullOrEmpty(_runtimeId))
            {
                return;
            }

            if (!string.IsNullOrEmpty(vehicleId))
            {
                _runtimeId = vehicleId.Trim();
                return;
            }

            // Zaxira ID: chunk prefabi nomi + obyekt nomi + mahalliy koordinata.
            // Chunk prefabida mahalliy koordinata barqaror, shuning uchun qayta yuklashda ID bir xil chiqadi.
            Vector3 local = transform.localPosition;
            string objectName = string.IsNullOrEmpty(name) ? "vehicle" : name;
            _runtimeId = GetChunkOwnerPrefix(transform) + objectName + "@" +
                         Mathf.RoundToInt(local.x * 10f) + "_" +
                         Mathf.RoundToInt(local.y * 10f) + "_" +
                         Mathf.RoundToInt(local.z * 10f);
        }

        private static string GetChunkOwnerPrefix(Transform target)
        {
            Transform current = target;
            Transform chunkRoot = null;

            while (current != null)
            {
                if (current.name == ChunkManager.ChunksContainerName)
                {
                    break;
                }

                chunkRoot = current;
                current = current.parent;
            }

            if (current == null || chunkRoot == null)
            {
                return string.Empty;
            }

            return chunkRoot.name + "/";
        }
    }
}
