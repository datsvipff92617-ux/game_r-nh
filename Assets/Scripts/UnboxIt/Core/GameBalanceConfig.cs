using System;
using UnityEngine;

namespace UnboxIt
{
    [Serializable]
    public struct UpgradeDefinition
    {
        public UpgradeId Id;
        public UpgradeBranch Branch;
        public ShopItemDeliveryMode DeliveryMode;
        public ToolId LinkedTool;
        public string DisplayName;
        public string SpecialEffectTag;
        public string Description;
        public int[] LevelCosts;
        public string[] LevelLabels;
        public int RequiredForLayerSlot;

        public int MaxLevel => LevelCosts != null ? LevelCosts.Length : 0;
    }

    [Serializable]
    public struct LayerSpec
    {
        public LayerType Type;
        public string DisplayName;
        public float HalfWidthX;
        public float HalfDepthZ;
        public float HeightY;
        public float BasePieceHp;
        public float PieceWeightKg;
        public float BaseScrapValue;
        public float AutoClearThreshold;
    }

    /// <summary>
    /// Toàn bộ thông số cân bằng cho UNBOX IT! — Kho Hàng Vô Tận (Robot Khui Thùng, Nguy Hiểm, Băng Chuyền Giao Hàng & Tìm Chìa Khóa).
    /// Zero Magic Numbers: mọi kích thước, sát thương, thời gian bẫy, giá bán và nâng cấp đều định nghĩa tập trung tại đây.
    /// </summary>
    public static class GameBalanceConfig
    {
        // --- Không gian nhà kho siêu đại chứa trọn biển 120.000 hộp hàng (112m x 135m x 18m) ---
        public const float WarehouseHalfWidth = 56.0f;
        public const float WarehouseHalfDepth = 23.0f; // Biên phía Nam (giữ tương thích)
        public const float WarehouseMinZ = -23.0f;
        public const float WarehouseMaxZ = 112.0f;
        public const float WarehouseHeight = 18.0f;
        public const float PalletHeight = 0.28f;

        // --- Biển 120.000 hộp hàng phía sau (100 cột × 100 hàng sâu × 12 tầng = 120,000 hộp!) ---
        public const int MegaSeaCols = 100;
        public const int MegaSeaRows = 100;
        public const int MegaSeaTiers = 12;
        public const float MegaSeaCellWidth = 1.00f;
        public const float MegaSeaCellDepth = 1.00f;
        public const float MegaSeaCellHeight = 0.84f;
        public const float MegaSeaStartZ = 4.5f;
        public const int MaxLivePhysicsCrates = 140;

        // --- Vị trí cố định các khu vực tương tác trong kho ---
        public static readonly Vector3 PackageCenterBase = new Vector3(0f, 0f, 3.2f);
        public static readonly Vector3 CrateSeaCenter = new Vector3(0f, 0f, 5.2f);
        public static readonly Vector3 ShutterGatePosition = new Vector3(0f, 0f, 3.65f);
        public static readonly Vector3 ShutterButtonPosition = new Vector3(3.8f, 0f, 1.85f);
        public static readonly Vector3 WorkbenchPosition = new Vector3(0f, 0f, -3.2f);
        public static readonly Vector3 AutoUnboxerPosition = new Vector3(-6.4f, 0f, -2.6f);
        public static readonly Vector3 HelperBotDockPosition = new Vector3(6.8f, 0f, -3.5f);
        public static readonly Vector3 CompactorPosition = new Vector3(-13.2f, 0f, -1.5f);
        public static readonly Vector3 UpgradeStationPosition = new Vector3(13.0f, 0f, -1.5f);
        public static readonly Vector3 DeliveryConveyorOrigin = new Vector3(13.0f, 0f, -6.5f);
        public static readonly Vector3 RepairBayPosition = new Vector3(-11.5f, 0f, -13.0f);
        public static readonly Vector3 RadarTowerPosition = new Vector3(11.5f, 0f, -13.0f);
        public static readonly Vector3 ExitDoorPosition = new Vector3(0f, 0f, -22.55f);
        public static readonly Vector3 PlayerSpawnPosition = new Vector3(0f, 0.05f, -7.0f);

