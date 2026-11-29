using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Hộp hàng VẬT LÝ THẬT rỗng ruột (4 vách + đáy + 2 cánh nắp mở trên bản lề) với 1 DẢI BĂNG DÍNH XANH LIỀN MẠCH:
    /// - Rút hộp từ chồng -> đánh thức vật lý các hộp phía trên để trọng lực làm đổ chồng hộp thật sự!
    /// - Đặt lên Bàn Khui Hàng -> vào Mini-Game cận cảnh: dùng Chuột Phải cậy vết mép băng dính xanh ở đầu hộp,
    ///   rồi giữ Chuột Phải kéo miết dọc theo dải băng dính liền mạch (phần dính thu ngắn, cuộn xanh lớn dần ngay tại mũi chuột!).
    /// - Lột xong 100% -> cả cuộn băng dính xanh rời ra rơi xuống bàn/sàn (để dọn vào Máy Phân Hủy) và 2 cánh nắp bật mở 118°!
    /// - Không phát âm thanh gõ/giật nền ngẫu nhiên từ xa gây khó chịu.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(BoxCollider))]
    public class UnboxingCrate : MonoBehaviour
    {
        public CrateType CrateType { get; private set; }
        public CrateHazardType HazardType { get; private set; }
        public Vector3 BoxSize { get; private set; }
        public bool ContainsKeyShard { get; private set; }
        public bool IsHighValueLoot { get; private set; }

        public bool IsEdgePried { get; private set; }
        public int PryClicksDone { get; private set; }
        public int RequiredPryClicks => (CrateType == CrateType.WoodLocked || CrateType == CrateType.SteelSealed) ? 4 : 3;
        public float SealResistance => CrateType switch
        {
            CrateType.WoodLocked => 1.75f,
            CrateType.SteelSealed => 2.25f,
            CrateType.AnomalousHazard => 1.25f,
            _ => 1.0f
        };
        public int CrowbarHitsDone { get; private set; }
        public float PeelProgress { get; private set; }
        public bool IsSealBroken { get; private set; }
        public bool IsFlapsOpen { get; private set; }
        public bool IsLootCollected { get; private set; }
        public bool IsOpened => IsSealBroken;
        public bool IsEmptyReadyToDiscard => IsFlapsOpen && IsLootCollected && !IsBombArmed;
        public bool IsDestroyedOrConsumed { get; private set; }

        public bool IsBombArmed { get; private set; }
        public bool IsHazardNeutralized { get; private set; }
        public bool IsBeingCarried { get; private set; }
        public bool IsMountedOnWorkbench => _mountedWorkbench != null;
        public bool IsScanned => _xrayTimer > 0f;
        public float FuseRemaining => _fuseTimer;
        public float EmptyBoxRecycleValue => Mathf.Max(6f, _baseValue * 0.28f);
        public float EmptyBoxWeightKg => _weightKg * 0.55f;
        public int BaseLootCashValue => Mathf.Max(12, Mathf.RoundToInt(_baseValue));
        public Rigidbody Body { get; private set; }

        private EndlessCrateSeaManager _seaManager;
        private UnboxingWorkbench _mountedWorkbench;
        private float _baseValue;
        private float _weightKg;
        private float _xrayTimer;
        private float _fuseTimer;
        private float _tickAccum;
        private float _flapOpenProgress;
        private float _peelSoundCooldown;
        private bool _wasPulledFromStack;

        private Transform _flapLeftPivot;
        private Transform _flapRightPivot;
        private Transform _sealVisualRoot;
        private Transform _stuckTapeTransform;
        private Transform _frontFoldedEnd;
        private Transform _backFoldedEnd;
        private Transform _edgeNotchTransform;
        private Transform _curlingRollTransform;
        private GameObject _edgeHighlightRing;
        private GameObject _xrayShell;
        private MeshRenderer _xrayRenderer;
        private MeshRenderer _hazardLedRenderer;
        private Light _fuseLight;
        private GameObject _bombVisualInside;
        private InsideCrateLootPickup _insideLootPickup;
        private KeyShardPickup _insideKeyPickup;
        private Material _sealMaterial;

        public void Initialize(
            EndlessCrateSeaManager manager,
            CrateType crateType,
            CrateHazardType hazard,
            bool containsKeyShard,
            bool highValueLoot,
            Vector3 boxSize,
            PhysicsMaterial frictionMat = null)
        {
            _seaManager = manager;
            CrateType = crateType;
            HazardType = hazard;
            ContainsKeyShard = containsKeyShard;
            IsHighValueLoot = highValueLoot;
            BoxSize = boxSize;

            SetupStatsByType(crateType);
            BuildHollowCrateWithContinuousBlueTape(boxSize);

            Body = GetComponent<Rigidbody>();
            Body.mass = Mathf.Clamp(_weightKg * 0.72f, 1.8f, 7.5f);
            Body.linearDamping = 0.28f;
            Body.angularDamping = 0.48f;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            BoxCollider col = GetComponent<BoxCollider>();
            col.size = boxSize;
            if (frictionMat != null) col.sharedMaterial = frictionMat;
        }

        private void SetupStatsByType(CrateType type)
        {
            switch (type)
            {
                case CrateType.CardboardSmall:
                    _baseValue = 22f; _weightKg = 2.2f; break;
                case CrateType.FragileLoot:
                    _baseValue = 42f; _weightKg = 2.6f; break;
                case CrateType.WoodLocked:
                    _baseValue = 78f; _weightKg = 4.6f; break;
                case CrateType.SteelSealed:
                    _baseValue = 150f; _weightKg = 6.8f; break;
                case CrateType.AnomalousHazard:
                    _baseValue = 85f; _weightKg = 3.8f; break;
                default:
                    _baseValue = 24f; _weightKg = 2.2f; break;
            }
            if (IsHighValueLoot) _baseValue *= 1.85f;
            if (ContainsKeyShard) _baseValue *= 1.4f;
        }

        private void BuildHollowCrateWithContinuousBlueTape(Vector3 size)
        {
            float w = size.x;
            float h = size.y;
            float d = size.z;
            float t = Mathf.Clamp(Mathf.Min(w, d) * 0.055f, 0.032f, 0.048f);

            Material outerMat = ProceduralMaterialLibrary.GetCrateMaterial(CrateType);
            Material innerMat = ProceduralMaterialLibrary.GetSolid($"CrateInterior_{CrateType}", new Color(0.28f, 0.21f, 0.14f), 0.08f);

            // 1. Hộp rỗng ruột vuông vắn (4 vách + đáy + tấm lót trong)
            MakeFlatWall("WallBottom", new Vector3(0f, -h * 0.5f + t * 0.5f, 0f), new Vector3(w, t, d), outerMat, transform);
            MakeFlatWall("WallFront", new Vector3(0f, 0f, -d * 0.5f + t * 0.5f), new Vector3(w, h, t), outerMat, transform);
            MakeFlatWall("WallBack", new Vector3(0f, 0f, d * 0.5f - t * 0.5f), new Vector3(w, h, t), outerMat, transform);
            MakeFlatWall("WallLeft", new Vector3(-w * 0.5f + t * 0.5f, 0f, 0f), new Vector3(t, h, d - t * 2f), outerMat, transform);
            MakeFlatWall("WallRight", new Vector3(w * 0.5f - t * 0.5f, 0f, 0f), new Vector3(t, h, d - t * 2f), outerMat, transform);
            MakeFlatWall("InnerFloorPad", new Vector3(0f, -h * 0.5f + t + 0.01f, 0f), new Vector3(w - t * 2.2f, 0.02f, d - t * 2.2f), innerMat, transform);

            // 2. Hai cánh nắp gập trên bản lề thật
            float flapWidth = w * 0.495f;
            float flapThick = t * 0.72f;

            GameObject leftPivot = new GameObject("FlapLeftHinge");
            leftPivot.transform.SetParent(transform, false);
            leftPivot.transform.localPosition = new Vector3(-w * 0.5f, h * 0.5f, 0f);
            MakeFlatWall("FlapLeftPanel", new Vector3(flapWidth * 0.5f, -flapThick * 0.5f, 0f), new Vector3(flapWidth, flapThick, d * 0.99f), outerMat, leftPivot.transform);
            _flapLeftPivot = leftPivot.transform;

            GameObject rightPivot = new GameObject("FlapRightHinge");
            rightPivot.transform.SetParent(transform, false);
            rightPivot.transform.localPosition = new Vector3(w * 0.5f, h * 0.5f, 0f);
            MakeFlatWall("FlapRightPanel", new Vector3(-flapWidth * 0.5f, -flapThick * 0.5f, 0f), new Vector3(flapWidth, flapThick, d * 0.99f), outerMat, rightPivot.transform);
            _flapRightPivot = rightPivot.transform;

            // 3. MỘT DẢI BĂNG DÍNH XANH DƯƠNG LIỀN MẠCH DUY NHẤT dọc suốt khe nắp (hoặc thanh niêm phong liền cho Gỗ/Sắt)
            GameObject sealRoot = new GameObject("TopContinuousSeal");
            sealRoot.transform.SetParent(transform, false);
            sealRoot.transform.localPosition = new Vector3(0f, h * 0.5f + 0.009f, 0f);
            _sealVisualRoot = sealRoot.transform;

            if (CrateType == CrateType.WoodLocked)
            {
                _sealMaterial = ProceduralMaterialLibrary.GetSolid("WoodBrace", new Color(0.46f, 0.30f, 0.15f), 0.2f);
            }
            else if (CrateType == CrateType.SteelSealed)
            {
                _sealMaterial = ProceduralMaterialLibrary.GetHazardStripeMaterial();
            }
            else
            {
                // BĂNG DÍNH XANH DƯƠNG LIỀN MẠCH BÓNG ĐẸP!
                _sealMaterial = ProceduralMaterialLibrary.GetBluePackingTapeMaterial();
            }

            float tapeWidth = w * 0.22f;
            float tapeHeight = (CrateType == CrateType.WoodLocked || CrateType == CrateType.SteelSealed) ? 0.032f : 0.012f;

            // Dải băng dính liền 100% từ đầu (-Z) tới cuối (+Z)
            GameObject stuckStrip = MakeFlatWall("ContinuousTapeStrip", Vector3.zero, new Vector3(tapeWidth, tapeHeight, d * 1.005f), _sealMaterial, sealRoot.transform);
            _stuckTapeTransform = stuckStrip.transform;

            // Mép gập xuống 2 mặt trước/sau hộp tạo cảm giác dán băng dính thật
            GameObject frontEnd = MakeFlatWall("TapeFoldFront", new Vector3(0f, -0.055f, -d * 0.504f), new Vector3(tapeWidth, 0.11f, 0.012f), _sealMaterial, sealRoot.transform);
            GameObject backEnd = MakeFlatWall("TapeFoldBack", new Vector3(0f, -0.055f, d * 0.504f), new Vector3(tapeWidth, 0.11f, 0.012f), _sealMaterial, sealRoot.transform);
            _frontFoldedEnd = frontEnd.transform;
            _backFoldedEnd = backEnd.transform;

            // Vết mép băng dính ở đầu hộp (-Z) hơi vênh nhẹ để người chơi đưa Chuột Phải vào cậy lên!
            GameObject notch = MakeFlatWall("TapePeelEdgeNotch", new Vector3(0f, 0.012f, -d * 0.45f), new Vector3(tapeWidth * 1.06f, 0.014f, 0.085f),
                ProceduralMaterialLibrary.GetSolid("BlueTapeEdgeTab", new Color(0.32f, 0.78f, 1.0f), 0.85f, 0.1f, new Color(0.12f, 0.42f, 0.65f)), sealRoot.transform);
            notch.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            _edgeNotchTransform = notch.transform;

            // Vòng sáng chỉ dẫn vết mép băng dính (chỉ bật khi đặt lên Bàn Khui & vào Mini-Game!)
            _edgeHighlightRing = ProceduralMeshFactory.CreateTorus("PeelTargetRing", 0.095f, 0.014f, new Vector3(0f, 0.035f, -d * 0.44f), Vector3.one,
                ProceduralMaterialLibrary.GetSolid("PeelGuideCyan", new Color(0.35f, 0.96f, 1.0f), 0.9f, 0f, new Color(0.55f, 2.2f, 2.6f)), sealRoot.transform);
            _edgeHighlightRing.SetActive(false);

            // Cuộn băng dính xanh đang bị lột cong lên ngay tại vị trí con trỏ chuột kéo!
            GameObject curlObj = new GameObject("ActiveCurlingTapeRoll");
            curlObj.transform.SetParent(sealRoot.transform, false);
            curlObj.transform.localPosition = new Vector3(0f, 0.035f, -d * 0.44f);
            MeshFilter cmf = curlObj.AddComponent<MeshFilter>();
            cmf.sharedMesh = ProceduralMeshFactory.GetCurledTapeRibbonMesh(12);
            MeshRenderer cmr = curlObj.AddComponent<MeshRenderer>();
            cmr.sharedMaterial = _sealMaterial;
            curlObj.SetActive(false);
            _curlingRollTransform = curlObj.transform;

            // Đèn cảnh báo cực nhỏ trên góc hộp đối với hộp có nguy hiểm
            if (HazardType != CrateHazardType.None)
            {
                Color ledColor = HazardType == CrateHazardType.ElectricShock
                    ? new Color(0.25f, 0.78f, 1.0f)
                    : new Color(1.0f, 0.20f, 0.15f);
                Material ledMat = ProceduralMaterialLibrary.GetSolid($"CrateLed_{HazardType}", ledColor, 0.8f, 0f, ledColor * 1.4f);
                GameObject led = ProceduralMeshFactory.CreateSphere("HazardMicroLed", new Vector3(w * 0.36f, h * 0.51f, -d * 0.36f), Vector3.one * 0.065f, ledMat, transform);
                _hazardLedRenderer = led.GetComponent<MeshRenderer>();
            }

            // Vỏ phát sáng X-Quang
            Material xrayMat = ProceduralMaterialLibrary.GetXRayOverlayMaterial(HazardType != CrateHazardType.None, ContainsKeyShard || IsHighValueLoot);
            _xrayShell = ProceduralMeshFactory.CreateBeveledBox("XRayOverlay", Vector3.zero, size * 1.05f, xrayMat, transform);
            _xrayRenderer = _xrayShell.GetComponent<MeshRenderer>();
            _xrayShell.SetActive(false);
        }

        private static GameObject MakeFlatWall(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public Vector3 GetPeelFrontWorldPos()
        {
            if (_sealVisualRoot == null) return transform.position + Vector3.up * (BoxSize.y * 0.5f);
            float zLocal = Mathf.Lerp(-BoxSize.z * 0.45f, BoxSize.z * 0.48f, PeelProgress);
            return _sealVisualRoot.TransformPoint(new Vector3(0f, 0.025f, zLocal));
        }

        public Vector3 GetTopCenterWorldPos()
        {
            return transform.TransformPoint(new Vector3(0f, BoxSize.y * 0.5f + 0.015f, 0f));
        }

        public void SetMinigameGuideVisible(bool visible)
        {
            if (_edgeHighlightRing != null)
            {
                _edgeHighlightRing.SetActive(visible && !IsFlapsOpen);
            }
        }

        /// <summary>
        /// Pha 1 Tay Robot [1]: Mép băng dính dính chặt — phải nhấp Chuột Phải 3-4 lần mới cậy bong được mép lên!
        /// </summary>
        public bool TryBareHandPryClick()
        {
            if (IsFlapsOpen || IsDestroyedOrConsumed) return false;
            UnboxItGameManager.Instance?.NotifyFirstPlayerAction();

            if (IsEdgePried) return true;

            PryClicksDone++;
            if (PryClicksDone >= RequiredPryClicks)
            {
                BeginPeelVisualState();
                ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.TapeRip, 0.65f, 1.04f, 1.16f);
                return true;
            }

            // Vênh mép băng dính nhích dần sau mỗi lần cào cậy bằng tay không
            if (_edgeNotchTransform != null)
            {
                float pryRatio = (float)PryClicksDone / RequiredPryClicks;
                _edgeNotchTransform.localRotation = Quaternion.Euler(-16f - pryRatio * 34f, 0f, 0f);
                _edgeNotchTransform.localPosition = new Vector3(0f, 0.012f + pryRatio * 0.022f, -BoxSize.z * 0.45f);
            }
            ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.SafeDialClick, 0.48f, 1.15f + PryClicksDone * 0.12f, 1.25f + PryClicksDone * 0.12f);
            return false;
        }

        /// <summary>
        /// Pha 1 cho Công Cụ Chuyên Dụng (Dao [2], Găng Từ [5], Plasma [6]): Bỏ qua cậy mép 3 lần — bắt đường rọc/lột ngay tức thì!
        /// </summary>
        public bool TryPryTapeEdge(ToolId activeTool, out string blockMsg)
        {
            blockMsg = string.Empty;
            if (IsFlapsOpen || IsDestroyedOrConsumed) return false;

            UnboxItGameManager.Instance?.NotifyFirstPlayerAction();
            if (!IsEdgePried)
            {
                BeginPeelVisualState();
                ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.TapeRip, 0.62f, 1.10f, 1.24f);
            }
            return true;
        }

        private void BeginPeelVisualState()
        {
            IsEdgePried = true;
            PeelProgress = Mathf.Max(PeelProgress, 0.06f);
            if (_frontFoldedEnd != null) _frontFoldedEnd.gameObject.SetActive(false);
            if (_edgeNotchTransform != null) _edgeNotchTransform.gameObject.SetActive(false);
            if (_curlingRollTransform != null) _curlingRollTransform.gameObject.SetActive(true);
            UpdateContinuousTapeGeometry();
        }

        /// <summary>
        /// Kéo/cắt liên tục có tốc độ tối đa theo từng công cụ (Tay không rít chậm ~0.42/s; Dao/Găng/Plasma lướt nhanh gấp 6-12 lần!).
        /// </summary>
        public void AdvanceContinuousPeel(float targetProgress01, float maxRatePerSecond, ToolId activeTool, int toolLevel)
        {
            if (IsFlapsOpen || IsDestroyedOrConsumed) return;
            if (!IsEdgePried) BeginPeelVisualState();

            float clampedTarget = Mathf.Clamp01(targetProgress01);
            if (clampedTarget <= PeelProgress + 0.001f) return;

            float step = Mathf.Max(0.05f, maxRatePerSecond / SealResistance) * Time.deltaTime;
            PeelProgress = Mathf.MoveTowards(PeelProgress, clampedTarget, step);
            UpdateContinuousTapeGeometry();

            if (_peelSoundCooldown <= 0f)
            {
                _peelSoundCooldown = activeTool == ToolId.BareHands ? 0.18f : 0.09f;
                float pitchBase = activeTool == ToolId.AngleGrinderAndTorch ? 1.35f : (activeTool == ToolId.UtilityKnife ? 1.18f : 0.90f);
                ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.TapeRip, 0.50f, pitchBase + PeelProgress * 0.22f, pitchBase + 0.10f + PeelProgress * 0.22f);
            }

            if (PeelProgress >= 0.96f)
            {
                PeelProgress = 1f;
                FinishPeelingAndOpenFlaps(activeTool, toolLevel);
            }
        }

        /// <summary>
        /// Cơ chế mở tức thì đặc thù của Xà Beng [4] (nạy bật tung nắp 1-2 phát) và Súng EMP [7] (xả điện/quái an toàn rồi bật nắp!).
        /// </summary>
        public bool TryInstantOpenWithSpecialtyTool(ToolId activeTool, int toolLevel)
        {
            if (IsFlapsOpen || IsDestroyedOrConsumed) return false;
            UnboxItGameManager.Instance?.NotifyFirstPlayerAction();

            if (activeTool == ToolId.CrowbarAndCutters)
            {
                int neededHits = (CrateType == CrateType.SteelSealed && toolLevel <= 1) ? 2 : 1;
                CrowbarHitsDone++;
                UnboxItEvents.RaiseCameraTrauma(0.24f);
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.WoodSnap, transform.position, 0.88f, 0.92f, 1.12f);

                if (CrowbarHitsDone < neededHits)
                {
                    BeginPeelVisualState();
                    PeelProgress = 0.55f;
                    UpdateContinuousTapeGeometry();
                    UnboxItEvents.RaiseToast("Nạy mạnh thêm 1 phát nữa để bật tung đai thép!", new Color(1f, 0.85f, 0.35f));
                    return false;
                }

                PeelProgress = 1f;
                FinishPeelingAndOpenFlaps(ToolId.CrowbarAndCutters, toolLevel);
                return true;
            }

            if (activeTool == ToolId.EmpCannon)
            {
                UnboxItEvents.RaiseCameraTrauma(0.20f);
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.EmpBlast, transform.position, 0.85f);

                if (!IsHazardNeutralized && (HazardType == CrateHazardType.ElectricShock || HazardType == CrateHazardType.CrateMimic))
                {
                    IsHazardNeutralized = true;
                    if (_hazardLedRenderer != null) _hazardLedRenderer.gameObject.SetActive(false);
                    int bonus = HazardType == CrateHazardType.CrateMimic ? 100 : 60;
                    UnboxItGameManager gm = UnboxItGameManager.Instance;
                    if (gm != null)
                    {
                        gm.Stats.HazardsDefused++;
                        gm.AddMoney(bonus, true);
                    }
                    string hazardName = HazardType == CrateHazardType.CrateMimic ? "Quái Thùng Mimic" : "Bẫy Rò Điện";
                    UnboxItEvents.RaiseToast($"[SÚNG EMP] Đã vô hiệu hóa {hazardName} ngay bên trong hộp! Thưởng +${bonus}!", new Color(0.38f, 0.92f, 1f));
                }

                PeelProgress = 1f;
                FinishPeelingAndOpenFlaps(ToolId.EmpCannon, toolLevel);
                return true;
            }

            return false;
        }

        public string GetXRayWorkbenchReport()
        {
            if (ContainsKeyShard) return "🔍 [X-QUANG] PHÁT HIỆN CHIẾC CHÌA KHÓA VÀNG NẰM TRONG HỘP NÀY!!";
            if (!IsHazardNeutralized && HazardType == CrateHazardType.FuseBomb)
                return "⚠ [X-QUANG] BÊN TRONG CÓ BOM NỔ! Đổi sang [6] Plasma để GỠ BOM x3 tiền (hoặc [Esc] bỏ qua)!";
            if (!IsHazardNeutralized && HazardType == CrateHazardType.ElectricShock)
                return "⚡ [X-QUANG] BÊN TRONG CÓ TỤ ĐIỆN GIẬT! Đổi sang [7] EMP để xả điện an toàn (+$60)!";
            if (!IsHazardNeutralized && HazardType == CrateHazardType.CrateMimic)
                return "👾 [X-QUANG] CÓ QUÁI THÙNG MIMIC ẨN BÊN TRONG! Đổi [7] EMP tiêu diệt ngay (+$100)!";

            int estValue = Mathf.Max(10, Mathf.RoundToInt(_baseValue));
            return $"✓ [X-QUANG] HỘP AN TOÀN — Vật phẩm ước tính ~${estValue}  (Dùng [2] Dao để nhận x1.5–x2.0 tiền!)";
        }

        public void SetContinuousPeelProgress(float targetProgress01, ToolId activeTool)
        {
            AdvanceContinuousPeel(targetProgress01, 10f, activeTool, 1);
        }

        private void UpdateContinuousTapeGeometry()
        {
            float d = BoxSize.z;
            float w = BoxSize.x;
            float tapeWidth = w * 0.22f;
            float tapeHeight = (CrateType == CrateType.WoodLocked || CrateType == CrateType.SteelSealed) ? 0.032f : 0.012f;

            float remaining = Mathf.Max(0.01f, 1f - PeelProgress);
            float remLen = d * 1.005f * remaining;
            float backZ = d * 0.502f;
            float peelLineZ = backZ - remLen;

            if (_stuckTapeTransform != null)
            {
                _stuckTapeTransform.localScale = new Vector3(tapeWidth, tapeHeight, remLen);
                _stuckTapeTransform.localPosition = new Vector3(0f, 0f, backZ - remLen * 0.5f);
            }

            if (_curlingRollTransform != null)
            {
                _curlingRollTransform.localPosition = new Vector3(0f, 0.028f + PeelProgress * 0.055f, peelLineZ);
                float curlScale = Mathf.Lerp(0.45f, 1.15f, PeelProgress);
                _curlingRollTransform.localScale = new Vector3(curlScale, curlScale, curlScale);
                _curlingRollTransform.localRotation = Quaternion.Euler(-22f - PeelProgress * 38f, 0f, 0f);
            }

            if (_edgeHighlightRing != null && _edgeHighlightRing.activeSelf)
            {
                _edgeHighlightRing.transform.localPosition = new Vector3(0f, 0.045f, peelLineZ);
            }
        }

        private void FinishPeelingAndOpenFlaps(ToolId activeTool, int toolLevel)
        {
            if (IsFlapsOpen) return;

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            int lvl = Mathf.Max(1, toolLevel);

            // Xử lý rác băng dính rơi sàn theo đúng bản chất từng công cụ:
            // - Plasma [6]: ĐỐT BỐC HƠI HOÀN TOÀN (ZERO rác sàn!)
            // - Găng Từ Tính [5]: Tự hút thẳng dải băng dính vào Khoang Robot (ZERO rác sàn!)
            // - Dao Rọc [2]: Cắt gọn giảm 50% rác rơi sàn
            // - Tay Không [1] / Xà Beng [4] / EMP [7]: Thả rơi cuộn băng dính xanh xuống sàn (buộc dọn nếu bóc nhiều!)
            bool vaporizeWaste = activeTool == ToolId.AngleGrinderAndTorch || activeTool == ToolId.MagnetGauntlet;
            bool skipWasteHalf = activeTool == ToolId.UtilityKnife && Random.value < 0.55f;

            if (activeTool == ToolId.MagnetGauntlet && gm != null)
            {
                gm.TryCollectDirectLootToBag(5, 0.2f);
            }
            else if (!vaporizeWaste && !skipWasteHalf && _curlingRollTransform != null)
            {
                Vector3 dropPos = _curlingRollTransform.position;
                Quaternion dropRot = _curlingRollTransform.rotation;
                bool isRigid = CrateType == CrateType.WoodLocked || CrateType == CrateType.SteelSealed;
                Vector3 sideDir = (Random.value < 0.5f ? transform.right : -transform.right) + Vector3.back * 0.25f;
                PeeledWasteStrip.SpawnPeelingRibbon(dropPos, dropRot, sideDir, _sealMaterial, isRigid ? 8f : 4.5f, isRigid ? 0.45f : 0.20f, isRigid);
            }

            if (_backFoldedEnd != null) _backFoldedEnd.gameObject.SetActive(false);
            if (_sealVisualRoot != null) _sealVisualRoot.gameObject.SetActive(false);

            // Plasma [6] TỰ ĐỘNG GỠ KÍP NỔ NGAY KHI CẮT MỞ THÙNG BOM → THƯỞNG x3 TIỀN!
            float rewardMult = 1.0f;
            if (activeTool == ToolId.AngleGrinderAndTorch && HazardType == CrateHazardType.FuseBomb && !IsHazardNeutralized)
            {
                IsHazardNeutralized = true;
                if (_hazardLedRenderer != null) _hazardLedRenderer.gameObject.SetActive(false);
                if (gm != null) gm.Stats.HazardsDefused++;
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.DefuseSuccess, transform.position, 0.92f);
                UnboxItEvents.RaiseToast("[PLASMA] Đốt sạch băng dính & TỰ GỠ KÍP BOM THÀNH CÔNG! Thưởng x3.0 tiền!", new Color(0.38f, 1f, 0.62f));
                rewardMult = GameBalanceConfig.BombDefuseRewardMultiplier;
            }
            else if (activeTool == ToolId.UtilityKnife)
            {
                // Dao Rọc cắt gọn giữ nguyên hộp -> thưởng x1.5 / x1.75 / x2.0 tiền!
                rewardMult = 1.50f + (lvl - 1) * 0.25f;
            }
            else if (activeTool == ToolId.CrowbarAndCutters)
            {
                // Xà Beng nạy siêu nhanh nhưng làm rạn nhẹ Hàng Dễ Vỡ (-25% tiền), còn đồ cứng thì lời thêm nhẹ ở Lv cao
                rewardMult = CrateType == CrateType.FragileLoot ? 0.75f : (1.0f + (lvl - 1) * 0.08f);
                if (CrateType == CrateType.FragileLoot)
                {
                    UnboxItEvents.RaiseToast("Xà Beng nạy mạnh làm rạn nhẹ Hàng Dễ Vỡ (-25% tiền) — dùng Dao Rọc [2] sẽ lời x1.5–x2.0!", new Color(1f, 0.76f, 0.30f));
                }
            }
            else if (activeTool == ToolId.MagnetGauntlet)
            {
                rewardMult = 1.15f + (lvl - 1) * 0.10f;
            }
            else if (activeTool == ToolId.AngleGrinderAndTorch)
            {
                rewardMult = 1.25f + (lvl - 1) * 0.15f;
            }

            OpenLidFlapsAndRevealContents(rewardMult);

            // ĐẶC QUYỀN GĂNG TỪ TÍNH [5]: Tự động hút món đồ vừa lộ vào Khoang Robot & phóng thẳng vỏ rỗng sang Máy Ép!
            if (activeTool == ToolId.MagnetGauntlet && IsFlapsOpen && !IsBombArmed && !IsDestroyedOrConsumed)
            {
                bool autoGrabbed = TryCollectInsideItem(gameObject);
                if (autoGrabbed && IsEmptyReadyToDiscard && _mountedWorkbench != null)
                {
                    _mountedWorkbench.StartRedockCooldown();
                    _mountedWorkbench.TossMountedCrateAside(true);
                    gm?.PeelMinigame?.ExitMinigame(false);
                    UnboxItEvents.RaiseToast("[GĂNG TỪ TÍNH] Đã tự hút đồ & phóng vỏ rỗng bay về Máy Phân Hủy!", new Color(0.32f, 0.94f, 1f));
                }
            }
        }

        private void NotifyPulledFromStackOnce()
        {
            if (_wasPulledFromStack) return;
            _wasPulledFromStack = true;
            // Đánh thức ngay các hộp nằm phía trên vị trí hộp này để trọng lực làm đổ chồng hộp thật sự!
            _seaManager?.WakeCratesAbove(transform.position);
        }

        public void MountOnWorkbench(UnboxingWorkbench bench, Vector3 worldPos, Quaternion worldRot)
        {
            NotifyPulledFromStackOnce();
            _mountedWorkbench = bench;
            IsBeingCarried = false;
            transform.SetPositionAndRotation(worldPos, worldRot);
            if (Body != null)
            {
                if (!Body.isKinematic)
                {
                    Body.linearVelocity = Vector3.zero;
                    Body.angularVelocity = Vector3.zero;
                }
                Body.isKinematic = true;
            }
            Physics.SyncTransforms();
        }

        public void DetachFromWorkbench(Vector3 impulseVelocity)
        {
            SetMinigameGuideVisible(false);
            if (_mountedWorkbench != null)
            {
                UnboxingWorkbench prev = _mountedWorkbench;
                _mountedWorkbench = null;
                prev.ReleaseCrate(this);
            }
            if (Body != null)
            {
                Body.isKinematic = false;
                Body.useGravity = true;
                Body.linearVelocity = impulseVelocity;
                Body.AddTorque(Random.insideUnitSphere * 2.2f, ForceMode.Impulse);
            }
        }

        public void SetCarriedState(bool carried)
        {
            if (carried) NotifyPulledFromStackOnce();
            if (carried && _mountedWorkbench != null)
            {
                SetMinigameGuideVisible(false);
                UnboxingWorkbench prev = _mountedWorkbench;
                _mountedWorkbench = null;
                prev.ReleaseCrate(this);
            }

            IsBeingCarried = carried;
            if (Body != null)
            {
                Body.isKinematic = false;
                Body.useGravity = !carried;
                Body.linearDamping = carried ? 4.5f : 0.28f;
            }
        }

        private void Update()
        {
            if (IsDestroyedOrConsumed) return;

            if (_peelSoundCooldown > 0f) _peelSoundCooldown -= Time.deltaTime;

            if (_edgeHighlightRing != null && _edgeHighlightRing.activeSelf)
            {
                float pulse = 0.92f + Mathf.Sin(Time.time * 6.5f) * 0.14f;
                _edgeHighlightRing.transform.localScale = Vector3.one * pulse;
            }

            if (IsFlapsOpen && _flapOpenProgress < 1f)
            {
                _flapOpenProgress = Mathf.MoveTowards(_flapOpenProgress, 1f, Time.deltaTime * 4.2f);
                float eased = 1f - Mathf.Pow(1f - _flapOpenProgress, 3f);
                float angle = 118f * eased;
                if (_flapLeftPivot != null) _flapLeftPivot.localRotation = Quaternion.Euler(0f, 0f, angle);
                if (_flapRightPivot != null) _flapRightPivot.localRotation = Quaternion.Euler(0f, 0f, -angle);
            }

            if (_xrayTimer > 0f)
            {
                _xrayTimer -= Time.deltaTime;
                if (_xrayTimer <= 0f && _xrayShell != null && !IsBombArmed)
                {
                    _xrayShell.SetActive(false);
                }
            }

            if (IsBombArmed)
            {
                _fuseTimer -= Time.deltaTime;
                float urgency = 1f - Mathf.Clamp01(_fuseTimer / GameBalanceConfig.BombFuseDurationSeconds);
                float tickInterval = Mathf.Lerp(0.42f, 0.08f, urgency);
                _tickAccum += Time.deltaTime;
                if (_tickAccum >= tickInterval)
                {
                    _tickAccum = 0f;
                    ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.BombTick, transform.position, 0.92f, 0.95f + urgency * 0.55f, 1.05f + urgency * 0.55f);
                    if (_xrayShell != null) _xrayShell.SetActive(!_xrayShell.activeSelf);
                    if (_fuseLight != null) _fuseLight.intensity = (_xrayShell != null && _xrayShell.activeSelf) ? 12f : 2.5f;
                }

                if (_fuseTimer <= 0f)
                {
                    DetonateBomb();
                }
            }
        }

        public void ApplyXRayScan(float duration)
        {
            if (IsDestroyedOrConsumed || IsEmptyReadyToDiscard) return;
            _xrayTimer = Mathf.Max(_xrayTimer, duration);
            if (_xrayShell != null)
            {
                bool showDanger = HazardType != CrateHazardType.None && !IsHazardNeutralized;
                if (_xrayRenderer != null)
                {
                    _xrayRenderer.sharedMaterial = ProceduralMaterialLibrary.GetXRayOverlayMaterial(showDanger, ContainsKeyShard || IsHighValueLoot);
                }
                _xrayShell.SetActive(true);
            }
        }

        public bool TryNeutralizeHazard(ToolId tool)
        {
            if (IsDestroyedOrConsumed || IsHazardNeutralized) return false;

            if (HazardType == CrateHazardType.FuseBomb && tool == ToolId.AngleGrinderAndTorch)
            {
                IsBombArmed = false;
                IsHazardNeutralized = true;
                if (_fuseLight != null) Destroy(_fuseLight.gameObject);
                if (_xrayShell != null) _xrayShell.SetActive(false);
                if (_hazardLedRenderer != null) _hazardLedRenderer.gameObject.SetActive(false);
                if (_bombVisualInside != null) Destroy(_bombVisualInside);

                UnboxItGameManager gm = UnboxItGameManager.Instance;
                if (gm != null) gm.Stats.HazardsDefused++;
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.DefuseSuccess, transform.position, 0.95f);
                UnboxItEvents.RaiseToast("GỠ KÍP NỔ THÀNH CÔNG! Lõi thưởng x3 tiền nằm sẵn trong hộp — nhấn [E] lấy!", new Color(0.35f, 1f, 0.58f));

                if (!IsFlapsOpen)
                {
                    OpenLidFlapsAndRevealContents(GameBalanceConfig.BombDefuseRewardMultiplier);
                }
                else if (_insideLootPickup == null && !IsLootCollected)
                {
                    SpawnSingleInsideItem(GameBalanceConfig.BombDefuseRewardMultiplier);
                }
                _mountedWorkbench?.RefreshSign();
                return true;
            }

            if (HazardType == CrateHazardType.ElectricShock && tool == ToolId.EmpCannon)
            {
                IsHazardNeutralized = true;
                if (_hazardLedRenderer != null) _hazardLedRenderer.gameObject.SetActive(false);
                UnboxItGameManager gm = UnboxItGameManager.Instance;
                if (gm != null) gm.Stats.HazardsDefused++;
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.DefuseSuccess, transform.position, 0.85f);
                ApplyXRayScan(4f);
                return true;
            }

            return false;
        }

        public bool CanToolDamage(ToolId tool, out string requiredToolMsg)
        {
            // Bỏ hoàn toàn khóa phân tầng cứng — MỌI chiếc hộp đều mở được bằng Tay Không, còn Công Cụ sẽ khác biệt vượt trội về cơ chế & tốc độ!
            requiredToolMsg = string.Empty;
            return true;
        }

        /// <summary>
        /// Tương tác bằng Chuột Trái bên ngoài (gỡ bom bằng Plasma [6], đập mở nhanh bằng Xà Beng [4] hoặc nhắc kéo hộp vào Bàn Khui!).
        /// </summary>
        public void ApplyToolHit(ToolId tool, int toolLevel, Vector3 hitPoint)
        {
            if (IsDestroyedOrConsumed) return;
            UnboxItGameManager.Instance?.NotifyFirstPlayerAction();

            if (HazardType == CrateHazardType.FuseBomb && tool == ToolId.AngleGrinderAndTorch && !IsHazardNeutralized)
            {
                TryNeutralizeHazard(tool);
                return;
            }

            if (IsFlapsOpen)
            {
                if (!IsLootCollected)
                {
                    TryCollectInsideItem(gameObject);
                }
                else if (IsEmptyReadyToDiscard && _mountedWorkbench != null)
                {
                    _mountedWorkbench.TossMountedCrateAside(false);
                }
                return;
            }

            // Nếu hộp đang ở trên bàn -> mở ngay chế độ cận cảnh trên Bàn Khui!
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (IsMountedOnWorkbench && gm != null && gm.PeelMinigame != null)
            {
                gm.PeelMinigame.EnterMinigame(_mountedWorkbench, this);
                return;
            }

            // Xà Beng [4] có thể nạy bật tung hộp vật lý trực tiếp ngoài sàn kho không cần lên bàn!
            if (tool == ToolId.CrowbarAndCutters)
            {
                TryInstantOpenWithSpecialtyTool(tool, toolLevel);
                return;
            }

            UnboxItEvents.RaiseToast("Bấm [Chuột Phải] cầm hộp kéo lại gần Bàn Khui để TỰ ĐỘNG ĐẶT & MỞ LUÔN (hoặc nhấn [E])!", new Color(0.55f, 0.92f, 1f));
        }

        private void OpenLidFlapsAndRevealContents(float rewardMultiplier)
        {
            if (IsFlapsOpen) return;
            IsSealBroken = true;
            IsFlapsOpen = true;
            _flapOpenProgress = 0f;

            SetMinigameGuideVisible(false);
            if (_sealVisualRoot != null) _sealVisualRoot.gameObject.SetActive(false);
            if (_xrayShell != null) _xrayShell.SetActive(false);

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null) gm.Stats.CratesOpened++;

            if (HazardType == CrateHazardType.FuseBomb && !IsHazardNeutralized)
            {
                SpawnBombVisualInside();
                ArmFuseBomb();
                // Nếu đang ở góc nhìn cận cảnh Mini-Game mà gặp Bom -> thoát ngay để người chơi chạy/ném bom!
                gm?.PeelMinigame?.ForceExitForHazard();
                _seaManager?.NotifyCrateOpened(this);
                _mountedWorkbench?.RefreshSign();
                return;
            }

            if (HazardType == CrateHazardType.ElectricShock && !IsHazardNeutralized)
            {
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ElectricZap, transform.position, 0.9f);
                UnboxItEvents.RaiseHazardAlert("GIẬT ĐIỆN TỪ TRONG HỘP! Xả bằng Súng EMP [7] trước khi mở!", new Color(0.32f, 0.85f, 1f));
                if (gm != null && gm.PlayerFps != null && Vector3.Distance(gm.PlayerFps.transform.position, transform.position) <= GameBalanceConfig.ElectricShockRadius)
                {
                    Vector3 push = (gm.PlayerFps.transform.position - transform.position).normalized * 4.2f;
                    gm.DamageRobotArmor(GameBalanceConfig.ElectricShockDamage, push, "Bị tụ điện bên trong hộp giật!");
                }
            }

            if (HazardType == CrateHazardType.CrateMimic && !IsHazardNeutralized)
            {
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.MimicScreech, transform.position, 1.0f);
                UnboxItEvents.RaiseHazardAlert("QUÁI THÙNG BẬT TỪ TRONG HỘP RA! Đập [Xà Beng 4], ném xa [Găng 5] hoặc bắn [EMP 7]!", new Color(1f, 0.25f, 0.35f));
                gm?.PeelMinigame?.ForceExitForHazard();
                _seaManager?.SpawnCrateMimic(transform.position + Vector3.up * (BoxSize.y * 0.65f));
                IsLootCollected = true;
                _seaManager?.NotifyCrateOpened(this);
                _mountedWorkbench?.RefreshSign();
                return;
            }

            SpawnSingleInsideItem(rewardMultiplier);
            _seaManager?.NotifyCrateOpened(this);
            _mountedWorkbench?.RefreshSign();
        }

        private void SpawnSingleInsideItem(float rewardMultiplier)
        {
            if (ContainsKeyShard)
            {
                GameObject keyGo = new GameObject("InsideGoldenKeyShard");
                keyGo.transform.SetParent(transform, false);
                keyGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                _insideKeyPickup = keyGo.AddComponent<KeyShardPickup>();
                _insideKeyPickup.InitializeInsideCrate(this);
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.KeyFoundChime, transform.position, 1.0f);
                UnboxItEvents.RaiseToast("TRONG HỘP CÓ CHIẾC CHÌA KHÓA VÀNG!! Nhấn Chuột Trái hoặc [E] để lấy ngay!", new Color(1f, 0.88f, 0.22f));
                return;
            }

            GameObject lootGo = new GameObject("InsideCrateLoot");
            lootGo.transform.SetParent(transform, false);
            lootGo.transform.localPosition = new Vector3(0f, -BoxSize.y * 0.12f, 0f);
            _insideLootPickup = lootGo.AddComponent<InsideCrateLootPickup>();
            int value = Mathf.Max(10, Mathf.RoundToInt(_baseValue * rewardMultiplier));
            _insideLootPickup.Initialize(this, value, _weightKg * 0.6f, IsHighValueLoot, CrateType);
        }

        public bool TryCollectInsideItem(GameObject interactor)
        {
            if (!IsFlapsOpen || IsLootCollected) return false;
            if (_insideKeyPickup != null && _insideKeyPickup.CanInteract())
            {
                _insideKeyPickup.OnInteract(interactor);
                return true;
            }
            if (_insideLootPickup != null && _insideLootPickup.CanInteract())
            {
                _insideLootPickup.OnInteract(interactor);
                return true;
            }
            return false;
        }

        public void NotifyInsideItemCollected()
        {
            IsLootCollected = true;
            _insideLootPickup = null;
            _insideKeyPickup = null;
            _mountedWorkbench?.RefreshSign();
        }

        private void SpawnBombVisualInside()
        {
            if (_bombVisualInside != null) return;
            GameObject bomb = new GameObject("InsideBombDevice");
            bomb.transform.SetParent(transform, false);
            bomb.transform.localPosition = new Vector3(0f, -BoxSize.y * 0.08f, 0f);
            Material dark = ProceduralMaterialLibrary.GetSolid("BombCasing", new Color(0.16f, 0.16f, 0.18f), 0.5f, 0.7f);
            Material red = ProceduralMaterialLibrary.GetSolid("BombLedRed", new Color(1f, 0.15f, 0.12f), 0.9f, 0f, new Color(3.2f, 0.2f, 0.15f));
            ProceduralMeshFactory.CreateCylinder("BombCore", Vector3.zero, new Vector3(0.24f, 0.28f, 0.24f), dark, bomb.transform);
            ProceduralMeshFactory.CreateSphere("BombBeacon", new Vector3(0f, 0.17f, 0f), Vector3.one * 0.12f, red, bomb.transform);
            _bombVisualInside = bomb;
        }

        private void ArmFuseBomb()
        {
            IsBombArmed = true;
            _fuseTimer = GameBalanceConfig.BombFuseDurationSeconds;
            _tickAccum = 0f;

            if (_xrayRenderer != null)
            {
                _xrayRenderer.sharedMaterial = ProceduralMaterialLibrary.GetXRayOverlayMaterial(true, false);
                _xrayShell.SetActive(true);
            }

            GameObject lightGo = new GameObject("BombFuseLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = Vector3.up * 0.35f;
            _fuseLight = lightGo.AddComponent<Light>();
            _fuseLight.type = LightType.Point;
            _fuseLight.color = new Color(1f, 0.22f, 0.12f);
            _fuseLight.range = 7.5f;
            _fuseLight.intensity = 10f;

            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.BombTick, transform.position, 1.0f);
            UnboxItEvents.RaiseHazardAlert("BOM TRONG HỘP (3.2s)! Bấm [Chuột Phải] NÉM HỘP RA XA hoặc dùng [Plasma 6] GỠ KÍP!", new Color(1f, 0.25f, 0.18f));
        }

        private void DetonateBomb()
        {
            if (IsDestroyedOrConsumed) return;
            IsBombArmed = false;
            Vector3 pos = transform.position;

            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ExplosionBoom, pos, 1.0f);
            UnboxItEvents.RaiseCameraTrauma(0.88f);
            UnboxItEvents.RaiseHazardAlert("BÙM!! QUẢ BOM TRONG HỘP ĐÃ PHÁT NỔ!", new Color(1f, 0.35f, 0.12f));

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null && gm.PlayerFps != null)
            {
                float dist = Vector3.Distance(gm.PlayerFps.transform.position, pos);
                if (dist <= GameBalanceConfig.BombExplosionRadius)
                {
                    float falloff = 1f - Mathf.Clamp01(dist / GameBalanceConfig.BombExplosionRadius);
                    float dmg = GameBalanceConfig.BombMaxArmorDamage * (0.35f + 0.65f * falloff);
                    Vector3 pushDir = (gm.PlayerFps.transform.position - pos).normalized + Vector3.up * 0.38f;
                    gm.DamageRobotArmor(dmg, pushDir.normalized * GameBalanceConfig.BombKnockbackImpulse * (0.5f + 0.5f * falloff), "Trúng bom bẫy trong hộp!");
                }
            }

            if (ContainsKeyShard && !IsLootCollected)
            {
                _seaManager?.SpawnKeyShardPickup(pos + Vector3.up * 0.65f);
            }

            ConsumeAndDestroyCrate();
        }

        public void ConsumeAndDestroyCrate()
        {
            if (IsDestroyedOrConsumed) return;
            IsDestroyedOrConsumed = true;
            if (_mountedWorkbench != null)
            {
                _mountedWorkbench.ReleaseCrate(this);
                _mountedWorkbench = null;
            }
            _seaManager?.NotifyCrateDestroyed(this);
            Destroy(gameObject);
        }

        /// <summary>
        /// Dùng cho Máy Tự Động Bóc Hộp & Robot Bóc Hộp: mở nắp sạch băng dính, đánh dấu đã lấy ruột để biến thành vỏ hộp rỗng chạy ra băng chuyền!
        /// </summary>
        public void ForceFinishAutoUnboxAsEmptyShell()
        {
            if (IsDestroyedOrConsumed) return;
            IsSealBroken = true;
            IsFlapsOpen = true;
            IsLootCollected = true;
            IsHazardNeutralized = true;
            IsBombArmed = false;
            _flapOpenProgress = 0.05f;
            SetMinigameGuideVisible(false);
            if (_sealVisualRoot != null) _sealVisualRoot.gameObject.SetActive(false);
            if (_xrayShell != null) _xrayShell.SetActive(false);
            if (_hazardLedRenderer != null) _hazardLedRenderer.gameObject.SetActive(false);

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null) gm.Stats.CratesOpened++;
            _seaManager?.NotifyCrateOpened(this);
        }

        public string GetPromptLabel()
        {
            if (IsBombArmed) return $"[BOM NỔ SAU {_fuseTimer:0.0}s!] [Chuột Phải] NÉM RA XA | [Plasma 6] GỠ KÍP x3!";

            if (IsFlapsOpen)
            {
                if (!IsLootCollected)
                {
                    if (_insideKeyPickup != null) return _insideKeyPickup.GetInteractionPrompt();
                    if (_insideLootPickup != null) return _insideLootPickup.GetInteractionPrompt();
                    return "[E] Lấy vật phẩm bên trong hộp!";
                }
                return IsMountedOnWorkbench
                    ? $"Vỏ hộp rỗng — [E] Vứt sang 1 bên | [Giữ Chuột Trái] Cầm & [Chuột Phải] Ném Máy Phân Hủy (+${Mathf.RoundToInt(EmptyBoxRecycleValue)})"
                    : $"Vỏ hộp rỗng — [Giữ Chuột Trái] Cầm & [Chuột Phải] Ném vào Máy Phân Hủy (+${Mathf.RoundToInt(EmptyBoxRecycleValue)})";
            }

            string label = CrateType switch
            {
                CrateType.WoodLocked => "Kiện Gỗ Đóng Đinh",
                CrateType.SteelSealed => "Hòm Khóa Sắt",
                CrateType.FragileLoot => "Hộp Hàng Cổ",
                CrateType.AnomalousHazard => "Hộp Dị Thường",
                _ => "Hộp Carton (Băng dính xanh)"
            };

            if (IsScanned)
            {
                if (HazardType == CrateHazardType.FuseBomb && !IsHazardNeutralized) return $"{label} — [X-QUANG: CÓ BOM!]";
                if (HazardType == CrateHazardType.ElectricShock && !IsHazardNeutralized) return $"{label} — [X-QUANG: RÒ ĐIỆN!]";
                if (HazardType == CrateHazardType.CrateMimic && !IsHazardNeutralized) return $"{label} — [X-QUANG: CÓ QUÁI THÙNG!]";
                if (ContainsKeyShard) return $"{label} — [X-QUANG: MẢNH CHÌA KHÓA VÀNG!!]";
                if (IsHighValueLoot) return $"{label} — [X-QUANG: ĐỒ CỔ GIÁ CAO!]";
            }

            if (IsMountedOnWorkbench)
            {
                return $"{label} trên Bàn — [E] Cúi xuống mở hộp (đổi công cụ [1..7] trực tiếp trên bàn)";
            }
            return $"{label} — [Giữ Chuột Trái] Cầm kéo vào Bàn để mở | [Chuột Phải lúc cầm] Ném | [E] Đặt thẳng lên Bàn";
        }
    }

    public class InsideCrateLootPickup : MonoBehaviour, IInteractable
    {
        private UnboxingCrate _parentCrate;
        private int _cashValue;
        private float _weightKg;
        private string _itemName;
        private Transform _visualPivot;
        private bool _collected;

        public void Initialize(UnboxingCrate parentCrate, int value, float weightKg, bool highValue, CrateType crateType)
        {
            _parentCrate = parentCrate;
            _cashValue = value;
            _weightKg = weightKg;

            GameObject pivot = new GameObject("LootVisual");
            pivot.transform.SetParent(transform, false);
            _visualPivot = pivot.transform;

            Material gold = ProceduralMaterialLibrary.GetSolid("AntiqueGoldLoot", new Color(1.0f, 0.82f, 0.22f), 0.85f, 0.92f, new Color(0.35f, 0.24f, 0.04f));
            Material copper = ProceduralMaterialLibrary.GetSolid("ToolCopperCoil", new Color(0.84f, 0.45f, 0.18f), 0.78f, 0.90f);
            Material cyan = ProceduralMaterialLibrary.GetSolid("ToolCyanGlow", new Color(0.20f, 0.92f, 1.0f), 0.9f, 0f, new Color(0.35f, 1.85f, 2.30f));
            Material gunmetal = ProceduralMaterialLibrary.GetSolid("ToolGunmetal", new Color(0.32f, 0.36f, 0.41f), 0.58f, 0.82f);

            if (highValue || crateType == CrateType.SteelSealed)
            {
                _itemName = "Lõi Năng Lượng Cổ 1987";
                ProceduralMeshFactory.CreateCylinder("CoreBody", Vector3.zero, new Vector3(0.24f, 0.28f, 0.24f), gold, pivot.transform);
                ProceduralMeshFactory.CreateTorus("CoreRing", 0.14f, 0.030f, Vector3.zero, Vector3.one, cyan, pivot.transform);
            }
            else if (crateType == CrateType.WoodLocked)
            {
                _itemName = "Cuộn Đồng Công Nghiệp";
                ProceduralMeshFactory.CreateTorus("CopperSpool", 0.15f, 0.058f, Vector3.zero, Vector3.one, copper, pivot.transform);
                ProceduralMeshFactory.CreateCylinder("SpoolAxle", Vector3.zero, new Vector3(0.12f, 0.16f, 0.12f), gunmetal, pivot.transform);
            }
            else if (crateType == CrateType.FragileLoot)
            {
                _itemName = "Thiết Bị Radio Cổ 1987";
                ProceduralMeshFactory.CreateBeveledBox("RadioCase", Vector3.zero, new Vector3(0.32f, 0.18f, 0.20f), gunmetal, pivot.transform);
                ProceduralMeshFactory.CreateBeveledBox("RadioDial", new Vector3(0f, 0.02f, -0.105f), new Vector3(0.22f, 0.07f, 0.02f), cyan, pivot.transform);
            }
            else
            {
                _itemName = "Kiện Hàng Linh Kiện Kho";
                ProceduralMeshFactory.CreateBeveledBox("PartCase", Vector3.zero, new Vector3(0.30f, 0.20f, 0.26f), copper, pivot.transform);
                ProceduralMeshFactory.CreateBeveledBox("PartTrim", new Vector3(0f, 0.10f, 0f), new Vector3(0.26f, 0.04f, 0.09f), gold, pivot.transform);
            }

            SphereCollider col = gameObject.AddComponent<SphereCollider>();
            col.radius = 0.32f;
        }

        private void Update()
        {
            if (_visualPivot != null)
            {
                _visualPivot.Rotate(Vector3.up, 48f * Time.deltaTime, Space.Self);
            }
        }

        public string GetInteractionPrompt() => $"[E / Chuột Trái] Lấy {_itemName} (~${_cashValue}) từ trong hộp";
        public bool CanInteract() => !_collected;

        public void OnInteract(GameObject interactor)
        {
            if (_collected) return;
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null) return;

            if (!gm.TryCollectDirectLootToBag(_cashValue, _weightKg))
            {
                UnboxItEvents.RaiseToast("Khoang chứa Robot đã đầy! Trút sang Máy Phân Hủy bên trái [E] trước.", new Color(1f, 0.78f, 0.25f));
                return;
            }

            _collected = true;
            ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.ScrapPickup, 0.75f, 1.02f, 1.15f);
            UnboxItEvents.RaiseToast($"Đã lấy {_itemName} (~${_cashValue})! Bấm [E] vứt vỏ hộp sang 1 bên hoặc mang qua Máy Phân Hủy.", new Color(0.45f, 1f, 0.68f));
            _parentCrate?.NotifyInsideItemCollected();
            Destroy(gameObject);
        }
    }
}
