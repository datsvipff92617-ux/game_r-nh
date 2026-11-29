using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UnboxIt
{
    /// <summary>
    /// Điều khiển Cánh Tay Robot chi tiết & 6 Công Cụ có lối chơi riêng biệt:
    /// [1] Tay Kẹp Robot | [2] Dao Rọc Công Nghiệp | [3] Máy Quét X-Quang | [4] Xà Beng Trợ Lực |
    /// [5] Găng Từ Tính | [6] Máy Cắt Plasma & Gỡ Kíp | [7] Súng Xung Điện EMP.
    /// Hỗ trợ bưng ném thùng/bom bằng Chuột Phải (PD Spring) và nhặt công cụ giao trên băng chuyền bằng [E].
    /// </summary>
    public class PlayerToolAndInteraction : MonoBehaviour
    {
        public ToolId CurrentTool { get; private set; } = ToolId.BareHands;
        public string CurrentPromptText { get; private set; } = string.Empty;
        public bool IsTargetingWeakpoint { get; private set; }
        public bool IsTargetingBlocked { get; private set; }
        public bool IsWeakpointLampOn { get; private set; }
        public float KnifeDurabilityRatio => 1f;
        public bool IsReplacingKnifeBlade => false;

        private static readonly ToolId[] HotbarOrder =
        {
            ToolId.BareHands,
            ToolId.UtilityKnife,
            ToolId.XRayScanner,
            ToolId.CrowbarAndCutters,
            ToolId.MagnetGauntlet,
            ToolId.AngleGrinderAndTorch,
            ToolId.EmpCannon
        };

        private FirstPersonController _fps;
        private Camera _cam;
        private RobotArmRig _armRig;

        private readonly Dictionary<ToolId, GameObject> _toolModels = new Dictionary<ToolId, GameObject>();
        private readonly Dictionary<ToolId, ToolVisualRefs> _toolRefs = new Dictionary<ToolId, ToolVisualRefs>();

        private float _toolCooldown;
        private float _actionAnimTimer;
        private float _equipAnimTimer;
        private float _blockedBounceTimer;
        private float _xrayPulseCooldown;
        private float _empFlashTimer;
        private bool _isActivelyUsingContinuousTool;
        private float _armBobTimer;

        // Hệ thống bưng vật lý (Giữ Chuột Trái để cầm & kéo đi, thả Chuột Trái để thả nhẹ, bấm Chuột Phải lúc đang cầm để NÉM!)
        private ScrapItem _carriedScrap;
        private UnboxingCrate _carriedCrate;
        private PeeledWasteStrip _carriedStrip;
        private bool _carryHeldByLeftMouse;
        private bool _consumedLmbThisFrame;

        public UnboxingCrate CarriedCrate => _carriedCrate;

        public void Initialize(FirstPersonController fps)
        {
            _fps = fps;
            _cam = fps.PlayerCamera;

            GameObject rigObj = new GameObject("RobotArmRig");
            rigObj.transform.SetParent(_fps.CameraPivot, false);
            _armRig = rigObj.AddComponent<RobotArmRig>();
            _armRig.BuildRobotArms();

            BuildAllToolModels();
            SelectTool(ToolId.BareHands);
        }

        public void UpdateRobotArmorLed(float ratio)
        {
            _armRig?.SetArmorHealthRatio(ratio);
        }

        public void SetArmsVisible(bool visible)
        {
            if (_armRig != null) _armRig.gameObject.SetActive(visible);
        }

        public void ResetKnifeDurability(int knifeLevel) { }

        public void SelectTool(ToolId tool)
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null && !gm.IsToolUnlocked(tool))
            {
                UnboxItEvents.RaiseToast($"Chưa sở hữu {GameBalanceConfig.GetToolDisplayName(tool, 1)} — mua tại Quầy Cửa Hàng [B] rồi nhận trên băng chuyền!", new Color(1f, 0.72f, 0.30f));
                return;
            }

            CurrentTool = tool;
            _equipAnimTimer = 1f;
            foreach (var kv in _toolModels)
            {
                if (kv.Value != null) kv.Value.SetActive(kv.Key == tool);
            }

            bool isBare = tool == ToolId.BareHands;
            _armRig?.SetGripPose(isBare, isBare ? 0.15f : 0.88f);
            UnboxItEvents.RaiseToolChanged(tool);
        }

        public void ForceReleaseCarried()
        {
            _carryHeldByLeftMouse = false;
            if (_carriedScrap != null)
            {
                _carriedScrap.SetCarriedState(false);
                _carriedScrap = null;
            }
            if (_carriedCrate != null)
            {
                _carriedCrate.SetCarriedState(false);
                _carriedCrate = null;
            }
            if (_carriedStrip != null)
            {
                _carriedStrip.SetCarriedState(false);
                _carriedStrip = null;
            }
        }

        public bool TryPlaceCarriedCrateOnWorkbench(UnboxingWorkbench bench)
        {
            if (_carriedCrate == null || bench == null) return false;
            UnboxingCrate crate = _carriedCrate;
            _carriedCrate = null;
            if (bench.TryMountCrate(crate))
            {
                return true;
            }
            _carriedCrate = crate;
            return false;
        }

        private void Update()
        {
            if (_fps == null || _cam == null) return;
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null) return;

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (gm.PeelMinigame != null && gm.PeelMinigame.IsActive)
            {
                return;
            }

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                gm.HandleEscapeKey();
                return;
            }

            if (kb != null && kb.bKey.wasPressedThisFrame && (gm.Phase == GamePhase.Playing || gm.Phase == GamePhase.CoreRevealedShowcase))
            {
                gm.ToggleUpgradeShopHotkey();
                return;
            }

            if (!_fps.InputEnabled || gm.IsRobotRebooting)
            {
                CurrentPromptText = string.Empty;
                IsTargetingWeakpoint = false;
                IsTargetingBlocked = false;
                _isActivelyUsingContinuousTool = false;
                UpdateToolAnimation();
                return;
            }

            if (gm.ConveyorBuilder != null && gm.ConveyorBuilder.IsBuildModeActive)
            {
                CurrentPromptText = gm.ConveyorBuilder.GetBuildModePrompt();
                IsTargetingWeakpoint = false;
                IsTargetingBlocked = false;
                _isActivelyUsingContinuousTool = false;
                UpdateToolAnimation();
                return;
            }

            if (_toolCooldown > 0f) _toolCooldown -= Time.deltaTime;
            if (_xrayPulseCooldown > 0f) _xrayPulseCooldown -= Time.deltaTime;
            if (_empFlashTimer > 0f) _empFlashTimer -= Time.deltaTime;
            _consumedLmbThisFrame = false;

            HandleToolSwitching(kb, mouse, gm);
            HandleAimAndInteract(kb, mouse, gm);
            HandleToolAction(mouse, gm);
            UpdateToolAnimation();
        }

        private void FixedUpdate()
        {
            if (_cam == null) return;
            Vector3 holdTarget = _cam.transform.position + _cam.transform.forward * GameBalanceConfig.CarryHoldDistance;

            if (_carriedScrap != null)
            {
                if (_carriedScrap.IsConsumed || _carriedScrap.Body == null ||
                    Vector3.Distance(_carriedScrap.transform.position, holdTarget) > GameBalanceConfig.CarryBreakDistance)
                {
                    ForceReleaseCarried();
                }
                else
                {
                    Vector3 toTarget = holdTarget - _carriedScrap.Body.position;
                    Vector3 force = toTarget * GameBalanceConfig.CarrySpringStrength - _carriedScrap.Body.linearVelocity * GameBalanceConfig.CarryDamping;
                    _carriedScrap.Body.AddForce(force * Time.fixedDeltaTime, ForceMode.VelocityChange);
                }
            }
            else if (_carriedCrate != null)
            {
                if (_carriedCrate.IsDestroyedOrConsumed || _carriedCrate.Body == null ||
                    Vector3.Distance(_carriedCrate.transform.position, holdTarget) > GameBalanceConfig.CarryBreakDistance + 1.2f)
                {
                    ForceReleaseCarried();
                }
                else
                {
                    Vector3 toTarget = holdTarget - _carriedCrate.Body.position;
                    Vector3 force = toTarget * (GameBalanceConfig.CarrySpringStrength * 0.72f) - _carriedCrate.Body.linearVelocity * GameBalanceConfig.CarryDamping;
                    _carriedCrate.Body.AddForce(force * Time.fixedDeltaTime, ForceMode.VelocityChange);
                }
            }
            else if (_carriedStrip != null)
            {
                if (_carriedStrip.IsConsumed || _carriedStrip.Body == null ||
                    Vector3.Distance(_carriedStrip.transform.position, holdTarget) > GameBalanceConfig.CarryBreakDistance)
                {
                    ForceReleaseCarried();
                }
                else
                {
                    Vector3 toTarget = holdTarget - _carriedStrip.Body.position;
                    Vector3 force = toTarget * GameBalanceConfig.CarrySpringStrength - _carriedStrip.Body.linearVelocity * GameBalanceConfig.CarryDamping;
                    _carriedStrip.Body.AddForce(force * Time.fixedDeltaTime, ForceMode.VelocityChange);
                }
            }
        }

        private void HandleToolSwitching(Keyboard kb, Mouse mouse, UnboxItGameManager gm)
        {
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) SelectTool(HotbarOrder[0]);
                else if (kb.digit2Key.wasPressedThisFrame) SelectTool(HotbarOrder[1]);
                else if (kb.digit3Key.wasPressedThisFrame) SelectTool(HotbarOrder[2]);
                else if (kb.digit4Key.wasPressedThisFrame) SelectTool(HotbarOrder[3]);
                else if (kb.digit5Key.wasPressedThisFrame) SelectTool(HotbarOrder[4]);
                else if (kb.digit6Key.wasPressedThisFrame) SelectTool(HotbarOrder[5]);
                else if (kb.digit7Key.wasPressedThisFrame) SelectTool(HotbarOrder[6]);
            }

            if (mouse != null)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.1f)
                {
                    int dir = scrollY > 0f ? 1 : -1;
                    int curIdx = System.Array.IndexOf(HotbarOrder, CurrentTool);
                    if (curIdx < 0) curIdx = 0;
                    for (int step = 1; step <= HotbarOrder.Length; step++)
                    {
                        int nextIdx = (curIdx + dir * step + HotbarOrder.Length) % HotbarOrder.Length;
                        ToolId candidate = HotbarOrder[nextIdx];
                        if (gm.IsToolUnlocked(candidate))
                        {
                            SelectTool(candidate);
                            break;
                        }
                    }
                }
            }
        }

        private void HandleAimAndInteract(Keyboard kb, Mouse mouse, UnboxItGameManager gm)
        {
            CurrentPromptText = string.Empty;
            IsTargetingWeakpoint = false;
            IsTargetingBlocked = false;

            Ray ray = new Ray(_cam.transform.position, _cam.transform.forward);
            bool hasHit = Physics.Raycast(ray, out RaycastHit hit, GameBalanceConfig.InteractionReach, ~0, QueryTriggerInteraction.Ignore);
            bool hitIsVirtualProxy = hasHit && hit.collider.GetComponentInParent<VirtualCrateColliderTag>() != null;
            float maxVirtualDist = (hasHit && !hitIsVirtualProxy) ? hit.distance : GameBalanceConfig.InteractionReach;

            bool shutterOpen = gm.ShutterGate == null || gm.ShutterGate.IsRevealed;
            VirtualCrateHit virtualHit = default;
            bool hasVirtualHit = shutterOpen && gm.CrateSea != null && gm.CrateSea.RaycastVirtualCrate(ray, maxVirtualDist, out virtualHit);
            bool useVirtualTarget = hasVirtualHit && (!hasHit || hitIsVirtualProxy || virtualHit.Distance < hit.distance);

            if (_carriedCrate != null || _carriedScrap != null || _carriedStrip != null)
            {
                AutoUnboxerMachine targetAutoUnboxer = (_carriedCrate != null && hasHit && !hitIsVirtualProxy)
                    ? hit.collider.GetComponentInParent<AutoUnboxerMachine>()
                    : null;

                if (targetAutoUnboxer != null && targetAutoUnboxer.IsInstalled && !_carriedCrate.IsFlapsOpen)
                {
                    CurrentPromptText = "[E] Nạp hộp vào MÁY TỰ ĐỘNG BÓC VỎ HỘP! | [Chuột Phải] Ném";
                    if (kb != null && kb.eKey.wasPressedThisFrame)
                    {
                        targetAutoUnboxer.TryAcceptCrate(_carriedCrate);
                        return;
                    }
                }
                else if (_carriedCrate != null && hasHit && !hitIsVirtualProxy && hit.collider.GetComponentInParent<UnboxingWorkbench>() != null)
                {
                    CurrentPromptText = "[E] Đặt hộp vuông vắn lên Bàn Khui Hàng | [Chuột Phải] Ném";
                    if (kb != null && kb.eKey.wasPressedThisFrame)
                    {
                        TryPlaceCarriedCrateOnWorkbench(hit.collider.GetComponentInParent<UnboxingWorkbench>());
                        return;
                    }
                }
                else
                {
                    if (_carriedCrate != null && _carriedCrate.IsBombArmed)
                    {
                        CurrentPromptText = $"[ĐANG CẦM HỘP BOM! {_carriedCrate.FuseRemaining:0.0}s] Bấm CHUỘT PHẢI NÉM RA XA NGAY!";
                    }
                    else if (_carriedCrate != null && !_carriedCrate.IsFlapsOpen)
                    {
                        CurrentPromptText = "[ĐANG GIỮ HỘP] Kéo lại gần Bàn Khui để TỰ MỞ LUÔN!  |  [Chuột Phải] NÉM  |  Thả Chuột Trái: Đặt xuống";
                    }
                    else
                    {
                        CurrentPromptText = "[ĐANG GIỮ ĐỒ] Bấm [Chuột Phải] NÉM vào Máy Phân Hủy  |  Thả [Chuột Trái]: Đặt xuống";
                    }
                }

                // Nhấn Chuột Phải trong lúc đang cầm → NÉM MẠNH VĂNG ĐI!
                if (mouse != null && mouse.rightButton.wasPressedThisFrame)
                {
                    float impulse = CurrentTool == ToolId.MagnetGauntlet ? GameBalanceConfig.MagnetThrowImpulse : GameBalanceConfig.CarryThrowImpulse;
                    if (_carriedScrap != null && _carriedScrap.Body != null)
                    {
                        Rigidbody rb = _carriedScrap.Body;
                        ForceReleaseCarried();
                        rb.AddForce(_cam.transform.forward * impulse, ForceMode.Impulse);
                    }
                    else if (_carriedCrate != null && _carriedCrate.Body != null)
                    {
                        Rigidbody rb = _carriedCrate.Body;
                        ForceReleaseCarried();
                        rb.AddForce(_cam.transform.forward * impulse + Vector3.up * 2.5f, ForceMode.Impulse);
                    }
                    else if (_carriedStrip != null && _carriedStrip.Body != null)
                    {
                        Rigidbody rb = _carriedStrip.Body;
                        ForceReleaseCarried();
                        rb.AddForce(_cam.transform.forward * impulse + Vector3.up * 1.8f, ForceMode.Impulse);
                    }
                    ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.ScrapDrop, 0.7f, 1.08f, 1.24f);
                }
                // Thả Chuột Trái (khi đang giữ Chuột Trái để cầm) hoặc nhấn [Q] → THẢ NHẸ XUỐNG!
                else if ((_carryHeldByLeftMouse && mouse != null && !mouse.leftButton.isPressed) || (kb != null && kb.qKey.wasPressedThisFrame))
                {
                    ForceReleaseCarried();
                }
                return;
            }

            // Các công cụ cho phép Giữ Chuột Trái để cầm hộp/đồ trực tiếp ngoài kho (trừ X-Quang/Găng/EMP bắn tia & Xà Beng đập Quái)
            bool lmbCanGrabObjects = CurrentTool == ToolId.BareHands || CurrentTool == ToolId.UtilityKnife || CurrentTool == ToolId.CrowbarAndCutters || CurrentTool == ToolId.AngleGrinderAndTorch;

            if (useVirtualTarget)
            {
                CurrentPromptText = EndlessCrateSeaManager.GetVirtualCratePrompt(in virtualHit);

                // Bấm [E]: Rút trực tiếp hộp trong biển 30.000 hộp (làm ĐỔ cả chồng phía trên theo trọng lực!) và đưa lên Bàn Khui
                if (kb != null && kb.eKey.wasPressedThisFrame)
                {
                    UnboxingCrate extracted = gm.CrateSea.ExtractVirtualCrate(virtualHit.Col, virtualHit.Row, virtualHit.Tier, -_cam.transform.forward);
                    if (extracted != null)
                    {
                        if (gm.Workbench == null || !gm.Workbench.TryMountCrate(extracted))
                        {
                            _carriedCrate = extracted;
                            _carriedCrate.SetCarriedState(true);
                            _carryHeldByLeftMouse = false;
                            _armRig?.SetGripPose(true, 1f);
                        }
                    }
                    return;
                }

                // GIỮ CHUỘT TRÁI: Rút & CẦM CHẶT hộp kéo đi (làm đổ cả chồng phía trên!), thả chuột để đặt / bấm Chuột Phải để NÉM!
                if (lmbCanGrabObjects && mouse != null && mouse.leftButton.wasPressedThisFrame)
                {
                    UnboxingCrate extracted = gm.CrateSea.ExtractVirtualCrate(virtualHit.Col, virtualHit.Row, virtualHit.Tier, -_cam.transform.forward);
                    if (extracted != null)
                    {
                        _carriedCrate = extracted;
                        _carriedCrate.SetCarriedState(true);
                        _carryHeldByLeftMouse = true;
                        _consumedLmbThisFrame = true;
                        _armRig?.SetGripPose(true, 1f);
                        ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.ScrapPickup, 0.65f, 0.85f, 0.98f);
                    }
                    return;
                }
            }
            else if (hasHit && !hitIsVirtualProxy)
            {
                // 1. Nhắm vào Quái Thùng Mimic
                CrateMimicHazard mimic = hit.collider.GetComponentInParent<CrateMimicHazard>();
                if (mimic != null && !mimic.IsDead)
                {
                    IsTargetingWeakpoint = true;
                    CurrentPromptText = $"THỰC THỂ ẨN ({Mathf.CeilToInt(mimic.HealthRatio * 100f)}%) — Đập [Xà Beng 4], Ném xa [Găng 5] hoặc Tiêu diệt [EMP 7]!";
                    return;
                }

                // 2. Nhắm vào vật thể tương tác [E] (Chìa Khóa, Nút Rèm Sắt, Công Cụ Băng Chuyền, Phế liệu, Băng dính, Máy Ép, Cửa Hàng, Trạm Sạc, Cửa Thoát)
                IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
                if (interactable != null && interactable.CanInteract())
                {
                    CurrentPromptText = interactable.GetInteractionPrompt();
                    bool holdSweep = interactable is ScrapItem || interactable is PeeledWasteStrip;
                    bool wantInteract = kb != null && (kb.eKey.wasPressedThisFrame || (holdSweep && kb.eKey.isPressed));
                    if (wantInteract)
                    {
                        interactable.OnInteract(gameObject);
                        return;
                    }

                    // Giữ Chuột Trái để cầm Phế Liệu / Tờ Băng Dính (rồi bấm Chuột Phải để NÉM vào Máy Phân Hủy!)
                    if (lmbCanGrabObjects && interactable is ScrapItem scrap && mouse != null && mouse.leftButton.wasPressedThisFrame)
                    {
                        _carriedScrap = scrap;
                        _carriedScrap.SetCarriedState(true);
                        _carryHeldByLeftMouse = true;
                        _consumedLmbThisFrame = true;
                        _armRig?.SetGripPose(true, 1f);
                        ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.ScrapPickup, 0.55f);
                        return;
                    }

                    if (lmbCanGrabObjects && interactable is PeeledWasteStrip strip && mouse != null && mouse.leftButton.wasPressedThisFrame)
                    {
                        _carriedStrip = strip;
                        _carriedStrip.SetCarriedState(true);
                        _carryHeldByLeftMouse = true;
                        _consumedLmbThisFrame = true;
                        _armRig?.SetGripPose(true, 1f);
                        ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.TapeRip, 0.45f, 1.15f, 1.30f);
                        return;
                    }
                }

                // 3. Nhắm vào Hộp Hàng Vuông (UnboxingCrate)
                UnboxingCrate crate = hit.collider.GetComponentInParent<UnboxingCrate>();
                if (crate != null && !crate.IsDestroyedOrConsumed)
                {
                    IsTargetingBlocked = !crate.IsFlapsOpen && !crate.CanToolDamage(CurrentTool, out _);
                    IsTargetingWeakpoint = crate.ContainsKeyShard && (crate.IsScanned || crate.IsFlapsOpen);
                    CurrentPromptText = crate.GetPromptLabel();

                    if (kb != null && kb.eKey.wasPressedThisFrame)
                    {
                        if (crate.IsFlapsOpen && !crate.IsLootCollected)
                        {
                            crate.TryCollectInsideItem(gameObject);
                            return;
                        }
                        if (crate.IsEmptyReadyToDiscard && crate.IsMountedOnWorkbench && gm.Workbench != null)
                        {
                            gm.Workbench.TossMountedCrateAside(false);
                            return;
                        }
                        if (!crate.IsFlapsOpen && crate.IsMountedOnWorkbench && gm.PeelMinigame != null)
                        {
                            gm.PeelMinigame.EnterMinigame(gm.Workbench, crate);
                            return;
                        }
                        if (!crate.IsFlapsOpen && !crate.IsMountedOnWorkbench && gm.Workbench != null)
                        {
                            gm.Workbench.TryMountCrate(crate);
                            return;
                        }
                    }

                    // GIỮ CHUỘT TRÁI để CẦM hộp kéo đi (bỏ qua nếu đang cầm Plasma gỡ Bom hoặc Xà Beng nạy hộp kín trên sàn!)
                    bool plasmaDefuseBomb = CurrentTool == ToolId.AngleGrinderAndTorch && crate.HazardType == CrateHazardType.FuseBomb && !crate.IsHazardNeutralized;
                    bool crowbarCrackFloor = CurrentTool == ToolId.CrowbarAndCutters && !crate.IsFlapsOpen && !crate.IsMountedOnWorkbench;
                    if (lmbCanGrabObjects && !plasmaDefuseBomb && !crowbarCrackFloor && !crate.IsMountedOnWorkbench &&
                        mouse != null && mouse.leftButton.wasPressedThisFrame)
                    {
                        _carriedCrate = crate;
                        _carriedCrate.SetCarriedState(true);
                        _carryHeldByLeftMouse = true;
                        _consumedLmbThisFrame = true;
                        _armRig?.SetGripPose(true, 1f);
                        ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.ScrapPickup, 0.65f, 0.85f, 0.98f);
                        return;
                    }
                }
            }

            // Găng Từ Tính [5] có thể chụp & kéo thùng (kể cả hộp trong Biển 120.000 Hộp!) hoặc ném Quái từ xa bằng Chuột Phải!
            if (CurrentTool == ToolId.MagnetGauntlet && mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                bool magPhysHit = Physics.Raycast(ray, out RaycastHit magHit, GameBalanceConfig.MagnetRange, ~0, QueryTriggerInteraction.Ignore);
                bool magIsProxy = magPhysHit && magHit.collider.GetComponentInParent<VirtualCrateColliderTag>() != null;
                float magMaxVirt = (magPhysHit && !magIsProxy) ? magHit.distance : GameBalanceConfig.MagnetRange;

                if (gm.CrateSea != null && gm.CrateSea.RaycastVirtualCrate(ray, magMaxVirt, out VirtualCrateHit farVirtual))
                {
                    UnboxingCrate pulled = gm.CrateSea.ExtractVirtualCrate(farVirtual.Col, farVirtual.Row, farVirtual.Tier, -_cam.transform.forward);
                    if (pulled != null && pulled.Body != null)
                    {
                        Vector3 pullForce = (_cam.transform.position - pulled.transform.position).normalized * 11.5f + Vector3.up * 2.8f;
                        pulled.Body.AddForce(pullForce, ForceMode.Impulse);
                        _actionAnimTimer = 1f;
                        ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.VacuumHumPulse, 0.75f);
                        return;
                    }
                }

                if (magPhysHit && !magIsProxy)
                {
                    CrateMimicHazard farMimic = magHit.collider.GetComponentInParent<CrateMimicHazard>();
                    if (farMimic != null && !farMimic.IsDead)
                    {
                        farMimic.ApplyDamage(18f, _cam.transform.forward * 14f + Vector3.up * 4.5f, 1.2f);
                        _actionAnimTimer = 1f;
                        ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.EmpBlast, 0.65f, 1.2f, 1.35f);
                        UnboxItEvents.RaiseToast("Đã dùng Găng Từ Tính hất văng Thực Thể Ẩn ra xa!", new Color(0.45f, 0.92f, 1f));
                        return;
                    }

                    UnboxingCrate farCrate = magHit.collider.GetComponentInParent<UnboxingCrate>();
                    if (farCrate != null && !farCrate.IsDestroyedOrConsumed && farCrate.Body != null)
                    {
                        // Nếu là thùng bom đang đếm ngược → hất văng ra xa; nếu là thùng bình thường → kéo về phía mình!
                        Vector3 forceDir = farCrate.IsBombArmed
                            ? (_cam.transform.forward * GameBalanceConfig.MagnetThrowImpulse + Vector3.up * 3.5f)
                            : ((_cam.transform.position - farCrate.transform.position).normalized * 9.5f + Vector3.up * 2.5f);
                        farCrate.Body.AddForce(forceDir, ForceMode.Impulse);
                        _actionAnimTimer = 1f;
                        ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.VacuumHumPulse, 0.75f);
                        if (farCrate.IsBombArmed)
                        {
                            UnboxItEvents.RaiseToast("Đã hất văng Thùng Bom ra xa bằng Găng Từ Tính!", new Color(0.45f, 1f, 0.75f));
                        }
                    }
                }
            }
        }

        private void HandleToolAction(Mouse mouse, UnboxItGameManager gm)
        {
            _isActivelyUsingContinuousTool = false;
            if (mouse == null || _consumedLmbThisFrame || _carriedScrap != null || _carriedCrate != null || _carriedStrip != null) return;

            int toolLevel = gm.GetToolLevel(CurrentTool);

            // 1. MÁY QUÉT X-QUANG [3]: Giữ chuột trái soi xuyên vỏ toàn bộ thùng phía trước!
            if (CurrentTool == ToolId.XRayScanner)
            {
                if (mouse.leftButton.isPressed)
                {
                    _isActivelyUsingContinuousTool = true;
                    if (_xrayPulseCooldown <= 0f)
                    {
                        _xrayPulseCooldown = 0.28f;
                        float scanRange = GameBalanceConfig.XRayScanRange + (toolLevel - 1) * 4.0f;
                        float coneDot = Mathf.Clamp(GameBalanceConfig.XRayScanConeDot - (toolLevel - 1) * 0.06f, 0.70f, 0.92f);
                        gm.CrateSea?.ScanCratesInCone(_cam.transform.position, _cam.transform.forward, scanRange, coneDot, GameBalanceConfig.XRayHighlightDuration);
                        ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.XRayScanPulse, 0.55f);
                    }
                }
                return;
            }

            // 2. GĂNG TỪ TÍNH [5]: Giữ chuột trái hút toàn bộ phế liệu rơi xung quanh thẳng vào khoang Robot!
            if (CurrentTool == ToolId.MagnetGauntlet)
            {
                if (mouse.leftButton.isPressed)
                {
                    _isActivelyUsingContinuousTool = true;
                    RunMagnetScrapPull(gm, toolLevel);
                }
                return;
            }

            // 3. SÚNG XUNG ĐIỆN EMP [7]: Bấm chuột trái phóng sóng EMP tiêu diệt Quái & xả điện diện rộng!
            if (CurrentTool == ToolId.EmpCannon)
            {
                if (mouse.leftButton.wasPressedThisFrame && _toolCooldown <= 0f)
                {
                    _toolCooldown = GameBalanceConfig.EmpBlastCooldown / (1f + (toolLevel - 1) * 0.35f);
                    _actionAnimTimer = 1f;
                    _empFlashTimer = 0.30f;

                    float radius = GameBalanceConfig.EmpBlastRadius + (toolLevel - 1) * 3.5f;
                    int hitCount = gm.CrateSea != null ? gm.CrateSea.NeutralizeHazardsInEmpRadius(transform.position, radius) : 0;
                    ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.EmpBlast, 0.95f);
                    UnboxItEvents.RaiseCameraTrauma(0.42f);
                    if (hitCount > 0)
                    {
                        UnboxItEvents.RaiseToast($"XUNG ĐIỆN EMP! Đã vô hiệu hóa {hitCount} mối nguy hiểm xung quanh!", new Color(0.55f, 0.85f, 1f));
                    }
                }
                return;
            }

            // 4. Các công cụ phá & khui thùng trực tiếp: Tay Robot [1], Dao [2], Xà Beng [4], Máy Cắt Plasma [6]
            bool continuous = CurrentTool == ToolId.AngleGrinderAndTorch;
            bool trigger = continuous ? mouse.leftButton.isPressed : (mouse.leftButton.wasPressedThisFrame || mouse.leftButton.isPressed);
            if (!trigger || _toolCooldown > 0f) return;

            _isActivelyUsingContinuousTool = continuous;
            _toolCooldown = GetToolUseCooldown(CurrentTool, toolLevel);
            _actionAnimTimer = 1f;

            Ray ray = new Ray(_cam.transform.position, _cam.transform.forward);
            bool hitSomething = Physics.Raycast(ray, out RaycastHit hit, GameBalanceConfig.ToolReach, ~0, QueryTriggerInteraction.Ignore);
            bool hitProxy = hitSomething && hit.collider.GetComponentInParent<VirtualCrateColliderTag>() != null;
            if (!hitSomething || hitProxy)
            {
                if (gm.CrateSea != null && gm.CrateSea.RaycastVirtualCrate(ray, GameBalanceConfig.ToolReach, out _))
                {
                    UnboxItEvents.RaiseToast("Nhấn [E] để rút hộp lên Bàn Khui (hoặc [Chuột Phải] kéo hộp ra làm đổ cả chồng phía trên)!", new Color(0.55f, 0.92f, 1f));
                }
                return;
            }

            // Kiểm tra đánh trúng Quái Thùng Mimic
            CrateMimicHazard mimic = hit.collider.GetComponentInParent<CrateMimicHazard>();
            if (mimic != null && !mimic.IsDead)
            {
                float dmg = CurrentTool == ToolId.CrowbarAndCutters ? 42f : (CurrentTool == ToolId.AngleGrinderAndTorch ? 36f : 18f);
                float stun = CurrentTool == ToolId.CrowbarAndCutters ? GameBalanceConfig.MimicStunDuration : 0.35f;
                Vector3 knock = _cam.transform.forward * (CurrentTool == ToolId.CrowbarAndCutters ? 10.5f : 5.5f) + Vector3.up * 2.5f;
                mimic.ApplyDamage(dmg, knock, stun);
                UnboxItEvents.RaiseCameraTrauma(0.28f);
                return;
            }

            // Kiểm tra rọc băng dính / mở khóa / gỡ bom trên Hộp Hàng
            UnboxingCrate crate = hit.collider.GetComponentInParent<UnboxingCrate>();
            if (crate != null && !crate.IsDestroyedOrConsumed)
            {
                if (!crate.IsFlapsOpen && !crate.CanToolDamage(CurrentTool, out _))
                {
                    _blockedBounceTimer = 1f;
                }
                crate.ApplyToolHit(CurrentTool, toolLevel, hit.point);
            }
        }

        private void RunMagnetScrapPull(UnboxItGameManager gm, int level)
        {
            float range = GameBalanceConfig.MagnetRange + (level - 1) * 3.0f;
            float force = GameBalanceConfig.MagnetPullForce + (level - 1) * 14f;
            Vector3 mouth = _cam.transform.position + _cam.transform.forward * 1.15f;

            for (int i = ScrapItem.ActiveScraps.Count - 1; i >= 0; i--)
            {
                ScrapItem scrap = ScrapItem.ActiveScraps[i];
                if (scrap == null || scrap.IsConsumed || scrap.Body == null) continue;

                Vector3 toMouth = mouth - scrap.transform.position;
                float dist = toMouth.magnitude;
                if (dist > range) continue;

                if (dist < 1.35f)
                {
                    if (gm.TryCollectScrapToBag(scrap))
                    {
                        ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.ScrapPickup, 0.35f, 1.05f, 1.25f);
                    }
                }
                else
                {
                    scrap.Body.AddForce((toMouth / dist) * force * Time.deltaTime * 18f, ForceMode.Acceleration);
                }
            }

            for (int i = PeeledWasteStrip.ActiveStrips.Count - 1; i >= 0; i--)
            {
                PeeledWasteStrip strip = PeeledWasteStrip.ActiveStrips[i];
                if (strip == null || strip.IsConsumed || !strip.CanInteract() || strip.Body == null) continue;

                Vector3 toMouth = mouth - strip.transform.position;
                float dist = toMouth.magnitude;
                if (dist > range) continue;

                if (dist < 1.55f)
                {
                    if (gm.SweepNearbyWasteStrips(strip.transform.position, 0.6f) > 0)
                    {
                        ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.ScrapPickup, 0.32f, 1.1f, 1.28f);
                    }
                }
                else
                {
                    strip.Body.AddForce((toMouth / dist) * force * Time.deltaTime * 18f, ForceMode.Acceleration);
                }
            }

            if (_toolCooldown <= 0f)
            {
                _toolCooldown = 0.20f;
                ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.VacuumHumPulse, 0.32f, 0.92f, 1.08f);
            }
        }

        private void UpdateToolAnimation()
        {
            if (_armRig == null || _armRig.RightArmRoot == null) return;
            float dt = Time.deltaTime;

            Vector3 baseRightPos = new Vector3(0.28f, -0.20f, 0.42f);
            Quaternion baseRightRot = Quaternion.identity;

            float speedRatio = _fps != null ? _fps.CurrentPlanarSpeedRatio : 0f;
            _armBobTimer += dt * (speedRatio > 0.1f ? (8.5f + speedRatio * 3.5f) : 2.1f);
            float swayX = Mathf.Cos(_armBobTimer * 0.5f) * (0.006f + speedRatio * 0.015f);
            float swayY = Mathf.Abs(Mathf.Sin(_armBobTimer)) * (0.005f + speedRatio * 0.015f);
            Vector3 targetPos = baseRightPos + new Vector3(swayX, -swayY, 0f);
            Quaternion targetRot = baseRightRot;

            if (_equipAnimTimer > 0f)
            {
                _equipAnimTimer = Mathf.MoveTowards(_equipAnimTimer, 0f, dt * 4.8f);
                float e = _equipAnimTimer * _equipAnimTimer;
                targetPos += new Vector3(0f, -0.22f * e, -0.09f * e);
                targetRot *= Quaternion.Euler(30f * e, 0f, -14f * e);
            }

            if (_blockedBounceTimer > 0f)
            {
                _blockedBounceTimer = Mathf.MoveTowards(_blockedBounceTimer, 0f, dt * 5.2f);
                float b = Mathf.Sin(_blockedBounceTimer * Mathf.PI);
                targetPos += new Vector3(0.05f * b, 0.05f * b, -0.15f * b);
                targetRot *= Quaternion.Euler(-30f * b, 18f * b, -20f * b);
            }

            if (_actionAnimTimer > 0f)
            {
                _actionAnimTimer = Mathf.MoveTowards(_actionAnimTimer, 0f, dt * 5.4f);
                float p = Mathf.Sin(_actionAnimTimer * Mathf.PI);
                float sweep = (1f - _actionAnimTimer) * 2f - 1f; // Quét lướt kéo từ trước về sau kiểu gọt vỏ khoai tây!

                switch (CurrentTool)
                {
                    case ToolId.BareHands:
                        // Kéo bóc cuộn dải băng dính về phía người
                        targetPos += new Vector3(-0.09f * p, 0.05f * p, 0.15f * p - 0.06f * sweep * p);
                        targetRot *= Quaternion.Euler(-22f * p, -14f * p, 14f * p);
                        break;
                    case ToolId.UtilityKnife:
                        // Hoạt ảnh gọt / rọc băng dính mượt kiểu gọt khoai tây (nghiêng lưỡi lướt kéo gọn dải băng dính!)
                        targetPos += new Vector3(-0.16f * p, -0.02f * p, 0.14f * p - 0.11f * sweep * p);
                        targetRot *= Quaternion.Euler(18f * p, -36f * p, 52f * p);
                        break;
                    case ToolId.CrowbarAndCutters:
                        targetPos += new Vector3(-0.08f * p, 0.06f * p, 0.16f * p);
                        targetRot *= Quaternion.Euler(42f * p, -16f * p, 18f * p);
                        break;
                    case ToolId.AngleGrinderAndTorch:
                        targetPos += new Vector3(Random.Range(-0.012f, 0.012f), Random.Range(-0.012f, 0.012f), 0.10f * p);
                        targetRot *= Quaternion.Euler(8f * p, -8f * p, 0f);
                        break;
                    case ToolId.EmpCannon:
                        targetPos += new Vector3(0f, 0.03f * p, -0.14f * p);
                        targetRot *= Quaternion.Euler(-16f * p, 0f, 0f);
                        break;
                    default:
                        targetPos += new Vector3(0f, 0.02f * p, 0.09f * p);
                        break;
                }
            }

            // Cập nhật hoạt ảnh bộ phận chuyển động trên từng công cụ thực tế
            if (_toolRefs.TryGetValue(CurrentTool, out ToolVisualRefs vref))
            {
                if (CurrentTool == ToolId.XRayScanner)
                {
                    if (vref.AnimatedPartA != null) vref.AnimatedPartA.Rotate(Vector3.forward, (_isActivelyUsingContinuousTool ? 320f : 45f) * dt, Space.Self);
                    if (vref.EffectVisual != null) vref.EffectVisual.SetActive(_isActivelyUsingContinuousTool);
                }
                else if (CurrentTool == ToolId.MagnetGauntlet)
                {
                    if (vref.AnimatedPartA != null)
                    {
                        float pulse = 1f + Mathf.Sin(Time.time * (_isActivelyUsingContinuousTool ? 24f : 5f)) * 0.18f;
                        vref.AnimatedPartA.localScale = Vector3.one * (0.075f * pulse);
                    }
                    if (vref.EffectVisual != null) vref.EffectVisual.SetActive(_isActivelyUsingContinuousTool);
                }
                else if (CurrentTool == ToolId.AngleGrinderAndTorch)
                {
                    if (vref.AnimatedPartA != null) vref.AnimatedPartA.Rotate(Vector3.up, (_isActivelyUsingContinuousTool ? 2200f : 320f) * dt, Space.Self);
                    if (vref.EffectVisual != null) vref.EffectVisual.SetActive(_isActivelyUsingContinuousTool || _actionAnimTimer > 0.1f);
                }
                else if (CurrentTool == ToolId.EmpCannon)
                {
                    if (vref.AnimatedPartA != null) vref.AnimatedPartA.Rotate(Vector3.up, 180f * dt, Space.Self);
                    if (vref.EffectVisual != null) vref.EffectVisual.SetActive(_empFlashTimer > 0f);
                }
            }

            // Phối hợp động tác tay trái phụ khi bóc băng dính hoặc bưng hộp
            if (_armRig.LeftArmRoot != null && _armRig.LeftArmRoot.gameObject.activeSelf)
            {
                Vector3 leftTarget = new Vector3(-0.29f - swayX, -0.22f - swayY, 0.40f);
                if (_actionAnimTimer > 0f && CurrentTool == ToolId.BareHands)
                {
                    float p = Mathf.Sin(_actionAnimTimer * Mathf.PI);
                    leftTarget += new Vector3(0.08f * p, 0.04f * p, 0.12f * p);
                }
                _armRig.LeftArmRoot.localPosition = Vector3.Lerp(_armRig.LeftArmRoot.localPosition, leftTarget, dt * 18f);
            }

            _armRig.RightArmRoot.localPosition = Vector3.Lerp(_armRig.RightArmRoot.localPosition, targetPos, dt * 22f);
            _armRig.RightArmRoot.localRotation = Quaternion.Slerp(_armRig.RightArmRoot.localRotation, targetRot, dt * 22f);
        }

        private static float GetToolUseCooldown(ToolId tool, int level)
        {
            int lvl = Mathf.Max(1, level);
            switch (tool)
            {
                case ToolId.BareHands: return 0.28f;
                case ToolId.UtilityKnife: return Mathf.Max(0.11f, 0.21f - (lvl - 1) * 0.03f);
                case ToolId.CrowbarAndCutters: return Mathf.Max(0.16f, 0.28f - (lvl - 1) * 0.04f);
                case ToolId.AngleGrinderAndTorch: return Mathf.Max(0.09f, 0.16f - (lvl - 1) * 0.025f);
                default: return 0.22f;
            }
        }

        private void BuildAllToolModels()
        {
            _toolModels.Clear();
            _toolRefs.Clear();
            if (_armRig == null || _armRig.ToolMountPoint == null) return;

            for (int i = 0; i < HotbarOrder.Length; i++)
            {
                ToolId tool = HotbarOrder[i];
                if (tool == ToolId.BareHands) continue;

                GameObject model = ProceduralMeshFactory.BuildRealisticToolModel(tool, _armRig.ToolMountPoint, out ToolVisualRefs refs);
                model.SetActive(false);
                _toolModels[tool] = model;
                _toolRefs[tool] = refs;
            }
        }
    }
}