        // --- Thông số Máy Tự Động Bóc, Băng Chuyền Tự Đặt & Robot Trợ Lý ---
        public static readonly float[] AutoUnboxerCycleByLevel = { 0f, 2.3f, 1.45f, 0.80f };
        public static readonly int[] ConveyorQuotaByLevel = { 0, 10, 22, 42 };
        public static readonly float[] PlaceableConveyorSpeedByLevel = { 0f, 4.6f, 6.8f, 9.6f };
        public static readonly float[] HelperBotSpeedByLevel = { 0f, 5.2f, 6.8f, 8.8f };
        public static readonly float[] UnboxerBotPeelTimeByLevel = { 0f, 3.0f, 2.0f, 1.25f };

        // --- Biển thùng hàng vô tận & Săn 1 Chiếc Chìa Khóa Vàng duy nhất ---
        public const int RequiredKeyShards = 1;
        public const int TargetActiveCrateCount = 48;
        public const int ReplenishTriggerCount = 38;
        public const float CrateSeaHalfWidth = 7.4f;
        public const float CrateSeaHalfDepth = 6.2f;
        public const float CrateDropChuteHeight = 9.2f;

        // --- Hệ thống Robot & Nguy Hiểm (Bẫy Nổ, Rò Điện, Quái Thùng Mimic) ---
        public static readonly float[] RobotMaxArmorByLevel = { 100f, 150f, 210f, 280f };
        public const float RepairBayHealPerSecond = 34f;
        public const float RepairBayRadius = 3.6f;
        public const float RobotRebootSeconds = 2.0f;

        public const float BombFuseDurationSeconds = 3.2f;
        public const float BombExplosionRadius = 5.6f;
        public const float BombMaxArmorDamage = 48f;
        public const float BombKnockbackImpulse = 10.5f;
        public const float BombDefuseRewardMultiplier = 3.0f;

        public const float ElectricShockDamage = 22f;
        public const float ElectricShockRadius = 3.2f;

        public const float MimicBaseHealth = 85f;
        public const float MimicMoveSpeed = 4.6f;
        public const float MimicAttackDamage = 20f;
        public const float MimicAttackCooldown = 1.15f;
        public const int MimicBountyCash = 140;
        public const float MimicStunDuration = 1.6f;

        // --- Công cụ đặc thù (X-Quang, Găng Từ Tính, EMP, Dao, Xà Beng, Plasma) ---
        public const float XRayScanRange = 13.5f;
        public const float XRayScanConeDot = 0.88f;
        public const float XRayHighlightDuration = 14.0f;

        public const float MagnetRange = 11.5f;
        public const float MagnetPullForce = 32f;
        public const float MagnetScrapPullRadius = 4.2f;
        public const float MagnetThrowImpulse = 16.5f;

        public const float EmpBlastRadius = 9.5f;
        public const float EmpBlastCooldown = 1.35f;

        // --- Thông số nhân vật Robot FPS (tầm mắt Robot cao 2.05m nhìn thoải mái xuống Bàn Khui & Chồng Thùng) ---
        public const float BaseWalkSpeed = 6.6f;
        public const float SprintSpeedMultiplier = 1.50f;
        public const float AgilitySpeedBonusPerLevel = 0.14f;
        public const float JumpVelocity = 6.2f;
        public const float PlayerEyeHeightStanding = 2.05f;
        public const float PlayerEyeHeightCrouching = 1.32f;
        public const float MouseSensitivity = 0.14f;
        public const float InteractionReach = 4.8f;
        public const float ToolReach = 4.4f;

        // --- Giới hạn bừa bộn băng dính & vỏ hộp quanh khu làm việc (buộc dọn vào Máy Phân Hủy!) ---
        public const int WasteClutterWarningThreshold = 14;
        public const int WasteClutterSlowdownThreshold = 24;
        public const int MaxActiveWasteStripsOnFloor = 70;
        public const float WasteSweepPickupRadius = 1.85f;

