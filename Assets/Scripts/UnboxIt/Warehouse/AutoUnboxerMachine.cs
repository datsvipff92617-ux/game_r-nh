using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// CỖ MÁY TỰ ĐỘNG BÓC VỎ HỘP (Đặt cố định bên trái Bàn Khui):
    /// - Thả/ném hộp, đẩy bằng Băng Chuyền Tự Đặt hoặc để Robot Bốc Vác đưa vào cửa nạp phía Đông/Bắc (+X/+Z).
    /// - Máy tự kéo hộp vào buồng cắt dao đôi, bóc mở nắp, tự cộng tiền đồ bên trong vào Quỹ,
    ///   đẩy vỏ hộp rỗng ra cửa xả phía Tây (-X, hướng thẳng sang Máy Ép để bạn nối Băng Chuyền!),
    ///   và HÚ CÒI SÁNG VÀNG + hiện ngay CHIẾC CHÌA KHÓA VÀNG trên đỉnh máy nếu bóc trúng!
    /// </summary>
    public class AutoUnboxerMachine : MonoBehaviour, IInteractable
    {
        public int Level { get; private set; }
        public bool IsInstalled => Level > 0;
        public bool IsBusy => _processingCrate != null || _jamTimer > 0f;
        public Vector3 IntakeDropPoint => transform.position + new Vector3(1.55f, 0.95f, 0.2f);
        public Vector3 ExitChutePoint => transform.position + new Vector3(-2.15f, 0.85f, 0f);

        private GameObject _machineHardwareRoot;
        private Transform _cutterA;
        private Transform _cutterB;
        private Transform _pressHead;
        private Transform _beaconSpin;
        private MeshRenderer _statusLedRenderer;
        private TextMesh _signText;

        private UnboxingCrate _processingCrate;
        private float _processTimer;
        private float _processDuration;
        private float _jamTimer;
        private int _totalAutoUnboxed;

        public void BuildMachine(Vector3 worldPos)
        {
            transform.position = worldPos;

            Material darkSteel = ProceduralMaterialLibrary.GetSolid("AutoUnboxSteel", new Color(0.16f, 0.19f, 0.24f), 0.54f, 0.78f);
            Material bodyOrange = ProceduralMaterialLibrary.GetSolid("AutoUnboxOrange", new Color(0.88f, 0.42f, 0.12f), 0.46f, 0.35f);
            Material bodyTeal = ProceduralMaterialLibrary.GetSolid("CompactorTealPBR", new Color(0.15f, 0.42f, 0.36f), 0.46f, 0.56f);
            Material chrome = ProceduralMaterialLibrary.GetSolid("ToolChromeSteel", new Color(0.84f, 0.88f, 0.92f), 0.85f, 0.94f);
            Material hazard = ProceduralMaterialLibrary.GetHazardStripeMaterial();
            Material cyanGlow = ProceduralMaterialLibrary.GetSolid("ToolCyanGlow", new Color(0.20f, 0.92f, 1.0f), 0.9f, 0f, new Color(0.35f, 1.85f, 2.30f));

            // 1. Bệ quy hoạch cố định (luôn nhìn thấy vị trí đặt máy ngay cả khi chưa mua!)
            ProceduralMeshFactory.CreateBeveledBox("AutoUnboxFixedPad", new Vector3(0f, 0.08f, 0f), new Vector3(3.8f, 0.16f, 2.5f), darkSteel, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("PadBorderF", new Vector3(0f, 0.17f, -1.22f), new Vector3(3.8f, 0.04f, 0.10f), hazard, transform);
            ProceduralMeshFactory.CreateBeveledBox("PadBorderB", new Vector3(0f, 0.17f, 1.22f), new Vector3(3.8f, 0.04f, 0.10f), hazard, transform);

            // 2. Thân cỗ máy tự động bóc (chỉ hiện sau khi mua tại Cửa Hàng!)
            _machineHardwareRoot = new GameObject("AutoUnboxerHardware");
            _machineHardwareRoot.transform.SetParent(transform, false);

            // Khung gầm & buồng bóc 2 cột thép
            ProceduralMeshFactory.CreateBeveledBox("MainBed", new Vector3(0f, 0.48f, 0f), new Vector3(3.2f, 0.64f, 1.95f), bodyTeal, _machineHardwareRoot.transform, true);
            ProceduralMeshFactory.CreateBeveledBox("SideWallFront", new Vector3(0f, 1.48f, -0.92f), new Vector3(2.2f, 1.38f, 0.18f), darkSteel, _machineHardwareRoot.transform, true);
            ProceduralMeshFactory.CreateBeveledBox("SideWallBack", new Vector3(0f, 1.48f, 0.92f), new Vector3(2.2f, 1.38f, 0.18f), darkSteel, _machineHardwareRoot.transform, true);
            ProceduralMeshFactory.CreateBeveledBox("TopRoofHood", new Vector3(0f, 2.24f, 0f), new Vector3(2.35f, 0.28f, 2.08f), bodyOrange, _machineHardwareRoot.transform, true);

            // Máng nạp hộp bên phải (+X) có viền sọc vàng-đen cực rõ
            ProceduralMeshFactory.CreateBeveledBox("IntakeTray", new Vector3(1.55f, 0.68f, 0f), new Vector3(1.15f, 0.18f, 1.55f), hazard, _machineHardwareRoot.transform, true);
            ProceduralMeshFactory.CreateBeveledBox("IntakeArrowGlow", new Vector3(1.55f, 0.80f, 0f), new Vector3(0.55f, 0.04f, 0.85f), cyanGlow, _machineHardwareRoot.transform);

            // Máng xả vỏ hộp rỗng bên trái (-X) hướng thẳng về Máy Ép Thủy Lực
            GameObject exitSlide = ProceduralMeshFactory.CreateBeveledBox("ExitRampSlide", new Vector3(-1.68f, 0.62f, 0f), new Vector3(1.15f, 0.14f, 1.45f), darkSteel, _machineHardwareRoot.transform, true);
            exitSlide.transform.localRotation = Quaternion.Euler(0f, 0f, 14f);

            // Trục dao xoay đôi + Đầu kẹp laser trượt lên xuống bên trong buồng bóc
            GameObject c1 = ProceduralMeshFactory.CreateToothedRoller("BladeRollerA", new Vector3(0.28f, 1.72f, 0f), new Vector3(0.32f, 1.48f, 0.32f), chrome, _machineHardwareRoot.transform, Quaternion.Euler(90f, 0f, 0f));
            GameObject c2 = ProceduralMeshFactory.CreateToothedRoller("BladeRollerB", new Vector3(-0.28f, 1.72f, 0f), new Vector3(0.32f, 1.48f, 0.32f), chrome, _machineHardwareRoot.transform, Quaternion.Euler(90f, 0f, 0f));
            _cutterA = c1.transform;
            _cutterB = c2.transform;

            GameObject head = ProceduralMeshFactory.CreateBeveledBox("LaserPeelBridge", new Vector3(0f, 1.88f, 0f), new Vector3(1.15f, 0.16f, 1.45f), hazard, _machineHardwareRoot.transform);
            _pressHead = head.transform;

            // Đèn báo trạng thái trên đỉnh máy
            GameObject ledObj = ProceduralMeshFactory.CreateCylinder("AutoUnboxBeacon", new Vector3(0f, 2.55f, 0f), new Vector3(0.34f, 0.36f, 0.34f), cyanGlow, _machineHardwareRoot.transform);
            _beaconSpin = ledObj.transform;
            _statusLedRenderer = ledObj.GetComponent<MeshRenderer>();

            // Vùng cảm biến tự động nuốt bất kỳ hộp chưa mở nào rơi/chạy băng chuyền vào cửa nạp!
            GameObject sensorObj = new GameObject("AutoUnboxIntakeSensor");
            sensorObj.transform.SetParent(_machineHardwareRoot.transform, false);
            sensorObj.transform.localPosition = new Vector3(1.45f, 1.15f, 0f);
            BoxCollider trig = sensorObj.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.size = new Vector3(1.75f, 1.65f, 1.95f);
            AutoUnboxIntakeSensor sensor = sensorObj.AddComponent<AutoUnboxIntakeSensor>();
            sensor.Machine = this;

            _machineHardwareRoot.SetActive(false);

            GameObject signObj = new GameObject("AutoUnboxerSign");
            signObj.transform.SetParent(transform, false);
            signObj.transform.localPosition = new Vector3(0f, 3.25f, 0f);
            _signText = signObj.AddComponent<TextMesh>();
            _signText.fontSize = 30;
            _signText.characterSize = 0.060f;
            _signText.anchor = TextAnchor.MiddleCenter;
            _signText.alignment = TextAlignment.Center;
            _signText.color = new Color(1f, 0.84f, 0.42f);
            RefreshSign();
        }

        public void SetUpgradeLevel(int level)
        {
            Level = Mathf.Clamp(level, 0, GameBalanceConfig.AutoUnboxerCycleByLevel.Length - 1);
            if (_machineHardwareRoot != null) _machineHardwareRoot.SetActive(Level > 0);
            if (_signText != null) _signText.transform.localPosition = new Vector3(0f, Level > 0 ? 3.25f : 1.35f, 0f);
            RefreshSign();
        }

        public void ResetMachine()
        {
            _processingCrate = null;
            _processTimer = 0f;
            _jamTimer = 0f;
            _totalAutoUnboxed = 0;
            RefreshSign();
        }

        public bool TryAcceptCrate(UnboxingCrate crate)
        {
            if (!IsInstalled || IsBusy || crate == null || crate.IsDestroyedOrConsumed || crate.IsFlapsOpen || crate.IsMountedOnWorkbench)
                return false;

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null && gm.PlayerTools != null && gm.PlayerTools.CarriedCrate == crate)
            {
                gm.PlayerTools.ForceReleaseCarried();
            }

            _processingCrate = crate;
            _processDuration = GameBalanceConfig.AutoUnboxerCycleByLevel[Level];
            _processTimer = 0f;

            // Khóa hộp tạm thời vào giữa buồng cắt của máy
            crate.SetCarriedState(false);
            if (crate.Body != null)
            {
                if (!crate.Body.isKinematic)
                {
                    crate.Body.linearVelocity = Vector3.zero;
                    crate.Body.angularVelocity = Vector3.zero;
                }
                crate.Body.isKinematic = true;
            }
            crate.transform.SetPositionAndRotation(transform.position + new Vector3(0.45f, 1.25f, 0f), Quaternion.identity);
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.CompactorCrush, transform.position, 0.65f, 1.15f, 1.28f);
            RefreshSign();
            return true;
        }

        private void Update()
        {
            if (!IsInstalled) return;
            float dt = Time.deltaTime;

            if (_jamTimer > 0f)
            {
                _jamTimer -= dt;
                if (_jamTimer <= 0f) RefreshSign();
                return;
            }

            if (_processingCrate == null)
            {
                if (_pressHead != null)
                    _pressHead.localPosition = Vector3.Lerp(_pressHead.localPosition, new Vector3(0f, 1.88f, 0f), dt * 6f);
                return;
            }

            if (_processingCrate.IsDestroyedOrConsumed)
            {
                _processingCrate = null;
                RefreshSign();
                return;
            }

            _processTimer += dt;
            float t = Mathf.Clamp01(_processTimer / Mathf.Max(0.2f, _processDuration));

            // Hoạt ảnh hộp trôi ngang qua buồng dao cắt đôi & đầu cắt gọt lên xuống
            _processingCrate.transform.position = Vector3.Lerp(
                transform.position + new Vector3(0.75f, 1.22f, 0f),
                transform.position + new Vector3(-0.75f, 1.22f, 0f),
                t);

            if (_cutterA != null) _cutterA.Rotate(Vector3.up, 720f * dt, Space.Self);
            if (_cutterB != null) _cutterB.Rotate(Vector3.up, -720f * dt, Space.Self);
            if (_beaconSpin != null) _beaconSpin.Rotate(Vector3.up, 340f * dt, Space.Self);
            if (_pressHead != null)
            {
                _pressHead.localPosition = new Vector3(0f, 1.62f + Mathf.Sin(t * Mathf.PI * 6f) * 0.14f, 0f);
            }

            if (t >= 1f)
            {
                CompleteAutoUnbox();
            }
        }

        private void CompleteAutoUnbox()
        {
            UnboxingCrate crate = _processingCrate;
            _processingCrate = null;
            if (crate == null || crate.IsDestroyedOrConsumed)
            {
                RefreshSign();
                return;
            }

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            _totalAutoUnboxed++;

            // 1. NẾU BÓC TRÚNG CHIẾC CHÌA KHÓA VÀNG → HÚ CÒI SÁNG VÀNG & BẬT CHÌA KHÓA LÊN ĐỈNH MÁY NGAY!!
            if (crate.ContainsKeyShard)
            {
                gm?.CrateSea?.SpawnKeyShardPickup(transform.position + new Vector3(0f, 2.95f, -0.35f));
                UnboxItEvents.RaiseHazardAlert("MÁY TỰ ĐỘNG BÓC VỪA TÌM THẤY CHIẾC CHÌA KHÓA VÀNG!! Chạy lại đỉnh máy nhấn [E] lấy ngay!", new Color(1f, 0.88f, 0.22f));
            }
            else
            {
                // 2. Xử lý bẫy an toàn bên trong buồng thép
                bool hadHazard = crate.HazardType != CrateHazardType.None && !crate.IsHazardNeutralized;
                int cash = crate.BaseLootCashValue;
                if (hadHazard)
                {
                    if (Level >= 2)
                    {
                        cash = Mathf.RoundToInt(cash * 1.6f);
                        if (gm != null) gm.Stats.HazardsDefused++;
                        ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.DefuseSuccess, transform.position, 0.78f);
                    }
                    else
                    {
                        _jamTimer = 1.6f;
                        ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ElectricZap, transform.position, 0.65f);
                        UnboxItEvents.RaiseToast("Máy Tự Động Bóc (Lv.1) đã chặn an toàn 1 hộp bẫy! (Nâng Lv.2 để tự gỡ thưởng x1.6)", new Color(1f, 0.75f, 0.30f));
                    }
                }

                gm?.AddMoney(cash, true);
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.CashRegister, transform.position, 0.55f, 1.02f, 1.15f);
            }

            // 3. Biến hộp thành vỏ rỗng đã mở nắp & đẩy ra máng xả bên trái (-X) để trượt lên băng chuyền vào Máy Ép!
            crate.ForceFinishAutoUnboxAsEmptyShell();
            crate.transform.position = ExitChutePoint;
            if (crate.Body != null)
            {
                crate.Body.isKinematic = false;
                crate.Body.useGravity = true;
                crate.Body.linearVelocity = new Vector3(-3.6f, 0.8f, Random.Range(-0.4f, 0.4f));
            }

            RefreshSign();
        }

        private void RefreshSign()
        {
            if (_signText == null) return;
            if (!IsInstalled)
            {
                _signText.text = "BỆ LẮP MÁY TỰ ĐỘNG BÓC HỘP (Cố Định)\nMua 'Máy Tự Động Bóc Vỏ Hộp' tại Cửa Hàng [B]";
                return;
            }
            if (_jamTimer > 0f)
            {
                _signText.text = $"MÁY TỰ ĐỘNG BÓC Lv.{Level}\nĐANG XẢ BẪY AN TOÀN...";
                return;
            }
            if (_processingCrate != null)
            {
                _signText.text = $"MÁY TỰ ĐỘNG BÓC Lv.{Level}\nĐANG CẮT BÓC VỎ HỘP... (Đã bóc: {_totalAutoUnboxed})";
                return;
            }

            float spd = GameBalanceConfig.AutoUnboxerCycleByLevel[Level];
            _signText.text = $"MÁY TỰ ĐỘNG BÓC HỘP Lv.{Level} ({spd:0.0}s/hộp)\nThả/Ném hộp vào cửa bên phải (+X) • Vỏ rỗng ra bên trái (-X) nối vào Máy Ép!";
        }

        public string GetInteractionPrompt()
        {
            if (!IsInstalled) return "Bệ Máy Tự Động Bóc Hộp — Mở Cửa Hàng [B] để mua & lắp đặt tại đây";
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null && gm.PlayerTools != null && gm.PlayerTools.CarriedCrate != null && !gm.PlayerTools.CarriedCrate.IsFlapsOpen)
            {
                return "[E] Đưa hộp đang cầm vào Máy Tự Động Bóc Hộp!";
            }
            return $"Máy Tự Động Bóc Hộp Lv.{Level} — Ném hộp / nối Băng Chuyền [G] / để Robot thả hộp vào cửa bên phải!";
        }

        public bool CanInteract() => true;

        public void OnInteract(GameObject interactor)
        {
            if (!IsInstalled)
            {
                UnboxItEvents.RaiseToast("Hãy mở Cửa Hàng [B] và mua 'Máy Tự Động Bóc Vỏ Hộp' để lắp tại bệ này!", new Color(1f, 0.86f, 0.34f));
                return;
            }

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null && gm.PlayerTools != null && gm.PlayerTools.CarriedCrate != null)
            {
                if (!TryAcceptCrate(gm.PlayerTools.CarriedCrate))
                {
                    UnboxItEvents.RaiseToast("Máy đang bóc hộp khác hoặc hộp đã mở sẵn rồi!", new Color(1f, 0.78f, 0.30f));
                }
            }
            else
            {
                UnboxItEvents.RaiseToast("Hãy ném hộp chưa mở vào cửa phải (+X), hoặc nối Băng Chuyền [G] / mua Robot Bốc Vác tự nạp hộp!", new Color(0.55f, 0.94f, 1f));
            }
        }
    }

    public class AutoUnboxIntakeSensor : MonoBehaviour
    {
        public AutoUnboxerMachine Machine;

        private void OnTriggerStay(Collider other)
        {
            if (Machine == null || !Machine.IsInstalled || Machine.IsBusy || other == null) return;
            UnboxingCrate crate = other.GetComponentInParent<UnboxingCrate>();
            if (crate != null && !crate.IsFlapsOpen && !crate.IsMountedOnWorkbench && !crate.IsBeingCarried)
            {
                Machine.TryAcceptCrate(crate);
            }
        }
    }
}
