using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Guliston.Data;
using Guliston.Economy;
using Guliston.Player;
using Guliston.Vehicles;

namespace Guliston.Save
{
    /// <summary>Inventardagi bitta uyumning saqlash yozuvi.</summary>
    [Serializable]
    public sealed class InventorySaveEntry
    {
        public string itemId;
        public int count;
    }

    /// <summary>Bitta mashinaning saqlash yozuvi (VehicleStreamingAnchor ma'lumotlari).</summary>
    [Serializable]
    public sealed class VehicleSaveEntry
    {
        public string vehicleId;
        public float fuel;
        public float health;
        public float posX;
        public float posY;
        public float posZ;
        public float rotX;
        public float rotY;
        public float rotZ;
        public float rotW;
    }

    /// <summary>
    /// Saqlash faylining JSON tuzilishi (JsonUtility bilan mos: faqat public maydonlar).
    /// Bitta slot: bitta fayl.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public long money;
        public float playerX;
        public float playerY;
        public float playerZ;
        public float playerYaw;
        public InventorySaveEntry[] inventory = new InventorySaveEntry[0];
        public VehicleSaveEntry[] vehicles = new VehicleSaveEntry[0];
    }

    /// <summary>
    /// Saqlash/yuklash tizimi (5-bosqich): Application.persistentDataPath ostidagi JSON fayl.
    /// Saqlanadi: pul, inventar (item ID + soni), o'yinchi pozitsiyasi, mashinalar holati
    /// (vehicleId, yoqilg'i, HP, pozitsiya, rotatsiya — VehicleStreamingAnchor orqali).
    ///
    /// - Save() / Load() qo'lda yoki avtosaqlash orqali (autoSaveIntervalSeconds, Inspector'da).
    /// - Mobil ilova fonda qolsa (OnApplicationPause) darhol saqlanadi.
    /// - Yuklashda inventar ID lari itemDefinitions massividan topiladi: Inspector'ga
    ///   Assets/Data/Items ichidagi barcha item assetlarini torting.
    /// - Saqlash atomik: avval .tmp faylga yoziladi, keyin asosiy fayl almashtiriladi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Save/Save System")]
    public sealed class SaveSystem : MonoBehaviour
    {
        public const int CurrentVersion = 1;

        [Header("Saqlanadigan obyektlar")]
        [Tooltip("O'yinchi hamyoni.")]
        [SerializeField] private PlayerWallet wallet;

        [Tooltip("O'yinchi inventari.")]
        [SerializeField] private Inventory inventory;

        [Tooltip("O'yinchi transformi (pozitsiya). Bo'sh bo'lsa, PlayerController transformi olinadi.")]
        [SerializeField] private Transform playerTransform;

        [Tooltip("PlayerController (ixtiyoriy). Bo'sh bo'lsa, avtomatik topiladi.")]
        [SerializeField] private PlayerController playerController;

        [Tooltip("Inventar ID larini topish uchun barcha ItemDefinition assetlari (Assets/Data/Items).")]
        [SerializeField] private ItemDefinition[] itemDefinitions = new ItemDefinition[0];

        [Header("Fayl")]
        [Tooltip("Saqlash fayli nomi (Application.persistentDataPath ichida).")]
        [SerializeField] private string fileName = "guliston_save.json";

        [Tooltip("Bo'sh bo'lsa, Application.persistentDataPath ishlatiladi. Faqat test/debug uchun boshqa papka.")]
        [SerializeField] private string saveDirectoryOverride = "";

        [Header("Avtosaqlash")]
        [Tooltip("Avtomatik saqlash yoqilsinmi?")]
        [SerializeField] private bool autoSaveEnabled = true;

        [Tooltip("Avtosaqlash oralig'i (sekund, kamida 5).")]
        [SerializeField, Min(5f)] private float autoSaveIntervalSeconds = 60f;

        [Tooltip("Sahna boshida saqlash fayli bo'lsa avtomatik yuklansinmi?")]
        [SerializeField] private bool loadOnStart = true;

        [Tooltip("Saqlash/yuklash hodisalarini Console'ga yozish.")]
        [SerializeField] private bool logEvents = false;

        private float _nextAutoSaveTime;
        private bool _initialized;

        /// <summary>Saqlash faylining to'liq yo'li.</summary>
        public string SavePath
        {
            get
            {
                string directory = string.IsNullOrEmpty(saveDirectoryOverride)
                    ? Application.persistentDataPath
                    : saveDirectoryOverride;
                string file = string.IsNullOrEmpty(fileName) ? "guliston_save.json" : fileName;
                return Path.Combine(directory, file);
            }
        }

        /// <summary>Saqlash fayli mavjudmi?</summary>
        public bool HasSaveFile
        {
            get { return File.Exists(SavePath); }
        }

        /// <summary>Oxirgi xatolik matni (bo'lmasa null).</summary>
        public string LastError { get; private set; }

        public float AutoSaveIntervalSeconds
        {
            get { return autoSaveIntervalSeconds < 5f ? 5f : autoSaveIntervalSeconds; }
        }

        private void Awake()
        {
            ResolveReferences();
            _nextAutoSaveTime = Time.unscaledTime + AutoSaveIntervalSeconds;
        }

        private void Start()
        {
            ResolveReferences();
            _initialized = true;

            if (loadOnStart && HasSaveFile)
            {
                Load();
            }

            _nextAutoSaveTime = Time.unscaledTime + AutoSaveIntervalSeconds;
        }

        private void Update()
        {
            if (!autoSaveEnabled || !_initialized)
            {
                return;
            }

            if (Time.unscaledTime < _nextAutoSaveTime)
            {
                return;
            }

            _nextAutoSaveTime = Time.unscaledTime + AutoSaveIntervalSeconds;
            Save();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && autoSaveEnabled && _initialized)
            {
                Save();
            }
        }

        private void OnApplicationQuit()
        {
            if (autoSaveEnabled && _initialized)
            {
                Save();
            }
        }

        /// <summary>
        /// Joriy holatni JSON faylga saqlaydi. Muvaffaqiyatli bo'lsa true.
        /// </summary>
        public bool Save()
        {
            LastError = null;
            ResolveReferences();

            if (wallet == null)
            {
                LastError = "PlayerWallet topilmadi.";
                return false;
            }

            if (playerTransform == null)
            {
                LastError = "O'yinchi transformi topilmadi.";
                return false;
            }

            try
            {
                SaveData data = BuildSaveData();
                string json = JsonUtility.ToJson(data, true);
                string path = SavePath;
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Atomik yozish: avval vaqtinchalik fayl, keyin almashtirish.
                string tempPath = path + ".tmp";
                File.WriteAllText(tempPath, json);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                File.Move(tempPath, path);

                if (logEvents)
                {
                    Debug.Log("[SaveSystem] Saqlandi: " + path);
                }

                return true;
            }
            catch (Exception exception)
            {
                LastError = exception.Message;
                Debug.LogWarning("[SaveSystem] Saqlash xatosi: " + exception.Message);
                return false;
            }
        }

        /// <summary>
        /// JSON fayldan holatni yuklaydi va qo'llaydi. Fayl yo'q yoki buzilgan bo'lsa false.
        /// </summary>
        public bool Load()
        {
            LastError = null;
            ResolveReferences();

            string path = SavePath;
            if (!File.Exists(path))
            {
                LastError = "Saqlash fayli topilmadi.";
                return false;
            }

            try
            {
                string json = File.ReadAllText(path);
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                if (data == null)
                {
                    LastError = "Saqlash fayli bo'sh yoki buzilgan.";
                    return false;
                }

                if (!ApplySaveData(data))
                {
                    return false;
                }

                if (logEvents)
                {
                    Debug.Log("[SaveSystem] Yuklandi: " + path);
                }

                return true;
            }
            catch (Exception exception)
            {
                LastError = exception.Message;
                Debug.LogWarning("[SaveSystem] Yuklash xatosi: " + exception.Message);
                return false;
            }
        }

        /// <summary>Saqlash faylini o'chiradi (yangi o'yin uchun).</summary>
        public bool DeleteSaveFile()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    File.Delete(SavePath);
                }

                return true;
            }
            catch (Exception exception)
            {
                LastError = exception.Message;
                Debug.LogWarning("[SaveSystem] Faylni o'chirish xatosi: " + exception.Message);
                return false;
            }
        }

        private SaveData BuildSaveData()
        {
            SaveData data = new SaveData();
            data.version = CurrentVersion;
            data.money = wallet.CurrentMoney;

            Vector3 playerPosition = playerTransform.position;
            data.playerX = playerPosition.x;
            data.playerY = playerPosition.y;
            data.playerZ = playerPosition.z;
            data.playerYaw = playerTransform.eulerAngles.y;

            List<InventorySaveEntry> inventoryEntries = new List<InventorySaveEntry>();
            if (inventory != null)
            {
                IReadOnlyList<InventoryStack> stacks = inventory.Stacks;
                for (int i = 0; i < stacks.Count; i++)
                {
                    InventoryStack stack = stacks[i];
                    if (stack == null || stack.IsEmpty || stack.Item == null)
                    {
                        continue;
                    }

                    InventorySaveEntry entry = new InventorySaveEntry();
                    entry.itemId = stack.Item.Id;
                    entry.count = stack.Count;
                    inventoryEntries.Add(entry);
                }
            }

            data.inventory = inventoryEntries.ToArray();

            // Tirik anchorlarning joriy holatini lug'atga yozamiz, so'ng barchasini (yashirinlar ham) olamiz.
            VehicleStreamingAnchor.SaveAllActive();
            List<VehicleStreamingAnchor.VehicleSaveState> vehicleStates = VehicleStreamingAnchor.ExportStates();
            vehicleStates.Sort(CompareVehicleStates);

            List<VehicleSaveEntry> vehicleEntries = new List<VehicleSaveEntry>(vehicleStates.Count);
            for (int i = 0; i < vehicleStates.Count; i++)
            {
                VehicleStreamingAnchor.VehicleSaveState state = vehicleStates[i];
                VehicleSaveEntry entry = new VehicleSaveEntry();
                entry.vehicleId = state.VehicleId;
                entry.fuel = state.Fuel;
                entry.health = state.Health;
                entry.posX = state.Position.x;
                entry.posY = state.Position.y;
                entry.posZ = state.Position.z;
                entry.rotX = state.Rotation.x;
                entry.rotY = state.Rotation.y;
                entry.rotZ = state.Rotation.z;
                entry.rotW = state.Rotation.w;
                vehicleEntries.Add(entry);
            }

            data.vehicles = vehicleEntries.ToArray();
            return data;
        }

        private bool ApplySaveData(SaveData data)
        {
            if (data == null)
            {
                LastError = "Saqlash ma'lumoti bo'sh.";
                return false;
            }

            if (wallet == null)
            {
                LastError = "PlayerWallet topilmadi.";
                return false;
            }

            if (data.version > CurrentVersion)
            {
                LastError = "Saqlash fayli yangi versiyada (" + data.version + "), ilova eski.";
                return false;
            }

            wallet.SetMoney(data.money);

            if (playerTransform != null)
            {
                CharacterController controller = playerTransform.GetComponent<CharacterController>();
                bool wasEnabled = controller != null && controller.enabled;
                if (wasEnabled)
                {
                    controller.enabled = false;
                }

                playerTransform.position = new Vector3(data.playerX, data.playerY, data.playerZ);
                playerTransform.eulerAngles = new Vector3(0f, data.playerYaw, 0f);

                if (wasEnabled)
                {
                    controller.enabled = true;
                }
            }

            if (inventory != null)
            {
                inventory.Clear();
                if (data.inventory != null)
                {
                    for (int i = 0; i < data.inventory.Length; i++)
                    {
                        InventorySaveEntry entry = data.inventory[i];
                        if (entry == null || string.IsNullOrEmpty(entry.itemId) || entry.count <= 0)
                        {
                            continue;
                        }

                        ItemDefinition definition = FindItem(entry.itemId);
                        if (definition == null)
                        {
                            Debug.LogWarning("[SaveSystem] Item topilmadi: " + entry.itemId);
                            continue;
                        }

                        int added = inventory.Add(definition, entry.count);
                        if (added < entry.count)
                        {
                            Debug.LogWarning("[SaveSystem] Inventarga sig'madi: " + entry.itemId);
                        }
                    }
                }
            }

            List<VehicleStreamingAnchor.VehicleSaveState> vehicleStates = new List<VehicleStreamingAnchor.VehicleSaveState>();
            if (data.vehicles != null)
            {
                for (int i = 0; i < data.vehicles.Length; i++)
                {
                    VehicleSaveEntry entry = data.vehicles[i];
                    if (entry == null || string.IsNullOrEmpty(entry.vehicleId))
                    {
                        continue;
                    }

                    VehicleStreamingAnchor.VehicleSaveState state = new VehicleStreamingAnchor.VehicleSaveState();
                    state.VehicleId = entry.vehicleId;
                    state.Fuel = entry.fuel;
                    state.Health = entry.health;
                    state.Position = new Vector3(entry.posX, entry.posY, entry.posZ);
                    state.Rotation = new Quaternion(entry.rotX, entry.rotY, entry.rotZ, entry.rotW);
                    vehicleStates.Add(state);
                }
            }

            VehicleStreamingAnchor.ImportStates(vehicleStates);
            return true;
        }

        private void ResolveReferences()
        {
            if (playerController == null)
            {
                playerController = FindObjectOfType<PlayerController>();
            }

            if (wallet == null)
            {
                wallet = FindObjectOfType<PlayerWallet>();
            }

            if (inventory == null)
            {
                inventory = FindObjectOfType<Inventory>();
            }

            if (playerTransform == null && playerController != null)
            {
                playerTransform = playerController.transform;
            }
        }

        private ItemDefinition FindItem(string itemId)
        {
            if (itemDefinitions == null || string.IsNullOrEmpty(itemId))
            {
                return null;
            }

            for (int i = 0; i < itemDefinitions.Length; i++)
            {
                ItemDefinition item = itemDefinitions[i];
                if (item != null && item.Id == itemId)
                {
                    return item;
                }
            }

            return null;
        }

        private static int CompareVehicleStates(VehicleStreamingAnchor.VehicleSaveState a, VehicleStreamingAnchor.VehicleSaveState b)
        {
            return string.CompareOrdinal(a.VehicleId ?? string.Empty, b.VehicleId ?? string.Empty);
        }
    }
}
