using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Thanh chắn & Rèm cuốn bằng SẮT công nghiệp che kín 100% biển 120.000 hộp hàng lúc mới vào game:
    /// - Người chơi ban đầu hoàn toàn KHÔNG nhìn thấy đằng sau có gì!
    /// - Khi bước tới Trụ Nút Đỏ nhấn [E], đèn cảnh báo quay sáng, trục sắt trên trần quay kéo rèm sắt
    ///   lên dần trong 3.6 giây để hé lộ đột ngột đại dương 120.000 chiếc hộp hàng khổng lồ phía sau!
    /// </summary>
    public class WarehouseShutterGate : MonoBehaviour
    {
        public bool IsRevealed => _openProgress >= 0.92f;
        public bool IsOpeningOrOpen => _isOpening || _openProgress > 0.01f;

        private const float ShutterLiftHeight = 11.4f;
        private const float ShutterLiftDuration = 3.4f;

        private Transform _curtainPanelRoot;
        private Transform _rollerDrum;
        private Transform _beaconL;
        private Transform _beaconR;
        private Transform _buttonCap;
        private MeshRenderer _buttonCapRenderer;
        private TextMesh _buttonSign;
        private TextMesh _curtainBanner;

        private bool _isOpening;
        private float _openProgress;
        private bool _firedRevealToast;

        public void BuildShutterGate(Vector3 gatePos, Vector3 buttonPos)
        {
            transform.position = Vector3.zero;

            float fullWidth = GameBalanceConfig.WarehouseHalfWidth * 2f; // 112m che kín từ tường Tây sang tường Đông
            float fullHeight = GameBalanceConfig.WarehouseHeight;        // 18m che kín từ sàn tới trần

            Material darkSteel = ProceduralMaterialLibrary.GetSolid("ShutterDarkSteel", new Color(0.15f, 0.18f, 0.22f), 0.55f, 0.82f);
            Material shutterWall = ProceduralMaterialLibrary.GetWarehouseWallMaterial();
            Material hazard = ProceduralMaterialLibrary.GetHazardStripeMaterial();
            Material redBtn = ProceduralMaterialLibrary.GetSolid("ShutterRedBtn", new Color(0.96f, 0.16f, 0.14f), 0.85f, 0.15f, new Color(2.4f, 0.24f, 0.18f));
            Material amberGlow = ProceduralMaterialLibrary.GetSolid("ShutterAmberGlow", new Color(1.0f, 0.68f, 0.10f), 0.9f, 0f, new Color(2.2f, 1.3f, 0.15f));
            Material chrome = ProceduralMaterialLibrary.GetSolid("ToolChromeSteel", new Color(0.84f, 0.88f, 0.92f), 0.85f, 0.94f);

            // 1. Tấm Rèm Sắt Khổng Lồ (kèm Collider thật chặn kín không cho nhìn/đi xuyên khi chưa bấm nút)
            GameObject curtainRoot = new GameObject("SteelShutterCurtain");
            curtainRoot.transform.SetParent(transform, false);
            curtainRoot.transform.position = gatePos;
            _curtainPanelRoot = curtainRoot.transform;

            GameObject mainSheet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mainSheet.name = "ShutterIronSheet";
            mainSheet.transform.SetParent(_curtainPanelRoot, false);
            mainSheet.transform.localPosition = new Vector3(0f, fullHeight * 0.5f, 0f);
            mainSheet.transform.localScale = new Vector3(fullWidth, fullHeight, 0.36f);
            mainSheet.GetComponent<MeshRenderer>().sharedMaterial = shutterWall;

            // Các thanh gân thép ngang nổi rõ kết cấu cửa cuốn sắt công nghiệp
            for (int r = 0; r < 8; r++)
            {
                float ry = 1.2f + r * 1.65f;
                ProceduralMeshFactory.CreateBeveledBox($"SteelRib_{r}", new Vector3(0f, ry, -0.22f), new Vector3(fullWidth, 0.18f, 0.14f), darkSteel, _curtainPanelRoot);
            }

            // Thanh chắn an toàn sọc vàng-đen dày ở đáy rèm sắt
            ProceduralMeshFactory.CreateBeveledBox("ShutterBottomSafetyBar", new Vector3(0f, 0.42f, -0.24f), new Vector3(fullWidth, 0.84f, 0.22f), hazard, _curtainPanelRoot);

            // Dòng chữ sơn công nghiệp cảnh báo ngay mặt trước rèm sắt (khi chưa mở!)
            GameObject bannerObj = new GameObject("ShutterFrontBanner");
            bannerObj.transform.SetParent(_curtainPanelRoot, false);
            bannerObj.transform.localPosition = new Vector3(0f, 3.85f, -0.35f);
            _curtainBanner = bannerObj.AddComponent<TextMesh>();
            _curtainBanner.text = "KHU VỰC KHO HÀNG NIÊM PHONG #1987\nBấm NÚT ĐỎ bên phải [E] để kéo rèm sắt mở kho!";
            _curtainBanner.fontSize = 44;
            _curtainBanner.characterSize = 0.11f;
            _curtainBanner.anchor = TextAnchor.MiddleCenter;
            _curtainBanner.alignment = TextAlignment.Center;
            _curtainBanner.color = new Color(1f, 0.86f, 0.32f);

            // 2. Lô cuốn sắt gọn sát trần (ĐÃ XÓA sạch 2 cây cột ray dọc hai bên theo yêu cầu để kho thoáng hoàn toàn!)
            GameObject drum = ProceduralMeshFactory.CreateCylinder("OverheadRollerDrum", new Vector3(0f, fullHeight - 0.85f, gatePos.z - 0.15f), new Vector3(0.9f, fullWidth, 0.9f), darkSteel, transform, Quaternion.Euler(0f, 0f, 90f));
            _rollerDrum = drum.transform;

            // 2 Đèn xoay cảnh báo gắn TRỰC TIẾP lên tấm rèm sắt (kéo lên cùng rèm & tự tắt sạch khi rèm đã mở xong — không bao giờ lơ lửng giữa kho!)
            _beaconL = CreateWarningBeacon("ShutterBeaconL", new Vector3(-8.5f, 4.8f, -0.35f), darkSteel, amberGlow, _curtainPanelRoot);
            _beaconR = CreateWarningBeacon("ShutterBeaconR", new Vector3(8.5f, 4.8f, -0.35f), darkSteel, amberGlow, _curtainPanelRoot);

            // 3. TRỤ NÚT BẤM ĐỎ KHỔNG LỒ đặt ngay trước rèm sắt để người chơi bấm [E] mở màn!
            GameObject ped = new GameObject("ShutterRevealPedestal");
            ped.transform.SetParent(transform, false);
            ped.transform.position = buttonPos;

            ProceduralMeshFactory.CreateBeveledBox("PedestalBase", new Vector3(0f, 0.10f, 0f), new Vector3(0.92f, 0.20f, 0.92f), hazard, ped.transform, true);
            ProceduralMeshFactory.CreateBeveledBox("PedestalPillar", new Vector3(0f, 0.68f, 0f), new Vector3(0.46f, 1.05f, 0.46f), darkSteel, ped.transform, true);
            ProceduralMeshFactory.CreateBeveledBox("PedestalDeck", new Vector3(0f, 1.24f, 0f), new Vector3(0.64f, 0.12f, 0.64f), chrome, ped.transform, true);

            GameObject cap = ProceduralMeshFactory.CreateCylinder("BigRedRevealButton", new Vector3(0f, 1.38f, 0f), new Vector3(0.36f, 0.16f, 0.36f), redBtn, ped.transform, null, true);
            _buttonCap = cap.transform;
            _buttonCapRenderer = cap.GetComponent<MeshRenderer>();

            BoxCollider interactBox = ped.AddComponent<BoxCollider>();
            interactBox.center = new Vector3(0f, 0.85f, 0f);
            interactBox.size = new Vector3(1.1f, 1.7f, 1.1f);

            ShutterRevealButtonTrigger btnTrigger = ped.AddComponent<ShutterRevealButtonTrigger>();
            btnTrigger.Gate = this;

            GameObject signObj = new GameObject("ShutterButtonSign");
            signObj.transform.SetParent(ped.transform, false);
            signObj.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            _buttonSign = signObj.AddComponent<TextMesh>();
            _buttonSign.fontSize = 32;
            _buttonSign.characterSize = 0.062f;
            _buttonSign.anchor = TextAnchor.MiddleCenter;
            _buttonSign.alignment = TextAlignment.Center;
            _buttonSign.color = new Color(1f, 0.42f, 0.34f);

            ResetClosed();
        }

        private Transform CreateWarningBeacon(string name, Vector3 localPos, Material baseMat, Material glowMat, Transform parentTf)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parentTf, false);
            root.transform.localPosition = localPos;
            ProceduralMeshFactory.CreateCylinder("BeaconMount", Vector3.zero, new Vector3(0.36f, 0.18f, 0.36f), baseMat, root.transform);
            GameObject spinner = new GameObject("BeaconSpinner");
            spinner.transform.SetParent(root.transform, false);
            spinner.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            ProceduralMeshFactory.CreateCylinder("BeaconLens", Vector3.zero, new Vector3(0.28f, 0.32f, 0.28f), glowMat, spinner.transform);
            ProceduralMeshFactory.CreateBeveledBox("BeaconBar", new Vector3(0f, 0f, 0.14f), new Vector3(0.08f, 0.26f, 0.06f), baseMat, spinner.transform);
            return spinner.transform;
        }

        public void ResetClosed()
        {
            _isOpening = false;
            _openProgress = 0f;
            _firedRevealToast = false;
            if (_beaconL != null && _beaconL.parent != null) _beaconL.parent.gameObject.SetActive(true);
            if (_beaconR != null && _beaconR.parent != null) _beaconR.parent.gameObject.SetActive(true);
            ApplyCurtainTransform();
            RefreshButtonVisual();
        }

        public void TriggerOpenShutter()
        {
            if (_isOpening || _openProgress >= 0.99f) return;

            _isOpening = true;
            _firedRevealToast = false;
            RefreshButtonVisual();

            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.VaultDoorOpen, GameBalanceConfig.ShutterGatePosition + Vector3.up * 3f, 1.0f);
            UnboxItEvents.RaiseCameraTrauma(0.26f);
            UnboxItEvents.RaiseToast("ĐANG KÉO RÈM SẮT MỞ KHO HÀNG #1987...", new Color(1f, 0.85f, 0.32f));
            UnboxItGameManager.Instance?.NotifyFirstPlayerAction();
        }

        public void ToggleShutterInstantForDebug()
        {
            if (IsRevealed || _isOpening)
            {
                ResetClosed();
                UnboxItEvents.RaiseToast("[TEST] Đã hạ Rèm Sắt che kín lại biển 30.000 hộp!", new Color(1f, 0.78f, 0.32f));
            }
            else
            {
                TriggerOpenShutter();
            }
        }

        private void Update()
        {
            if (_isOpening && _openProgress < 1f)
            {
                _openProgress = Mathf.MoveTowards(_openProgress, 1f, Time.deltaTime / ShutterLiftDuration);
                ApplyCurtainTransform();

                if (_rollerDrum != null)
                {
                    _rollerDrum.Rotate(Vector3.up, 260f * Time.deltaTime, Space.Self);
                }
                if (_beaconL != null) _beaconL.Rotate(Vector3.up, 420f * Time.deltaTime, Space.Self);
                if (_beaconR != null) _beaconR.Rotate(Vector3.up, -420f * Time.deltaTime, Space.Self);

                if (!_firedRevealToast && _openProgress >= 0.48f)
                {
                    _firedRevealToast = true;
                    UnboxItEvents.RaiseHazardAlert("CHÌA KHÓA THOÁT KHO ĐANG GIẤU TRONG 30.000 CHIẾC HỘP NÀY — HÃY TÌM NÓ!!", new Color(1f, 0.88f, 0.24f));
                }

                if (_openProgress >= 1f)
                {
                    _isOpening = false;
                    // Tắt sạch 2 đèn cảnh báo rèm sau khi cửa đã kéo lên hoàn toàn để kho gọn gàng!
                    if (_beaconL != null && _beaconL.parent != null) _beaconL.parent.gameObject.SetActive(false);
                    if (_beaconR != null && _beaconR.parent != null) _beaconR.parent.gameObject.SetActive(false);
                    RefreshButtonVisual();
                }
            }
            else if (!IsRevealed)
            {
                // Khi chưa bấm nút: nút đỏ phập phồng nhẹ mời người chơi bấm!
                if (_buttonCap != null)
                {
                    float bob = 1.38f + Mathf.Sin(Time.time * 4.5f) * 0.018f;
                    _buttonCap.localPosition = new Vector3(0f, bob, 0f);
                }
            }
        }

        private void ApplyCurtainTransform()
        {
            if (_curtainPanelRoot == null) return;
            // Ease-in-out mượt mà như động cơ ròng rọc sắt thật
            float eased = _openProgress * _openProgress * (3f - 2f * _openProgress);
            Vector3 basePos = GameBalanceConfig.ShutterGatePosition;
            _curtainPanelRoot.position = new Vector3(basePos.x, basePos.y + eased * ShutterLiftHeight, basePos.z);
            Physics.SyncTransforms();
        }

        private void RefreshButtonVisual()
        {
            if (_buttonCap != null)
            {
                _buttonCap.localPosition = new Vector3(0f, IsOpeningOrOpen ? 1.31f : 1.38f, 0f);
            }
            if (_buttonCapRenderer != null)
            {
                _buttonCapRenderer.sharedMaterial = IsOpeningOrOpen
                    ? ProceduralMaterialLibrary.GetSolid("ShutterGreenBtn", new Color(0.22f, 0.96f, 0.48f), 0.85f, 0.1f, new Color(0.35f, 1.9f, 0.72f))
                    : ProceduralMaterialLibrary.GetSolid("ShutterRedBtn", new Color(0.96f, 0.16f, 0.14f), 0.85f, 0.15f, new Color(2.4f, 0.24f, 0.18f));
            }
            if (_buttonSign != null)
            {
                _buttonSign.text = IsRevealed
                    ? "RÈM SẮT ĐÃ MỞ!\nHãy tìm Chiếc Chìa Khóa Vàng trong 30.000 hộp!"
                    : (_isOpening ? "ĐANG KÉO RÈM SẮT LÊN..." : "NÚT MỞ CỬA KHO HÀNG\nNhấn [E] để kéo rèm sắt lên!");
                _buttonSign.color = IsOpeningOrOpen ? new Color(0.45f, 1f, 0.68f) : new Color(1f, 0.45f, 0.35f);
            }
        }

        public string GetButtonPrompt()
        {
            if (IsRevealed) return "Rèm sắt đã kéo lên — Kho 30.000 hộp đã mở hoàn toàn!";
            if (_isOpening) return "Đang kéo rèm sắt lên...";
            return "[E] Bấm NÚT ĐỎ kéo rèm sắt lên — Mở khóa khu vực kho hàng!";
        }
    }

    public class ShutterRevealButtonTrigger : MonoBehaviour, IInteractable
    {
        public WarehouseShutterGate Gate;

        public string GetInteractionPrompt() => Gate != null ? Gate.GetButtonPrompt() : string.Empty;
        public bool CanInteract() => Gate != null && !Gate.IsOpeningOrOpen;

        public void OnInteract(GameObject interactor)
        {
            Gate?.TriggerOpenShutter();
        }
    }
}