        // --- PD Spring Carry Controller ---
        public const float CarryHoldDistance = 2.38f;
        public const float CarrySpringStrength = 440f;
        public const float CarryDamping = 26f;
        public const float CarryBreakDistance = 4.6f;
        public const float CarryThrowImpulse = 12.4f;

        // --- Hiệu năng vật lý phế liệu ---
        public const int MaxActiveScrapRigidbodies = 96;
        public const int BaseBagCapacity = 12;
        public static readonly int[] BagCapacityByLevel = { 12, 26, 52, 95, 160 };

        // --- Thưởng hiệu suất & độ bền lưỡi dao ---
        public const float WeakpointDamageMultiplier = 2.1f;
        public const float BaseWeakpointEfficiencyBonus = 0.50f;
        public const float LampLv1WeakpointEfficiencyBonus = 0.80f;
        public const float LampLv2WeakpointEfficiencyBonus = 1.15f;
        public const float LampLv3WeakpointEfficiencyBonus = 1.60f;
        public const float CleanToolBonus = 0.25f;

        public const float KnifeLv1MaxDurability = 40f;
        public const float KnifeLv2MaxDurability = 85f;
        public const float KnifeLv3MaxDurability = 160f;
        public const float KnifeLv4MaxDurability = 280f;
        public const float KnifeLv5MaxDurability = 460f;
        public const float KnifeBladeReplaceDuration = 0.45f;

        // --- Cỗ Máy Ép Phế Liệu Công Nghiệp (vị trí cố định) ---
        public static readonly int[] CompactorCapacityByLevel = { 18, 40, 80, 150 };
        public static readonly float[] CompactorCycleTimeByLevel = { 2.2f, 1.55f, 1.05f, 0.65f };
        public static readonly float[] CompactorValueBonusByLevel = { 1.0f, 1.25f, 1.55f, 1.90f };

        // --- Legacy arrays kept for compatibility with untouched legacy scripts ---
        public static readonly float[] VacuumRangeByLevel = { 0f, 6.5f, 9.0f, 12.0f, 15.5f };
        public static readonly float[] VacuumForceByLevel = { 0f, 24f, 36f, 52f, 70f };
        public static readonly float[] VacuumRadiusByLevel = { 0f, 2.0f, 2.8f, 3.8f, 5.0f };
        public static readonly float[] ConveyorSpeedByLevel = { 0f, 4.8f, 7.6f, 11.2f };
        public static readonly float[] RobotMoveSpeedByLevel = { 0f, 5.5f, 7.2f, 9.2f, 11.5f };
        public static readonly int[] RobotCarryCapByLevel = { 0, 6, 10, 16, 24 };
        public const float LiftMinHeight = 0.24f;
        public const float LiftMaxHeight = 11.10f;
        public const float LiftBaseMoveSpeed = 3.6f;
        public const float LiftTurboMoveSpeed = 7.0f;
        public const float CoreShowcaseDurationSeconds = 5.0f;
        public const float CoreReactionMinInterval = 22f;
        public const float CoreReactionMaxInterval = 38f;

        // --- Xếp hạng cuối game (chỉ hiện sau khi mở Cửa Thoát bằng Chìa Khóa!) ---
        public const float RankSPlusMaxSeconds = 480f;  // <= 8 phút
        public const float RankAMaxSeconds = 900f;      // <= 15 phút
        public const float RankBMaxSeconds = 1500f;     // <= 25 phút
        public const float SpeedChallengeGoalSeconds = 600f;

