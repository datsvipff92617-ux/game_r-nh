namespace UnboxIt
{
    public enum LayerType
    {
        Soft = 0,        // Tầng 1: Lớp Mềm
        Cushion = 1,     // Tầng 2: Lớp Đệm
        Hard = 2,        // Tầng 3: Lớp Cứng
        Industrial = 3,  // Tầng 4: Lớp Công Nghiệp
        CoreMystery = 4  // Tầng 5: Lớp Lõi Bí Ẩn
    }

    public enum PieceKind
    {
        // Tầng 1: Lớp Mềm
        ClingFilm,
        BrownTape,
        Cardboard5Ply,

        // Tầng 2: Lớp Đệm
        BubbleWrapSheet,
        FoamPeanutsPack,

        // Tầng 3: Lớp Cứng
        WoodPlank,
        SteelStrap,
        RigidFoamBlock,

        // Tầng 4: Lớp Công Nghiệp
        WeldedSheetMetal,
        HeatShrinkSeal,
        ThinConcretePanel,

        // Tầng 5: Lớp Lõi Bí Ẩn
        BirthdayGiftWrap,
        Newspaper1987,
        SafeVaultBolt
    }

    public enum ToolId
    {
        BareHands = 0,            // Phím 1: Bàn tay kẹp Robot cơ khí
        UtilityKnife = 1,         // Phím 2: Dao rọc công nghiệp
        BubbleRoller = 2,         // (Legacy)
        CrowbarAndCutters = 3,    // Phím 4: Xà beng trợ lực (nạy gỗ + đập choáng quái)
        AngleGrinderAndTorch = 4, // Phím 6: Máy cắt Plasma & gỡ kíp nổ
        SafeCrackerKit = 5,       // (Legacy)
        ScrapVacuum = 6,          // (Legacy)
        XRayScanner = 7,          // Phím 3: Máy quét X-Quang soi xuyên thùng (bẫy/chìa khóa)
        MagnetGauntlet = 8,       // Phím 5: Găng Từ Tính (hút đồ, kéo thùng, ném bom ra xa)
        EmpCannon = 9             // Phím 7: Súng Xung Điện EMP (tiêu diệt quái thùng & xả điện)
    }

    public enum CrateType
    {
        CardboardSmall = 0,
        FragileLoot = 1,
        WoodLocked = 2,
        SteelSealed = 3,
        AnomalousHazard = 4
    }

    public enum CrateHazardType
    {
        None = 0,
        FuseBomb = 1,
        ElectricShock = 2,
        CrateMimic = 3
    }

    public enum ShopItemDeliveryMode
    {
        ConveyorTool = 0,  // Dụng cụ cầm tay: chạy thật trên băng chuyền giao hàng tới khay nhận
        FixedMachine = 1,  // Cỗ máy kho: lắp đặt & nâng cấp cố định tại vị trí định sẵn
        RobotModule = 2    // Nâng cấp mô-đun trực tiếp cho thân Robot
    }

    public enum UpgradeBranch
    {
        BranchA_ManualSpeed,
        BranchB_WarehouseAutomation,
        Utility
    }

    public enum UpgradeId
    {
        // Nhánh A: Công cụ cầm tay (giao qua băng chuyền)
        KnifeUpgrade,
        BubbleRollerTool,
        CrowbarUpgrade,
        IndustrialKitUpgrade,
        CoreCrackerTool,
        PlayerAgility,

        // Nhánh B: Tự động hóa & Cỗ máy cố định
        ScrapBagCapacity,
        ScrapVacuumUpgrade,
        ConveyorBelt,
        FloorCleanerRobot,

        // Phụ trợ (Utility)
        ScaffoldingLift,
        WeakpointLamp,
        CompactorUpgrade,

        // Công cụ & Trạm mới cho Biển Thùng Hàng Vô Tận & Nguy Hiểm
        XRayScannerTool,
        MagnetGauntletTool,
        EmpCannonTool,
        KeyRadarStation,
        RobotArmorStation,
        AutoUnboxerStation,
        CarrierHelperBot,
        UnboxerHelperBot
    }

    public enum GamePhase
    {
        MainMenu,
        Playing,
        CoreRevealedShowcase,
        DeliveryReceipt
    }

    public enum AsmrSoundId
    {
        TapeRip,
        CardboardTear,
        BubblePop,
        NailPry,
        WoodSnap,
        SteelCut,
        MetalGrindSpark,
        HeatTorchHiss,
        ConcreteChip,
        PaperRustle,
        SafeDialClick,
        VaultDoorOpen,
        CoreKnock,
        WindUpToyChime,
        ScrapPickup,
        ScrapDrop,
        CompactorCrush,
        CashRegister,
        BladeSnap,
        UpgradeBuy,
        ReceiptPrint,
        VacuumHumPulse,
        XRayScanPulse,
        BombTick,
        ExplosionBoom,
        ElectricZap,
        MimicScreech,
        EmpBlast,
        DefuseSuccess,
        KeyFoundChime,
        ConveyorDeliveryChime,
        RobotDamageHit
    }

    public interface IInteractable
    {
        string GetInteractionPrompt();
        bool CanInteract();
        void OnInteract(UnityEngine.GameObject interactor);
    }
}
