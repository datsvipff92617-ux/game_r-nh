using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Trạm Sạc & Gia Cố Giáp Robot đặt CỐ ĐỊNH góc trái kho:
    /// Đứng lên bệ phát sáng xanh để hồi Giáp/Pin Robot sau khi trúng bom nổ, điện giật hoặc Quái Thùng.
    /// </summary>
    public class RobotRepairBay : MonoBehaviour, IInteractable
    {
        private int _level;
        private Transform _holoRing;
        private Light _padLight;
        private TextMesh _signText;
        private GameObject _armorUpgradePillars;

        public void BuildBay(Vector3 worldPos)
        {
            transform.position = worldPos;

            Material darkSteel = ProceduralMaterialLibrary.GetSolid("RepairBaySteel", new Color(0.16f, 0.20f, 0.25f), 0.5f, 0.72f);
            Material bodyTeal = ProceduralMaterialLibrary.GetSolid("CompactorTealPBR", new Color(0.15f, 0.39f, 0.34f), 0.48f, 0.56f);
            Material greenGlow = ProceduralMaterialLibrary.GetSolid("ToolGreenGlow", new Color(0.25f, 1.0f, 0.55f), 0.9f, 0f, new Color(0.35f, 2.0f, 0.85f));
            Material cyanGlow = ProceduralMaterialLibrary.GetSolid("ToolCyanGlow", new Color(0.20f, 0.92f, 1.0f), 0.9f, 0f, new Color(0.35f, 1.85f, 2.30f));

            ProceduralMeshFactory.CreateCylinder("ChargePadBase", new Vector3(0f, 0.08f, 0f), new Vector3(3.4f, 0.16f, 3.4f), darkSteel, transform, null, true);
            ProceduralMeshFactory.CreateTorus("ChargePadRing", 1.55f, 0.08f, new Vector3(0f, 0.17f, 0f), Vector3.one, greenGlow, transform);
            ProceduralMeshFactory.CreateBeveledBox("StationPillar", new Vector3(-1.35f, 1.35f, 0f), new Vector3(0.65f, 2.55f, 1.45f), bodyTeal, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("StatusBarGlow", new Vector3(-0.98f, 1.65f, 0f), new Vector3(0.08f, 1.15f, 0.78f), greenGlow, transform);

            GameObject ring = ProceduralMeshFactory.CreateTorus("ArmorHoloRing", 0.52f, 0.045f, new Vector3(0f, 2.25f, 0f), Vector3.one, cyanGlow, transform, Quaternion.Euler(90f, 0f, 0f));
            _holoRing = ring.transform;

            _armorUpgradePillars = new GameObject("ArmorUpgradeModules");
            _armorUpgradePillars.transform.SetParent(transform, false);
            ProceduralMeshFactory.CreateCylinder("ShieldEmitterL", new Vector3(0f, 1.1f, -1.55f), new Vector3(0.28f, 2.1f, 0.28f), darkSteel, _armorUpgradePillars.transform);
            ProceduralMeshFactory.CreateCylinder("ShieldEmitterR", new Vector3(0f, 1.1f, 1.55f), new Vector3(0.28f, 2.1f, 0.28f), darkSteel, _armorUpgradePillars.transform);
            ProceduralMeshFactory.CreateSphere("EmitterTipL", new Vector3(0f, 2.25f, -1.55f), Vector3.one * 0.28f, cyanGlow, _armorUpgradePillars.transform);
            ProceduralMeshFactory.CreateSphere("EmitterTipR", new Vector3(0f, 2.25f, 1.55f), Vector3.one * 0.28f, cyanGlow, _armorUpgradePillars.transform);
            _armorUpgradePillars.SetActive(false);

            GameObject lo = new GameObject("RepairPadLight");
            lo.transform.SetParent(transform, false);
            lo.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            _padLight = lo.AddComponent<Light>();
            _padLight.type = LightType.Point;
            _padLight.color = new Color(0.32f, 1f, 0.62f);
            _padLight.range = 8.5f;
            _padLight.intensity = 6.5f;

            GameObject sign = new GameObject("RepairSign");
            sign.transform.SetParent(transform, false);
            sign.transform.localPosition = new Vector3(0f, 3.25f, 0f);
            sign.transform.localRotation = Quaternion.Euler(0f, -45f, 0f);
            _signText = sign.AddComponent<TextMesh>();
            _signText.fontSize = 32;
            _signText.characterSize = 0.072f;
            _signText.anchor = TextAnchor.MiddleCenter;
            _signText.alignment = TextAlignment.Center;
            _signText.color = new Color(0.55f, 1f, 0.74f);
            RefreshSign();
        }

        public void SetUpgradeLevel(int level)
        {
            _level = Mathf.Max(0, level);
            if (_armorUpgradePillars != null) _armorUpgradePillars.SetActive(_level >= 1);
            RefreshSign();
        }

        private void RefreshSign()
        {
            if (_signText == null) return;
            float maxArmor = GameBalanceConfig.RobotMaxArmorByLevel[Mathf.Clamp(_level, 0, GameBalanceConfig.RobotMaxArmorByLevel.Length - 1)];
            _signText.text = $"TRẠM SẠC & GIÁP ROBOT (Cố Định)\nGiáp tối đa: {maxArmor:0} • Đứng vào bệ để tự hồi giáp";
        }

        private void Update()
        {
            if (_holoRing != null) _holoRing.Rotate(Vector3.forward, 55f * Time.deltaTime, Space.Self);

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null || gm.Phase != GamePhase.Playing || gm.PlayerFps == null) return;

            float dist = Vector3.Distance(gm.PlayerFps.transform.position, transform.position);
            if (dist <= GameBalanceConfig.RepairBayRadius && gm.CurrentRobotArmor < gm.MaxRobotArmor)
            {
                float healRate = GameBalanceConfig.RepairBayHealPerSecond * (1f + _level * 0.45f);
                gm.HealRobotArmor(healRate * Time.deltaTime);
                if (_padLight != null) _padLight.intensity = 10.5f + Mathf.Sin(Time.time * 12f) * 3.0f;
            }
            else if (_padLight != null)
            {
                _padLight.intensity = 6.0f;
            }
        }

        public string GetInteractionPrompt() => "[E] Sạc nhanh Giáp Robot (hoặc đứng trên bệ xanh)";
        public bool CanInteract() => true;

        public void OnInteract(GameObject interactor)
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null) return;
            gm.HealRobotArmor(gm.MaxRobotArmor);
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.DefuseSuccess, transform.position, 0.8f);
            UnboxItEvents.RaiseToast("Đã sạc đầy 100% Giáp & Pin Robot!", new Color(0.45f, 1f, 0.68f));
        }
    }

    /// <summary>
    /// Trạm Radar Dò Chìa Khóa đặt CỐ ĐỊNH góc phải kho:
    /// Chưa mua thì ở trạng thái bệ chờ; sau khi mua sẽ lắp cố định chảo radar quay, báo khoảng cách & chiếu cột sáng vàng lên thùng chứa Mảnh Chìa Khóa!
    /// </summary>
    public class KeyRadarTower : MonoBehaviour
    {
        public int Level { get; private set; }

        private GameObject _towerInstalledRoot;
        private Transform _dishPivot;
        private GameObject _keyBeaconColumn;
        private TextMesh _signText;

        public void BuildTower(Vector3 worldPos)
        {
            transform.position = worldPos;

            Material darkSteel = ProceduralMaterialLibrary.GetSolid("RadarBaseSteel", new Color(0.18f, 0.21f, 0.26f), 0.5f, 0.72f);
            Material chrome = ProceduralMaterialLibrary.GetSolid("ToolChromeSteel", new Color(0.84f, 0.88f, 0.92f), 0.85f, 0.94f);
            Material hazard = ProceduralMaterialLibrary.GetHazardStripeMaterial();
            Material goldGlow = ProceduralMaterialLibrary.GetSolid("KeyGoldPBR", new Color(1.0f, 0.84f, 0.20f), 0.88f, 0.94f, new Color(0.95f, 0.68f, 0.10f));

            // Bệ quy hoạch cố định trên sàn (luôn thấy vị trí dành sẵn)
            ProceduralMeshFactory.CreateCylinder("RadarFixedPad", new Vector3(0f, 0.12f, 0f), new Vector3(3.1f, 0.24f, 3.1f), darkSteel, transform, null, true);
            ProceduralMeshFactory.CreateTorus("RadarPadRim", 1.48f, 0.07f, new Vector3(0f, 0.24f, 0f), Vector3.one, hazard, transform);

            // Cột & Chảo Radar (chỉ hiện sau khi mua cố định tại Shop!)
            _towerInstalledRoot = new GameObject("RadarInstalledHardware");
            _towerInstalledRoot.transform.SetParent(transform, false);
            ProceduralMeshFactory.CreateCylinder("TowerMast", new Vector3(0f, 1.65f, 0f), new Vector3(0.42f, 3.0f, 0.42f), darkSteel, _towerInstalledRoot.transform, null, true);
            ProceduralMeshFactory.CreateTorus("MastRing", 0.36f, 0.05f, new Vector3(0f, 2.75f, 0f), Vector3.one, goldGlow, _towerInstalledRoot.transform);

            GameObject dishPivot = new GameObject("RadarDishPivot");
            dishPivot.transform.SetParent(_towerInstalledRoot.transform, false);
            dishPivot.transform.localPosition = new Vector3(0f, 3.25f, 0f);
            ProceduralMeshFactory.CreateFrustum("ParabolicDish", 0.55f, 0.12f, new Vector3(0f, 0.12f, 0.18f), new Vector3(2.15f, 0.52f, 2.15f), chrome, dishPivot.transform, Quaternion.Euler(58f, 0f, 0f));
            ProceduralMeshFactory.CreateCylinder("DishFeedArm", new Vector3(0f, 0.22f, 0.58f), new Vector3(0.08f, 0.85f, 0.08f), darkSteel, dishPivot.transform, Quaternion.Euler(70f, 0f, 0f));
            ProceduralMeshFactory.CreateSphere("SignalTip", new Vector3(0f, 0.34f, 0.96f), Vector3.one * 0.26f, goldGlow, dishPivot.transform);
            _dishPivot = dishPivot.transform;
            _towerInstalledRoot.SetActive(false);

            // Cột sáng định vị chiếu thẳng từ thùng chứa Mảnh Chìa Khóa lên trần (bật từ Lv2 trở lên)
            _keyBeaconColumn = ProceduralMeshFactory.CreateCylinder("KeyBeaconBeam", Vector3.zero, new Vector3(0.32f, 11.0f, 0.32f),
                ProceduralMaterialLibrary.GetXRayOverlayMaterial(false, true), null);
            _keyBeaconColumn.SetActive(false);

            GameObject sign = new GameObject("RadarSign");
            sign.transform.SetParent(transform, false);
            sign.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            sign.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            _signText = sign.AddComponent<TextMesh>();
            _signText.fontSize = 32;
            _signText.characterSize = 0.072f;
            _signText.anchor = TextAnchor.MiddleCenter;
            _signText.alignment = TextAlignment.Center;
            _signText.color = new Color(1f, 0.90f, 0.48f);
            RefreshSign();
        }

        public void SetUpgradeLevel(int level)
        {
            Level = Mathf.Max(0, level);
            if (_towerInstalledRoot != null) _towerInstalledRoot.SetActive(Level >= 1);
            if (_signText != null) _signText.transform.localPosition = new Vector3(0f, Level >= 1 ? 4.45f : 1.35f, 0f);
            RefreshSign();
        }

        private void OnDestroy()
        {
            if (_keyBeaconColumn != null) Destroy(_keyBeaconColumn);
        }

        private void RefreshSign()
        {
            if (_signText == null) return;
            _signText.text = Level <= 0
                ? "BỆ LẮP TRẠM RADAR (Cố Định)\nMua 'Trạm Radar Dò Chìa Khóa' tại Cửa Hàng"
                : $"TRẠM RADAR DÒ CHÌA KHÓA Lv.{Level}\nĐang quét sóng định vị Mảnh Chìa Khóa...";
        }

        private void Update()
        {
            if (Level <= 0)
            {
                if (_keyBeaconColumn != null) _keyBeaconColumn.SetActive(false);
                return;
            }

            if (_dishPivot != null)
            {
                _dishPivot.Rotate(Vector3.up, (42f + Level * 24f) * Time.deltaTime, Space.Self);
            }

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null || gm.CrateSea == null || gm.HasMasterKey)
            {
                if (_keyBeaconColumn != null) _keyBeaconColumn.SetActive(false);
                return;
            }

            Vector3 fromPos = gm.PlayerFps != null ? gm.PlayerFps.transform.position : Vector3.zero;
            if (gm.CrateSea.TryGetNearestKeyWorldPosition(fromPos, out Vector3 keyPos, out UnboxingCrate keyCrate) && Level >= 2)
            {
                _keyBeaconColumn.SetActive(true);
                _keyBeaconColumn.transform.position = new Vector3(keyPos.x, keyPos.y + 6.5f, keyPos.z);
                float pulse = 0.28f + Mathf.Sin(Time.time * 5.2f) * 0.09f;
                _keyBeaconColumn.transform.localScale = new Vector3(pulse, 14.0f, pulse);
                if (Level >= 3 && keyCrate != null)
                {
                    keyCrate.ApplyXRayScan(1.5f);
                }
            }
            else if (_keyBeaconColumn != null)
            {
                _keyBeaconColumn.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Cửa Thoát Kho có Ổ Khóa Chìa Khóa Vàng lớn ở tường Nam:
    /// Tìm đủ 3 Mảnh Chìa Khóa trong biển thùng → ghép thành Chìa Khóa Vàng → bấm [E] mở cửa hoàn thành game & xem thời gian hoàn thành!
    /// </summary>
    public class WarehouseExitGate : MonoBehaviour, IInteractable
    {
        private Transform _doorPanel;
        private MeshRenderer _lockIndicatorRenderer;
        private TextMesh _signText;
        private bool _opened;

        public void BuildExitGate(Vector3 worldPos)
        {
            transform.position = worldPos;

            Material frameSteel = ProceduralMaterialLibrary.GetSolid("ExitFrameSteel", new Color(0.18f, 0.21f, 0.26f), 0.5f, 0.78f);
            Material doorSteel = ProceduralMaterialLibrary.GetSolid("ExitDoorSteel", new Color(0.28f, 0.32f, 0.38f), 0.45f, 0.70f);
            Material hazard = ProceduralMaterialLibrary.GetHazardStripeMaterial();
            Material goldLock = ProceduralMaterialLibrary.GetSolid("KeyGoldPBR", new Color(1.0f, 0.84f, 0.20f), 0.88f, 0.94f, new Color(0.65f, 0.44f, 0.05f));
            Material redLight = ProceduralMaterialLibrary.GetSolid("ExitRedLock", new Color(0.95f, 0.18f, 0.16f), 0.7f, 0f, new Color(1.8f, 0.22f, 0.16f));

            // Khung cửa thép dày & cánh cửa trượt lên trên khi mở khóa
            ProceduralMeshFactory.CreateBeveledBox("GateFrameL", new Vector3(-2.85f, 2.65f, 0f), new Vector3(0.45f, 5.3f, 0.65f), hazard, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("GateFrameR", new Vector3(2.85f, 2.65f, 0f), new Vector3(0.45f, 5.3f, 0.65f), hazard, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("GateHeader", new Vector3(0f, 5.45f, 0f), new Vector3(6.2f, 0.58f, 0.72f), frameSteel, transform, true);

            GameObject door = ProceduralMeshFactory.CreateBeveledBox("ExitBlastDoor", new Vector3(0f, 2.60f, 0.06f), new Vector3(5.25f, 5.15f, 0.36f), doorSteel, transform, true);
            _doorPanel = door.transform;

            // Ổ Khóa Vàng nổi bật ngay chính giữa cánh cửa (nhìn từ xa biết ngay cần Chìa Khóa!)
            ProceduralMeshFactory.CreateCylinder("KeyholeHousing", new Vector3(0f, -0.35f, 0.24f), new Vector3(0.75f, 0.14f, 0.75f), goldLock, door.transform, Quaternion.Euler(90f, 0f, 0f));
            ProceduralMeshFactory.CreateBeveledBox("KeyholeSlot", new Vector3(0f, -0.35f, 0.32f), new Vector3(0.11f, 0.36f, 0.06f), frameSteel, door.transform);

            GameObject lamp = ProceduralMeshFactory.CreateBeveledBox("ExitStatusBar", new Vector3(0f, 5.45f, 0.42f), new Vector3(2.8f, 0.28f, 0.12f), redLight, transform);
            _lockIndicatorRenderer = lamp.GetComponent<MeshRenderer>();

            GameObject sign = new GameObject("ExitGateSign");
            sign.transform.SetParent(transform, false);
            sign.transform.localPosition = new Vector3(0f, 6.28f, 0.48f);
            sign.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _signText = sign.AddComponent<TextMesh>();
            _signText.fontSize = 36;
            _signText.characterSize = 0.088f;
            _signText.anchor = TextAnchor.MiddleCenter;
            _signText.alignment = TextAlignment.Center;
            _signText.color = new Color(1f, 0.85f, 0.35f);

            RefreshVisualState(0, GameBalanceConfig.RequiredKeyShards, false);
        }

        public void ResetGate()
        {
            _opened = false;
            if (_doorPanel != null) _doorPanel.localPosition = new Vector3(0f, 2.60f, 0.06f);
            RefreshVisualState(0, GameBalanceConfig.RequiredKeyShards, false);
        }

        public void RefreshVisualState(int shards, int required, bool hasMasterKey)
        {
            if (_lockIndicatorRenderer != null)
            {
                _lockIndicatorRenderer.sharedMaterial = hasMasterKey
                    ? ProceduralMaterialLibrary.GetSolid("ExitGreenUnlock", new Color(0.20f, 1.0f, 0.48f), 0.7f, 0f, new Color(0.35f, 2.2f, 0.75f))
                    : ProceduralMaterialLibrary.GetSolid("ExitRedLock", new Color(0.95f, 0.18f, 0.16f), 0.7f, 0f, new Color(1.8f, 0.22f, 0.16f));
            }
            if (_signText != null)
            {
                _signText.text = hasMasterKey
                    ? "CỬA THOÁT KHO — ĐÃ CÓ CHÌA KHÓA VÀNG!\n[E] Tra Chìa Khóa Mở Cửa Hoàn Thành"
                    : "CỬA THOÁT KHO (ĐANG KHÓA)\nTìm CHIẾC CHÌA KHÓA VÀNG giấu trong 120.000 hộp hàng!";
            }
        }

        private void Update()
        {
            if (_opened && _doorPanel != null)
            {
                _doorPanel.localPosition = Vector3.MoveTowards(_doorPanel.localPosition, new Vector3(0f, 6.8f, 0.06f), 3.2f * Time.deltaTime);
            }
        }

        public string GetInteractionPrompt()
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null && gm.HasMasterKey)
            {
                return "[E] Tra CHÌA KHÓA VÀNG mở Cửa Thoát Kho & Hoàn Thành Game!";
            }
            return "Cửa Thoát Kho đang khóa — Cần tìm CHIẾC CHÌA KHÓA VÀNG trong đống 120.000 hộp";
        }

        public bool CanInteract() => !_opened;

        public void OnInteract(GameObject interactor)
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null || _opened) return;

            if (!gm.HasMasterKey)
            {
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.SafeDialClick, transform.position, 0.8f, 0.65f, 0.8f);
                UnboxItEvents.RaiseToast($"Cửa đang khóa chặt! Còn thiếu {GameBalanceConfig.RequiredKeyShards - gm.KeyShardsFound} Mảnh Chìa Khóa trong biển thùng hàng.", new Color(1f, 0.75f, 0.30f));
                return;
            }

            _opened = true;
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.VaultDoorOpen, transform.position, 1.0f);
            gm.CompleteGameViaExitDoor();
        }
    }
}
