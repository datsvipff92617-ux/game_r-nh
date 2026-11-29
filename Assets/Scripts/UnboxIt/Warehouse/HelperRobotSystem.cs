using System.Collections.Generic;
using UnityEngine;

namespace UnboxIt
{
    public enum HelperRobotRole
    {
        CarrierBot,
        UnboxerBot
    }

    /// <summary>
    /// Quản lý ĐỘI ROBOT TRỢ LÝ TỰ ĐỘNG trong kho:
    /// - CarrierBot (Robot Bốc Vác vàng): tự chạy ra biển 120.000 hộp rút hộp (làm đổ chồng thật!),
    ///   chở vào Máy Tự Động Bóc hoặc thả lên Băng Chuyền bạn đặt, và tự dọn vỏ hộp/băng dính rác sang Máy Ép!
    /// - UnboxerBot (Robot Bóc Hộp xanh ngọc): tự rút & dùng tia laser bóc hộp kiếm tiền hộ bạn,
    ///   và HÚ CÒI + BẮN CỘT SÁNG VÀNG LÊN TRỜI ngay khi bóc trúng CHIẾC CHÌA KHÓA VÀNG!
    /// </summary>
    public class HelperRobotManager : MonoBehaviour
    {
        public int CarrierLevel { get; private set; }
        public int UnboxerLevel { get; private set; }
        public int ActiveCarrierCount => _carriers.Count;
        public int ActiveUnboxerCount => _unboxers.Count;

        private readonly List<AutonomousHelperRobot> _carriers = new List<AutonomousHelperRobot>(4);
        private readonly List<AutonomousHelperRobot> _unboxers = new List<AutonomousHelperRobot>(4);

        public void SetCarrierLevel(int level)
        {
            CarrierLevel = Mathf.Clamp(level, 0, GameBalanceConfig.HelperBotSpeedByLevel.Length - 1);
            SyncBotRoster(_carriers, HelperRobotRole.CarrierBot, CarrierLevel);
        }

        public void SetUnboxerLevel(int level)
        {
            UnboxerLevel = Mathf.Clamp(level, 0, GameBalanceConfig.UnboxerBotPeelTimeByLevel.Length - 1);
            SyncBotRoster(_unboxers, HelperRobotRole.UnboxerBot, UnboxerLevel);
        }

        public void ClearAllRobots()
        {
            for (int i = 0; i < _carriers.Count; i++)
            {
                if (_carriers[i] != null) Destroy(_carriers[i].gameObject);
            }
            _carriers.Clear();

            for (int i = 0; i < _unboxers.Count; i++)
            {
                if (_unboxers[i] != null) Destroy(_unboxers[i].gameObject);
            }
            _unboxers.Clear();

            CarrierLevel = 0;
            UnboxerLevel = 0;
        }

