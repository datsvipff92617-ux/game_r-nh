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
    /// - Phân khu làm việc riêng biệt cho từng con + khóa giữ mục tiêu (Reservation) → KHÔNG BAO GIỜ tụ đám vào cùng 1 hộp!
    /// - Lực tách đàn Boids giữ khoảng cách mượt mà giữa các Robot.
    /// - Khung gầm xe ủi nặng (180kg) + cản trước đẩy dạt mọi thùng hàng rơi chắn lối → KHÔNG BAO GIỜ bị kẹt bởi đống hộp đổ!
    /// </summary>
    public class HelperRobotManager : MonoBehaviour
    {
        public int CarrierLevel { get; private set; }
        public int UnboxerLevel { get; private set; }
        public int ActiveCarrierCount => _carriers.Count;
        public int ActiveUnboxerCount => _unboxers.Count;

        public readonly List<AutonomousHelperRobot> AllRobots = new List<AutonomousHelperRobot>(8);
        public readonly HashSet<UnboxingCrate> ReservedCrates = new HashSet<UnboxingCrate>();
        public readonly HashSet<int> ReservedCols = new HashSet<int>();
        public readonly HashSet<PeeledWasteStrip> ReservedStrips = new HashSet<PeeledWasteStrip>();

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

            AllRobots.Clear();
            ReservedCrates.Clear();
            ReservedCols.Clear();
            ReservedStrips.Clear();
            CarrierLevel = 0;
            UnboxerLevel = 0;
        }

        public void ReserveCrate(UnboxingCrate crate)
        {
            if (crate != null) ReservedCrates.Add(crate);
        }

        public void ReleaseCrate(UnboxingCrate crate)
        {
            if (crate != null) ReservedCrates.Remove(crate);
        }

        public void ReserveCol(int col)
        {
            if (col >= 0) ReservedCols.Add(col);
        }

        public void ReleaseCol(int col)
        {
            if (col >= 0) ReservedCols.Remove(col);
        }

        public void ReserveStrip(PeeledWasteStrip strip)
        {
            if (strip != null) ReservedStrips.Add(strip);
        }

        public void ReleaseStrip(PeeledWasteStrip strip)
        {
            if (strip != null) ReservedStrips.Remove(strip);
        }

        private void SyncBotRoster(List<AutonomousHelperRobot> list, HelperRobotRole role, int targetCount)
        {
            for (int i = list.Count - 1; i >= targetCount; i--)
            {
                if (list[i] != null)
                {
                    AllRobots.Remove(list[i]);
                    Destroy(list[i].gameObject);
                }
                list.RemoveAt(i);
            }

            while (list.Count < targetCount)
            {
                int idx = list.Count;
                GameObject botObj = new GameObject($"{role}_{idx + 1}");
                botObj.transform.SetParent(transform, false);

                // Tách vị trí xuất phát rộng rãi 2.4m mỗi con để không chạm nhau từ giây đầu
                float xOff = (role == HelperRobotRole.CarrierBot ? -2.2f : 2.2f) + (idx - 1) * 2.4f;
                float zOff = role == HelperRobotRole.CarrierBot ? 0.4f : -2.2f;
                botObj.transform.position = GameBalanceConfig.HelperBotDockPosition + new Vector3(xOff, 0.04f, zOff);

                AutonomousHelperRobot bot = botObj.AddComponent<AutonomousHelperRobot>();
                bot.Initialize(this, role, idx, targetCount);
                list.Add(bot);
                AllRobots.Add(bot);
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

        private const float BotRadius = 0.40f;
        private const float VirtualClearanceRadius = 0.43f;
        private const float BotHeight = 1.44f;
        private const float FrontAisleZ = GameBalanceConfig.MegaSeaStartZ - 1.35f;
        private const float BottomTierPullChance = 0.55f;
        private const int MinColSpacingBetweenBots = 2;
        private const int LooseCratePilePriorityCount = 24;
        private const float LooseCrateRandomRange = 28.0f;
        private static readonly float[] AvoidAngles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f, 148f, -148f };

        private HelperRobotManager _manager;
        private HelperRobotRole _role;
        private int _slotIndex;
        private int _level;
        private BotState _state = BotState.IdleAtDock;

        private Rigidbody _rb;
        private CapsuleCollider _botCollider;
        private readonly RaycastHit[] _steerHits = new RaycastHit[10];
        private readonly Collider[] _shoveHits = new Collider[16];

        private Transform _headPivot;
        private Transform _forkOrArmsPivot;
        private Transform _wheelL;
        private Transform _wheelR;
        private GameObject _laserBeamVisual;
        private GameObject _keyBeaconBeam;
        private TextMesh _overheadLabel;

        private int _reservedCol = -1;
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
        private float _retreatTimer;
        private Vector3 _retreatGoal;
        private UnboxingCrate _blacklistedCrate;
        private float _blacklistUntilTime;
        private int _blacklistedCol = -1;
        private float _blacklistedColUntilTime;

        public void Initialize(HelperRobotManager manager, HelperRobotRole role, int slotIndex, int level)
        {
            _manager = manager;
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
                dynamicFriction = 0.04f,
                staticFriction = 0.04f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };

            // Khung gầm Robot nặng 180kg giúp dễ dàng đẩy dạt các đống hộp rơi chắn đường mà không bị kẹt!
            // Khóa trục Y + xoay để Robot chạy phẳng mượt trên sàn kho (Y = 0) mà không bị kẹt/nhảy vật lý!
            // linearDamping = 0 vì chúng ta điều khiển trực tiếp vận tốc ngang mỗi FixedUpdate (không bị lực cản kéo tụt tốc).
            _rb.mass = 180f;
            _rb.linearDamping = 0f;
            _rb.angularDamping = 6.0f;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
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

            ProceduralMeshFactory.CreateBeveledBox("ChassisBase", new Vector3(0f, 0.34f, 0f), new Vector3(0.76f, 0.32f, 0.88f), darkSteel, transform);
            // Cản đẩy thùng phía trước (Front Bulldozer Bumper)
            ProceduralMeshFactory.CreateBeveledBox("FrontPlowBumper", new Vector3(0f, 0.30f, 0.48f), new Vector3(0.82f, 0.24f, 0.14f), chrome, transform);
            GameObject wl = ProceduralMeshFactory.CreateCylinder("WheelL", new Vector3(-0.40f, 0.22f, 0f), new Vector3(0.42f, 0.12f, 0.42f), darkSteel, transform, Quaternion.Euler(0f, 0f, 90f));
            GameObject wr = ProceduralMeshFactory.CreateCylinder("WheelR", new Vector3(0.40f, 0.22f, 0f), new Vector3(0.42f, 0.12f, 0.42f), darkSteel, transform, Quaternion.Euler(0f, 0f, 90f));
            _wheelL = wl.transform;
            _wheelR = wr.transform;

            ProceduralMeshFactory.CreateBeveledBox("TorsoShell", new Vector3(0f, 0.78f, -0.04f), new Vector3(0.68f, 0.60f, 0.70f), bodyMat, transform);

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
            ClearReservations();
            ReleaseCarriedCrateIfAny();
        }

        private void ClearReservations()
        {
            if (_manager != null)
            {
                if (_targetCrate != null) _manager.ReleaseCrate(_targetCrate);
                if (_reservedCol >= 0) _manager.ReleaseCol(_reservedCol);
                if (_targetStrip != null) _manager.ReleaseStrip(_targetStrip);
            }
            _targetCrate = null;
            _reservedCol = -1;
            _targetStrip = null;
        }

        private void SetTargetStrip(PeeledWasteStrip strip)
        {
            if (_manager != null && _targetStrip != null) _manager.ReleaseStrip(_targetStrip);
            _targetStrip = strip;
            if (_manager != null && _targetStrip != null) _manager.ReserveStrip(_targetStrip);
        }

        private void SetTargetCrate(UnboxingCrate crate)
        {
            if (_manager != null && _targetCrate != null) _manager.ReleaseCrate(_targetCrate);
            _targetCrate = crate;
            if (_manager != null && _targetCrate != null) _manager.ReserveCrate(_targetCrate);
        }

        private void SetReservedCol(int col)
        {
            if (_manager != null && _reservedCol >= 0) _manager.ReleaseCol(_reservedCol);
            _reservedCol = col;
            if (_manager != null && _reservedCol >= 0) _manager.ReserveCol(_reservedCol);
        }

        private void AttachCarriedCrate(UnboxingCrate crate)
        {
            ReleaseCarriedCrateIfAny();
            _carriedCrate = crate;
            if (crate == null) return;

            _manager?.ReserveCrate(crate);
            crate.SetCarriedState(true);
            if (crate.Body != null)
            {
                if (!crate.Body.isKinematic)
                {
                    crate.Body.linearVelocity = Vector3.zero;
                    crate.Body.angularVelocity = Vector3.zero;
                }
                crate.Body.isKinematic = true;
            }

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

            if (_carriedCrate != null)
            {
                _manager?.ReleaseCrate(_carriedCrate);
                if (!_carriedCrate.IsDestroyedOrConsumed)
                {
                    _carriedCrate.SetCarriedState(false);
                    if (_carriedCrate.Body != null)
                    {
                        _carriedCrate.Body.isKinematic = false;
                        _carriedCrate.Body.useGravity = true;
                    }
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
                    Vector3 holdPos = transform.position + transform.forward * 0.92f + Vector3.up * 1.15f;
                    _carriedCrate.transform.SetPositionAndRotation(holdPos, transform.rotation);
                }
            }

            if (gm.ShutterGate != null && !gm.ShutterGate.IsRevealed)
            {
                _hasMoveGoal = false;
                if (_headPivot != null) _headPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.8f + _slotIndex) * 28f, 0f);
                return;
            }

            float moveSpeed = GameBalanceConfig.HelperBotSpeedByLevel[Mathf.Clamp(_level, 1, GameBalanceConfig.HelperBotSpeedByLevel.Length - 1)];
            _hasMoveGoal = false;

            // Nhịp lùi thoát kẹt ngắn (nếu vừa bị ép góc bởi máy/cột/robot khác): lùi thẳng ra hành lang rộng rồi tiếp tục làm việc!
            if (_retreatTimer > 0f)
            {
                _retreatTimer -= dt;
                _hasMoveGoal = true;
                _currentMoveGoal = _retreatGoal;
                _desiredMoveSpeed = moveSpeed;
                float rDist = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(_retreatGoal.x, _retreatGoal.z));
                if (rDist <= 0.75f || _retreatTimer <= 0f)
                {
                    _retreatTimer = 0f;
                    _lastProgressCheckPos = transform.position;
                    _stuckTimer = 0f;
                }
                return;
            }

            switch (_state)
            {
                case BotState.IdleAtDock:
                {
                    if (_retargetCooldown <= 0f) PickNextJob(gm);
                    break;
                }

                case BotState.MoveToVirtualCell:
                {
                    Vector3 approachPos = new Vector3(_targetMovePos.x, 0f, _targetMovePos.z - 1.05f);
                    if (SetNavGoalAndCheckArrival(approachPos, moveSpeed, 1.65f, dt, gm))
                    {
                        int col = _targetCol;
                        int row = _targetRow;
                        int tier = _targetTier;
                        SetReservedCol(-1);

                        UnboxingCrate pulled = gm.CrateSea != null
                            ? gm.CrateSea.ExtractVirtualCrate(col, row, tier, Vector3.back)
                            : null;
                        if (pulled == null)
                        {
                            _state = BotState.IdleAtDock;
                            _retargetCooldown = 0.35f;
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
                        SetTargetCrate(null);
                        _state = BotState.IdleAtDock;
                        break;
                    }

                    Vector3 p = _targetCrate.transform.position;
                    if (SetNavGoalAndCheckArrival(new Vector3(p.x, 0f, p.z), moveSpeed, 1.85f, dt, gm))
                    {
                        UnboxingCrate target = _targetCrate;
                        Vector3 pulledOrigin = target.transform.position;
                        SetTargetCrate(null);

                        // Đánh thức toàn bộ các hộp đang đè phía trên (kể cả khi Robot rút hộp ở dưới cùng đống hộp đổ!)
                        gm.CrateSea?.WakeCratesAbove(pulledOrigin);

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
                        SetTargetStrip(null);
                        _state = BotState.IdleAtDock;
                        break;
                    }
                    Vector3 p = _targetStrip.transform.position;
                    if (SetNavGoalAndCheckArrival(new Vector3(p.x, 0f, p.z), moveSpeed, 1.55f, dt, gm))
                    {
                        PeeledWasteStrip strip = _targetStrip;
                        SetTargetStrip(null);
                        float val = strip.CashValue;
                        float wt = strip.WeightKg;
                        strip.ConsumeAndDestroy();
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

                    if (SetNavGoalAndCheckArrival(_targetMovePos, moveSpeed * 0.94f, 1.95f, dt, gm))
                    {
                        UnboxingCrate box = _carriedCrate;
                        ReleaseCarriedCrateIfAny();

                        if (gm.AutoUnboxer != null && gm.AutoUnboxer.IsInstalled && !gm.AutoUnboxer.IsBusy &&
                            Vector3.Distance(transform.position, gm.AutoUnboxer.IntakeDropPoint) <= 4.0f &&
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

                    Vector3 compTarget = GameBalanceConfig.CompactorPosition + new Vector3(3.2f, 0f, 0f);
                    if (SetNavGoalAndCheckArrival(compTarget, moveSpeed, 1.95f, dt, gm))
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
                        SetTargetCrate(null);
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
                // Khi đứng yên vẫn nhẹ nhàng tách ra nếu có Robot khác đụng sát vào
                Vector3 idleSep = ComputeBotSeparationVector(curPos);
                if (idleSep.sqrMagnitude > 0.04f)
                {
                    _rb.WakeUp();
                    Vector3 push = idleSep.normalized * 1.8f;
                    _rb.linearVelocity = new Vector3(push.x, 0f, push.z);
                }
                else
                {
                    _rb.linearVelocity = Vector3.zero;
                }
                EnforceHardVirtualAndWallBounds(gm);
                return;
            }

            _rb.WakeUp();

            // 1. Điều hướng 2 chặng qua hành lang mở tránh cắt chéo xuyên tường 30.000 hộp
            Vector3 navTarget = _retreatTimer > 0f
                ? _currentMoveGoal
                : ComputeSafeCorridorWaypoint(curPos, _currentMoveGoal);
            Vector3 toTarget = new Vector3(navTarget.x - curPos.x, 0f, navTarget.z - curPos.z);
            float dist = toTarget.magnitude;

            if (dist > 0.08f)
            {
                Vector3 desiredDir = toTarget / dist;

                // 2. Cộng lực tách đàn Boids vừa đủ để các Robot KHÔNG BAO GIỜ tụ đám dính vào nhau
                // nhưng vẫn không triệt tiêu hướng tiến vào mục tiêu!
                Vector3 sep = ComputeBotSeparationVector(curPos);
                Vector3 combined = desiredDir + sep * 0.65f;
                combined.y = 0f;
                if (combined.sqrMagnitude > 0.01f) desiredDir = combined.normalized;

                Vector3 steeredDir = ChooseSteeredDirection(curPos, desiredDir, gm);

                float speed = Mathf.Min(_desiredMoveSpeed, Mathf.Max(2.4f, dist * 5.5f));
                Vector3 vel = steeredDir * speed;
                _rb.linearVelocity = new Vector3(vel.x, 0f, vel.z);

                Quaternion targetRot = Quaternion.LookRotation(steeredDir, Vector3.up);
                _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, targetRot, Time.fixedDeltaTime * 9f));

                if (_wheelL != null) _wheelL.Rotate(Vector3.right, speed * 90f * Time.fixedDeltaTime, Space.Self);
                if (_wheelR != null) _wheelR.Rotate(Vector3.right, speed * 90f * Time.fixedDeltaTime, Space.Self);

                // 3. CẢN XE ỦI PHÍA TRƯỚC: Đẩy dạt mạnh toàn bộ thùng hàng rơi chắn trước mặt ra hai bên để Robot KHÔNG BAO GIỜ bị kẹt!
                ShoveBlockingCratesOutOfPath(curPos, steeredDir);
            }
            else
            {
                _rb.linearVelocity = Vector3.zero;
            }

            EnforceHardVirtualAndWallBounds(gm);
        }

        private Vector3 ComputeBotSeparationVector(Vector3 myPos)
        {
            if (_manager == null) return Vector3.zero;
            Vector3 repel = Vector3.zero;
            const float minSpacing = 2.15f;

            for (int i = 0; i < _manager.AllRobots.Count; i++)
            {
                AutonomousHelperRobot other = _manager.AllRobots[i];
                if (other == null || other == this) continue;
                Vector3 diff = myPos - other.transform.position;
                diff.y = 0f;
                float d = diff.magnitude;
                if (d < minSpacing)
                {
                    Vector3 pushDir = d > 0.02f ? (diff / d) : new Vector3(_avoidSideBias, 0f, -0.5f).normalized;
                    float weight = (minSpacing - d) / minSpacing;
                    repel += pushDir * (weight * 1.15f);
                }
            }
            return repel;
        }

        /// <summary>
        /// Cản ủi phía trước Robot: đẩy dạt thực sự mọi hộp vật lý đang chắn trước mặt sang hai bên & về phía trước
        /// giúp Robot tự mở đường thoát khỏi đống hộp đổ mà không bao giờ bị kẹt!
        /// </summary>
        private void ShoveBlockingCratesOutOfPath(Vector3 curPos, Vector3 moveDir)
        {
            Vector3 bumperCenter = curPos + moveDir * 0.85f + Vector3.up * 0.60f;
            int count = Physics.OverlapSphereNonAlloc(bumperCenter, 1.15f, _shoveHits, ~0, QueryTriggerInteraction.Ignore);
            Vector3 rightDir = Vector3.Cross(Vector3.up, moveDir).normalized;

            for (int i = 0; i < count; i++)
            {
                Collider col = _shoveHits[i];
                if (col == null || col == _botCollider || col == _ignoredCarriedCollider) continue;

                UnboxingCrate crate = col.GetComponentInParent<UnboxingCrate>();
                if (crate == null || crate.IsDestroyedOrConsumed || crate.IsMountedOnWorkbench || crate.IsBeingCarried) continue;
                if (crate == _targetCrate || crate == _carriedCrate) continue;
                if (crate.Body == null || crate.Body.isKinematic) continue;

                crate.Body.WakeUp();
                Vector3 toCrate = crate.transform.position - curPos;
                toCrate.y = 0f;
                float sideSign = Vector3.Dot(toCrate, rightDir) >= 0f ? 1f : -1f;
                Vector3 shoveDir = (moveDir * 0.55f + rightDir * (sideSign * 0.85f) + Vector3.up * 0.14f).normalized;
                crate.Body.AddForce(shoveDir * (16.0f * Time.fixedDeltaTime), ForceMode.VelocityChange);
            }
        }

        private void EnforceHardVirtualAndWallBounds(UnboxItGameManager gm)
        {
            float dt = Time.fixedDeltaTime;
            if (dt <= 1e-5f) return;

            float limitX = GameBalanceConfig.WarehouseHalfWidth - 1.0f;
            float minZ = GameBalanceConfig.WarehouseMinZ + 1.0f;
            float maxZ = (gm != null && gm.ShutterGate != null && !gm.ShutterGate.IsRevealed)
                ? (GameBalanceConfig.ShutterGatePosition.z - 0.85f)
                : (GameBalanceConfig.WarehouseMaxZ - 1.0f);

            // Dự đoán vị trí bước vật lý tiếp theo (nextPos) và điều chỉnh THUẦN bằng vận tốc tuyến tính!
            // TUYỆT ĐỐI KHÔNG gọi _rb.position hay _rb.MovePosition xen kẽ với dynamic linearVelocity (tránh PhysX 5 khóa cứng Robot!).
            Vector3 curPos = _rb.position;
            Vector3 vel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            Vector3 nextPos = curPos + vel * dt;

            bool adjusted = false;
            if (gm != null && gm.CrateSea != null)
            {
                if (gm.CrateSea.ResolveCircleAgainstVirtualSea(ref nextPos, VirtualClearanceRadius))
                {
                    adjusted = true;
                }
            }

            float clampedX = Mathf.Clamp(nextPos.x, -limitX, limitX);
            float clampedZ = Mathf.Clamp(nextPos.z, minZ, maxZ);
            if (Mathf.Abs(clampedX - nextPos.x) > 0.0005f || Mathf.Abs(clampedZ - nextPos.z) > 0.0005f)
            {
                nextPos.x = clampedX;
                nextPos.z = clampedZ;
                adjusted = true;
            }

            if (adjusted)
            {
                Vector3 safeVel = new Vector3((nextPos.x - curPos.x) / dt, 0f, (nextPos.z - curPos.z) / dt);
                float maxAllowed = Mathf.Max(_desiredMoveSpeed, 6.5f) * 1.35f;
                if (safeVel.sqrMagnitude > maxAllowed * maxAllowed)
                {
                    safeVel = safeVel.normalized * maxAllowed;
                }
                _rb.linearVelocity = safeVel;
            }
        }

        private static Vector3 ComputeSafeCorridorWaypoint(Vector3 curPos, Vector3 finalGoal)
        {
            // Chỉ coi là "ở sâu bên trong hẻm 30.000 hộp" khi thực sự vượt qua mép tường hộp (MegaSeaStartZ = 4.5m).
            // Tránh 100% hiện tượng giật đi giật lại ở khoảng trống hành lang phía trước (Z = 2.5..4.3m)!
            const float seaEntryThresholdZ = GameBalanceConfig.MegaSeaStartZ - 0.10f;
            bool curInsideSea = curPos.z > seaEntryThresholdZ;
            bool goalInsideSea = finalGoal.z > seaEntryThresholdZ;
            float dx = Mathf.Abs(finalGoal.x - curPos.x);

            if (curInsideSea && dx > 0.65f)
            {
                return new Vector3(curPos.x, 0f, FrontAisleZ);
            }

            if (!curInsideSea && goalInsideSea && dx > 0.65f)
            {
                return new Vector3(finalGoal.x, 0f, FrontAisleZ);
            }

            return finalGoal;
        }

        private Vector3 ChooseSteeredDirection(Vector3 curPos, Vector3 desiredDir, UnboxItGameManager gm)
        {
            Vector3 castOrigin = curPos + Vector3.up * 0.66f;
            const float checkDist = 1.05f;

            for (int i = 0; i < AvoidAngles.Length; i++)
            {
                float angle = AvoidAngles[i] * _avoidSideBias;
                Vector3 candidate = Quaternion.Euler(0f, angle, 0f) * desiredDir;

                // Kiểm tra tường 30.000 hộp ảo ở cự ly gần 0.45m (lọt mượt vào hẻm 1 cột rộng 1.00m!)
                if (gm != null && gm.CrateSea != null &&
                    gm.CrateSea.IsPointBlockedByVirtualSea(curPos + candidate * 0.45f, VirtualClearanceRadius))
                {
                    continue;
                }

                // CHỈ né cỗ máy cố định (Bàn Khui, Máy Bóc, Máy Ép, Cửa Hàng, Tường) & Robot khác —
                // KHÔNG né hộp vật lý rời trên sàn vì Robot sẽ tự ủi đẩy dạt chúng ra!
                int hits = Physics.SphereCastNonAlloc(castOrigin, 0.34f, candidate, _steerHits, checkDist, ~0, QueryTriggerInteraction.Ignore);
                bool blocked = false;
                for (int h = 0; h < hits; h++)
                {
                    Collider col = _steerHits[h].collider;
                    if (col == null || col == _botCollider || col == _ignoredCarriedCollider) continue;
                    if (col.GetComponentInParent<UnboxingCrate>() != null) continue;
                    if (col.GetComponentInParent<ScrapItem>() != null) continue;
                    if (col.GetComponentInParent<PeeledWasteStrip>() != null) continue;
                    if (col.GetComponentInParent<VirtualCrateColliderTag>() != null) continue;

                    blocked = true;
                    break;
                }

                if (!blocked) return candidate;
            }

            // Nếu bị kẹt 3 phía sát tường hộp -> tự quay đầu lùi ra khoảng trống phía Nam kho!
            return new Vector3(_avoidSideBias * 0.45f, 0f, -0.89f).normalized;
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

            if (Vector2.Distance(new Vector2(cur.x, cur.z), new Vector2(_lastProgressCheckPos.x, _lastProgressCheckPos.z)) > 0.38f)
            {
                _lastProgressCheckPos = cur;
                _stuckTimer = 0f;
            }
            else
            {
                _stuckTimer += dt;
                if (_stuckTimer > 1.8f)
                {
                    _stuckTimer = 0f;
                    _avoidSideBias = -_avoidSideBias;

                    // Kích hoạt nhịp lùi thoát kẹt 0.85s ra hành lang mở & tạm bỏ qua mục tiêu vừa bị chắn trong 6s
                    _retreatTimer = 0.85f;
                    float safeZ = Mathf.Clamp(Mathf.Min(cur.z - 1.8f, FrontAisleZ - 0.5f), GameBalanceConfig.WarehouseMinZ + 2.0f, FrontAisleZ);
                    float safeX = Mathf.Clamp(cur.x + _avoidSideBias * 2.2f, -GameBalanceConfig.WarehouseHalfWidth + 2.0f, GameBalanceConfig.WarehouseHalfWidth - 2.0f);
                    _retreatGoal = new Vector3(safeX, 0f, safeZ);

                    if (_carriedCrate == null)
                    {
                        if (_targetCrate != null)
                        {
                            _blacklistedCrate = _targetCrate;
                            _blacklistUntilTime = Time.time + 6.0f;
                        }
                        if (_reservedCol >= 0)
                        {
                            _blacklistedCol = _reservedCol;
                            _blacklistedColUntilTime = Time.time + 6.0f;
                        }
                        ClearReservations();
                        _state = BotState.IdleAtDock;
                        _retargetCooldown = 0.25f;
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
            ClearReservations();

            HashSet<UnboxingCrate> reservedCrates = _manager != null ? _manager.ReservedCrates : null;
            HashSet<int> reservedCols = _manager != null ? _manager.ReservedCols : null;
            HashSet<PeeledWasteStrip> reservedStrips = _manager != null ? _manager.ReservedStrips : null;
            UnboxingCrate skipCrate = Time.time < _blacklistUntilTime ? _blacklistedCrate : null;
            int skipCol = Time.time < _blacklistedColUntilTime ? _blacklistedCol : -1;

            // Tự động cân bằng giữa việc nhặt/bóc hộp rơi ngẫu nhiên trên sàn và rút hộp ngẫu nhiên mới từ tường 30.000 hộp!
            float preferLooseChance = gm.CrateSea.LiveUnopenedCrateCount >= LooseCratePilePriorityCount ? 0.65f : 0.40f;

            if (_role == HelperRobotRole.CarrierBot)
            {
                // 1. Ưu tiên dọn vỏ hộp rỗng ngẫu nhiên (không trùng với Robot khác) về Máy Ép kiếm tiền
                UnboxingCrate emptyBox = gm.CrateSea.FindRandomLooseCrateForRobot(transform.position, true, LooseCrateRandomRange, reservedCrates, skipCrate);
                if (emptyBox != null)
                {
                    SetTargetCrate(emptyBox);
                    _state = BotState.MoveToLooseCrate;
                    RefreshLabel();
                    return;
                }

                // 2. Dọn băng dính rác ngẫu nhiên (có khóa ReservedStrips để KHÔNG 2 Robot nào cùng nhắm 1 mảnh rác!)
                PeeledWasteStrip strip = PickRandomUnreservedStrip(reservedStrips);
                if (strip != null)
                {
                    SetTargetStrip(strip);
                    _state = BotState.MoveToWasteStrip;
                    RefreshLabel();
                    return;
                }

                // 3. Xen kẽ ngẫu nhiên: rút hộp bất kỳ trên sàn (kể cả hộp nằm dưới đáy chồng đổ) HOẶC rút hộp bất kỳ trên toàn tường 30.000 hộp (kể cả tầng đáy tier = 0!)
                if (Random.value < preferLooseChance)
                {
                    UnboxingCrate looseUnopened = gm.CrateSea.FindRandomLooseCrateForRobot(transform.position, false, LooseCrateRandomRange, reservedCrates, skipCrate);
                    if (looseUnopened != null)
                    {
                        SetTargetCrate(looseUnopened);
                        _state = BotState.MoveToLooseCrate;
                        RefreshLabel();
                        return;
                    }
                }

                if (gm.CrateSea.TryFindRandomExposedCell(reservedCols, MinColSpacingBetweenBots, BottomTierPullChance, out _targetCol, out _targetRow, out _targetTier, out _targetMovePos, skipCol))
                {
                    SetReservedCol(_targetCol);
                    _state = BotState.MoveToVirtualCell;
                    RefreshLabel();
                    return;
                }

                UnboxingCrate fallbackLoose = gm.CrateSea.FindRandomLooseCrateForRobot(transform.position, false, LooseCrateRandomRange, reservedCrates, skipCrate);
                if (fallbackLoose != null)
                {
                    SetTargetCrate(fallbackLoose);
                    _state = BotState.MoveToLooseCrate;
                    RefreshLabel();
                    return;
                }

                _retargetCooldown = 0.55f;
            }
            else
            {
                // Robot Bóc Hộ: lấy ngẫu nhiên hộp rơi trên sàn (kể cả hộp đáy) HOẶC rút thẳng hộp ngẫu nhiên bất kỳ trên tường 30.000 hộp (kể cả tầng đáy làm đổ cả chồng!), tuyệt đối không trùng nhau!
                if (Random.value < preferLooseChance)
                {
                    UnboxingCrate loose = gm.CrateSea.FindRandomLooseCrateForRobot(transform.position, false, LooseCrateRandomRange, reservedCrates, skipCrate);
                    if (loose != null)
                    {
                        SetTargetCrate(loose);
                        _state = BotState.MoveToLooseCrate;
                        RefreshLabel();
                        return;
                    }
                }

                if (gm.CrateSea.TryFindRandomExposedCell(reservedCols, MinColSpacingBetweenBots, BottomTierPullChance, out _targetCol, out _targetRow, out _targetTier, out _targetMovePos, skipCol))
                {
                    SetReservedCol(_targetCol);
                    _state = BotState.MoveToVirtualCell;
                    RefreshLabel();
                    return;
                }

                UnboxingCrate fallbackLoose = gm.CrateSea.FindRandomLooseCrateForRobot(transform.position, false, LooseCrateRandomRange, reservedCrates, skipCrate);
                if (fallbackLoose != null)
                {
                    SetTargetCrate(fallbackLoose);
                    _state = BotState.MoveToLooseCrate;
                    RefreshLabel();
                    return;
                }

                _retargetCooldown = 0.55f;
            }
        }

        private static PeeledWasteStrip PickRandomUnreservedStrip(HashSet<PeeledWasteStrip> reservedStrips)
        {
            PeeledWasteStrip chosen = null;
            int count = 0;
            for (int i = 0; i < PeeledWasteStrip.ActiveStrips.Count; i++)
            {
                PeeledWasteStrip s = PeeledWasteStrip.ActiveStrips[i];
                if (s == null || s.IsConsumed || !s.CanInteract()) continue;
                if (reservedStrips != null && reservedStrips.Contains(s)) continue;
                count++;
                if (Random.Range(0, count) == 0) chosen = s;
            }
            return chosen;
        }

        private void PickupCrateAndSetDelivery(UnboxingCrate crate, UnboxItGameManager gm)
        {
            AttachCarriedCrate(crate);

            if (gm.AutoUnboxer != null && gm.AutoUnboxer.IsInstalled)
            {
                _targetMovePos = gm.AutoUnboxer.IntakeDropPoint + new Vector3(0.55f, 0f, (_slotIndex - 1) * 0.5f);
            }
            else if (gm.ConveyorBuilder != null && gm.ConveyorBuilder.TryGetNearestBeltEntryForRobot(transform.position, out Vector3 beltPos))
            {
                _targetMovePos = beltPos;
            }
            else
            {
                _targetMovePos = GameBalanceConfig.WorkbenchPosition + new Vector3(2.65f + _slotIndex * 0.95f, 0f, 0.8f);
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
            SetTargetCrate(crate);
            _hasMoveGoal = false;
            _stateTimer = GameBalanceConfig.UnboxerBotPeelTimeByLevel[Mathf.Clamp(_level, 1, GameBalanceConfig.UnboxerBotPeelTimeByLevel.Length - 1)];
            _state = BotState.UnboxingCrate;
            RefreshLabel();
        }

        private void FinishBotUnboxing(UnboxItGameManager gm)
        {
            UnboxingCrate crate = _targetCrate;
            SetTargetCrate(null);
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