        // --- Legacy LayerSpecs (giữ nguyên cho tương thích file cũ) ---
        public static readonly LayerSpec[] LayerSpecs =
        {
            new LayerSpec { Type = LayerType.Soft, DisplayName = "Thùng Carton", HalfWidthX = 2f, HalfDepthZ = 2f, HeightY = 2f, BasePieceHp = 60f, PieceWeightKg = 2f, BaseScrapValue = 16f, AutoClearThreshold = 0.94f },
            new LayerSpec { Type = LayerType.Cushion, DisplayName = "Thùng Dễ Vỡ", HalfWidthX = 2f, HalfDepthZ = 2f, HeightY = 2f, BasePieceHp = 90f, PieceWeightKg = 2f, BaseScrapValue = 30f, AutoClearThreshold = 0.94f },
            new LayerSpec { Type = LayerType.Hard, DisplayName = "Kiện Gỗ", HalfWidthX = 2f, HalfDepthZ = 2f, HeightY = 2f, BasePieceHp = 150f, PieceWeightKg = 4f, BaseScrapValue = 55f, AutoClearThreshold = 0.94f },
            new LayerSpec { Type = LayerType.Industrial, DisplayName = "Hòm Thép", HalfWidthX = 2f, HalfDepthZ = 2f, HeightY = 2f, BasePieceHp = 220f, PieceWeightKg = 6f, BaseScrapValue = 110f, AutoClearThreshold = 0.94f },
            new LayerSpec { Type = LayerType.CoreMystery, DisplayName = "Hòm Chìa Khóa", HalfWidthX = 2f, HalfDepthZ = 2f, HeightY = 2f, BasePieceHp = 250f, PieceWeightKg = 5f, BaseScrapValue = 180f, AutoClearThreshold = 0.96f }
        };

        public static LayerSpec GetLayerSpec(LayerType type) => LayerSpecs[(int)type];

