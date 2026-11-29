using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Cỗ Máy Ép & Nghiền Phế Liệu Thủy Lực công nghiệp đặt CỐ ĐỊNH bên trái kho:
    /// Khung thép vát cạnh, phễu nạp hình thang mở rộng, 2 trục nghiền răng cưa quay ngược chiều,
    /// pít-tông thủy lực chrome đôi, đồng hồ áp suất, ống xả và đèn báo vòm xoay khi đang vận hành.
    /// </summary>
    public class ScrapCompactor : MonoBehaviour, IInteractable
    {
        public Vector3 HopperDropPoint => transform.position + new Vector3(0.45f, 1.85f, 0f);

        private int _upgradeLevel;
        private int _queuedItems;
        private float _queuedWeightKg;
        private float _queuedCashValue;
        private float _cycleTimer;
        private bool _isCrushing;

        private Transform _pistonHeadTransform;
        private Transform _rollerLeft;
        private Transform _rollerRight;
        private Transform _crushedBaleTransform;
        private Transform _beaconRotor;
        private Transform _gaugeNeedle;
        private Transform _progressBarFill;
        private MeshRenderer _beaconRenderer;
        private Light _beaconLight;
        private TextMesh _signText;
        private Vector3 _pistonTopLocalPos;
        private Vector3 _pistonBottomLocalPos;
        private Vector3 _baseWorldPos;
        private GameObject _lv2TurboVisuals;

        public int CurrentCapacity => GameBalanceConfig.CompactorCapacityByLevel[Mathf.Clamp(_upgradeLevel, 0, GameBalanceConfig.CompactorCapacityByLevel.Length - 1)];
        public float CurrentCycleDuration => GameBalanceConfig.CompactorCycleTimeByLevel[Mathf.Clamp(_upgradeLevel, 0, GameBalanceConfig.CompactorCycleTimeByLevel.Length - 1)];
        public float CurrentValueMultiplier => GameBalanceConfig.CompactorValueBonusByLevel[Mathf.Clamp(_upgradeLevel, 0, GameBalanceConfig.CompactorValueBonusByLevel.Length - 1)];

        public void BuildMachine(Vector3 worldPos)
        {
            _baseWorldPos = worldPos;
            transform.position = worldPos;

            Material bodyTeal = ProceduralMaterialLibrary.GetSolid("CompactorTealPBR", new Color(0.15f, 0.39f, 0.34f), 0.48f, 0.56f);
            Material darkChassis = ProceduralMaterialLibrary.GetSolid("CompactorDarkSteel", new Color(0.14f, 0.16f, 0.20f), 0.45f, 0.78f);
            Material chrome = ProceduralMaterialLibrary.GetSolid("ToolChromeSteel", new Color(0.84f, 0.88f, 0.92f), 0.85f, 0.94f);
            Material hazardMat = ProceduralMaterialLibrary.GetHazardStripeMaterial();
            Material copperPipe = ProceduralMaterialLibrary.GetSolid("ToolCopperCoil", new Color(0.78f, 0.44f, 0.20f), 0.72f, 0.88f);
            Material baleMat = ProceduralMaterialLibrary.GetSolid("CompactorBale", new Color(0.64f, 0.48f, 0.30f), 0.14f);
            Material dialFace = ProceduralMaterialLibrary.GetSolid("CompactorDialWhite", new Color(0.92f, 0.95f, 0.96f), 0.6f, 0.1f, new Color(0.22f, 0.30f, 0.32f));
            Material screenGlow = ProceduralMaterialLibrary.GetSolid("CompactorLedPanel", new Color(0.10f, 0.28f, 0.24f), 0.75f, 0.1f, new Color(0.08f, 0.42f, 0.30f));

            // 1. Chân đế chống rung có bu-lông & bệ thép vát cạnh
            ProceduralMeshFactory.CreateBeveledBox("HeavyBasePlinth", new Vector3(0f, 0.14f, 0f), new Vector3(3.3f, 0.28f, 3.8f), darkChassis, transform, true);
            for (int fx = -1; fx <= 1; fx += 2)
            {
                for (int fz = -1; fz <= 1; fz += 2)
                {
                    ProceduralMeshFactory.CreateCylinder($"FootBolt_{fx}_{fz}", new Vector3(fx * 1.48f, 0.30f, fz * 1.72f), new Vector3(0.22f, 0.12f, 0.22f), chrome, transform);
                }
            }

            // 2. Thân vỏ chính & buồng nghiền sâu bên trong
            ProceduralMeshFactory.CreateBeveledBox("MainMotorHousing", new Vector3(-0.78f, 1.42f, 0f), new Vector3(1.45f, 2.35f, 3.35f), bodyTeal, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("CrusherLowerTub", new Vector3(0.55f, 0.74f, 0f), new Vector3(1.85f, 0.98f, 3.15f), darkChassis, transform, true);

            // 3. Phễu nạp hình thang loe rộng trên miệng buồng nghiền (nhìn như máy công nghiệp thật!)
            ProceduralMeshFactory.CreateFrustum("FlaredIntakeHopper", 0.54f, 0.36f, new Vector3(0.55f, 1.62f, 0f), new Vector3(2.25f, 0.85f, 3.10f), hazardMat, transform);
            ProceduralMeshFactory.CreateBeveledBox("HopperRimFront", new Vector3(1.52f, 1.98f, 0f), new Vector3(0.16f, 0.22f, 3.18f), darkChassis, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("HopperRimLeft", new Vector3(0.55f, 1.98f, -1.55f), new Vector3(2.10f, 0.22f, 0.18f), darkChassis, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("HopperRimRight", new Vector3(0.55f, 1.98f, 1.55f), new Vector3(2.10f, 0.22f, 0.18f), darkChassis, transform, true);

            // 4. Hai trục nghiền thép có răng cưa quay ngược chiều nằm ngay trong họng phễu
            GameObject rL = ProceduralMeshFactory.CreateToothedRoller("ShredderRollerA", new Vector3(0.26f, 1.24f, 0f), new Vector3(0.46f, 2.65f, 0.46f), chrome, transform, Quaternion.Euler(90f, 0f, 0f));
            GameObject rR = ProceduralMeshFactory.CreateToothedRoller("ShredderRollerB", new Vector3(0.84f, 1.24f, 0f), new Vector3(0.46f, 2.65f, 0.46f), chrome, transform, Quaternion.Euler(90f, 0f, 0f));
            _rollerLeft = rL.transform;
            _rollerRight = rR.transform;

            // 5. Cổng vòm thép + Cặp xi-lanh pít-tông thủy lực chrome bóng + Đầu ép
            ProceduralMeshFactory.CreateCylinder("HydraulicColumnL", new Vector3(0.55f, 2.65f, -1.42f), new Vector3(0.28f, 2.8f, 0.28f), darkChassis, transform, null, true);
            ProceduralMeshFactory.CreateCylinder("HydraulicColumnR", new Vector3(0.55f, 2.65f, 1.42f), new Vector3(0.28f, 2.8f, 0.28f), darkChassis, transform, null, true);
            ProceduralMeshFactory.CreateBeveledBox("OverheadHydraulicArch", new Vector3(0.28f, 3.92f, 0f), new Vector3(2.35f, 0.56f, 3.35f), bodyTeal, transform, true);
            ProceduralMeshFactory.CreateCylinder("RamCylinderOuterL", new Vector3(0.55f, 3.45f, -0.58f), new Vector3(0.32f, 0.95f, 0.32f), darkChassis, transform);
            ProceduralMeshFactory.CreateCylinder("RamCylinderOuterR", new Vector3(0.55f, 3.45f, 0.58f), new Vector3(0.32f, 0.95f, 0.32f), darkChassis, transform);

            GameObject pistonHead = new GameObject("HydraulicPressPlaten");
            pistonHead.transform.SetParent(transform, false);
            _pistonTopLocalPos = new Vector3(0.55f, 2.95f, 0f);
            _pistonBottomLocalPos = new Vector3(0.55f, 1.62f, 0f);
            pistonHead.transform.localPosition = _pistonTopLocalPos;
            ProceduralMeshFactory.CreateCylinder("ChromeRodL", new Vector3(0f, 0.55f, -0.58f), new Vector3(0.16f, 1.25f, 0.16f), chrome, pistonHead.transform);
            ProceduralMeshFactory.CreateCylinder("ChromeRodR", new Vector3(0f, 0.55f, 0.58f), new Vector3(0.16f, 1.25f, 0.16f), chrome, pistonHead.transform);
            ProceduralMeshFactory.CreateBeveledBox("PressPlate", Vector3.zero, new Vector3(1.52f, 0.28f, 2.45f), hazardMat, pistonHead.transform);
            _pistonHeadTransform = pistonHead.transform;

            // Khối phế liệu đang bị ép dẹt bên trong buồng
            GameObject bale = ProceduralMeshFactory.CreateBeveledBox("CrushedBaleVisual", new Vector3(0.55f, 1.48f, 0f), new Vector3(1.20f, 0.55f, 1.95f), baleMat, transform);
            bale.SetActive(false);
            _crushedBaleTransform = bale.transform;

            // 6. Chi tiết cơ khí công nghiệp: ống thủy lực đồng, đồng hồ đo áp suất mặt tròn có kim quay, màn hình LED & đèn vòm cảnh báo
            ProceduralMeshFactory.CreateCylinder("ExhaustPipe1", new Vector3(-1.38f, 2.45f, -0.95f), new Vector3(0.22f, 2.5f, 0.22f), copperPipe, transform);
            ProceduralMeshFactory.CreateCylinder("ExhaustPipe2", new Vector3(-1.38f, 2.45f, 0.95f), new Vector3(0.22f, 2.5f, 0.22f), copperPipe, transform);
            ProceduralMeshFactory.CreateTorus("GaugeBezel", 0.26f, 0.045f, new Vector3(0.15f, 2.55f, -1.68f), Vector3.one, chrome, transform, Quaternion.Euler(90f, 0f, 0f));
            ProceduralMeshFactory.CreateCylinder("GaugeFace", new Vector3(0.15f, 2.55f, -1.67f), new Vector3(0.46f, 0.04f, 0.46f), dialFace, transform, Quaternion.Euler(90f, 0f, 0f));
            GameObject needle = ProceduralMeshFactory.CreateBeveledBox("GaugeNeedle", new Vector3(0.15f, 2.55f, -1.71f), new Vector3(0.03f, 0.20f, 0.02f), ProceduralMaterialLibrary.GetSolid("CompactorRed", new Color(0.95f, 0.16f, 0.14f)), transform);
            _gaugeNeedle = needle.transform;

            // Màn hình tiến độ LED sáng mặt trước
            ProceduralMeshFactory.CreateBeveledBox("LedDisplayFrame", new Vector3(1.48f, 3.92f, 0f), new Vector3(0.14f, 0.44f, 2.45f), screenGlow, transform);
            GameObject fill = ProceduralMeshFactory.CreateBeveledBox("ProgressFill", new Vector3(1.56f, 3.92f, 0f), new Vector3(0.06f, 0.22f, 0.04f),
                ProceduralMaterialLibrary.GetSolid("CompactorGreen", new Color(0.2f, 0.96f, 0.52f), 0.3f, 0f, new Color(0.2f, 1.4f, 0.5f)), transform);
            _progressBarFill = fill.transform;

            // Đèn cảnh báo hình vòm trên đỉnh máy
            GameObject beaconPivot = new GameObject("BeaconPivot");
            beaconPivot.transform.SetParent(transform, false);
            beaconPivot.transform.localPosition = new Vector3(0.35f, 4.35f, 0f);
            ProceduralMeshFactory.CreateCylinder("BeaconBase", new Vector3(0f, -0.10f, 0f), new Vector3(0.38f, 0.16f, 0.38f), darkChassis, beaconPivot.transform);
            GameObject dome = ProceduralMeshFactory.CreateSphere("BeaconDome", new Vector3(0f, 0.06f, 0f), new Vector3(0.34f, 0.34f, 0.34f),
                ProceduralMaterialLibrary.GetSolid("CompactorLampIdle", new Color(0.2f, 0.95f, 0.45f), 0.7f, 0f, new Color(0.25f, 1.5f, 0.55f)), beaconPivot.transform);
            _beaconRenderer = dome.GetComponent<MeshRenderer>();
            _beaconRotor = beaconPivot.transform;

            GameObject blObj = new GameObject("CompactorBeaconLight");
            blObj.transform.SetParent(beaconPivot.transform, false);
            blObj.transform.localPosition = new Vector3(0.3f, 0.25f, 0f);
            _beaconLight = blObj.AddComponent<Light>();
            _beaconLight.type = LightType.Point;
            _beaconLight.color = new Color(0.35f, 1f, 0.55f);
            _beaconLight.range = 6.5f;
            _beaconLight.intensity = 4.2f;

            // Cụm nâng cấp tăng áp (bật lên khi người chơi mua nâng cấp Máy Ép tại vị trí cố định)
            _lv2TurboVisuals = new GameObject("CompactorTurboModules");
            _lv2TurboVisuals.transform.SetParent(transform, false);
            ProceduralMeshFactory.CreateCylinder("TurboTankL", new Vector3(-1.62f, 1.55f, -1.25f), new Vector3(0.55f, 1.75f, 0.55f), hazardMat, _lv2TurboVisuals.transform);
            ProceduralMeshFactory.CreateCylinder("TurboTankR", new Vector3(-1.62f, 1.55f, 1.25f), new Vector3(0.55f, 1.75f, 0.55f), hazardMat, _lv2TurboVisuals.transform);
            _lv2TurboVisuals.SetActive(false);

            CreateWorldSign("CỖ MÁY ÉP & NGHIỀN THỦY LỰC\n[E] Trút phế liệu / Ném thẳng vào phễu", new Vector3(1.62f, 4.92f, 0f), Quaternion.Euler(0f, -90f, 0f));

            // Vùng Trigger phễu hứng phế liệu vật lý
            GameObject hopperObj = new GameObject("HopperTrigger");
            hopperObj.transform.SetParent(transform, false);
            hopperObj.transform.localPosition = new Vector3(0.65f, 1.72f, 0f);
            BoxCollider trigger = hopperObj.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(2.35f, 1.55f, 3.05f);
            CompactorHopperSensor sensor = hopperObj.AddComponent<CompactorHopperSensor>();
            sensor.Initialize(this);
        }

        public void SetUpgradeLevel(int level)
        {
            _upgradeLevel = Mathf.Max(0, level);
            if (_lv2TurboVisuals != null) _lv2TurboVisuals.SetActive(_upgradeLevel >= 1);
            RefreshSignText();
        }

        private void Update()
        {
            // Trục nghiền răng cưa luôn quay chậm chờ lệnh, và quay siêu tốc khi đang ép!
            float rollerSpeed = _isCrushing ? (320f + _upgradeLevel * 90f) : 38f;
            if (_rollerLeft != null) _rollerLeft.Rotate(Vector3.up, rollerSpeed * Time.deltaTime, Space.Self);
            if (_rollerRight != null) _rollerRight.Rotate(Vector3.up, -rollerSpeed * Time.deltaTime, Space.Self);

            if (_queuedItems > 0 && !_isCrushing)
            {
                _isCrushing = true;
                _cycleTimer = 0f;
                if (_crushedBaleTransform != null) _crushedBaleTransform.gameObject.SetActive(true);
                SetLampColor(true);
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.CompactorCrush, transform.position, 0.88f);
            }

            if (_isCrushing)
            {
                float duration = Mathf.Max(0.25f, CurrentCycleDuration);
                _cycleTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_cycleTimer / duration);

                float pistonCurve = Mathf.Sin(t * Mathf.PI);
                if (_pistonHeadTransform != null)
                {
                    _pistonHeadTransform.localPosition = Vector3.Lerp(_pistonTopLocalPos, _pistonBottomLocalPos, pistonCurve);
                }
                if (_crushedBaleTransform != null)
                {
                    float baleH = Mathf.Lerp(0.62f, 0.14f, Mathf.Clamp01(t * 1.35f));
                    _crushedBaleTransform.localScale = new Vector3(1.22f, baleH, 1.98f);
                    _crushedBaleTransform.localPosition = new Vector3(0.55f, 1.24f + baleH * 0.5f, 0f);
                }
                if (_progressBarFill != null)
                {
                    _progressBarFill.localScale = new Vector3(0.06f, 0.22f, Mathf.Max(0.04f, 2.22f * t));
                }
                if (_gaugeNeedle != null)
                {
                    _gaugeNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(50f, -120f, pistonCurve));
                }
                if (_beaconRotor != null)
                {
                    _beaconRotor.Rotate(Vector3.up, 340f * Time.deltaTime, Space.Self);
                }

                if (t > 0.28f && t < 0.68f)
                {
                    transform.position = _baseWorldPos + Random.insideUnitSphere * 0.020f;
                }
                else
                {
                    transform.position = _baseWorldPos;
                }

                if (_cycleTimer >= duration)
                {
                    FinishCrushCycle();
                }
            }
            else
            {
                transform.position = _baseWorldPos;
                if (_pistonHeadTransform != null)
                {
                    _pistonHeadTransform.localPosition = Vector3.Lerp(_pistonHeadTransform.localPosition, _pistonTopLocalPos, Time.deltaTime * 8f);
                }
                if (_progressBarFill != null)
                {
                    _progressBarFill.localScale = new Vector3(0.06f, 0.22f, 0.04f);
                }
                if (_gaugeNeedle != null)
                {
                    _gaugeNeedle.localRotation = Quaternion.Slerp(_gaugeNeedle.localRotation, Quaternion.Euler(0f, 0f, 50f), Time.deltaTime * 6f);
                }
            }
        }

        public bool TryFeedScrap(ScrapItem scrap)
        {
            if (scrap == null || scrap.IsConsumed) return false;
            if (_queuedItems >= CurrentCapacity) return false;

            _queuedItems++;
            _queuedWeightKg += scrap.WeightKg;
            _queuedCashValue += scrap.BaseValue * scrap.EfficiencyMultiplier;
            scrap.ConsumeAndDestroy();
            RefreshSignText();
            return true;
        }

        public bool TryFeedEmptyCrate(UnboxingCrate crate)
        {
            if (crate == null || crate.IsDestroyedOrConsumed || !crate.IsEmptyReadyToDiscard) return false;
            if (_queuedItems >= CurrentCapacity) return false;

            _queuedItems++;
            _queuedWeightKg += crate.EmptyBoxWeightKg;
            _queuedCashValue += crate.EmptyBoxRecycleValue;
            crate.ConsumeAndDestroyCrate();
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ScrapDrop, HopperDropPoint, 0.72f);
            RefreshSignText();
            return true;
        }

        public bool TryFeedWasteStrip(PeeledWasteStrip strip)
        {
            if (strip == null || strip.IsConsumed) return false;
            if (_queuedItems >= CurrentCapacity) return false;

            _queuedItems++;
            _queuedWeightKg += strip.WeightKg;
            _queuedCashValue += strip.CashValue;
            strip.ConsumeAndDestroy();
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ScrapDrop, HopperDropPoint, 0.55f, 1.1f, 1.25f);
            RefreshSignText();
            return true;
        }

        public void FeedFromBatch(int count, float totalKg, float totalBaseTimesEfficiency)
        {
            if (count <= 0) return;
            _queuedItems += count;
            _queuedWeightKg += totalKg;
            _queuedCashValue += totalBaseTimesEfficiency;
            RefreshSignText();
        }

        private void FinishCrushCycle()
        {
            _isCrushing = false;
            if (_crushedBaleTransform != null) _crushedBaleTransform.gameObject.SetActive(false);
            SetLampColor(false);

            int payout = Mathf.Max(1, Mathf.RoundToInt(_queuedCashValue * CurrentValueMultiplier));
            float kg = _queuedWeightKg;
            int items = _queuedItems;

            _queuedItems = 0;
            _queuedWeightKg = 0f;
            _queuedCashValue = 0f;
            RefreshSignText();

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null)
            {
                gm.Stats.TotalScrapKg += kg;
                gm.AddMoney(payout, true);
            }

            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.CashRegister, transform.position, 0.92f);
            UnboxItEvents.RaiseToast($"MÁY ÉP BÁN XONG: +${payout} ({items} món • {kg:0.0} kg)", new Color(0.35f, 1f, 0.52f));
        }

        private void SetLampColor(bool crushing)
        {
            if (_beaconRenderer != null)
            {
                _beaconRenderer.sharedMaterial = crushing
                    ? ProceduralMaterialLibrary.GetSolid("CompactorLampBusy", new Color(1f, 0.24f, 0.14f), 0.7f, 0f, new Color(2.0f, 0.30f, 0.12f))
                    : ProceduralMaterialLibrary.GetSolid("CompactorLampIdle", new Color(0.2f, 0.95f, 0.45f), 0.7f, 0f, new Color(0.25f, 1.5f, 0.55f));
            }
            if (_beaconLight != null)
            {
                _beaconLight.color = crushing ? new Color(1f, 0.30f, 0.16f) : new Color(0.35f, 1f, 0.55f);
            }
        }

        private void RefreshSignText()
        {
            if (_signText == null) return;
            string state = _isCrushing ? "ĐANG NGHIỀN..." : "SẴN SÀNG";
            _signText.text = $"MÁY PHÂN HỦY & ÉP PHẾ LIỆU Lv.{_upgradeLevel + 1} ({state})\nBuồng: {_queuedItems}/{CurrentCapacity}  |  Giá bán x{CurrentValueMultiplier:0.00}  |  [E] Trút rác / Ném hộp & băng dính";
        }

        public string GetInteractionPrompt()
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            int bagCount = gm != null ? gm.BagScrapCount : 0;
            if (bagCount > 0)
            {
                return $"[E] Trút {bagCount} món đồ/phế liệu vào Cỗ Máy Ép (Buồng: {_queuedItems}/{CurrentCapacity})";
            }
            return $"Cỗ Máy Ép Thủy Lực (Buồng: {_queuedItems}/{CurrentCapacity}) — Nhặt đồ từ thùng rồi mang tới bán";
        }

        public bool CanInteract() => true;

        public void OnInteract(GameObject interactor)
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null) return;

            if (gm.BagScrapCount <= 0)
            {
                UnboxItEvents.RaiseToast("Khoang chứa Robot đang trống! Hãy khui thùng và nhặt phế liệu/cổ vật rơi ra.", new Color(0.95f, 0.86f, 0.42f));
                return;
            }

            int accepted = gm.DumpBagIntoCompactor(this);
            if (accepted > 0)
            {
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ScrapDrop, HopperDropPoint, 0.78f);
            }
            else
            {
                UnboxItEvents.RaiseToast("Buồng nghiền đang đầy! Chờ vài giây hoặc nâng cấp Máy Ép.", new Color(1f, 0.65f, 0.25f));
            }
        }

        private void CreateWorldSign(string text, Vector3 localPos, Quaternion localRot)
        {
            GameObject signObj = new GameObject("CompactorSign");
            signObj.transform.SetParent(transform, false);
            signObj.transform.localPosition = localPos;
            signObj.transform.localRotation = localRot;

            _signText = signObj.AddComponent<TextMesh>();
            _signText.text = text;
            _signText.fontSize = 36;
            _signText.characterSize = 0.082f;
            _signText.anchor = TextAnchor.MiddleCenter;
            _signText.alignment = TextAlignment.Center;
            _signText.color = new Color(0.84f, 1f, 0.88f);
        }
    }
}
