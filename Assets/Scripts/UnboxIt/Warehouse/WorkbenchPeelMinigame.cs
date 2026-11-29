using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UnboxIt
{
    /// <summary>
    /// Mini-Game Cận Cảnh Mở Hộp trên Bàn Khui với CƠ CHẾ RIÊNG BIỆT RÕ RỆT CHO TỪNG CÔNG CỤ [1..7]:
    /// - [1] Tay Robot: Phải nhấp Chuột Phải 3-4 lần cậy bong mép băng dính, rồi giữ kéo chậm có lực cản keo & dễ tuột tay.
    /// - [2] Dao Rọc: Lưỡi dao 3D lướt theo chuột — KHÔNG cần cậy mép, giữ LMB/RMB rọc 1 đường cực nhanh (6-12x) & thưởng x1.5-2.0 tiền!
    /// - [3] Máy X-Quang: Soi xuyên ruột hộp hiện ngay đồ bên trong (Chìa Khóa / Bom / Điện / Quái / Giá trị tiền) trước khi bóc!
    /// - [4] Xà Beng: Bấm 1 CLICK nạy bật tung nắp tức thì không cần kéo chuột (nhanh cực mạnh; hơi làm rạn Hàng Dễ Vỡ -25%).
    /// - [5] Găng Từ Tính: Giữ chuột tự bóc bằng từ trường, tự hút sạch rác + tự hút đồ trong hộp & tự phóng vỏ rỗng sang Máy Ép!
    /// - [6] Plasma & Gỡ Kíp: Tia Plasma đốt bốc hơi băng dính siêu tốc (ZERO rác sàn!) + TỰ GỠ KÍP BOM nhận x3 tiền!
    /// - [7] Súng EMP: Bắn 1 xung điện xả an toàn Bẫy Điện/Quái Mimic ẩn bên trong (+$60-$100) rồi mở nắp an toàn!
    /// - Hỗ trợ bấm [1..7] hoặc lăn chuột đổi công cụ TRỰC TIẾP NGAY TRÊN BÀN KHUI!
    /// </summary>
    public class WorkbenchPeelMinigame : MonoBehaviour
    {
        public bool IsActive { get; private set; }
        public string ActiveInstructionText { get; private set; } = string.Empty;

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

        private UnboxingWorkbench _bench;
        private UnboxingCrate _crate;
        private Camera _cam;
        private Transform _savedCamParent;
        private Vector3 _savedCamLocalPos;
        private Quaternion _savedCamLocalRot;
        private bool _isDraggingTape;
        private float _toolActionRecoil;
        private float _empFlashTimer;

        // Mô hình 3D công cụ thật đi theo con trỏ chuột ngay trên mặt hộp!
        private Transform _cursorToolPivot;
        private readonly Dictionary<ToolId, GameObject> _cursorToolModels = new Dictionary<ToolId, GameObject>();
        private readonly Dictionary<ToolId, ToolVisualRefs> _cursorToolRefs = new Dictionary<ToolId, ToolVisualRefs>();
        private ToolId _lastShownTool = (ToolId)(-1);

        public void EnterMinigame(UnboxingWorkbench bench, UnboxingCrate crate)
        {
            if (bench == null || crate == null || crate.IsDestroyedOrConsumed) return;
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null || gm.PlayerFps == null || gm.PlayerFps.PlayerCamera == null) return;

            if (IsActive) ExitMinigame(false);

            _bench = bench;
            _crate = crate;
            _cam = gm.PlayerFps.PlayerCamera;
            _isDraggingTape = false;
            _toolActionRecoil = 0f;
            _empFlashTimer = 0f;

            _savedCamParent = _cam.transform.parent;
            _savedCamLocalPos = _cam.transform.localPosition;
            _savedCamLocalRot = _cam.transform.localRotation;

            _cam.transform.SetParent(null, true);

            EnsureCursorToolRig();
            _cursorToolPivot.gameObject.SetActive(true);
            _lastShownTool = (ToolId)(-1);

            IsActive = true;
            gm.PlayerTools?.ForceReleaseCarried();
            gm.PlayerTools?.SetArmsVisible(false);
            gm.PlayerFps.InputEnabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            _crate.SetMinigameGuideVisible(true);
            RefreshInstruction();
        }

        public void ForceExitForHazard()
        {
            if (IsActive) ExitMinigame(false);
        }

        public void ExitMinigame(bool tossEmptyCrateAside)
        {
            if (!IsActive) return;
            IsActive = false;
            _isDraggingTape = false;
            ActiveInstructionText = string.Empty;

            if (_cursorToolPivot != null) _cursorToolPivot.gameObject.SetActive(false);

            if (_crate != null)
            {
                _crate.SetMinigameGuideVisible(false);
            }

            if (_bench != null)
            {
                _bench.StartRedockCooldown();
                if (tossEmptyCrateAside && _crate != null && _crate.IsEmptyReadyToDiscard)
                {
                    _bench.TossMountedCrateAside(false);
                }
            }

            if (_cam != null && _savedCamParent != null)
            {
                _cam.transform.SetParent(_savedCamParent, false);
                _cam.transform.localPosition = _savedCamLocalPos;
                _cam.transform.localRotation = _savedCamLocalRot;
            }

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null)
            {
                gm.PlayerTools?.SetArmsVisible(true);
                if (gm.Phase == GamePhase.Playing && !gm.IsAnyModalOpen())
                {
                    gm.SetGameplayCursorState(true);
                }
            }

            _bench = null;
            _crate = null;
        }

        private void EnsureCursorToolRig()
        {
            if (_cursorToolPivot != null) return;

            GameObject pivot = new GameObject("Workbench3DCursorTool");
            pivot.transform.SetParent(transform, false);
            _cursorToolPivot = pivot.transform;

            // 1. Mô hình mũi kẹp Tay Robot cho [1] BareHands
            GameObject handModel = new GameObject("CursorBareClaw");
            handModel.transform.SetParent(_cursorToolPivot, false);
            Material armor = ProceduralMaterialLibrary.GetSolid("RobotArmorSlate", new Color(0.24f, 0.28f, 0.34f), 0.55f, 0.72f);
            Material yellow = ProceduralMaterialLibrary.GetSolid("RobotAccentYellow", new Color(0.95f, 0.72f, 0.14f), 0.45f, 0.25f);
            ProceduralMeshFactory.CreateBeveledBox("ClawWrist", new Vector3(0f, 0.14f, -0.06f), new Vector3(0.09f, 0.08f, 0.16f), armor, handModel.transform);
            GameObject clawL = ProceduralMeshFactory.CreateBeveledBox("ClawLeft", new Vector3(-0.04f, 0.05f, 0.04f), new Vector3(0.028f, 0.032f, 0.14f), yellow, handModel.transform);
            clawL.transform.localRotation = Quaternion.Euler(28f, 12f, 0f);
            GameObject clawR = ProceduralMeshFactory.CreateBeveledBox("ClawRight", new Vector3(0.04f, 0.05f, 0.04f), new Vector3(0.028f, 0.032f, 0.14f), yellow, handModel.transform);
            clawR.transform.localRotation = Quaternion.Euler(28f, -12f, 0f);
            handModel.SetActive(false);
            _cursorToolModels[ToolId.BareHands] = handModel;

            // 2. Các công cụ [2..7] dùng chung mô hình 3D thật với Cánh Tay Robot & Băng Chuyền!
            for (int i = 1; i < HotbarOrder.Length; i++)
            {
                ToolId tool = HotbarOrder[i];
                GameObject holder = new GameObject($"CursorTool_{tool}");
                holder.transform.SetParent(_cursorToolPivot, false);
                GameObject model = ProceduralMeshFactory.BuildRealisticToolModel(tool, holder.transform, out ToolVisualRefs refs);
                // Xoay nhẹ mũi công cụ chúc xuống mặt nắp hộp cho đúng góc thao tác thực tế
                model.transform.localRotation = Quaternion.Euler(46f, -18f, 0f);
                model.transform.localPosition = new Vector3(0.04f, 0.16f, -0.08f);
                model.transform.localScale = Vector3.one * 0.92f;
                holder.SetActive(false);
                _cursorToolModels[tool] = holder;
                _cursorToolRefs[tool] = refs;
            }

            _cursorToolPivot.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsActive) return;

            if (_crate == null || _crate.IsDestroyedOrConsumed || _bench == null)
            {
                ExitMinigame(false);
                return;
            }

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null) return;

            if (_toolActionRecoil > 0f) _toolActionRecoil = Mathf.MoveTowards(_toolActionRecoil, 0f, Time.deltaTime * 5.5f);
            if (_empFlashTimer > 0f) _empFlashTimer = Mathf.MoveTowards(_empFlashTimer, 0f, Time.deltaTime);

            // Camera cúi cận cảnh thẳng xuống nắp hộp cỡ lớn trên bàn
            Vector3 boxTop = _crate.GetTopCenterWorldPos();
            Vector3 targetCamPos = boxTop + new Vector3(0f, 1.18f, -0.84f);
            Quaternion targetCamRot = Quaternion.LookRotation((boxTop - targetCamPos).normalized, Vector3.up);
            _cam.transform.position = Vector3.Lerp(_cam.transform.position, targetCamPos, Time.deltaTime * 11f);
            _cam.transform.rotation = Quaternion.Slerp(_cam.transform.rotation, targetCamRot, Time.deltaTime * 11f);

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            // Cho phép đổi công cụ [1..7] hoặc cuộn chuột TRỰC TIẾP NGAY TRÊN BÀN để cảm nhận khác biệt tức thì!
            HandleInMinigameToolSwitch(kb, mouse, gm);

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                ExitMinigame(_crate.IsEmptyReadyToDiscard);
                return;
            }

            ToolId activeTool = gm.PlayerTools != null ? gm.PlayerTools.CurrentTool : ToolId.BareHands;
            int toolLevel = gm.GetToolLevel(activeTool);

            // Nếu đang cầm X-Quang [3] → tự động bật vỏ X-Quang trên hộp để soi ngay lập tức!
            if (activeTool == ToolId.XRayScanner && !_crate.IsFlapsOpen)
            {
                _crate.ApplyXRayScan(1.0f);
            }

            // Vòng sáng chỉ dẫn mép đầu chỉ cần cho Tay Không [1] (công cụ xịn không cần nhắm mép nhỏ!)
            _crate.SetMinigameGuideVisible(!_crate.IsFlapsOpen && activeTool == ToolId.BareHands);

            // Nếu đã mở nắp: bấm LMB/[E] lấy đồ, lấy xong bấm [E]/[RMB] vứt vỏ sang bên & thoát bàn
            if (_crate.IsFlapsOpen)
            {
                if (_cursorToolPivot != null && _cursorToolPivot.gameObject.activeSelf)
                    _cursorToolPivot.gameObject.SetActive(false);

                if (!_crate.IsLootCollected)
                {
                    bool grab = (kb != null && kb.eKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame);
                    if (grab)
                    {
                        _crate.TryCollectInsideItem(gameObject);
                    }
                }
                else
                {
                    bool tossAndLeave = (kb != null && kb.eKey.wasPressedThisFrame) || (mouse != null && mouse.rightButton.wasPressedThisFrame);
                    if (tossAndLeave)
                    {
                        ExitMinigame(true);
                        return;
                    }
                }
                RefreshInstruction();
                return;
            }

            // Cập nhật vị trí & hoạt ảnh mô hình 3D Công Cụ theo con trỏ chuột ngay trên mặt hộp
            Vector3 hitWorld = boxTop;
            bool hasMouseOnBox = mouse != null && TryProjectMouseOntoBoxTop(mouse.position.ReadValue(), out hitWorld);
            bool anyMouseHeld = mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed);
            UpdateCursorToolVisual(activeTool, hasMouseOnBox ? hitWorld : boxTop, anyMouseHeld);

            if (mouse != null && hasMouseOnBox)
            {
                ProcessToolSpecificUnboxing(activeTool, toolLevel, mouse, hitWorld);
            }

            RefreshInstruction();
        }

        private void HandleInMinigameToolSwitch(Keyboard kb, Mouse mouse, UnboxItGameManager gm)
        {
            if (gm.PlayerTools == null) return;

            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) gm.PlayerTools.SelectTool(HotbarOrder[0]);
                else if (kb.digit2Key.wasPressedThisFrame) gm.PlayerTools.SelectTool(HotbarOrder[1]);
                else if (kb.digit3Key.wasPressedThisFrame) gm.PlayerTools.SelectTool(HotbarOrder[2]);
                else if (kb.digit4Key.wasPressedThisFrame) gm.PlayerTools.SelectTool(HotbarOrder[3]);
                else if (kb.digit5Key.wasPressedThisFrame) gm.PlayerTools.SelectTool(HotbarOrder[4]);
                else if (kb.digit6Key.wasPressedThisFrame) gm.PlayerTools.SelectTool(HotbarOrder[5]);
                else if (kb.digit7Key.wasPressedThisFrame) gm.PlayerTools.SelectTool(HotbarOrder[6]);
            }

            if (mouse != null)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.1f)
                {
                    int dir = scrollY > 0f ? 1 : -1;
                    int curIdx = System.Array.IndexOf(HotbarOrder, gm.PlayerTools.CurrentTool);
                    if (curIdx < 0) curIdx = 0;
                    for (int step = 1; step <= HotbarOrder.Length; step++)
                    {
                        int nextIdx = (curIdx + dir * step + HotbarOrder.Length) % HotbarOrder.Length;
                        ToolId candidate = HotbarOrder[nextIdx];
                        if (gm.IsToolUnlocked(candidate))
                        {
                            gm.PlayerTools.SelectTool(candidate);
                            break;
                        }
                    }
                }
            }
        }

        private void ProcessToolSpecificUnboxing(ToolId tool, int level, Mouse mouse, Vector3 hitWorld)
        {
            Vector3 localHit = _crate.transform.InverseTransformPoint(hitWorld);
            float halfW = _crate.BoxSize.x * 0.56f;
            float halfD = _crate.BoxSize.z * 0.56f;
            bool insideBoxBounds = Mathf.Abs(localHit.x) <= halfW && Mathf.Abs(localHit.z) <= halfD;

            float startZ = -_crate.BoxSize.z * 0.44f;
            float endZ = _crate.BoxSize.z * 0.46f;
            float zProgress = Mathf.InverseLerp(startZ, endZ, localHit.z);

            switch (tool)
            {
                // =========================================================================
                // [1] TAY ROBOT MẶC ĐỊNH: Chậm & cần khéo tay — cậy mép 3-4 phát + kéo rít!
                // =========================================================================
                case ToolId.BareHands:
                {
                    if (mouse.rightButton.wasPressedThisFrame)
                    {
                        Vector3 peelFront = _crate.GetPeelFrontWorldPos();
                        float distToEdge = Vector3.Distance(hitWorld, peelFront);
                        if (distToEdge <= 0.34f)
                        {
                            _toolActionRecoil = 0.65f;
                            if (_crate.TryBareHandPryClick())
                            {
                                _isDraggingTape = true;
                            }
                        }
                        else
                        {
                            UnboxItEvents.RaiseToast("Bóc Tay Không phải đưa chuột vào đúng VÒNG SÁNG đầu mép băng dính rồi nhấp Chuột Phải cậy lên!", new Color(1f, 0.85f, 0.32f));
                        }
                    }

                    if (_isDraggingTape && mouse.rightButton.isPressed)
                    {
                        // Nếu kéo tay không lệch khỏi dải băng dính quá xa → tuột tay phải nắm lại!
                        if (Mathf.Abs(localHit.x) > 0.36f)
                        {
                            _isDraggingTape = false;
                            ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.SafeDialClick, 0.45f, 0.65f, 0.78f);
                            UnboxItEvents.RaiseToast("Tuột tay khỏi dải băng dính! Bám lại đầu cuộn xanh để kéo tiếp (hoặc mua Dao Rọc [2] rọc 1 đường siêu mượt!).", new Color(1f, 0.72f, 0.32f));
                        }
                        else
                        {
                            // Lực cản keo bám thật: tay không kéo chậm tối đa 0.42/giây!
                            _crate.AdvanceContinuousPeel(zProgress, 0.42f, ToolId.BareHands, level);
                        }
                    }

                    if (mouse.rightButton.wasReleasedThisFrame) _isDraggingTape = false;
                    break;
                }

                // =========================================================================
                // [2] DAO RỌC CÔNG NGHIỆP: BỎ QUA CẬY MÉP! Giữ LMB/RMB lướt 1 đường cực ngọt!
                // =========================================================================
                case ToolId.UtilityKnife:
                {
                    bool pressed = mouse.leftButton.isPressed || mouse.rightButton.isPressed;
                    if (pressed && insideBoxBounds && Mathf.Abs(localHit.x) <= 0.38f)
                    {
                        float sliceRate = 2.8f + (level - 1) * 1.2f; // Nhanh gấp 7x - 13x tay không!
                        // Cho phép rọc xuôi hoặc đẩy nhẹ tự nối dài đường cắt cực sướng tay
                        float target = Mathf.Max(zProgress, _crate.PeelProgress + 0.14f);
                        _crate.AdvanceContinuousPeel(target, sliceRate, ToolId.UtilityKnife, level);
                    }
                    break;
                }

                // =========================================================================
                // [3] MÁY QUÉT X-QUANG: Soi xuyên ruột hộp; bấm giữ vẫn có thể mở nhẹ hoặc bấm phím [2]/[4]/[6]
                // =========================================================================
                case ToolId.XRayScanner:
                {
                    if (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
                    {
                        ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.XRayScanPulse, 0.55f);
                        UnboxItEvents.RaiseToast(_crate.GetXRayWorkbenchReport(), _crate.ContainsKeyShard ? new Color(1f, 0.88f, 0.22f) : new Color(0.42f, 0.96f, 0.78f));
                    }
                    break;
                }

                // =========================================================================
                // [4] XÀ BENG TRỢ LỰC: 1 CLICK NẠY BẬT TUNG NẮP KHÔNG CẦN KÉO LỘT!
                // =========================================================================
                case ToolId.CrowbarAndCutters:
                {
                    bool click = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
                    if (click && insideBoxBounds)
                    {
                        _toolActionRecoil = 1.0f;
                        _crate.TryInstantOpenWithSpecialtyTool(ToolId.CrowbarAndCutters, level);
                    }
                    break;
                }

                // =========================================================================
                // [5] GĂNG TỪ TÍNH: Giữ chuột tự bóc siêu nhanh + tự hút đồ & tự phóng vỏ sang Máy Ép!
                // =========================================================================
                case ToolId.MagnetGauntlet:
                {
                    bool hold = mouse.leftButton.isPressed || mouse.rightButton.isPressed;
                    if (hold && insideBoxBounds)
                    {
                        float magRate = 2.2f + (level - 1) * 0.65f;
                        _crate.AdvanceContinuousPeel(1.0f, magRate, ToolId.MagnetGauntlet, level);
                    }
                    break;
                }

                // =========================================================================
                // [6] MÁY CẮT PLASMA & GỠ KÍP: Đốt bốc hơi băng dính (ZERO rác!) + TỰ GỠ BOM x3 tiền!
                // =========================================================================
                case ToolId.AngleGrinderAndTorch:
                {
                    bool hold = mouse.leftButton.isPressed || mouse.rightButton.isPressed;
                    if (hold && insideBoxBounds)
                    {
                        float plasmaRate = 3.6f + (level - 1) * 1.1f;
                        _crate.AdvanceContinuousPeel(1.0f, plasmaRate, ToolId.AngleGrinderAndTorch, level);
                    }
                    break;
                }

                // =========================================================================
                // [7] SÚNG XUNG ĐIỆN EMP: 1 CLICK xả an toàn Bẫy Điện/Quái (+$60-$100) & bật nắp!
                // =========================================================================
                case ToolId.EmpCannon:
                {
                    bool click = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
                    if (click && insideBoxBounds)
                    {
                        _toolActionRecoil = 0.85f;
                        _empFlashTimer = 0.25f;
                        _crate.TryInstantOpenWithSpecialtyTool(ToolId.EmpCannon, level);
                    }
                    break;
                }
            }
        }

        private void UpdateCursorToolVisual(ToolId tool, Vector3 hitWorld, bool isPressing)
        {
            if (_cursorToolPivot == null) return;
            if (!_cursorToolPivot.gameObject.activeSelf) _cursorToolPivot.gameObject.SetActive(true);

            if (_lastShownTool != tool)
            {
                _lastShownTool = tool;
                foreach (var kv in _cursorToolModels)
                {
                    if (kv.Value != null) kv.Value.SetActive(kv.Key == tool);
                }
            }

            float pressDrop = isPressing ? -0.045f : 0.025f;
            float recoilKick = Mathf.Sin(_toolActionRecoil * Mathf.PI);
            Vector3 desiredPos = hitWorld + new Vector3(0f, 0.08f + pressDrop + recoilKick * 0.14f, -0.04f);
            _cursorToolPivot.position = Vector3.Lerp(_cursorToolPivot.position, desiredPos, Time.deltaTime * 28f);

            float tiltX = isPressing ? 16f : 0f;
            if (tool == ToolId.CrowbarAndCutters) tiltX -= recoilKick * 52f;
            _cursorToolPivot.rotation = Quaternion.Slerp(_cursorToolPivot.rotation, Quaternion.Euler(tiltX, 0f, 0f), Time.deltaTime * 24f);

            if (_cursorToolRefs.TryGetValue(tool, out ToolVisualRefs vref))
            {
                float dt = Time.deltaTime;
                if (tool == ToolId.XRayScanner)
                {
                    if (vref.AnimatedPartA != null) vref.AnimatedPartA.Rotate(Vector3.forward, 260f * dt, Space.Self);
                    if (vref.EffectVisual != null) vref.EffectVisual.SetActive(true);
                }
                else if (tool == ToolId.MagnetGauntlet)
                {
                    if (vref.EffectVisual != null) vref.EffectVisual.SetActive(isPressing);
                }
                else if (tool == ToolId.AngleGrinderAndTorch)
                {
                    if (vref.AnimatedPartA != null) vref.AnimatedPartA.Rotate(Vector3.up, (isPressing ? 2400f : 420f) * dt, Space.Self);
                    if (vref.EffectVisual != null) vref.EffectVisual.SetActive(isPressing);
                }
                else if (tool == ToolId.EmpCannon)
                {
                    if (vref.AnimatedPartA != null) vref.AnimatedPartA.Rotate(Vector3.up, 220f * dt, Space.Self);
                    if (vref.EffectVisual != null) vref.EffectVisual.SetActive(_empFlashTimer > 0f);
                }
            }
        }

        private bool TryProjectMouseOntoBoxTop(Vector2 screenPos, out Vector3 hitWorld)
        {
            hitWorld = Vector3.zero;
            if (_cam == null || _crate == null) return false;

            Ray ray = _cam.ScreenPointToRay(screenPos);
            Plane topPlane = new Plane(Vector3.up, _crate.GetTopCenterWorldPos());
            if (topPlane.Raycast(ray, out float enter))
            {
                hitWorld = ray.GetPoint(enter);
                return true;
            }
            return false;
        }

        private void RefreshInstruction()
        {
            if (_crate == null)
            {
                ActiveInstructionText = string.Empty;
                return;
            }

            if (_crate.IsFlapsOpen)
            {
                ActiveInstructionText = !_crate.IsLootCollected
                    ? "NẮP ĐÃ MỞ! Click CHUỘT TRÁI (hoặc nhấn [E]) để lấy món đồ bên trong hộp!"
                    : "HỘP RỖNG! Nhấn [E] hoặc [Chuột Phải] vứt vỏ sang bên & rời bàn (đổi đồ [1..7] hoặc kéo hộp tiếp theo vào bàn!)";
                return;
            }

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            ToolId tool = gm != null && gm.PlayerTools != null ? gm.PlayerTools.CurrentTool : ToolId.BareHands;
            int pct = Mathf.RoundToInt(_crate.PeelProgress * 100f);

            switch (tool)
            {
                case ToolId.BareHands:
                    if (!_crate.IsEdgePried)
                    {
                        ActiveInstructionText = $"[1: TAY ROBOT] Nhấp CHUỘT PHẢI vào VÒNG SÁNG mép băng dính để cậy lên ({_crate.PryClicksDone}/{_crate.RequiredPryClicks})  |  Đổi đồ: [1..7]  |  [Esc]";
                    }
                    else
                    {
                        ActiveInstructionText = $"[1: TAY ROBOT] GIỮ CHUỘT PHẢI kéo chậm dọc giữa băng dính ({pct}%) — Mua Dao [2] để rọc 1 đường siêu nhanh!  |  [1..7]  |  [Esc]";
                    }
                    break;
                case ToolId.UtilityKnife:
                    ActiveInstructionText = $"[2: DAO RỌC x1.5–x2 TIỀN] Giữ CHUỘT TRÁI hoặc PHẢI lướt 1 đường dọc nắp hộp — KHÔNG cần cậy mép! ({pct}%)  |  [1..7]  |  [Esc]";
                    break;
                case ToolId.XRayScanner:
                    ActiveInstructionText = $"{_crate.GetXRayWorkbenchReport()}   |   Bấm [2] Dao / [4] Xà Beng / [6] Plasma / [7] EMP  |  [Esc]";
                    break;
                case ToolId.CrowbarAndCutters:
                    ActiveInstructionText = "[4: XÀ BENG TRỢ LỰC] Bấm 1 CLICK CHUỘT bất kỳ lên nắp hộp để NẠY BẬT TUNG TỨC THÌ! (Không cần lột!)  |  [1..7]  |  [Esc]";
                    break;
                case ToolId.MagnetGauntlet:
                    ActiveInstructionText = $"[5: GĂNG TỪ TÍNH] Giữ CHUỘT lên nắp hộp: Tự lột + Tự hút đồ + Tự phóng vỏ rỗng sang Máy Ép! ({pct}%)  |  [1..7]  |  [Esc]";
                    break;
                case ToolId.AngleGrinderAndTorch:
                    ActiveInstructionText = $"[6: PLASMA & GỠ KÍP] Giữ CHUỘT đốt bốc hơi sạch băng dính (ZERO rác!) + TỰ GỠ BOM x3 tiền! ({pct}%)  |  [1..7]  |  [Esc]";
                    break;
                case ToolId.EmpCannon:
                    ActiveInstructionText = "[7: SÚNG EMP] Bấm 1 CLICK phóng xung EMP xả an toàn Bẫy Điện & Quái Mimic (+$60-$100) rồi bật nắp!  |  [1..7]  |  [Esc]";
                    break;
            }
        }
    }
}