        /// <summary>
        /// Danh mục Cửa Hàng mới:
        /// - Công cụ cầm tay (ConveyorTool): mua xong chạy thật từ băng chuyền giao hàng tới khay nhận, mỗi món có CƠ CHẾ CHƠI RIÊNG BIỆT.
        /// - Cỗ máy kho (FixedMachine): đặt cố định tại vị trí quy hoạch sẵn, không di chuyển được.
        /// </summary>
        public static readonly UpgradeDefinition[] Upgrades =
        {
            // === CÔNG CỤ CẦM TAY (GIAO TẬN NƠI QUA BĂNG CHUYỀN — MỖI MÓN CÓ CƠ CHẾ BÓC HỘP KHÁC BIỆT HOÀN TOÀN!) ===
            new UpgradeDefinition
            {
                Id = UpgradeId.KnifeUpgrade,
                Branch = UpgradeBranch.BranchA_ManualSpeed,
                DeliveryMode = ShopItemDeliveryMode.ConveyorTool,
                LinkedTool = ToolId.UtilityKnife,
                DisplayName = "Dao Rọc Công Nghiệp [Phím 2]",
                SpecialEffectTag = "RỌC 1 ĐƯỜNG SIÊU MƯỢT (x6 TỐC ĐỘ) • THƯỞNG x1.5-2.0 TIỀN",
                Description = "Giao qua băng chuyền! Bỏ qua bước cậy mép 3 lần của tay không — giữ chuột lướt lưỡi dao 1 đường ngọt xớt (nhanh gấp 6-10x, không đứt băng dính) và tăng thưởng +50% đến +100% giá trị đồ bên trong!",
                LevelCosts = new[] { 35, 110, 260 },
                LevelLabels = new[] { "Dao Hợp Kim (x1.5 tiền)", "Dao Carbon (x1.75 tiền)", "Dao Titan (x2.0 tiền)" },
                RequiredForLayerSlot = 0
            },
            new UpgradeDefinition
            {
                Id = UpgradeId.XRayScannerTool,
                Branch = UpgradeBranch.BranchA_ManualSpeed,
                DeliveryMode = ShopItemDeliveryMode.ConveyorTool,
                LinkedTool = ToolId.XRayScanner,
                DisplayName = "Máy Quét X-Quang Cầm Tay [Phím 3]",
                SpecialEffectTag = "SOI XUYÊN 120K HỘP & ĐỌC RUỘT HỘP TRÊN BÀN",
                Description = "Giao qua băng chuyền! Ngoài kho: quét xuyên biển 120.000 hộp tô ĐỎ thùng Bom/Quái và VÀNG RỰC thùng giấu Chìa Khóa Vàng! Trên Bàn Khui: hiện thẳng đồ bên trong trước khi bóc để né sạch bẫy!",
                LevelCosts = new[] { 85, 220, 480 },
                LevelLabels = new[] { "X-Quang Cơ Bản", "X-Quang Tầm Rộng", "X-Quang Đa Phổ" },
                RequiredForLayerSlot = 0
            },
            new UpgradeDefinition
            {
                Id = UpgradeId.CrowbarUpgrade,
                Branch = UpgradeBranch.BranchA_ManualSpeed,
                DeliveryMode = ShopItemDeliveryMode.ConveyorTool,
                LinkedTool = ToolId.CrowbarAndCutters,
                DisplayName = "Xà Beng Trợ Lực [Phím 4]",
                SpecialEffectTag = "NẠY 1 CLICK BẬT TUNG NẮP KHÔNG CẦN LỘT • ĐẬP QUÁI",
                Description = "Giao qua băng chuyền! Trên bàn: bấm 1 phát nạy bật tung nắp tức thì không cần kéo băng dính (cực mạnh với thùng dày/gỗ/sắt; lưu ý hộp Dễ Vỡ bị giảm -25% tiền nếu nạy thô)! Ngoài kho: đập choáng Quái Thùng!",
                LevelCosts = new[] { 160, 380, 760 },
                LevelLabels = new[] { "Xà Beng Thép", "Xà Beng Thủy Lực", "Xà Beng Xung Lực" },
                RequiredForLayerSlot = -1
            },
            new UpgradeDefinition
            {
                Id = UpgradeId.MagnetGauntletTool,
                Branch = UpgradeBranch.BranchA_ManualSpeed,
                DeliveryMode = ShopItemDeliveryMode.ConveyorTool,
                LinkedTool = ToolId.MagnetGauntlet,
                DisplayName = "Găng Từ Tính Đa Năng [Phím 5]",
                SpecialEffectTag = "TỰ HÚT ĐỒ & TỰ PHÓNG VỎ RỖNG SANG MÁY ÉP • KÉO HỘP TỪ XA",
                Description = "Giao qua băng chuyền! Trên bàn: tự lột nhanh bằng lực từ, tự động hút món đồ vào khoang & tự phóng vỏ hộp rỗng bay thẳng vào phễu Máy Ép! Ngoài kho: kéo sập tháp hộp từ xa 12m & ném Bom ra xa!",
                LevelCosts = new[] { 240, 520, 980 },
                LevelLabels = new[] { "Từ Trường Cấp 1", "Nam Châm Điện Đôi", "Siêu Găng Hấp Dẫn" },
                RequiredForLayerSlot = -1
            },
            new UpgradeDefinition
            {
                Id = UpgradeId.IndustrialKitUpgrade,
                Branch = UpgradeBranch.BranchA_ManualSpeed,
                DeliveryMode = ShopItemDeliveryMode.ConveyorTool,
                LinkedTool = ToolId.AngleGrinderAndTorch,
                DisplayName = "Máy Cắt Plasma & Gỡ Kíp [Phím 6]",
                SpecialEffectTag = "ĐỐT SẠCH KHÔNG RÁC SÀN • TỰ GỠ BOM THƯỞNG x3 TIỀN",
                Description = "Giao qua băng chuyền! Tia Plasma cắt bốc hơi sạch mọi băng dính & khóa sắt trong 0.2s (ZERO rác rơi sàn!), đồng thời TỰ ĐỘNG GỠ KÍP BOM ngay trên bàn biến bẫy nổ thành x3 tiền thưởng!",
                LevelCosts = new[] { 380, 780, 1450 },
                LevelLabels = new[] { "Plasma Cấp 1", "Plasma Cao Áp", "Lưỡi Plasma Hồ Quang" },
                RequiredForLayerSlot = -1
            },
            new UpgradeDefinition
            {
                Id = UpgradeId.EmpCannonTool,
                Branch = UpgradeBranch.BranchA_ManualSpeed,
                DeliveryMode = ShopItemDeliveryMode.ConveyorTool,
                LinkedTool = ToolId.EmpCannon,
                DisplayName = "Súng Xung Điện EMP [Phím 7]",
                SpecialEffectTag = "XẢ AN TOÀN BẪY ĐIỆN & QUÁI TRÊN BÀN (+$100) • SÓNG EMP RỘNG",
                Description = "Giao qua băng chuyền! Trên bàn: bắn 1 xung EMP vô hiệu hóa sẵn Rò Điện & Quái Mimic ẩn trong hộp trước khi bật nắp (+$100 thưởng lõi điện)! Ngoài kho: tiêu diệt Quái & xả điện diện rộng!",
                LevelCosts = new[] { 460, 920 },
                LevelLabels = new[] { "Xung EMP Chuẩn", "Xung EMP Siêu Tụ" },
                RequiredForLayerSlot = -1
            },

            // === CỖ MÁY & TRẠM ĐẶT CỐ ĐỊNH TRONG KHO (KHÔNG DI CHUYỂN ĐƯỢC) ===
            new UpgradeDefinition
            {
                Id = UpgradeId.CompactorUpgrade,
                Branch = UpgradeBranch.BranchB_WarehouseAutomation,
                DeliveryMode = ShopItemDeliveryMode.FixedMachine,
                LinkedTool = ToolId.BareHands,
                DisplayName = "Nâng Cấp Cỗ Máy Ép Thủy Lực (Cố Định)",
                SpecialEffectTag = "CỐ ĐỊNH BÊN TRÁI • TĂNG GIÁ BÁN +90% & ÉP CỰC NHANH",
                Description = "Nâng cấp cố định ngay tại bệ Máy Ép bên trái kho: tăng công suất trục nghiền đôi, rút ngắn chu kỳ ép xuống 0.65s và tăng hệ số tiền bán phế liệu & cổ vật.",
                LevelCosts = new[] { 120, 320, 740 },
                LevelLabels = new[] { "Trục Nghiền Tăng Áp (+25%)", "Buồng Ép Công Nghiệp (+55%)", "Siêu Máy Ép 1987 (+90%)" },
                RequiredForLayerSlot = -1
            },
            new UpgradeDefinition
            {
                Id = UpgradeId.KeyRadarStation,
                Branch = UpgradeBranch.Utility,
                DeliveryMode = ShopItemDeliveryMode.FixedMachine,
                LinkedTool = ToolId.BareHands,
                DisplayName = "Trạm Radar Dò Chìa Khóa (Cố Định)",
                SpecialEffectTag = "CỐ ĐỊNH GÓC PHẢI • ĐỊNH VỊ THÙNG GIẤU CHÌA KHÓA",
                Description = "Lắp đặt cố định tại bệ Radar góc phải: chảo thu phát sóng quay liên tục, phát cột sáng định vị & báo khoảng cách chính xác tới thùng chứa Mảnh Chìa Khóa gần nhất!",
                LevelCosts = new[] { 180, 440, 880 },
                LevelLabels = new[] { "Radar Báo Khoảng Cách", "Radar Chiếu Tia Dẫn Đường", "Radar Khóa Mục Tiêu Xuyên Thùng" },
                RequiredForLayerSlot = -1
            },
            new UpgradeDefinition
            {
                Id = UpgradeId.AutoUnboxerStation,
                Branch = UpgradeBranch.BranchB_WarehouseAutomation,
                DeliveryMode = ShopItemDeliveryMode.FixedMachine,
                LinkedTool = ToolId.BareHands,
                DisplayName = "Máy Tự Động Bóc Vỏ Hộp (Cố Định)",
                SpecialEffectTag = "CỐ ĐỊNH BÊN TRÁI BÀN • THẢ HỘP VÀO TỰ BÓC & BÁO CHÌA KHÓA!",
                Description = "Lắp đặt cố định ngay bên trái Bàn Khui! Cứ ném hộp hoặc dẫn Băng Chuyền / Robot đưa hộp vào cửa nạp — máy tự cắt băng dính, thu tiền đồ bên trong, đẩy vỏ rỗng sang phía Máy Ép và HÚ CÒI SÁNG VÀNG nếu bóc trúng Chìa Khóa!",
                LevelCosts = new[] { 200, 480, 960 },
                LevelLabels = new[] { "Máy Bóc Tự Động (2.3s/hộp)", "Máy Bóc Chống Bẫy (1.45s)", "Siêu Máy Bóc Laser (0.8s)" },
                RequiredForLayerSlot = -1
            },
            new UpgradeDefinition
            {
                Id = UpgradeId.ConveyorBelt,
                Branch = UpgradeBranch.BranchB_WarehouseAutomation,
                DeliveryMode = ShopItemDeliveryMode.FixedMachine,
                LinkedTool = ToolId.BareHands,
                DisplayName = "Băng Chuyền Tự Đặt [Phím G]",
                SpecialEffectTag = "BẤM [G] ĐỂ TỰ ĐẶT, [R] XOAY, [T] DỐC • KÉO HỘP & RÁC VÀO MÁY!",
                Description = "Mở khóa chế độ xây dựng Băng Chuyền Tự Do [Phím G]! Tự nối đường bằng phẳng & đoạn dốc từ đống 120K hộp → Máy Tự Động Bóc → Phễu Máy Ép Thủy Lực theo đúng ý bạn! Chuột Phải để tháo lắp lại miễn phí.",
                LevelCosts = new[] { 120, 300, 660 },
                LevelLabels = new[] { "10 Đoạn Băng Chuyền (Tốc 4.6)", "22 Đoạn Băng Chuyền (Tốc 6.8)", "42 Đoạn Băng Chuyền Siêu Tốc" },
                RequiredForLayerSlot = -1
            },
            new UpgradeDefinition
            {
                Id = UpgradeId.CarrierHelperBot,
                Branch = UpgradeBranch.BranchB_WarehouseAutomation,
                DeliveryMode = ShopItemDeliveryMode.FixedMachine,
                LinkedTool = ToolId.BareHands,
                DisplayName = "Robot Bốc Vác Tự Động (1→3 Con)",
                SpecialEffectTag = "TỰ RÚT HỘP TỪ 120K → CHỞ VÀO MÁY BÓC / BĂNG CHUYỀN & DỌN RÁC",
                Description = "Triệu hồi đội Robot xe nâng tự hành: tự chạy ra đống 120.000 hộp rút hộp (làm đổ cả chồng thật!), chở thẳng vào Máy Tự Động Bóc hoặc Băng Chuyền bạn đặt, và tự dọn rác/vỏ rỗng sang Máy Ép!",
                LevelCosts = new[] { 260, 560, 1080 },
                LevelLabels = new[] { "1 Robot Bốc Vác", "2 Robot Bốc Vác (Chạy nhanh)", "3 Robot Bốc Vác Siêu Tốc" },
                RequiredForLayerSlot = -1
            },
            new UpgradeDefinition
            {
                Id = UpgradeId.UnboxerHelperBot,
                Branch = UpgradeBranch.BranchB_WarehouseAutomation,
                DeliveryMode = ShopItemDeliveryMode.FixedMachine,
                LinkedTool = ToolId.BareHands,
                DisplayName = "Robot Bóc Hộp Săn Chìa Khóa (1→3 Con)",
                SpecialEffectTag = "TỰ ĐỘNG BÓC HỘP TRONG 120K HỘP & HÚ CÒI KHI THẤY CHÌA KHÓA!",
                Description = "Triệu hồi đội Robot thợ khui chuyên nghiệp: tự chạy ra đống 120.000 hộp, rút hộp & dùng tia cắt tự bóc hộ bạn kiếm tiền liên tục! Hễ bóc trúng CHIẾC CHÌA KHÓA VÀNG sẽ bắn cột sáng vàng & gọi bạn tới lấy ngay!",
                LevelCosts = new[] { 340, 740, 1400 },
                LevelLabels = new[] { "1 Robot Bóc Hộ (3.0s/hộp)", "2 Robot Bóc Hộ (2.0s/hộp)", "3 Robot Bóc Siêu Tốc (1.25s)" },
                RequiredForLayerSlot = -1
            },
            new UpgradeDefinition
            {
                Id = UpgradeId.RobotArmorStation,
                Branch = UpgradeBranch.Utility,
                DeliveryMode = ShopItemDeliveryMode.FixedMachine,
                LinkedTool = ToolId.BareHands,
                DisplayName = "Trạm Giáp & Sạc Pin Robot (Cố Định)",
                SpecialEffectTag = "CỐ ĐỊNH GÓC TRÁI • TĂNG GIÁP TỐI ĐA LÊN 280",
                Description = "Nâng cấp cố định tại Trạm Sạc bên trái cửa kho: gia cố khung giáp Robot (100 → 150 → 210 → 280) chịu bom nổ & điện giật tốt hơn, hồi giáp siêu tốc khi đứng vào bệ.",
                LevelCosts = new[] { 130, 340, 720 },
                LevelLabels = new[] { "Giáp Gia Cường (150)", "Giáp Cách Điện (210)", "Giáp Titan Chống Nổ (280)" },
                RequiredForLayerSlot = -1
            },
            new UpgradeDefinition
            {
                Id = UpgradeId.ScrapBagCapacity,
                Branch = UpgradeBranch.Utility,
                DeliveryMode = ShopItemDeliveryMode.RobotModule,
                LinkedTool = ToolId.BareHands,
                DisplayName = "Khoang Chứa Lưng Robot",
                SpecialEffectTag = "MÔ-ĐUN ROBOT • MANG TỚI 160 MÓN ĐỒ",
                Description = "Mở rộng khoang chứa tích hợp trên khung thân Robot để thu gom được nhiều phế liệu và cổ vật hơn trước khi về Máy Ép.",
                LevelCosts = new[] { 70, 190, 450, 920 },
                LevelLabels = new[] { "26 món", "52 món", "95 món", "160 món" },
                RequiredForLayerSlot = -1
            }
        };

