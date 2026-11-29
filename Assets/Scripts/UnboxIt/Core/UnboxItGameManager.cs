using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UnboxIt
{
    /// <summary>
    /// Bộ điều phối trung tâm UNBOX IT! — Kho Hàng Vô Tận:
    /// - Quản lý Biển Thùng Hàng Nhỏ Vô Tận, 3 Mảnh Chìa Khóa Vàng → Cửa Thoát Kho.
    /// - Quản lý Giáp/Pin Robot & phục hồi tại Trạm Sạc khi trúng Bom, Rò Điện hoặc Quái Thùng Mimic.
    /// - Đếm thời gian hoàn thành ÂM THẦM (không hiện trên HUD, chỉ hiện ở màn hình kết thúc!).
    /// - Phân tách rõ: Công cụ cầm tay (giao qua Băng Chuyền) và Cỗ máy kho (đặt cố định tại chỗ).
    /// - Hỗ trợ bật/tắt chuột bằng phím [Alt] mượt mà trong Unity Editor & bản build.
    /// </summary>
    public class UnboxItGameManager : MonoBehaviour
    {
        public static UnboxItGameManager Instance { get; private set; }

        public GamePhase Phase { get; private set; } = GamePhase.MainMenu;
        public int Money { get; private set; }
        public int BagScrapCount { get; private set; }
        public float BagWeightKg { get; private set; }
        public float BagCashValue { get; private set; }
        public bool ShowSpeedrunTimer => false; // Luôn ẩn đồng hồ trên HUD khi chơi — chỉ đếm âm thầm!
        public float ShowcaseSecondsRemaining { get; private set; }

        // Trạng thái Robot & Săn Chìa Khóa
        public float CurrentRobotArmor { get; private set; } = 100f;
        public float MaxRobotArmor { get; private set; } = 100f;
        public bool IsRobotRebooting => _rebootTimer > 0f;
        public int KeyShardsFound { get; private set; }
        public bool HasMasterKey { get; private set; }

        public RunStats Stats { get; private set; } = new RunStats();
        public PersonalBestRecord PreviousPersonalBest { get; private set; }

        public FirstPersonController PlayerFps { get; private set; }
        public PlayerToolAndInteraction PlayerTools { get; private set; }
        public EndlessCrateSeaManager CrateSea { get; private set; }
        public WarehouseShutterGate ShutterGate { get; private set; }
        public UnboxingWorkbench Workbench { get; private set; }
        public AutoUnboxerMachine AutoUnboxer { get; private set; }
        public PlayerConveyorBuilder ConveyorBuilder { get; private set; }
        public HelperRobotManager HelperRobots { get; private set; }
        public WorkbenchPeelMinigame PeelMinigame { get; private set; }
        public GiantPackageController Package { get; private set; }
        public ScrapCompactor Compactor { get; private set; }
        public UpgradeStation UpgradeKiosk { get; private set; }
        public DeliveryConveyor DeliveryBelt { get; private set; }
        public ConveyorSystem Conveyor { get; private set; }
        public ScaffoldingSystem Scaffolding { get; private set; }
        public RobotRepairBay RepairBay { get; private set; }
        public KeyRadarTower RadarTower { get; private set; }
        public WarehouseExitGate ExitGate { get; private set; }
        public UnboxItHudAndMenus Ui { get; private set; }
        public PlaytestDebugPanel DebugPanel { get; private set; }

        private readonly Dictionary<UpgradeId, int> _upgradeLevels = new Dictionary<UpgradeId, int>();
        private readonly Dictionary<ToolId, int> _claimedToolLevels = new Dictionary<ToolId, int>();

        private GameObject _worldRoot;
        private bool _initialized;
        private bool _isCursorFreeMode;
        private float _rebootTimer;

        public int BagCapacity
        {
            get
            {
                int lvl = GetUpgradeLevel(UpgradeId.ScrapBagCapacity);
                return GameBalanceConfig.BagCapacityByLevel[Mathf.Clamp(lvl, 0, GameBalanceConfig.BagCapacityByLevel.Length - 1)];
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            InitializeWorldIfNeeded();
            ReturnToMainMenu();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                UnboxItEvents.ClearAll();
                ScrapItem.ClearAllActive();
                PeeledWasteStrip.ClearAllActive();
                ProceduralMaterialLibrary.ClearCache();
                ProceduralMeshFactory.ClearCache();
            }
        }

        public void InitializeWorldIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;

            _worldRoot = new GameObject("UnboxIt_WorldRoot");

            // Dọn sạch cụm preview Edit Mode cũ (nếu có) ngay lập tức để collider cũ không cản khung hình đầu
            int cleanupGuard = 0;
            GameObject editorPreview;
            while ((editorPreview = GameObject.Find("UnboxIt_EditorPreview")) != null && cleanupGuard++ < 8)
            {
                editorPreview.SetActive(false);
                Destroy(editorPreview);
            }

            // 1. Âm thanh thủ tục ASMR & cảnh báo nguy hiểm
            GameObject audioObj = new GameObject("ProceduralAsmrAudio");
            audioObj.transform.SetParent(_worldRoot.transform, false);
            audioObj.AddComponent<ProceduralAsmrAudio>();

            // 2. Nhà kho tinh gọn 44x44m (tự động hủy & dựng lại nếu Scene đang lưu bản cũ)
            GameObject existingEnv = GameObject.Find("WarehouseEnvironment");
            if (!IsWarehouseEnvironmentValid(existingEnv))
            {
                int envGuard = 0;
                while (existingEnv != null && envGuard++ < 8)
                {
                    existingEnv.SetActive(false);
                    Destroy(existingEnv);
                    existingEnv = GameObject.Find("WarehouseEnvironment");
                }
                WarehouseWorldBuilder.BuildWarehouseEnvironment(_worldRoot.transform);
            }
            Physics.SyncTransforms();

            // 3. Cỗ Máy Ép Thủy Lực Công Nghiệp (cố định bên trái)
            GameObject compObj = new GameObject("ScrapCompactor");
            compObj.transform.SetParent(_worldRoot.transform, false);
            Compactor = compObj.AddComponent<ScrapCompactor>();
            Compactor.BuildMachine(GameBalanceConfig.CompactorPosition);

            // 4. Trạm Mua Đồ Sáng Rực & Băng Chuyền Giao Hàng liền kề (cố định bên phải)
            GameObject kioskObj = new GameObject("UpgradeStation");
            kioskObj.transform.SetParent(_worldRoot.transform, false);
            UpgradeKiosk = kioskObj.AddComponent<UpgradeStation>();
            UpgradeKiosk.BuildStation(GameBalanceConfig.UpgradeStationPosition);

            GameObject delivObj = new GameObject("DeliveryConveyor");
            delivObj.transform.SetParent(_worldRoot.transform, false);
            DeliveryBelt = delivObj.AddComponent<DeliveryConveyor>();
            DeliveryBelt.BuildDeliveryConveyor(GameBalanceConfig.DeliveryConveyorOrigin);

            // 5. Các trạm cố định, Rèm Sắt Chắn Kho, Máy Tự Động Bóc, Băng Chuyền Tự Đặt [G] & Đội Robot Trợ Lý
            GameObject shutterObj = new GameObject("WarehouseShutterGate");
            shutterObj.transform.SetParent(_worldRoot.transform, false);
            ShutterGate = shutterObj.AddComponent<WarehouseShutterGate>();
            ShutterGate.BuildShutterGate(GameBalanceConfig.ShutterGatePosition, GameBalanceConfig.ShutterButtonPosition);

            GameObject autoUnboxObj = new GameObject("AutoUnboxerMachine");
            autoUnboxObj.transform.SetParent(_worldRoot.transform, false);
            AutoUnboxer = autoUnboxObj.AddComponent<AutoUnboxerMachine>();
            AutoUnboxer.BuildMachine(GameBalanceConfig.AutoUnboxerPosition);

            GameObject convBuilderObj = new GameObject("PlayerConveyorBuilder");
            convBuilderObj.transform.SetParent(_worldRoot.transform, false);
            ConveyorBuilder = convBuilderObj.AddComponent<PlayerConveyorBuilder>();
            ConveyorBuilder.Initialize();

            GameObject helperBotsObj = new GameObject("HelperRobotManager");
            helperBotsObj.transform.SetParent(_worldRoot.transform, false);
            HelperRobots = helperBotsObj.AddComponent<HelperRobotManager>();

            GameObject repairObj = new GameObject("RobotRepairBay");
            repairObj.transform.SetParent(_worldRoot.transform, false);
            RepairBay = repairObj.AddComponent<RobotRepairBay>();
            RepairBay.BuildBay(GameBalanceConfig.RepairBayPosition);

            GameObject radarObj = new GameObject("KeyRadarTower");
            radarObj.transform.SetParent(_worldRoot.transform, false);
            RadarTower = radarObj.AddComponent<KeyRadarTower>();
            RadarTower.BuildTower(GameBalanceConfig.RadarTowerPosition);

            GameObject exitObj = new GameObject("WarehouseExitGate");
            exitObj.transform.SetParent(_worldRoot.transform, false);
            ExitGate = exitObj.AddComponent<WarehouseExitGate>();
            ExitGate.BuildExitGate(GameBalanceConfig.ExitDoorPosition);

            // 6. Bàn Khui & Mini-Game Bóc Băng Dính Xanh + 100% Hộp Vật Lý Thật có trọng lực
            GameObject benchObj = new GameObject("UnboxingWorkbench");
            benchObj.transform.SetParent(_worldRoot.transform, false);
            Workbench = benchObj.AddComponent<UnboxingWorkbench>();
            Workbench.BuildWorkbench(GameBalanceConfig.WorkbenchPosition);

            GameObject mgObj = new GameObject("WorkbenchPeelMinigame");
            mgObj.transform.SetParent(_worldRoot.transform, false);
            PeelMinigame = mgObj.AddComponent<WorkbenchPeelMinigame>();

            GameObject seaObj = new GameObject("EndlessCrateSea");
            seaObj.transform.SetParent(_worldRoot.transform, false);
            CrateSea = seaObj.AddComponent<EndlessCrateSeaManager>();

            // 7. Nhân vật Robot góc nhìn thứ nhất + Cánh Tay Cơ Khí chi tiết
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }
            mainCam.farClipPlane = 240f;

            GameObject playerObj = new GameObject("Player_Robot_FPS");
            playerObj.transform.SetParent(_worldRoot.transform, false);
            playerObj.transform.position = GameBalanceConfig.PlayerSpawnPosition;
            PlayerFps = playerObj.AddComponent<FirstPersonController>();
            PlayerFps.Initialize(mainCam);

            PlayerTools = playerObj.AddComponent<PlayerToolAndInteraction>();
            PlayerTools.Initialize(PlayerFps);

            // 8. Giao diện Tiếng Việt + Studio Preview 3D Cửa Hàng (KHÔNG có đồng hồ trên HUD!) + Bảng Test QA [F1]
            GameObject uiObj = new GameObject("UnboxIt_UI");
            uiObj.transform.SetParent(_worldRoot.transform, false);
            Ui = uiObj.AddComponent<UnboxItHudAndMenus>();
            Ui.BuildAllUi();

            GameObject dbgObj = new GameObject("PlaytestDebugPanel");
            dbgObj.transform.SetParent(_worldRoot.transform, false);
            DebugPanel = dbgObj.AddComponent<PlaytestDebugPanel>();
            DebugPanel.BuildPanel();
        }

        private static bool IsWarehouseEnvironmentValid(GameObject env)
        {
            if (env == null) return false;
            // Yêu cầu đúng bản Nhà Kho Siêu Đại chứa 120.000 hộp tương tác (112m x 135m x 18m)
            if (env.transform.Find("WarehouseMega120KV5") == null) return false;

            Transform floorTf = env.transform.Find("WarehouseFloor");
            if (floorTf == null || !floorTf.gameObject.activeInHierarchy) return false;

            BoxCollider floorCol = floorTf.GetComponent<BoxCollider>();
            if (floorCol == null || !floorCol.enabled || floorCol.isTrigger) return false;

            const float SizeTolerance = 0.5f;
            float expectedWidth = GameBalanceConfig.WarehouseHalfWidth * 2f;
            float expectedDepth = GameBalanceConfig.WarehouseMaxZ - GameBalanceConfig.WarehouseMinZ;
            Vector3 floorSize = Vector3.Scale(floorCol.size, floorTf.lossyScale);
            if (Mathf.Abs(floorSize.x - expectedWidth) > SizeTolerance ||
                Mathf.Abs(floorSize.z - expectedDepth) > SizeTolerance)
            {
                return false;
            }

            Bounds floorBounds = floorCol.bounds;
            Vector3 spawn = GameBalanceConfig.PlayerSpawnPosition;
            return spawn.x >= floorBounds.min.x + 1f && spawn.x <= floorBounds.max.x - 1f
                && spawn.z >= floorBounds.min.z + 1f && spawn.z <= floorBounds.max.z - 1f;
        }

        private void Update()
        {
            if (Phase == GamePhase.Playing)
            {
                // Đếm thời gian HOÀN TOÀN ÂM THẦM trong nền — chỉ hiển thị khi người chơi mở Cửa Thoát Kho!
                if (Stats.TimerStarted && !Stats.TimerLocked)
                {
                    Stats.ElapsedSeconds += Time.deltaTime;
                }

                if (_rebootTimer > 0f)
                {
                    _rebootTimer -= Time.deltaTime;
                    if (_rebootTimer <= 0f)
                    {
                        FinishRobotReboot();
                    }
                }
            }

            if (Phase == GamePhase.Playing || Phase == GamePhase.CoreRevealedShowcase)
            {
                HandleGameplayCursorToggle();
            }
        }

        private void HandleGameplayCursorToggle()
        {
            if (IsAnyModalOpen() || (PeelMinigame != null && PeelMinigame.IsActive)) return;

            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.leftAltKey.wasPressedThisFrame || kb.rightAltKey.wasPressedThisFrame))
            {
                bool shouldLock = _isCursorFreeMode || Cursor.lockState != CursorLockMode.Locked;
                SetGameplayCursorState(shouldLock);
                if (!shouldLock)
                {
                    UnboxItEvents.RaiseToast("Đã hiện chuột — nhấn [Alt] hoặc click trong khung game để tiếp tục.", new Color(0.75f, 0.92f, 1f));
                }
                return;
            }

            Mouse mouse = Mouse.current;
            bool altHeld = kb != null && (kb.leftAltKey.isPressed || kb.rightAltKey.isPressed);
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !altHeld && Cursor.lockState != CursorLockMode.Locked && Application.isFocused)
            {
                Vector2 mousePos = mouse.position.ReadValue();
                bool insideGameViewport = mousePos.x >= 0f && mousePos.x <= Screen.width && mousePos.y >= 0f && mousePos.y <= Screen.height;
                if (insideGameViewport)
                {
                    SetGameplayCursorState(true);
                }
            }
        }

        public void ReturnToMainMenu()
        {
            Phase = GamePhase.MainMenu;
            PreviousPersonalBest = PersonalBestStorage.Load();

            if (CrateSea != null && CrateSea.ActiveCrateCount == 0)
            {
                CrateSea.BuildInitialCrateSea();
            }

            PeelMinigame?.ForceExitForHazard();
            DebugPanel?.ClosePanel();
            ConveyorBuilder?.ExitBuildMode();
            PlayerTools?.ForceReleaseCarried();
            if (PlayerFps != null)
            {
                PlayerFps.InputEnabled = false;
                PlayerFps.ResetToSpawn(GameBalanceConfig.PlayerSpawnPosition, 0f);
            }

            SetModalCursorState(true);
            Ui?.ShowMainMenu(PreviousPersonalBest);
        }

        public void StartNewRun(bool randomizedMode)
        {
            InitializeWorldIfNeeded();
            PreviousPersonalBest = PersonalBestStorage.Load();
            ClearDynamicRunObjects();

            Money = 0;
            BagScrapCount = 0;
            BagWeightKg = 0f;
            BagCashValue = 0f;
            KeyShardsFound = 0;
            HasMasterKey = false;
            _rebootTimer = 0f;
            Stats.Reset(randomizedMode);

            _upgradeLevels.Clear();
            for (int i = 0; i < GameBalanceConfig.Upgrades.Length; i++)
            {
                _upgradeLevels[GameBalanceConfig.Upgrades[i].Id] = 0;
            }

            _claimedToolLevels.Clear();
            _claimedToolLevels[ToolId.BareHands] = 1;

            MaxRobotArmor = GameBalanceConfig.RobotMaxArmorByLevel[0];
            CurrentRobotArmor = MaxRobotArmor;

            Compactor?.SetUpgradeLevel(0);
            AutoUnboxer?.SetUpgradeLevel(0);
            AutoUnboxer?.ResetMachine();
            ConveyorBuilder?.ClearAllPlacedConveyors();
            ConveyorBuilder?.SetUpgradeLevel(0);
            HelperRobots?.ClearAllRobots();
            RepairBay?.SetUpgradeLevel(0);
            RadarTower?.SetUpgradeLevel(0);
            ExitGate?.ResetGate();
            DeliveryBelt?.ClearAllDeliveries();
            ShutterGate?.ResetClosed();

            CrateSea?.BuildInitialCrateSea();
            Workbench?.RefreshSign();

            PlayerFps?.SetAgilityLevel(0);
            PlayerTools?.SelectTool(ToolId.BareHands);
            PlayerTools?.UpdateRobotArmorLed(1f);

            if (PlayerFps != null)
            {
                PlayerFps.ResetToSpawn(GameBalanceConfig.PlayerSpawnPosition, 0f);
                PlayerFps.InputEnabled = true;
            }

            Phase = GamePhase.Playing;
            Ui?.ShowGameplayHud();
            UnboxItEvents.RaiseRobotArmorChanged(CurrentRobotArmor, MaxRobotArmor);
            UnboxItEvents.RaiseKeyProgressChanged(0, GameBalanceConfig.RequiredKeyShards, false);
            SetGameplayCursorState(true);

            UnboxItEvents.RaiseToast("Bấm NÚT ĐỎ [E] ngay trước rèm sắt để mở kho hàng! Bạn phải tìm Chiếc Chìa Khóa để thoát khỏi đây...", new Color(1f, 0.88f, 0.36f));
        }

        private void ClearDynamicRunObjects()
        {
            PeelMinigame?.ForceExitForHazard();
            DebugPanel?.ClosePanel();
            ConveyorBuilder?.ExitBuildMode();
            PlayerTools?.ForceReleaseCarried();

            ScrapItem[] oldScraps = FindObjectsByType<ScrapItem>();
            for (int i = 0; i < oldScraps.Length; i++)
            {
                if (oldScraps[i] != null) Destroy(oldScraps[i].gameObject);
            }
            ScrapItem.ClearAllActive();

            PeeledWasteStrip[] oldStrips = FindObjectsByType<PeeledWasteStrip>();
            for (int i = 0; i < oldStrips.Length; i++)
            {
                if (oldStrips[i] != null) Destroy(oldStrips[i].gameObject);
            }
            PeeledWasteStrip.ClearAllActive();

            CrateSea?.ClearAll();
            DeliveryBelt?.ClearAllDeliveries();
        }

        public void NotifyFirstPlayerAction()
        {
            if (Phase == GamePhase.Playing && !Stats.TimerStarted)
            {
                // Kích hoạt đồng hồ âm thầm — KHÔNG hiển thị thông báo hay hộp đếm giờ trên màn hình!
                Stats.TimerStarted = true;
            }
        }

        // --- GIÁP ROBOT & NGUY HIỂM ---

        public void DamageRobotArmor(float amount, Vector3 knockbackImpulse, string reason)
        {
            if (Phase != GamePhase.Playing || IsRobotRebooting || amount <= 0f) return;

            CurrentRobotArmor = Mathf.Max(0f, CurrentRobotArmor - amount);
            Ui?.TriggerDamageFlash();
            UnboxItEvents.RaiseCameraTrauma(0.55f);
            UnboxItEvents.RaiseRobotArmorChanged(CurrentRobotArmor, MaxRobotArmor);
            PlayerTools?.UpdateRobotArmorLed(CurrentRobotArmor / Mathf.Max(1f, MaxRobotArmor));
            ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.RobotDamageHit, 0.95f);

            if (PlayerFps != null)
            {
                Rigidbody rb = PlayerFps.GetComponent<Rigidbody>();
                if (rb != null && knockbackImpulse.sqrMagnitude > 0.01f)
                {
                    rb.AddForce(knockbackImpulse, ForceMode.Impulse);
                }
            }

            if (CurrentRobotArmor <= 0f)
            {
                TriggerRobotShortCircuit(reason);
            }
            else if (!string.IsNullOrEmpty(reason))
            {
                UnboxItEvents.RaiseHazardAlert($"{reason} (-{Mathf.RoundToInt(amount)} Giáp! Về Trạm Sạc góc trái để hồi)", new Color(1f, 0.32f, 0.22f));
            }
        }

        public void HealRobotArmor(float amount)
        {
            if (amount <= 0f || CurrentRobotArmor >= MaxRobotArmor) return;
            CurrentRobotArmor = Mathf.Min(MaxRobotArmor, CurrentRobotArmor + amount);
            UnboxItEvents.RaiseRobotArmorChanged(CurrentRobotArmor, MaxRobotArmor);
            PlayerTools?.UpdateRobotArmorLed(CurrentRobotArmor / Mathf.Max(1f, MaxRobotArmor));
        }

        private void TriggerRobotShortCircuit(string reason)
        {
            Stats.RobotKnockouts++;
            _rebootTimer = GameBalanceConfig.RobotRebootSeconds;
            PeelMinigame?.ForceExitForHazard();
            DebugPanel?.ClosePanel();
            ConveyorBuilder?.ExitBuildMode();
            PlayerTools?.ForceReleaseCarried();
            if (PlayerFps != null) PlayerFps.InputEnabled = false;
            UnboxItEvents.RaiseHazardAlert($"ROBOT CHẬP MẠCH ({reason})! Đang khởi động lại tại Trạm Sạc...", new Color(1f, 0.20f, 0.16f));
        }

        private void FinishRobotReboot()
        {
            CurrentRobotArmor = MaxRobotArmor;
            UnboxItEvents.RaiseRobotArmorChanged(CurrentRobotArmor, MaxRobotArmor);
            PlayerTools?.UpdateRobotArmorLed(1f);

            if (PlayerFps != null)
            {
                PlayerFps.ResetToSpawn(GameBalanceConfig.RepairBayPosition + new Vector3(0f, 0.25f, 0f), 45f);
                if (!IsAnyModalOpen() && !_isCursorFreeMode)
                {
                    PlayerFps.InputEnabled = true;
                }
            }
            ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.DefuseSuccess, 0.85f);
            UnboxItEvents.RaiseToast("Robot đã phục hồi 100% Giáp tại Trạm Sạc! Toàn bộ đồ nghề vẫn được giữ nguyên.", new Color(0.45f, 1f, 0.68f));
        }

        // --- TIẾN ĐỘ CHÌA KHÓA & HOÀN THÀNH GAME ---

        public void CollectKeyShard()
        {
            KeyShardsFound = Mathf.Min(GameBalanceConfig.RequiredKeyShards, KeyShardsFound + 1);
            Stats.KeyShardsFound = KeyShardsFound;

            if (KeyShardsFound >= GameBalanceConfig.RequiredKeyShards)
            {
                HasMasterKey = true;
                ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.KeyFoundChime, 1.0f);
                UnboxItEvents.RaiseToast("TÌM THẤY CHIẾC CHÌA KHÓA VÀNG!! Hãy quay lại Cửa Thoát Kho (Phía Nam) nhấn [E] mở cửa thoát kho!", new Color(0.35f, 1f, 0.56f));
            }
            else
            {
                ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.KeyFoundChime, 0.9f);
                UnboxItEvents.RaiseToast($"Đã thu thập Mảnh Chìa Khóa Vàng ({KeyShardsFound}/{GameBalanceConfig.RequiredKeyShards})!", new Color(1f, 0.88f, 0.25f));
                CrateSea?.EnsureAtLeastOneActiveKeyCrate();
            }

            ExitGate?.RefreshVisualState(KeyShardsFound, GameBalanceConfig.RequiredKeyShards, HasMasterKey);
            UnboxItEvents.RaiseKeyProgressChanged(KeyShardsFound, GameBalanceConfig.RequiredKeyShards, HasMasterKey);
        }

        public void CompleteGameViaExitDoor()
        {
            if (Phase == GamePhase.DeliveryReceipt) return;
            Stats.TimerLocked = true;
            FinishShowcaseAndPrintReceipt();
        }

        public void FinishShowcaseAndPrintReceipt()
        {
            if (Phase == GamePhase.DeliveryReceipt) return;
            Phase = GamePhase.DeliveryReceipt;

            SpeedrunFormatter.EvaluateRank(Stats.ElapsedSeconds, out string rankCode, out string _);
            PersonalBestRecord beforePb = PreviousPersonalBest ?? PersonalBestStorage.Load();
            bool isNewPb = PersonalBestStorage.SaveIfImproved(Stats, rankCode, out PersonalBestRecord _);

            ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.ReceiptPrint, 0.9f);
            PeelMinigame?.ForceExitForHazard();
            DebugPanel?.ClosePanel();
            ConveyorBuilder?.ExitBuildMode();
            PlayerTools?.ForceReleaseCarried();
            if (PlayerFps != null) PlayerFps.InputEnabled = false;
            SetModalCursorState(true);

            Ui?.ShowDeliveryReceipt(Stats, beforePb, isNewPb, null);
        }

        // --- KINH TẾ & KHOANG CHỨA ROBOT ---

        public void AddMoney(int amount, bool notifyEvent)
        {
            if (amount <= 0) return;
            Money += amount;
            Stats.TotalMoneyEarned += amount;
            if (notifyEvent) UnboxItEvents.RaiseMoneyChanged(Money);
        }

        // --- CÔNG CỤ TEST NHANH (PLAYTEST QA [F1] / [F2]) ---

        public void DebugSetMoney(int amount)
        {
            Money = Mathf.Max(0, amount);
            UnboxItEvents.RaiseMoneyChanged(Money);
        }

        public void DebugUnlockAllToolsMax()
        {
            for (int i = 0; i < GameBalanceConfig.Upgrades.Length; i++)
            {
                UpgradeDefinition def = GameBalanceConfig.Upgrades[i];
                if (def.DeliveryMode == ShopItemDeliveryMode.ConveyorTool && def.LinkedTool != ToolId.BareHands)
                {
                    _upgradeLevels[def.Id] = def.MaxLevel;
                    _claimedToolLevels[def.LinkedTool] = def.MaxLevel;
                    UnboxItEvents.RaiseUpgradePurchased(def.Id, def.MaxLevel);
                }
            }
            PlayerTools?.SelectTool(ToolId.UtilityKnife);
            ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.UpgradeBuy, 0.85f);
            UnboxItEvents.RaiseToast("[TEST] Đã mở khóa & nâng MAX toàn bộ 6 công cụ [2..7]!", new Color(0.45f, 1f, 0.72f));
        }

        public void DebugMaxAllFixedMachines()
        {
            for (int i = 0; i < GameBalanceConfig.Upgrades.Length; i++)
            {
                UpgradeDefinition def = GameBalanceConfig.Upgrades[i];
                if (def.DeliveryMode != ShopItemDeliveryMode.ConveyorTool)
                {
                    _upgradeLevels[def.Id] = def.MaxLevel;
                    ApplyFixedOrModuleUpgrade(def.Id, def.MaxLevel);
                    UnboxItEvents.RaiseUpgradePurchased(def.Id, def.MaxLevel);
                }
            }
            ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.UpgradeBuy, 0.85f);
            UnboxItEvents.RaiseToast("[TEST] Đã lắp MAX Máy Ép, Trạm Radar Lv.3, Băng Chuyền Gom Rác, Giáp 280 & Khoang 160!", new Color(1f, 0.88f, 0.36f));
        }

        public void DebugClearAllFloorWaste()
        {
            PeeledWasteStrip[] strips = FindObjectsByType<PeeledWasteStrip>();
            for (int i = 0; i < strips.Length; i++)
            {
                if (strips[i] != null) strips[i].ConsumeAndDestroy();
            }

            UnboxingCrate[] crates = FindObjectsByType<UnboxingCrate>();
            for (int i = 0; i < crates.Length; i++)
            {
                if (crates[i] != null && crates[i].IsEmptyReadyToDiscard && !crates[i].IsMountedOnWorkbench)
                {
                    crates[i].ConsumeAndDestroyCrate();
                }
            }

            ScrapItem[] scraps = FindObjectsByType<ScrapItem>();
            for (int i = 0; i < scraps.Length; i++)
            {
                if (scraps[i] != null) scraps[i].ConsumeAndDestroy();
            }
            UnboxItEvents.RaiseToast("[TEST] Đã dọn sạch toàn bộ băng dính, vỏ hộp rỗng & phế liệu trên sàn!", new Color(0.65f, 0.95f, 1f));
        }

        public void DebugTeleportPlayer(Vector3 targetPos, float yawDeg)
        {
            PeelMinigame?.ForceExitForHazard();
            DebugPanel?.ClosePanel();
            ConveyorBuilder?.ExitBuildMode();
            PlayerTools?.ForceReleaseCarried();
            if (PlayerFps != null)
            {
                PlayerFps.ResetToSpawn(targetPos, yawDeg);
            }
        }

        public bool TryCollectScrapToBag(ScrapItem scrap)
        {
            if (scrap == null || scrap.IsConsumed) return false;
            if (BagScrapCount >= BagCapacity) return false;

            BagScrapCount++;
            BagWeightKg += scrap.WeightKg;
            BagCashValue += scrap.BaseValue * scrap.EfficiencyMultiplier;
            scrap.ConsumeAndDestroy();
            UnboxItEvents.RaiseBagChanged(BagScrapCount, BagCapacity);
            return true;
        }

        public int TotalFloorWasteCount => PeeledWasteStrip.ActiveStrips.Count + (CrateSea != null ? CrateSea.EmptyFloorBoxCount : 0);

        public int SweepNearbyWasteStrips(Vector3 center, float radius)
        {
            float rSqr = radius * radius;
            int collected = 0;
            for (int i = PeeledWasteStrip.ActiveStrips.Count - 1; i >= 0; i--)
            {
                PeeledWasteStrip strip = PeeledWasteStrip.ActiveStrips[i];
                if (strip == null || strip.IsConsumed || !strip.CanInteract()) continue;
                if ((strip.transform.position - center).sqrMagnitude > rSqr) continue;
                if (BagScrapCount >= BagCapacity) break;

                BagScrapCount++;
                BagWeightKg += strip.WeightKg;
                BagCashValue += strip.CashValue;
                strip.ConsumeAndDestroy();
                collected++;
            }
            if (collected > 0)
            {
                UnboxItEvents.RaiseBagChanged(BagScrapCount, BagCapacity);
            }
            return collected;
        }

        public bool TryCollectDirectLootToBag(int cashValue, float weightKg)
        {
            if (BagScrapCount >= BagCapacity) return false;

            BagScrapCount++;
            BagWeightKg += Mathf.Max(0.5f, weightKg);
            BagCashValue += Mathf.Max(1, cashValue);
            UnboxItEvents.RaiseBagChanged(BagScrapCount, BagCapacity);
            return true;
        }

        public int DumpBagIntoCompactor(ScrapCompactor compactor)
        {
            if (compactor == null || BagScrapCount <= 0) return 0;

            int count = BagScrapCount;
            compactor.FeedFromBatch(BagScrapCount, BagWeightKg, BagCashValue);
            BagScrapCount = 0;
            BagWeightKg = 0f;
            BagCashValue = 0f;
            UnboxItEvents.RaiseBagChanged(BagScrapCount, BagCapacity);
            return count;
        }

        // --- CỬA HÀNG: GIAO CÔNG CỤ QUA BĂNG CHUYỀN & LẮP CỖ MÁY CỐ ĐỊNH ---

        public int GetUpgradeLevel(UpgradeId id)
        {
            return _upgradeLevels.TryGetValue(id, out int lvl) ? lvl : 0;
        }

        public bool IsToolUnlocked(ToolId tool)
        {
            if (tool == ToolId.BareHands) return true;
            return _claimedToolLevels.TryGetValue(tool, out int lvl) && lvl > 0;
        }

        public int GetToolLevel(ToolId tool)
        {
            if (tool == ToolId.BareHands) return 1;
            return _claimedToolLevels.TryGetValue(tool, out int lvl) ? Mathf.Max(1, lvl) : 1;
        }

        public bool TryBuyUpgrade(UpgradeId id)
        {
            UpgradeDefinition def = GameBalanceConfig.GetUpgradeDefinition(id);
            int curLvl = GetUpgradeLevel(id);
            if (curLvl >= def.MaxLevel) return false;

            int cost = def.LevelCosts[curLvl];
            if (Money < cost)
            {
                UnboxItEvents.RaiseToast($"Chưa đủ tiền! Cần ${cost} (hiện có ${Money}).", new Color(1f, 0.45f, 0.35f));
                return false;
            }

            Money -= cost;
            Stats.TotalMoneySpent += cost;
            int nextLvl = curLvl + 1;
            _upgradeLevels[id] = nextLvl;

            ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.UpgradeBuy, 0.85f);
            UnboxItEvents.RaiseMoneyChanged(Money);
            UnboxItEvents.RaiseUpgradePurchased(id, nextLvl);

            if (def.DeliveryMode == ShopItemDeliveryMode.ConveyorTool && def.LinkedTool != ToolId.BareHands)
            {
                // Đóng bảng mua ngay để người chơi tận mắt xem món đồ thật chạy ra từ Băng Chuyền Giao Hàng!
                CloseUpgradeShop();
                DeliveryBelt?.DispatchToolDelivery(def.LinkedTool, nextLvl, def.DisplayName);
                UnboxItEvents.RaiseToast($"ĐÃ MUA {def.DisplayName}! Nhìn sang Băng Chuyền Giao Hàng bên cạnh để nhặt [E]!", new Color(0.45f, 1f, 0.68f));
            }
            else
            {
                ApplyFixedOrModuleUpgrade(id, nextLvl);
                UnboxItEvents.RaiseToast($"Đã lắp đặt cố định: {def.DisplayName} — {def.LevelLabels[nextLvl - 1]}!", new Color(1f, 0.88f, 0.36f));
            }
            return true;
        }

        public void ClaimDeliveredTool(ToolId tool, int level, string displayName)
        {
            int cur = _claimedToolLevels.TryGetValue(tool, out int existing) ? existing : 0;
            _claimedToolLevels[tool] = Mathf.Max(cur, level);
            PlayerTools?.SelectTool(tool);
            ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.DefuseSuccess, 0.85f);
            UnboxItEvents.RaiseToast($"Đã lắp lên Tay Robot: {displayName} (Lv.{_claimedToolLevels[tool]})!", new Color(0.42f, 1f, 0.72f));
        }

        private void ApplyFixedOrModuleUpgrade(UpgradeId id, int newLevel)
        {
            switch (id)
            {
                case UpgradeId.CompactorUpgrade:
                    Compactor?.SetUpgradeLevel(newLevel);
                    break;
                case UpgradeId.AutoUnboxerStation:
                    AutoUnboxer?.SetUpgradeLevel(newLevel);
                    break;
                case UpgradeId.ConveyorBelt:
                    ConveyorBuilder?.SetUpgradeLevel(newLevel);
                    UnboxItEvents.RaiseToast($"Đã mở khóa {GameBalanceConfig.ConveyorQuotaByLevel[newLevel]} đoạn Băng Chuyền Tự Đặt! Nhấn phím [G] để tự đặt đường dẫn vào Máy Ép / Máy Bóc!", new Color(0.45f, 0.96f, 1f));
                    break;
                case UpgradeId.CarrierHelperBot:
                    HelperRobots?.SetCarrierLevel(newLevel);
                    break;
                case UpgradeId.UnboxerHelperBot:
                    HelperRobots?.SetUnboxerLevel(newLevel);
                    break;
                case UpgradeId.KeyRadarStation:
                    RadarTower?.SetUpgradeLevel(newLevel);
                    break;
                case UpgradeId.RobotArmorStation:
                    RepairBay?.SetUpgradeLevel(newLevel);
                    MaxRobotArmor = GameBalanceConfig.RobotMaxArmorByLevel[Mathf.Clamp(newLevel, 0, GameBalanceConfig.RobotMaxArmorByLevel.Length - 1)];
                    CurrentRobotArmor = MaxRobotArmor;
                    UnboxItEvents.RaiseRobotArmorChanged(CurrentRobotArmor, MaxRobotArmor);
                    PlayerTools?.UpdateRobotArmorLed(1f);
                    break;
                case UpgradeId.ScrapBagCapacity:
                    UnboxItEvents.RaiseBagChanged(BagScrapCount, BagCapacity);
                    break;
            }
        }

        // --- Legacy compatibility shims (giữ nguyên cho file cũ không lỗi biên dịch) ---
        public float RecordLayerSplit(int slotIndex, LayerType layerType) => Stats.ElapsedSeconds;
        public void NotifyCoreVaultOpened() => CompleteGameViaExitDoor();
        public void ToggleSpeedrunTimerVisibility() { }
        public void ApplyWeakpointLampState(bool lampOn, int lampLevel) { }
        public void TryCycleElectricLift() { }
        public int RefundOptionalUpgrades() => 0;

        // --- ĐIỀU KHIỂN UI & CON TRỎ ---

        public void ToggleUpgradeShopHotkey()
        {
            if (Phase != GamePhase.Playing && Phase != GamePhase.CoreRevealedShowcase) return;
            if (Ui != null && Ui.IsShopOpen) CloseUpgradeShop();
            else OpenUpgradeShop();
        }

        public void OpenUpgradeShop()
        {
            if (Phase != GamePhase.Playing && Phase != GamePhase.CoreRevealedShowcase) return;
            ConveyorBuilder?.ExitBuildMode();
            Ui?.OpenShop();
            SetModalCursorState(true);
        }

        public void CloseUpgradeShop()
        {
            Ui?.CloseShop();
            if (Phase == GamePhase.Playing || Phase == GamePhase.CoreRevealedShowcase)
            {
                SetGameplayCursorState(true);
            }
        }

        public void HandleEscapeKey()
        {
            if (DebugPanel != null && DebugPanel.IsOpen)
            {
                DebugPanel.ClosePanel();
                return;
            }
            if (ConveyorBuilder != null && ConveyorBuilder.IsBuildModeActive)
            {
                ConveyorBuilder.ExitBuildMode();
                return;
            }
            if (Ui != null && Ui.IsNoteOpen)
            {
                Ui.CloseNoteModal();
                return;
            }
            if (Ui != null && Ui.IsShopOpen)
            {
                CloseUpgradeShop();
                return;
            }
            if (Phase == GamePhase.Playing || Phase == GamePhase.CoreRevealedShowcase)
            {
                SetGameplayCursorState(false);
            }
        }

        public bool IsAnyModalOpen()
        {
            return (Ui != null && (Ui.IsShopOpen || Ui.IsNoteOpen))
                || (DebugPanel != null && DebugPanel.IsOpen);
        }

        public void SetModalCursorState(bool openModal)
        {
            _isCursorFreeMode = false;
            if (PlayerFps != null) PlayerFps.InputEnabled = !openModal && (Phase == GamePhase.Playing || Phase == GamePhase.CoreRevealedShowcase);
            Cursor.lockState = openModal ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = openModal;
        }

        public void SetGameplayCursorState(bool locked)
        {
            _isCursorFreeMode = !locked;
            if (PlayerFps != null) PlayerFps.InputEnabled = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