        private void SyncBotRoster(List<AutonomousHelperRobot> list, HelperRobotRole role, int targetCount)
        {
            for (int i = list.Count - 1; i >= targetCount; i--)
            {
                if (list[i] != null) Destroy(list[i].gameObject);
                list.RemoveAt(i);
            }

            while (list.Count < targetCount)
            {
                int idx = list.Count;
                GameObject botObj = new GameObject($"{role}_{idx + 1}");
                botObj.transform.SetParent(transform, false);

                float xOff = (role == HelperRobotRole.CarrierBot ? -1.4f : 1.4f) + (idx - 1) * 1.45f;
                float zOff = role == HelperRobotRole.CarrierBot ? 0f : -1.8f;
                botObj.transform.position = GameBalanceConfig.HelperBotDockPosition + new Vector3(xOff, 0f, zOff);

                AutonomousHelperRobot bot = botObj.AddComponent<AutonomousHelperRobot>();
                bot.Initialize(role, idx, targetCount);
                list.Add(bot);
            }

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null) list[i].SetUpgradeLevel(targetCount);
            }
        }
    }

    public class AutonomousHelperRobot : MonoBehaviour
    {
        private enum BotState
        {
            IdleAtDock,
            MoveToVirtualCell,
            MoveToLooseCrate,
            MoveToWasteStrip,
            DeliverCrate,
            DeliverWasteToCompactor,
            UnboxingCrate,
            StunnedRepair,
            FoundKeyCelebration
        }

        private HelperRobotRole _role;
        private int _slotIndex;
        private int _level;
        private BotState _state = BotState.IdleAtDock;

        private Transform _headPivot;
        private Transform _forkOrArmsPivot;
        private Transform _wheelL;
        private Transform _wheelR;
        private GameObject _laserBeamVisual;
        private GameObject _keyBeaconBeam;
        private TextMesh _overheadLabel;

        private int _targetCol;
        private int _targetRow;
        private int _targetTier;
        private Vector3 _targetMovePos;
        private UnboxingCrate _targetCrate;
        private UnboxingCrate _carriedCrate;
        private PeeledWasteStrip _targetStrip;
        private float _stateTimer;
        private float _retargetCooldown;

        public void Initialize(HelperRobotRole role, int slotIndex, int level)
        {
            _role = role;
            _slotIndex = slotIndex;
            _level = Mathf.Max(1, level);
            BuildRobotVisual();
            RefreshLabel();
        }

        public void SetUpgradeLevel(int level)
        {
            _level = Mathf.Max(1, level);
            RefreshLabel();
        }

        private void BuildRobotVisual()
        {
            Material darkSteel = ProceduralMaterialLibrary.GetSolid("BotDarkSteel", new Color(0.15f, 0.18f, 0.22f), 0.55f, 0.78f);
            Material bodyMat = _role == HelperRobotRole.CarrierBot
                ? ProceduralMaterialLibrary.GetSolid("CarrierBotYellow", new Color(0.94f, 0.72f, 0.14f), 0.45f, 0.28f)
                : ProceduralMaterialLibrary.GetSolid("UnboxerBotTeal", new Color(0.14f, 0.62f, 0.58f), 0.48f, 0.42f);
            Material chrome = ProceduralMaterialLibrary.GetSolid("ToolChromeSteel", new Color(0.84f, 0.88f, 0.92f), 0.85f, 0.94f);
            Material eyeGlow = _role == HelperRobotRole.CarrierBot
                ? ProceduralMaterialLibrary.GetSolid("ToolCyanGlow", new Color(0.20f, 0.92f, 1.0f), 0.9f, 0f, new Color(0.35f, 1.85f, 2.30f))
                : ProceduralMaterialLibrary.GetSolid("KeyGoldPBR", new Color(1.0f, 0.84f, 0.20f), 0.88f, 0.94f, new Color(0.95f, 0.68f, 0.10f));

            // Khung gầm & 2 bánh xe trụ lăn thật
            ProceduralMeshFactory.CreateBeveledBox("ChassisBase", new Vector3(0f, 0.34f, 0f), new Vector3(0.88f, 0.32f, 0.96f), darkSteel, transform);
            GameObject wl = ProceduralMeshFactory.CreateCylinder("WheelL", new Vector3(-0.48f, 0.22f, 0f), new Vector3(0.44f, 0.14f, 0.44f), darkSteel, transform, Quaternion.Euler(0f, 0f, 90f));
            GameObject wr = ProceduralMeshFactory.CreateCylinder("WheelR", new Vector3(0.48f, 0.22f, 0f), new Vector3(0.44f, 0.14f, 0.44f), darkSteel, transform, Quaternion.Euler(0f, 0f, 90f));
            _wheelL = wl.transform;
            _wheelR = wr.transform;

            // Thân giáp Robot
            ProceduralMeshFactory.CreateBeveledBox("TorsoShell", new Vector3(0f, 0.78f, -0.04f), new Vector3(0.76f, 0.62f, 0.76f), bodyMat, transform);

            // Đầu cảm biến xoay quan sát
            GameObject head = new GameObject("BotHeadPivot");
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 1.24f, 0f);
            ProceduralMeshFactory.CreateCylinder("HeadDome", Vector3.zero, new Vector3(0.48f, 0.30f, 0.48f), darkSteel, head.transform);
            ProceduralMeshFactory.CreateBeveledBox("VisorEye", new Vector3(0f, 0.02f, 0.22f), new Vector3(0.32f, 0.10f, 0.06f), eyeGlow, head.transform);
            _headPivot = head.transform;

            // Càng nâng (CarrierBot) HOẶC Cặp tay dao laser cắt băng dính (UnboxerBot)
            GameObject arms = new GameObject("BotArmsPivot");
            arms.transform.SetParent(transform, false);
            arms.transform.localPosition = new Vector3(0f, 0.62f, 0.42f);
            _forkOrArmsPivot = arms.transform;

            if (_role == HelperRobotRole.CarrierBot)
            {
                ProceduralMeshFactory.CreateBeveledBox("ForkLeft", new Vector3(-0.28f, -0.14f, 0.34f), new Vector3(0.10f, 0.07f, 0.72f), chrome, arms.transform);
                ProceduralMeshFactory.CreateBeveledBox("ForkRight", new Vector3(0.28f, -0.14f, 0.34f), new Vector3(0.10f, 0.07f, 0.72f), chrome, arms.transform);
            }
            else
            {
                ProceduralMeshFactory.CreateBeveledBox("CutterArmL", new Vector3(-0.34f, 0.06f, 0.26f), new Vector3(0.10f, 0.10f, 0.56f), chrome, arms.transform);
                ProceduralMeshFactory.CreateBeveledBox("CutterArmR", new Vector3(0.34f, 0.06f, 0.26f), new Vector3(0.10f, 0.10f, 0.56f), chrome, arms.transform);

                Material laserMat = ProceduralMaterialLibrary.GetSolid("ToolPlasmaGlow", new Color(1.0f, 0.58f, 0.12f), 0.95f, 0f, new Color(3.2f, 1.45f, 0.25f));
                _laserBeamVisual = ProceduralMeshFactory.CreateCylinder("UnboxLaserBeam", new Vector3(0f, 0.04f, 0.65f), new Vector3(0.05f, 0.72f, 0.05f), laserMat, arms.transform, Quaternion.Euler(90f, 0f, 0f));
                _laserBeamVisual.SetActive(false);
            }

            // Cột sáng vàng bắn thẳng lên trần khi Robot Bóc Hộp tìm ra Chiếc Chìa Khóa Vàng!
            _keyBeaconBeam = ProceduralMeshFactory.CreateCylinder("RobotKeyFoundBeacon", new Vector3(0f, 8.0f, 0f), new Vector3(0.42f, 16.0f, 0.42f),
                ProceduralMaterialLibrary.GetXRayOverlayMaterial(false, true), transform);
            _keyBeaconBeam.SetActive(false);

            GameObject lblObj = new GameObject("BotLabel");
            lblObj.transform.SetParent(transform, false);
            lblObj.transform.localPosition = new Vector3(0f, 1.72f, 0f);
            _overheadLabel = lblObj.AddComponent<TextMesh>();
            _overheadLabel.fontSize = 26;
            _overheadLabel.characterSize = 0.048f;
            _overheadLabel.anchor = TextAnchor.MiddleCenter;
            _overheadLabel.alignment = TextAlignment.Center;
            _overheadLabel.color = _role == HelperRobotRole.CarrierBot ? new Color(1f, 0.90f, 0.42f) : new Color(0.45f, 1f, 0.88f);
        }

        private void OnDestroy()
        {
            ReleaseCarriedCrateIfAny();
        }

        private void ReleaseCarriedCrateIfAny()
        {
            if (_carriedCrate != null && !_carriedCrate.IsDestroyedOrConsumed)
            {
                _carriedCrate.SetCarriedState(false);
                if (_carriedCrate.Body != null)
                {
                    _carriedCrate.Body.isKinematic = false;
                    _carriedCrate.Body.useGravity = true;
                }
            }
            _carriedCrate = null;
        }

        private void Update()
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null || gm.Phase != GamePhase.Playing) return;

            float dt = Time.deltaTime;
            if (_retargetCooldown > 0f) _retargetCooldown -= dt;

            // Quay nhãn hướng về phía người chơi cho dễ đọc
            if (_overheadLabel != null && gm.PlayerFps != null && gm.PlayerFps.PlayerCamera != null)
            {
                Vector3 toCam = gm.PlayerFps.PlayerCamera.transform.position - _overheadLabel.transform.position;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.01f)
                {
                    _overheadLabel.transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
                }
            }

            // Giữ hộp đang kẹp trên càng nâng đi mượt theo Robot
            if (_carriedCrate != null)
            {
                if (_carriedCrate.IsDestroyedOrConsumed)
                {
                    _carriedCrate = null;
                }
                else
                {
                    Vector3 holdPos = transform.position + transform.forward * 0.95f + Vector3.up * 0.92f;
                    _carriedCrate.transform.SetPositionAndRotation(holdPos, transform.rotation);
                }
            }

            // Chờ người chơi nhấn Nút Đỏ kéo Rèm Sắt lên trước khi xuất kích vào biển 120.000 hộp!
            if (gm.ShutterGate != null && !gm.ShutterGate.IsRevealed)
            {
                if (_headPivot != null) _headPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.8f + _slotIndex) * 28f, 0f);
                return;
            }

            float moveSpeed = GameBalanceConfig.HelperBotSpeedByLevel[Mathf.Clamp(_level, 1, GameBalanceConfig.HelperBotSpeedByLevel.Length - 1)];

            switch (_state)
            {
                case BotState.IdleAtDock:
                {
                    if (_retargetCooldown <= 0f)
                    {
                        PickNextJob(gm);
                    }
                    break;
                }

                case BotState.MoveToVirtualCell:
                {
                    Vector3 approachPos = new Vector3(_targetMovePos.x, 0f, _targetMovePos.z - 1.35f);
                    if (MoveTowardsFlat(approachPos, moveSpeed, dt, 1.35f))
                    {
                        UnboxingCrate pulled = gm.CrateSea != null
                            ? gm.CrateSea.ExtractVirtualCrate(_targetCol, _targetRow, _targetTier, Vector3.back)
                            : null;
                        if (pulled == null)
                        {
                            _state = BotState.IdleAtDock;
                            _retargetCooldown = 0.4f;
                            break;
                        }

                        if (_role == HelperRobotRole.CarrierBot)
                        {
                            PickupCrateAndSetDelivery(pulled, gm);
                        }
                        else
                        {
                            StartUnboxingCrate(pulled);
                        }
                    }
                    break;
                }

                case BotState.MoveToLooseCrate:
                {
                    if (_targetCrate == null || _targetCrate.IsDestroyedOrConsumed || _targetCrate.IsBeingCarried || _targetCrate.IsMountedOnWorkbench)
                    {
                        _targetCrate = null;
                        _state = BotState.IdleAtDock;
                        break;
                    }

                    Vector3 p = _targetCrate.transform.position;
                    if (MoveTowardsFlat(new Vector3(p.x, 0f, p.z), moveSpeed, dt, 1.55f))
                    {
                        UnboxingCrate target = _targetCrate;
                        _targetCrate = null;
                        if (_role == HelperRobotRole.CarrierBot)
                        {
                            if (target.IsEmptyReadyToDiscard)
                            {
                                PickupCrateForCompactor(target);
                            }
                            else
                            {
                                PickupCrateAndSetDelivery(target, gm);
                            }
                        }
                        else
                        {
                            StartUnboxingCrate(target);
                        }
                    }
                    break;
                }

                case BotState.MoveToWasteStrip:
                {
                    if (_targetStrip == null || _targetStrip.IsConsumed)
                    {
                        _targetStrip = null;
                        _state = BotState.IdleAtDock;
                        break;
                    }
                    Vector3 p = _targetStrip.transform.position;
                    if (MoveTowardsFlat(new Vector3(p.x, 0f, p.z), moveSpeed, dt, 1.35f))
                    {
                        float val = _targetStrip.CashValue;
                        float wt = _targetStrip.WeightKg;
                        _targetStrip.ConsumeAndDestroy();
                        _targetStrip = null;
                        gm.Compactor?.FeedFromBatch(1, wt, val);
                        _state = BotState.IdleAtDock;
                        _retargetCooldown = 0.25f;
                    }
                    break;
                }

                case BotState.DeliverCrate:
                {
                    if (_carriedCrate == null || _carriedCrate.IsDestroyedOrConsumed)
                    {
                        _carriedCrate = null;
                        _state = BotState.IdleAtDock;
                        break;
                    }

                    if (MoveTowardsFlat(_targetMovePos, moveSpeed * 0.92f, dt, 1.55f))
                    {
                        UnboxingCrate box = _carriedCrate;
                        _carriedCrate = null;
                        box.SetCarriedState(false);

                        // Nếu điểm đến là Máy Tự Động Bóc & máy đang rảnh → nạp thẳng vào buồng cắt!
                        if (gm.AutoUnboxer != null && gm.AutoUnboxer.IsInstalled && !gm.AutoUnboxer.IsBusy &&
                            Vector3.Distance(transform.position, gm.AutoUnboxer.IntakeDropPoint) <= 3.6f &&
                            gm.AutoUnboxer.TryAcceptCrate(box))
                        {
                            _state = BotState.IdleAtDock;
                            _retargetCooldown = 0.35f;
                            break;
                        }

                        if (box.Body != null)
                        {
                            box.Body.isKinematic = false;
                            box.Body.useGravity = true;
                            box.transform.position = _targetMovePos + Vector3.up * 0.85f;
                            box.Body.linearVelocity = Vector3.zero;
                        }
                        _state = BotState.IdleAtDock;
                        _retargetCooldown = 0.45f;
                    }
                    break;
                }

                case BotState.DeliverWasteToCompactor:
                {
                    if (_carriedCrate == null || _carriedCrate.IsDestroyedOrConsumed)
                    {
                        _carriedCrate = null;
                        _state = BotState.IdleAtDock;
                        break;
                    }

                    Vector3 compTarget = GameBalanceConfig.CompactorPosition + new Vector3(2.8f, 0f, 0f);
                    if (MoveTowardsFlat(compTarget, moveSpeed, dt, 1.6f))
                    {
                        UnboxingCrate emptyBox = _carriedCrate;
                        _carriedCrate = null;
                        gm.Compactor?.FeedFromBatch(1, emptyBox.EmptyBoxWeightKg, emptyBox.EmptyBoxRecycleValue);
                        emptyBox.ConsumeAndDestroyCrate();
                        _state = BotState.IdleAtDock;
                        _retargetCooldown = 0.35f;
                    }
                    break;
                }

                case BotState.UnboxingCrate:
                {
                    if (_targetCrate == null || _targetCrate.IsDestroyedOrConsumed || _targetCrate.IsFlapsOpen)
                    {
                        if (_laserBeamVisual != null) _laserBeamVisual.SetActive(false);
                        _targetCrate = null;
                        _state = BotState.IdleAtDock;
                        break;
                    }

                    // Hướng mặt & chĩa tia laser cắt thẳng vào nắp hộp đang bóc
                    Vector3 toBox = _targetCrate.transform.position - transform.position;
                    toBox.y = 0f;
                    if (toBox.sqrMagnitude > 0.01f)
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toBox.normalized, Vector3.up), dt * 10f);

                    if (_laserBeamVisual != null) _laserBeamVisual.SetActive(true);
                    if (_forkOrArmsPivot != null)
                        _forkOrArmsPivot.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 18f) * 14f, Mathf.Cos(Time.time * 14f) * 12f, 0f);

                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                    {
                        if (_laserBeamVisual != null) _laserBeamVisual.SetActive(false);
                        FinishBotUnboxing(gm);
                    }
                    break;
                }

                case BotState.StunnedRepair:
                {
                    if (_headPivot != null) _headPivot.Rotate(Vector3.up, 320f * dt, Space.Self);
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                    {
                        _state = BotState.IdleAtDock;
                        RefreshLabel();
                    }
                    break;
                }

                case BotState.FoundKeyCelebration:
                {
                    if (_headPivot != null) _headPivot.Rotate(Vector3.up, 220f * dt, Space.Self);
                    if (gm.HasMasterKey)
                    {
                        if (_keyBeaconBeam != null) _keyBeaconBeam.SetActive(false);
                        _state = BotState.IdleAtDock;
                        RefreshLabel();
                    }
                    break;
                }
            }
        }

        private void PickNextJob(UnboxItGameManager gm)
        {
            if (gm.CrateSea == null) return;

            if (_role == HelperRobotRole.CarrierBot)
            {
                // Ưu tiên dọn vỏ hộp rỗng & tờ băng dính trên sàn vào Máy Ép nếu đang có rác!
                UnboxingCrate emptyBox = gm.CrateSea.FindLooseCrateForRobot(transform.position, true);
                if (emptyBox != null)
                {
                    _targetCrate = emptyBox;
                    _state = BotState.MoveToLooseCrate;
                    RefreshLabel();
                    return;
                }

                if (PeeledWasteStrip.ActiveStrips.Count > 0)
                {
                    PeeledWasteStrip strip = PeeledWasteStrip.ActiveStrips[0];
                    if (strip != null && !strip.IsConsumed && strip.CanInteract())
                    {
                        _targetStrip = strip;
                        _state = BotState.MoveToWasteStrip;
                        RefreshLabel();
                        return;
                    }
                }

                // Lấy hộp chưa mở rơi sẵn trên sàn (do chồng đổ) chở vào Máy Tự Động Bóc / Băng Chuyền / cạnh Bàn
                UnboxingCrate looseUnopened = gm.CrateSea.FindLooseCrateForRobot(transform.position, false);
                if (looseUnopened != null)
                {
                    _targetCrate = looseUnopened;
                    _state = BotState.MoveToLooseCrate;
                    RefreshLabel();
                    return;
                }

                // Không có hộp rơi sẵn -> chạy ra rút trực tiếp từ Biển 120.000 Hộp!
                int colOffset = (_slotIndex - 1) * 7 + Random.Range(-4, 5);
                if (gm.CrateSea.TryFindFrontCellForRobot(colOffset, out _targetCol, out _targetRow, out _targetTier, out _targetMovePos))
                {
                    _state = BotState.MoveToVirtualCell;
                    RefreshLabel();
                }
                else
                {
                    _retargetCooldown = 1.0f;
                }
            }
            else
            {
                // UnboxerBot: Ưu tiên bóc hộp rơi trên sàn gần biển hộp, hoặc rút trực tiếp từ 120.000 hộp để săn Chìa Khóa Vàng!
                UnboxingCrate loose = gm.CrateSea.FindLooseCrateForRobot(transform.position, false);
                if (loose != null)
                {
                    _targetCrate = loose;
                    _state = BotState.MoveToLooseCrate;
                    RefreshLabel();
                    return;
                }

                int colOffset = (_slotIndex - 1) * 9 + Random.Range(-5, 6);
                if (gm.CrateSea.TryFindFrontCellForRobot(colOffset, out _targetCol, out _targetRow, out _targetTier, out _targetMovePos))
                {
                    _state = BotState.MoveToVirtualCell;
                    RefreshLabel();
                }
                else
                {
                    _retargetCooldown = 1.0f;
                }
            }
        }

        private void PickupCrateAndSetDelivery(UnboxingCrate crate, UnboxItGameManager gm)
        {
            _carriedCrate = crate;
            crate.SetCarriedState(true);
            if (crate.Body != null) crate.Body.isKinematic = true;

            // Quyết định điểm giao thông minh: 1) Máy Tự Động Bóc -> 2) Băng Chuyền người chơi tự đặt -> 3) Bên cạnh Bàn Khui
            if (gm.AutoUnboxer != null && gm.AutoUnboxer.IsInstalled)
            {
                _targetMovePos = gm.AutoUnboxer.IntakeDropPoint;
            }
            else if (gm.ConveyorBuilder != null && gm.ConveyorBuilder.TryGetNearestBeltEntryForRobot(transform.position, out Vector3 beltPos))
            {
                _targetMovePos = beltPos;
            }
            else
            {
                _targetMovePos = GameBalanceConfig.WorkbenchPosition + new Vector3(2.35f + _slotIndex * 0.55f, 0f, 0.6f);
            }

            _state = BotState.DeliverCrate;
            RefreshLabel();
        }

        private void PickupCrateForCompactor(UnboxingCrate emptyBox)
        {
            _carriedCrate = emptyBox;
            emptyBox.SetCarriedState(true);
            if (emptyBox.Body != null) emptyBox.Body.isKinematic = true;
            _state = BotState.DeliverWasteToCompactor;
            RefreshLabel();
        }

        private void StartUnboxingCrate(UnboxingCrate crate)
        {
            _targetCrate = crate;
            _stateTimer = GameBalanceConfig.UnboxerBotPeelTimeByLevel[Mathf.Clamp(_level, 1, GameBalanceConfig.UnboxerBotPeelTimeByLevel.Length - 1)];
            _state = BotState.UnboxingCrate;
            RefreshLabel();
        }

        private void FinishBotUnboxing(UnboxItGameManager gm)
        {
            UnboxingCrate crate = _targetCrate;
            _targetCrate = null;
            if (crate == null || crate.IsDestroyedOrConsumed)
            {
                _state = BotState.IdleAtDock;
                return;
            }

            // NẾU ROBOT BÓC TRÚNG CHIẾC CHÌA KHÓA VÀNG!!
            if (crate.ContainsKeyShard)
            {
                Vector3 keyPos = crate.transform.position + Vector3.up * 0.95f;
                crate.ForceFinishAutoUnboxAsEmptyShell();
                gm.CrateSea?.SpawnKeyShardPickup(keyPos);
                if (_keyBeaconBeam != null) _keyBeaconBeam.SetActive(true);
                _state = BotState.FoundKeyCelebration;
                RefreshLabel();
                UnboxItEvents.RaiseHazardAlert("ROBOT BÓC HỘ ĐÃ TÌM THẤY CHIẾC CHÌA KHÓA VÀNG!! Chạy tới cột sáng vàng nhấn [E] lấy ngay!", new Color(1f, 0.88f, 0.22f));
                return;
            }

            bool hadHazard = crate.HazardType != CrateHazardType.None && !crate.IsHazardNeutralized;
            int cash = crate.BaseLootCashValue;
            crate.ForceFinishAutoUnboxAsEmptyShell();

            if (hadHazard)
            {
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ElectricZap, transform.position, 0.55f);
                gm.AddMoney(cash, true);
                _state = BotState.StunnedRepair;
                _stateTimer = 2.4f;
                RefreshLabel();
                return;
            }

            gm.AddMoney(cash, true);
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.TapeRip, transform.position, 0.40f, 1.1f, 1.25f);
            _state = BotState.IdleAtDock;
            _retargetCooldown = 0.4f;
            RefreshLabel();
        }

        private bool MoveTowardsFlat(Vector3 target, float speed, float dt, float stopDistance)
        {
            Vector3 cur = transform.position;
            Vector3 delta = new Vector3(target.x - cur.x, 0f, target.z - cur.z);
            float dist = delta.magnitude;
            if (dist <= stopDistance) return true;

            Vector3 dir = delta / dist;
            transform.position = cur + dir * Mathf.Min(dist, speed * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), dt * 9f);

            if (_wheelL != null) _wheelL.Rotate(Vector3.right, speed * 90f * dt, Space.Self);
            if (_wheelR != null) _wheelR.Rotate(Vector3.right, speed * 90f * dt, Space.Self);
            return false;
        }

        private void RefreshLabel()
        {
            if (_overheadLabel == null) return;
            if (_state == BotState.FoundKeyCelebration)
            {
                _overheadLabel.text = "★ TÌM THẤY CHÌA KHÓA VÀNG!! ★";
                _overheadLabel.color = new Color(1f, 0.90f, 0.22f);
                return;
            }
            if (_state == BotState.StunnedRepair)
            {
                _overheadLabel.text = "Đang xả bẫy tự sửa...";
                return;
            }
            _overheadLabel.text = _role == HelperRobotRole.CarrierBot
                ? $"Robot Bốc Vác #{_slotIndex + 1}"
                : $"Robot Bóc Hộ #{_slotIndex + 1}";
        }
    }
}