        public static UpgradeDefinition GetUpgradeDefinition(UpgradeId id)
        {
            for (int i = 0; i < Upgrades.Length; i++)
            {
                if (Upgrades[i].Id == id) return Upgrades[i];
            }
            return Upgrades[0];
        }

        public static string GetToolDisplayName(ToolId tool, int upgradeLevel)
        {
            switch (tool)
            {
                case ToolId.BareHands: return "Tay Kẹp Robot Cơ Khí";
                case ToolId.UtilityKnife:
                    if (upgradeLevel >= 3) return "Dao Rọc Lưỡi Titan";
                    if (upgradeLevel == 2) return "Dao Rọc Lưỡi Carbon";
                    return "Dao Rọc Công Nghiệp";
                case ToolId.XRayScanner:
                    if (upgradeLevel >= 3) return "Máy X-Quang Đa Phổ";
                    if (upgradeLevel == 2) return "Máy X-Quang Tầm Rộng";
                    return "Máy Quét X-Quang";
                case ToolId.CrowbarAndCutters:
                    if (upgradeLevel >= 3) return "Xà Beng Xung Lực";
                    if (upgradeLevel == 2) return "Xà Beng Thủy Lực";
                    return "Xà Beng Trợ Lực";
                case ToolId.MagnetGauntlet:
                    if (upgradeLevel >= 3) return "Siêu Găng Từ Tính";
                    if (upgradeLevel == 2) return "Găng Nam Châm Đôi";
                    return "Găng Từ Tính";
                case ToolId.AngleGrinderAndTorch:
                    if (upgradeLevel >= 3) return "Máy Cắt Plasma Hồ Quang";
                    if (upgradeLevel == 2) return "Máy Cắt Plasma Cao Áp";
                    return "Máy Cắt Plasma & Gỡ Kíp";
                case ToolId.EmpCannon:
                    return upgradeLevel >= 2 ? "Súng Xung EMP Siêu Tụ" : "Súng Xung Điện EMP";
                default:
                    return tool.ToString();
            }
        }
    }
}
