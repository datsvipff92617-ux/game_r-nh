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
    /// Quản lý ĐỘI ROBOT TRỢ LÝ TỰ ĐỘNG trong kho (vật lý va chạm thật 100%, KHÔNG đi xuyên hộp/máy!):
    /// - CarrierBot (Robot Bốc Vác vàng): tự chạy ra biển 30.000 hộp rút hộp (làm đổ chồng thật!),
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

                float xOff = (role == HelperRobotRole.CarrierBot ? -1.4f : 1.4f) + (idx - 1) * 1.65f;
                float zOff = role == HelperRobotRole.CarrierBot ? 0f : -2.1f;
                botObj.transform.position = GameBalanceConfig.HelperBotDockPosition + new Vector3(xOff, 0.04f, zOff);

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

    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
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

        private const float BotRadius = 0.56f;
        private const float BotHeight = 1.48f;
        private const float FrontAisleZ = GameBalanceConfig.MegaSeaStartZ - 1.55f;
        private static readonly float[] AvoidAngles = { 0f, 38f, -38f, 74f, -74f, 112f, -112f };

        private HelperRobotRole _role;
        private int _slotIndex;
        private int _level;
        private BotState _state = BotState.IdleAtDock;

        private Rigidbody _rb;
        private CapsuleCollider _botCollider;
        private readonly RaycastHit[] _steerHits = new RaycastHit[10];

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
        private Collider _ignoredCarriedCollider;
        private PeeledWasteStrip _targetStrip;

        private bool _hasMoveGoal;
        private Vector3 _currentMoveGoal;
        private float _desiredMoveSpeed;
        private float _stateTimer;
        private float _retargetCooldown;
        private float _stuckTimer;
        private Vector3 _lastProgressCheckPos;
        private float _avoidSideBias = 1f;

        public void Initialize(HelperRobotRole role, int slotIndex, int level)
        {
            _role = role;
            _slotIndex = slotIndex;
            _level = Mathf.Max(1, level);
            _avoidSideBias = (slotIndex % 2 == 0) ? 1f : -1f;

            SetupPhysicsBody();
            BuildRobotVisual();
            RefreshLabel();
            _lastProgressCheckPos = transform.position;
        }

        public void SetUpgradeLevel(int level)
        {
            _level = Mathf.Max(1, level);
            RefreshLabel();
        }

        private void SetupPhysicsBody()
        {
            _rb = GetComponent<Rigidbody>();
            _botCollider = GetComponent<CapsuleCollider>();

            _botCollider.radius = BotRadius;
            _botCollider.height = BotHeight;
            _botCollider.center = new Vector3(0f, BotHeight * 0.5f, 0f);
            _botCollider.sharedMaterial = new PhysicsMaterial("HelperBotLowFriction")
            {
                dynamicFriction = 0.05f,
                staticFriction = 0.05f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };

            _rb.mass = 48f;
            _rb.linearDamping = 2.0f;
            _rb.angularDamping = 6.0f;
            _rb.useGravity = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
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

            ProceduralMeshFactory.CreateBeveledBox("ChassisBase", new Vector3(0f, 0.34f, 0f), new Vector3(0.88f, 0.32f, 0.96f), darkSteel, transform);
            GameObject wl = ProceduralMeshFactory.CreateCylinder("WheelL", new Vector3(-0.48f, 0.22f, 0f), new Vector3(0.44f, 0.14f, 0.44f), darkSteel, transform, Quaternion.Euler(0f, 0f, 90f));
            GameObject wr = ProceduralMeshFactory.CreateCylinder("WheelR", new Vector3(0.48f, 0.22f, 0f), new Vector3(0.44f, 0.14f, 0.44f), darkSteel, transform, Quaternion.Euler(0f, 0f, 90f));
            _wheelL = wl.transform;
            _wheelR = wr.transform;

            ProceduralMeshFactory.CreateBeveledBox("TorsoShell", new Vector3(0f, 0.78f, -0.04f), new Vector3(0.76f, 0.62f, 0.76f), bodyMat, transform);

            GameObject head = new GameObject("BotHeadPivot");
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 1.24f, 0f);
            ProceduralMeshFactory.CreateCylinder("HeadDome", Vector3.zero, new Vector3(0.48f, 0.30f, 0.48f), darkSteel, head.transform);
            ProceduralMeshFactory.CreateBeveledBox("VisorEye", new Vector3(0f, 0.02f, 0.22f), new Vector3(0.32f, 0.10f, 0.06f), eyeGlow, head.transform);
            _headPivot = head.transform;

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

            _keyBeaconBeam = ProceduralMeshFactory.CreateCylinder("RobotKeyFoundBeacon", new Vector3(0f, 8.0f, 0f), new Vector3(0.42f, 16.0f, 0.42f),
                ProceduralMaterialLibrary.GetXRayOverlayMaterial(false, true), transform);
            _keyBeaconBeam.SetActive(false);

            GameObject lblObj = new GameObject("BotLabel");
            lblObj.transform.SetParent(transform, false);
            lblObj.transform.localPosition = new Vector3(0f, 1.78f, 0f);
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

        private void AttachCarriedCrate(UnboxingCrate crate)
        {
            ReleaseCarriedCrateIfAny();
            _carriedCrate = crate;
            if (crate == null) return;

            crate.SetCarriedState(true);
            if (crate.Body != null) crate.Body.isKinematic = true;

            Collider crateCol = crate.GetComponent<Collider>();
            if (_botCollider != null && crateCol != null)
            {
                Physics.IgnoreCollision(_botCollider, crateCol, true);
                _ignoredCarriedCollider = crateCol;
            }
        }

        private void ReleaseCarriedCrateIfAny()
        {
            if (_botCollider != null && _ignoredCarriedCollider != null)
            {
                Physics.IgnoreCollision(_botCollider, _ignoredCarriedCollider, false);
            }
            _ignoredCarriedCollider = null;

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
            if (gm == null || gm.Phase != GamePhase.Playing)
            {
                _hasMoveGoal = false;
                return;
            }

            float dt = Time.deltaTime;
            if (_retargetCooldown > 0f) _retargetCooldown -= dt;

            if (_overheadLabel != null && gm.PlayerFps != null && gm.PlayerFps.PlayerCamera != null)
            {
                Vector3 toCam = gm.PlayerFps.PlayerCamera.transform.position - _overheadLabel.transform.position;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.01f)
                    _overheadLabel.transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
            }

            if (_carriedCrate != null)
            {
                if (_carriedCrate.IsDestroyedOrConsumed)
                {
                    ReleaseCarriedCrateIfAny();
                }
                else
                {
                    Vector3 holdPos = transform.position + transform.forward * 0.92f + Vector3.up * 1.12f;
                    _carriedCrate.transform.SetPositionAndRotation(holdPos, transform.rotation);
                }
            }

            // Chờ người chơi nhấn Nút Đỏ kéo Rèm Sắt lên trước khi xuất kích vào biển 30.000 hộp!
            if (gm.ShutterGate != null && !gm.ShutterGate.IsRevealed)
            {
                _hasMoveGoal = false;
                if (_headPivot != null) _headPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.8f + _slotIndex) * 28f, 0f);
                return;
            }

            float moveSpeed = GameBalanceConfig.HelperBotSpeedByLevel[Mathf.Clamp(_level, 1, GameBalanceConfig.HelperBotSpeedByLevel.Length - 1)];
            _hasMoveGoal = false;

            switch (_state)
            {
                case BotState.IdleAtDock:
                {
                    if (_retargetCooldown <= 0f) PickNextJob(gm);
                    break;
                }

                case BotState.MoveToVirtualCell:
                {
                    Vector3 approachPos = new Vector3(_targetMovePos.x, 0f, _targetMovePos.z - 1.40f);
                    if (SetNavGoalAndCheckArrival(approachPos, moveSpeed, 1.45f, dt, gm))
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

                        if (_role == HelperRobotRole.CarrierBot) PickupCrateAndSetDelivery(pulled, gm);
                        else StartUnboxingCrate(pulled);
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
                    if (SetNavGoalAndCheckArrival(new Vector3(p.x, 0f, p.z), moveSpeed, 1.65f, dt, gm))
                    {
                        UnboxingCrate target = _targetCrate;
                        _targetCrate = null;
                        if (_role == HelperRobotRole.CarrierBot)
                        {
                            if (target.IsEmptyReadyToDiscard) PickupCrateForCompactor(target);
                            else PickupCrateAndSetDelivery(target, gm);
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
                    if (SetNavGoalAndCheckArrival(new Vector3(p.x, 0f, p.z), moveSpeed, 1.45f, dt, gm))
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
                        ReleaseCarriedCrateIfAny();
                        _state = BotState.IdleAtDock;
                        break;
                    }

                    if (SetNavGoalAndCheckArrival(_targetMovePos, moveSpeed * 0.92f, 1.85f, dt, gm))
                    {
                        UnboxingCrate box = _carriedCrate;
                        ReleaseCarriedCrateIfAny();

                        if (gm.AutoUnboxer != null && gm.AutoUnboxer.IsInstalled && !gm.AutoUnboxer.IsBusy &&
                            Vector3.Distance(transform.position, gm.AutoUnboxer.IntakeDropPoint) <= 3.8f &&
                            gm.AutoUnboxer.TryAcceptCrate(box))
                        {
                            _state = BotState.IdleAtDock;
                            _retargetCooldown = 0.35f;
                            break;
                        }

                        if (box != null && !box.IsDestroyedOrConsumed && box.Body != null)
                        {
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
                        ReleaseCarriedCrateIfAny();
                        _state = BotState.IdleAtDock;
                        break;
                    }

                    Vector3 compTarget = GameBalanceConfig.CompactorPosition + new Vector3(3.1f, 0f, 0f);
                    if (SetNavGoalAndCheckArrival(compTarget, moveSpeed, 1.85f, dt, gm))
                    {
                        UnboxingCrate emptyBox = _carriedCrate;
                        ReleaseCarriedCrateIfAny();
                        if (emptyBox != null && !emptyBox.IsDestroyedOrConsumed)
                        {
                            gm.Compactor?.FeedFromBatch(1, emptyBox.EmptyBoxWeightKg, emptyBox.EmptyBoxRecycleValue);
                            emptyBox.ConsumeAndDestroyCrate();
                        }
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

        private void FixedUpdate()
        {
            if (_rb == null) return;
            UnboxItGameManager gm = UnboxItGameManager.Instance;

            Vector3 curPos = _rb.position;
            if (!_hasMoveGoal || gm == null || gm.Phase != GamePhase.Playing)
            {
                _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
                EnforceHardVirtualAndWallBounds(gm);
                return;
            }

            // Điều hướng 2 chặng qua hành lang mở (Z = 2.95m) để Robot KHÔNG BAO GIỜ cắt chéo xuyên tường 30.000 hộp!
            Vector3 navTarget = ComputeSafeCorridorWaypoint(curPos, _currentMoveGoal);
            Vector3 toTarget = new Vector3(navTarget.x - curPos.x, 0f, navTarget.z - curPos.z);
            float dist = toTarget.magnitude;

            if (dist > 0.08f)
            {
                Vector3 desiredDir = toTarget / dist;
                Vector3 steeredDir = ChooseSteeredDirection(curPos, desiredDir, gm);

                float speed = Mathf.Min(_desiredMoveSpeed, dist * 6f);
                Vector3 vel = steeredDir * speed;
                _rb.linearVelocity = new Vector3(vel.x, _rb.linearVelocity.y, vel.z);

                Quaternion targetRot = Quaternion.LookRotation(steeredDir, Vector3.up);
                _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, targetRot, Time.fixedDeltaTime * 9f));

                if (_wheelL != null) _wheelL.Rotate(Vector3.right, speed * 90f * Time.fixedDeltaTime, Space.Self);
                if (_wheelR != null) _wheelR.Rotate(Vector3.right, speed * 90f * Time.fixedDeltaTime, Space.Self);
            }
            else
            {
                _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
            }

            EnforceHardVirtualAndWallBounds(gm);
        }

        private void EnforceHardVirtualAndWallBounds(UnboxItGameManager gm)
        {
            Vector3 pos = _rb.position;
            bool corrected = false;

            // 1. Hàng rào toán học O(1) chống xuyên 100% đối với toàn bộ 30.000 hộp ảo!
            if (gm != null && gm.CrateSea != null)
            {
                if (gm.CrateSea.ResolveCircleAgainstVirtualSea(ref pos, BotRadius + 0.08f))
                {
                    corrected = true;
                }
            }

            // 2. Giữ chặt trong tường nhà kho & phía trước rèm sắt nếu rèm đang đóng
            float limitX = GameBalanceConfig.WarehouseHalfWidth - 1.2f;
            float minZ = GameBalanceConfig.WarehouseMinZ + 1.2f;
            float maxZ = (gm != null && gm.ShutterGate != null && !gm.ShutterGate.IsRevealed)
                ? (GameBalanceConfig.ShutterGatePosition.z - 1.0f)
                : (GameBalanceConfig.WarehouseMaxZ - 1.2f);

            float clampedX = Mathf.Clamp(pos.x, -limitX, limitX);
            float clampedZ = Mathf.Clamp(pos.z, minZ, maxZ);
            if (Mathf.Abs(clampedX - pos.x) > 0.001f || Mathf.Abs(clampedZ - pos.z) > 0.001f)
            {
                pos.x = clampedX;
                pos.z = clampedZ;
                corrected = true;
            }

            if (pos.y < 0.02f)
            {
                pos.y = 0.02f;
                corrected = true;
            }

            if (corrected)
            {
                _rb.position = pos;
            }
        }

        private static Vector3 ComputeSafeCorridorWaypoint(Vector3 curPos, Vector3 finalGoal)
        {
            bool curInsideSea = curPos.z > FrontAisleZ + 0.45f;
            bool goalInsideSea = finalGoal.z > FrontAisleZ + 0.45f;
            float dx = Mathf.Abs(finalGoal.x - curPos.x);

            // Đang ở sâu trong hẻm hộp mà muốn chuyển sang cột X khác → lùi thẳng ra hành lang mở trước!
            if (curInsideSea && dx > 0.70f)
            {
                return new Vector3(curPos.x, 0f, FrontAisleZ);
            }

            // Đang ở hành lang ngoài mà muốn đi sâu vào 1 cột cụ thể → đi ngang tới đúng trục X cột đó rồi mới tiến vào!
            if (!curInsideSea && goalInsideSea && dx > 0.65f)
            {
                return new Vector3(finalGoal.x, 0f, FrontAisleZ);
            }

            return finalGoal;
        }

        private Vector3 ChooseSteeredDirection(Vector3 curPos, Vector3 desiredDir, UnboxItGameManager gm)
        {
            Vector3 castOrigin = curPos + Vector3.up * 0.68f;
            const float checkDist = 1.30f;

            for (int i = 0; i < AvoidAngles.Length; i++)
            {
                float angle = AvoidAngles[i] * _avoidSideBias;
                Vector3 candidate = Quaternion.Euler(0f, angle, 0f) * desiredDir;

                // Kiểm tra chắn bởi tường 30.000 hộp ảo trước
                if (gm != null && gm.CrateSea != null &&
                    gm.CrateSea.IsPointBlockedByVirtualSea(curPos + candidate * 1.05f, BotRadius + 0.08f))
                {
                    continue;
                }

                // Kiểm tra chắn bởi hộp vật lý, Bàn Khui, Máy Bóc, Máy Ép, Robot khác bằng SphereCast NonAlloc!
                int hits = Physics.SphereCastNonAlloc(castOrigin, 0.44f, candidate, _steerHits, checkDist, ~0, QueryTriggerInteraction.Ignore);
                bool blocked = false;
                for (int h = 0; h < hits; h++)
                {
                    Collider col = _steerHits[h].collider;
                    if (col == null || col == _botCollider || col == _ignoredCarriedCollider) continue;

                    // Không né chính chiếc hộp mục tiêu mà Robot đang tiến tới nhặt/bóc!
                    if (_targetCrate != null && col.transform.IsChildOf(_targetCrate.transform)) continue;
                    if (_carriedCrate != null && col.transform.IsChildOf(_carriedCrate.transform)) continue;

                    blocked = true;
                    break;
                }

                if (!blocked) return candidate;
            }

            // Nếu bốn phía đều dày đặc hộp rơi: nhẹ nhàng đẩy theo hướng ngang né ra
            return Quaternion.Euler(0f, 65f * _avoidSideBias, 0f) * desiredDir;
        }

        private bool SetNavGoalAndCheckArrival(Vector3 goal, float speed, float stopDistance, float dt, UnboxItGameManager gm)
        {
            Vector3 cur = transform.position;
            float flatDist = Vector2.Distance(new Vector2(cur.x, cur.z), new Vector2(goal.x, goal.z));
            if (flatDist <= stopDistance)
            {
                _hasMoveGoal = false;
                _stuckTimer = 0f;
                return true;
            }

            _hasMoveGoal = true;
            _currentMoveGoal = goal;
            _desiredMoveSpeed = speed;

            // Phát hiện kẹt đường bởi đống hộp đổ: tự động dọn/chuyển mục tiêu thông minh sau 2.4 giây!
            if (Vector2.Distance(new Vector2(cur.x, cur.z), new Vector2(_lastProgressCheckPos.x, _lastProgressCheckPos.z)) > 0.35f)
            {
                _lastProgressCheckPos = cur;
                _stuckTimer = 0f;
            }
            else
            {
                _stuckTimer += dt;
                if (_stuckTimer > 2.4f)
                {
                    _stuckTimer = 0f;
                    _avoidSideBias = -_avoidSideBias;

                    // Nếu đang đi tìm hộp mà kẹt trước đống hộp đổ → chụp luôn hộp gần nhất trước mặt để dọn đường!
                    if (_carriedCrate == null && (_state == BotState.MoveToVirtualCell || _state == BotState.MoveToLooseCrate))
                    {
                        UnboxingCrate blockingLoose = gm.CrateSea?.FindLooseCrateForRobot(cur, false);
                        if (blockingLoose != null && Vector3.Distance(cur, blockingLoose.transform.position) < 4.5f)
                        {
                            _targetCrate = blockingLoose;
                            _state = BotState.MoveToLooseCrate;
                        }
                        else
                        {
                            _state = BotState.IdleAtDock;
                            _retargetCooldown = 0.35f;
                        }
                    }
                }
            }
            return false;
        }

        private void PickNextJob(UnboxItGameManager gm)
        {
            if (gm.CrateSea == null) return;
            _stuckTimer = 0f;
            _lastProgressCheckPos = transform.position;

            if (_role == HelperRobotRole.CarrierBot)
            {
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

                UnboxingCrate looseUnopened = gm.CrateSea.FindLooseCrateForRobot(transform.position, false);
                if (looseUnopened != null)
                {
                    _targetCrate = looseUnopened;
                    _state = BotState.MoveToLooseCrate;
                    RefreshLabel();
                    return;
                }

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
            AttachCarriedCrate(crate);

            if (gm.AutoUnboxer != null && gm.AutoUnboxer.IsInstalled)
            {
                _targetMovePos = gm.AutoUnboxer.IntakeDropPoint + new Vector3(0.45f, 0f, 0f);
            }
            else if (gm.ConveyorBuilder != null && gm.ConveyorBuilder.TryGetNearestBeltEntryForRobot(transform.position, out Vector3 beltPos))
            {
                _targetMovePos = beltPos;
            }
            else
            {
                _targetMovePos = GameBalanceConfig.WorkbenchPosition + new Vector3(2.55f + _slotIndex * 0.55f, 0f, 0.7f);
            }

            _state = BotState.DeliverCrate;
            RefreshLabel();
        }

        private void PickupCrateForCompactor(UnboxingCrate emptyBox)
        {
            AttachCarriedCrate(emptyBox);
            _state = BotState.DeliverWasteToCompactor;
            RefreshLabel();
        }

        private void StartUnboxingCrate(UnboxingCrate crate)
        {
            _targetCrate = crate;
            _hasMoveGoal = false;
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
