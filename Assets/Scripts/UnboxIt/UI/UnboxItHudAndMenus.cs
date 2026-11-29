using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace UnboxIt
{
    /// <summary>
    /// Giao diện Tiếng Việt UNBOX IT! — Kho Hàng Vô Tận:
    /// - KHÔNG hiển thị đồng hồ đếm thời gian lúc đang chơi (đếm âm thầm và chỉ hiện khi hoàn thành game!).
    /// - HUD Robot gọn sắc nét: Thanh Giáp/Pin, Tiến độ 3 Mảnh Chìa Khóa, Radar định vị, Cảnh báo Nguy Hiểm & Hotbar 7 công cụ.
    /// - Màn hình Cửa Hàng SÁNG RỰC có khung RenderTexture 3D xoay & chạy hoạt ảnh thực tế cho từng món đồ đang chọn.
    /// </summary>
    public class UnboxItHudAndMenus : MonoBehaviour
    {
        public bool IsShopOpen => _shopPanel != null && _shopPanel.activeSelf;
        public bool IsNoteOpen => _notePanel != null && _notePanel.activeSelf;

        private Font _uiFont;
        private Canvas _canvas;
        private ShopPreviewStudio _previewStudio;

        private GameObject _mainMenuPanel;
        private Text _mainMenuPbText;

        private GameObject _hudRoot;
        private Image _crosshairImage;
        private Image _damageFlashOverlay;
        private Image _armorBarFill;
        private Text _armorText;
        private Text _moneyText;
        private Text _bagText;
        private Text _keyProgressText;
        private Text _toolStatusText;
        private GameObject _radarBox;
        private Text _radarStatusText;
        private Text _promptText;
        private Text _hazardAlertText;
        private Text _toastText;
        private Text _hotbarText;
        private float _toastTimer;
        private float _hazardAlertTimer;
        private float _damageFlashAlpha;

        private GameObject _shopPanel;
        private Text _shopMoneyHeader;
        private Text _previewTitleText;
        private Text _previewDeliveryTagText;
        private Text _previewSpecialText;
        private Text _previewDescText;
        private Text _previewLevelText;
        private Button _previewBuyBtn;
        private Text _previewBuyBtnLabel;
        private UpgradeId _selectedShopUpgrade = UpgradeId.KnifeUpgrade;
        private readonly List<ShopRowUi> _shopRows = new List<ShopRowUi>();

        private GameObject _notePanel;
        private Text _noteTitleText;
        private Text _noteBodyText;

        private GameObject _receiptPanel;
        private Text _receiptSummaryText;
        private Text _receiptSplitsText;
        private Text _receiptFunStatsText;
        private Text _receiptBadgeText;

        private class ShopRowUi
        {
            public UpgradeId Id;
            public Image RowBg;
            public Text TitleText;
            public Text TagText;
            public Text PriceText;
        }

        public void BuildAllUi()
        {
            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_uiFont == null) _uiFont = Font.CreateDynamicFontFromOSFont("Arial", 20);

            EnsureEventSystem();

            GameObject studioObj = new GameObject("Shop3DPreviewStudio");
            studioObj.transform.SetParent(transform, false);
            _previewStudio = studioObj.AddComponent<ShopPreviewStudio>();
            _previewStudio.Initialize();

            GameObject canvasObj = new GameObject("UnboxIt_Canvas");
            canvasObj.transform.SetParent(transform, false);
            _canvas = canvasObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            BuildHud(canvasObj.transform);
            BuildMainMenu(canvasObj.transform);
            BuildShopPanel(canvasObj.transform);
            BuildNotePanel(canvasObj.transform);
            BuildReceiptPanel(canvasObj.transform);

            UnboxItEvents.OnToastMessage += ShowToast;
            UnboxItEvents.OnHazardAlert += ShowHazardAlert;
            UnboxItEvents.OnNoteOpened += OpenNoteModal;
            UnboxItEvents.OnMoneyChanged += _ => RefreshShopRows();
            UnboxItEvents.OnUpgradePurchased += (_, __) => RefreshShopRows();
            UnboxItEvents.OnRobotArmorChanged += HandleRobotArmorVisual;
        }

        private void OnDestroy()
        {
            UnboxItEvents.OnToastMessage -= ShowToast;
            UnboxItEvents.OnHazardAlert -= ShowHazardAlert;
            UnboxItEvents.OnNoteOpened -= OpenNoteModal;
            UnboxItEvents.OnRobotArmorChanged -= HandleRobotArmorVisual;
        }

        private void HandleRobotArmorVisual(float cur, float max)
        {
            if (_armorBarFill != null && max > 0f)
            {
                float ratio = Mathf.Clamp01(cur / max);
                _armorBarFill.fillAmount = ratio;
                _armorBarFill.color = ratio > 0.55f
                    ? new Color(0.22f, 0.94f, 0.78f)
                    : (ratio > 0.28f ? new Color(1.0f, 0.76f, 0.16f) : new Color(1.0f, 0.22f, 0.18f));
            }
            if (_armorText != null)
            {
                _armorText.text = $"GIÁP ROBOT: {Mathf.CeilToInt(cur)} / {Mathf.CeilToInt(max)}";
            }
        }

        public void TriggerDamageFlash()
        {
            _damageFlashAlpha = 0.42f;
        }

        private void EnsureEventSystem()
        {
            EventSystem existing = FindAnyObjectByType<EventSystem>();
            if (existing != null)
            {
                if (existing.GetComponent<InputSystemUIInputModule>() == null)
                {
                    StandaloneInputModule legacy = existing.GetComponent<StandaloneInputModule>();
                    if (legacy != null) Destroy(legacy);
                    existing.gameObject.AddComponent<InputSystemUIInputModule>();
                }
                return;
            }

            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private void Update()
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null) return;

            if (_damageFlashOverlay != null && _damageFlashAlpha > 0.001f)
            {
                _damageFlashAlpha = Mathf.MoveTowards(_damageFlashAlpha, 0f, Time.deltaTime * 1.4f);
                _damageFlashOverlay.color = new Color(0.95f, 0.12f, 0.10f, _damageFlashAlpha);
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && _toastText != null) _toastText.text = string.Empty;
            }

            if (_hazardAlertTimer > 0f)
            {
                _hazardAlertTimer -= Time.deltaTime;
                if (_hazardAlertTimer <= 0f && _hazardAlertText != null) _hazardAlertText.text = string.Empty;
            }

            if (!_hudRoot.activeSelf) return;

            _moneyText.text = $"QUỸ CA ĐÊM: ${gm.Money}";
            int floorWaste = gm.TotalFloorWasteCount;
            if (floorWaste >= GameBalanceConfig.WasteClutterWarningThreshold)
            {
                string slowNote = floorWaste >= GameBalanceConfig.WasteClutterSlowdownThreshold ? " [VƯỚNG CHÂN!]" : "";
                _bagText.text = $"KHOANG: {gm.BagScrapCount}/{gm.BagCapacity}  |  <color=#FF7852>BĂNG DÍNH/HỘP SÀN: {floorWaste}{slowNote}</color>";
            }
            else
            {
                _bagText.text = $"KHOANG ROBOT: {gm.BagScrapCount} / {gm.BagCapacity}  (Rác sàn: {floorWaste})";
            }

            bool shutterRevealed = gm.ShutterGate == null || gm.ShutterGate.IsRevealed;
            int remainingBoxes = gm.CrateSea != null ? gm.CrateSea.ActiveCrateCount : 0;
            if (!shutterRevealed)
            {
                _keyProgressText.text = "KHO NIÊM PHONG — Bước tới NÚT ĐỎ nhấn [E] kéo rèm sắt để khám phá!";
                _keyProgressText.color = new Color(1.0f, 0.52f, 0.36f);
            }
            else if (gm.HasMasterKey)
            {
                _keyProgressText.text = $"CHÌA KHÓA VÀNG: ĐÃ TÌM THẤY! RA CỬA THOÁT [E]  |  KHO CÒN: {remainingBoxes:N0}";
                _keyProgressText.color = new Color(0.35f, 1.0f, 0.56f);
            }
            else
            {
                _keyProgressText.text = $"CHÌA KHÓA VÀNG: CHƯA THẤY  |  KHO CÒN: {remainingBoxes:N0} HỘP (Đã khui: {gm.Stats.CratesOpened})";
                _keyProgressText.color = new Color(1.0f, 0.88f, 0.34f);
            }

            bool inPeelMinigame = gm.PeelMinigame != null && gm.PeelMinigame.IsActive;
            if (gm.PlayerTools != null)
            {
                ToolId curTool = gm.PlayerTools.CurrentTool;
                int tLvl = gm.GetToolLevel(curTool);
                _toolStatusText.text = $"Đang gắn tay: {GameBalanceConfig.GetToolDisplayName(curTool, tLvl)}";

                if (inPeelMinigame)
                {
                    _promptText.text = gm.PeelMinigame.ActiveInstructionText;
                    _promptText.rectTransform.anchoredPosition = new Vector2(0f, -340f);
                }
                else
                {
                    _promptText.text = gm.IsRobotRebooting ? "HỆ THỐNG ROBOT ĐANG KHỞI ĐỘNG LẠI TẠI TRẠM SẠC..." : gm.PlayerTools.CurrentPromptText;
                    _promptText.rectTransform.anchoredPosition = new Vector2(0f, -58f);
                }

                if (_crosshairImage != null)
                {
                    _crosshairImage.enabled = !inPeelMinigame;
                    if (gm.PlayerTools.IsTargetingBlocked) _crosshairImage.color = new Color(1f, 0.25f, 0.20f);
                    else if (gm.PlayerTools.IsTargetingWeakpoint) _crosshairImage.color = new Color(1f, 0.88f, 0.16f);
                    else _crosshairImage.color = Color.white;
                }
            }

            // Bảng Radar định vị Mảnh Chìa Khóa (chỉ hiện sau khi mua Trạm Radar cố định — KHÔNG phải đồng hồ đếm giờ!)
            bool radarActive = gm.RadarTower != null && gm.RadarTower.Level > 0;
            if (_radarBox != null) _radarBox.SetActive(radarActive);
            if (radarActive && _radarStatusText != null)
            {
                if (gm.HasMasterKey)
                {
                    _radarStatusText.text = "RADAR TÍN HIỆU\nĐã đủ Chìa Khóa! Đi thẳng ra Cửa Thoát (Phía Nam).";
                }
                else
                {
                    if (gm.CrateSea != null && gm.PlayerFps != null &&
                        gm.CrateSea.TryGetNearestKeyWorldPosition(gm.PlayerFps.transform.position, out Vector3 keyPos, out _))
                    {
                        Vector3 delta = keyPos - gm.PlayerFps.transform.position;
                        float dist = delta.magnitude;
                        Vector3 fwd = gm.PlayerFps.transform.forward;
                        Vector3 right = gm.PlayerFps.transform.right;
                        float fDot = Vector3.Dot(fwd, delta.normalized);
                        float rDot = Vector3.Dot(right, delta.normalized);
                        string dirStr = fDot > 0.55f ? "PHÍA TRƯỚC" : (fDot < -0.55f ? "PHÍA SAU" : (rDot >= 0f ? "BÊN PHẢI" : "BÊN TRÁI"));
                        _radarStatusText.text = $"RADAR DÒ CHÌA KHÓA Lv.{gm.RadarTower.Level}\nTín hiệu vàng cách: <b>{dist:0.0}m</b> ({dirStr})";
                    }
                    else
                    {
                        _radarStatusText.text = "RADAR DÒ CHÌA KHÓA\nĐang quét biển 30.000 hộp hàng...";
                    }
                }
            }

            // Thanh Hotbar 7 công cụ chuyên biệt của Robot
            ToolId[] order =
            {
                ToolId.BareHands, ToolId.UtilityKnife, ToolId.XRayScanner,
                ToolId.CrowbarAndCutters, ToolId.MagnetGauntlet, ToolId.AngleGrinderAndTorch, ToolId.EmpCannon
            };
            string[] shortNames = { "1:TayRobot", "2:DaoRọc", "3:X-Quang", "4:XàBeng", "5:GăngTừ", "6:Plasma/GỡBom", "7:EMP" };
            string hb = string.Empty;
            for (int i = 0; i < order.Length; i++)
            {
                bool unlocked = gm.IsToolUnlocked(order[i]);
                bool selected = gm.PlayerTools != null && gm.PlayerTools.CurrentTool == order[i];
                string col = selected ? "#FFE15A" : (unlocked ? "#D8EEF8" : "#687482");
                string bracket = selected ? $"<b>[{shortNames[i]}]</b>" : shortNames[i];
                hb += $"<color={col}>{bracket}</color>   ";
            }
            _hotbarText.text = hb;
        }

        public void ShowMainMenu(PersonalBestRecord pb)
        {
            _mainMenuPanel.SetActive(true);
            _hudRoot.SetActive(false);
            _shopPanel.SetActive(false);
            _notePanel.SetActive(false);
            _receiptPanel.SetActive(false);
            _previewStudio?.SetStudioActive(false);

            if (pb != null && pb.HasRecord)
            {
                _mainMenuPbText.text = $"Kỷ lục thoát kho gần nhất: {SpeedrunFormatter.FormatTime(pb.BestTotalSeconds)}  |  Xếp hạng: {pb.BestRankCode}  |  Số lần hoàn thành: {pb.CompletedRunsCount}";
            }
            else
            {
                _mainMenuPbText.text = "Chưa có kỷ lục — Hãy tìm CHIẾC CHÌA KHÓA VÀNG trong 30.000 hộp hàng để mở Cửa Thoát Kho!";
            }
        }

        public void ShowGameplayHud()
        {
            _mainMenuPanel.SetActive(false);
            _hudRoot.SetActive(true);
            _shopPanel.SetActive(false);
            _notePanel.SetActive(false);
            _receiptPanel.SetActive(false);
            _previewStudio?.SetStudioActive(false);

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null) HandleRobotArmorVisual(gm.CurrentRobotArmor, gm.MaxRobotArmor);
        }

        public void OpenShop()
        {
            _shopPanel.SetActive(true);
            _previewStudio?.SetStudioActive(true);
            SelectShopUpgrade(_selectedShopUpgrade);
            RefreshShopRows();
        }

        public void CloseShop()
        {
            _shopPanel.SetActive(false);
            _previewStudio?.SetStudioActive(false);
        }

        public void SelectShopUpgrade(UpgradeId id)
        {
            _selectedShopUpgrade = id;
            _previewStudio?.ShowUpgradeItem(id);
            RefreshShopPreviewDetail();
            RefreshShopRows();
        }

        public void RefreshShopRows()
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null || _shopPanel == null) return;
            _shopMoneyHeader.text = $"QUỸ HIỆN CÓ:  ${gm.Money}   |   Chọn món bên trái để xem hoạt ảnh 3D trực tiếp bên phải";

            for (int i = 0; i < _shopRows.Count; i++)
            {
                ShopRowUi row = _shopRows[i];
                UpgradeDefinition def = GameBalanceConfig.GetUpgradeDefinition(row.Id);
                int lvl = gm.GetUpgradeLevel(row.Id);
                bool selected = row.Id == _selectedShopUpgrade;
                bool maxed = lvl >= def.MaxLevel;
                int cost = maxed ? 0 : def.LevelCosts[lvl];
                bool canAfford = !maxed && gm.Money >= cost;

                row.RowBg.color = selected
                    ? new Color(0.18f, 0.42f, 0.62f, 0.96f)
                    : new Color(0.11f, 0.17f, 0.26f, 0.92f);

                string deliveryShort = def.DeliveryMode == ShopItemDeliveryMode.ConveyorTool
                    ? "<color=#5CFFB0>[BĂNG CHUYỀN]</color>"
                    : (def.DeliveryMode == ShopItemDeliveryMode.FixedMachine
                        ? "<color=#FFD95C>[CỖ MÁY CỐ ĐỊNH]</color>"
                        : "<color=#6BE3FF>[MÔ-ĐUN ROBOT]</color>");

                row.TitleText.text = $"<b>{def.DisplayName}</b>";
                row.TagText.text = $"{deliveryShort}  •  Lv.{lvl}/{def.MaxLevel}";
                row.PriceText.text = maxed ? "<color=#6BFF9E>TỐI ĐA</color>" : (canAfford ? $"<color=#6BFF9E>${cost}</color>" : $"<color=#FF8872>${cost}</color>");
            }

            RefreshShopPreviewDetail();
        }

        private void RefreshShopPreviewDetail()
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null) return;

            UpgradeDefinition def = GameBalanceConfig.GetUpgradeDefinition(_selectedShopUpgrade);
            int lvl = gm.GetUpgradeLevel(def.Id);
            bool maxed = lvl >= def.MaxLevel;
            int cost = maxed ? 0 : def.LevelCosts[lvl];
            bool canAfford = !maxed && gm.Money >= cost;

            _previewTitleText.text = def.DisplayName;
            _previewDeliveryTagText.text = def.DeliveryMode == ShopItemDeliveryMode.ConveyorTool
                ? "HÌNH THỨC NHẬN: Chạy thật từ BĂNG CHUYỀN GIAO HÀNG bên phải (ra nhặt [E])"
                : (def.DeliveryMode == ShopItemDeliveryMode.FixedMachine
                    ? "HÌNH THỨC LẮP ĐẶT: Cố định tại vị trí quy hoạch sẵn trong kho (không di chuyển)"
                    : "HÌNH THỨC LẮP ĐẶT: Tích hợp trực tiếp vào thân Robot");
            _previewDeliveryTagText.color = def.DeliveryMode == ShopItemDeliveryMode.ConveyorTool
                ? new Color(0.42f, 1.0f, 0.68f)
                : new Color(1.0f, 0.86f, 0.36f);

            _previewSpecialText.text = $"TÁC DỤNG ĐẶC BIỆT: {def.SpecialEffectTag}";
            _previewDescText.text = def.Description;
            _previewLevelText.text = maxed
                ? $"Cấp hiện tại: TỐI ĐA (Lv.{lvl})"
                : $"Cấp hiện tại: Lv.{lvl}  →  Kế tiếp: {def.LevelLabels[lvl]}";

            _previewBuyBtn.interactable = canAfford;
            _previewBuyBtnLabel.text = maxed
                ? "ĐÃ NÂNG CẤP TỐI ĐA"
                : (canAfford
                    ? (def.DeliveryMode == ShopItemDeliveryMode.ConveyorTool ? $"MUA & GIAO QUA BĂNG CHUYỀN (${cost})" : $"MUA & LẮP ĐẶT CỐ ĐỊNH (${cost})")
                    : $"CHƯA ĐỦ TIỀN (CẦN ${cost})");
        }

        public void OpenNoteModal(string title, string body)
        {
            _noteTitleText.text = title;
            _noteBodyText.text = body;
            _notePanel.SetActive(true);
            UnboxItGameManager.Instance?.SetModalCursorState(true);
        }

        public void CloseNoteModal()
        {
            _notePanel.SetActive(false);
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null && (gm.Phase == GamePhase.Playing || gm.Phase == GamePhase.CoreRevealedShowcase) && !IsShopOpen)
            {
                gm.SetModalCursorState(false);
            }
        }

        /// <summary>
        /// Màn hình Hoàn Thành Game — LÚC NÀY MỚI HIỆN thời gian hoàn thành (đã đếm âm thầm suốt ván chơi)!
        /// </summary>
        public void ShowDeliveryReceipt(RunStats stats, PersonalBestRecord previousPb, bool isNewPb, LayerType[] layerOrder)
        {
            _hudRoot.SetActive(false);
            _shopPanel.SetActive(false);
            _notePanel.SetActive(false);
            _previewStudio?.SetStudioActive(false);
            _receiptPanel.SetActive(true);

            SpeedrunFormatter.EvaluateRank(stats.ElapsedSeconds, out string rankCode, out string rankTitle);
            string pbBanner = isNewPb ? "<color=#D62828>★ KỶ LỤC THOÁT KHO MỚI! ★</color>" : string.Empty;

            _receiptSummaryText.text =
                $"<b>TỔNG THỜI GIAN HOÀN THÀNH (ĐẾM ÂM THẦM):  <size=38>{SpeedrunFormatter.FormatTime(stats.ElapsedSeconds)}</size></b>\n" +
                $"Xếp hạng thoát kho: <b>{rankTitle}</b>   {pbBanner}";

            _receiptSplitsText.text =
                "<b>CHI TIẾT HÀNH TRÌNH TRONG BIỂN THÙNG HÀNG:</b>\n" +
                $"• Số thùng hàng đã khui mở: <b>{stats.CratesOpened} thùng</b>\n" +
                $"• Mảnh Chìa Khóa Vàng đã tìm thấy: <b>{stats.KeyShardsFound} / {GameBalanceConfig.RequiredKeyShards}</b>\n" +
                $"• Bẫy bom / rò điện đã vô hiệu hóa thành công: <b>{stats.HazardsDefused} lần</b>\n" +
                $"• Thực Thể Ẩn (Quái Thùng) đã tiêu diệt: <b>{stats.MimicsNeutralized} con</b>";

            _receiptFunStatsText.text =
                "<b>THỐNG KÊ HOẠT ĐỘNG ROBOT:</b>\n" +
                $"• Tổng khối lượng phế liệu & cổ vật đã ép: <b>{stats.TotalScrapKg:0.0} kg</b>\n" +
                $"• Tổng tiền kiếm được / đã đầu tư: <b>${stats.TotalMoneyEarned}</b> / <b>${stats.TotalMoneySpent}</b>\n" +
                $"• Số lần Robot chập mạch phải sửa lại: <b>{stats.RobotKnockouts} lần</b>";

            string badges = "THÀNH TÍCH:  [✓ ĐÃ THOÁT KHỎI KHO VÔ TẬN]";
            if (stats.HazardsDefused >= 2) badges += "  [★ CHUYÊN GIA GỠ BOM]";
            if (stats.MimicsNeutralized >= 1) badges += "  [★ THỢ SĂN DỊ THỂ]";
            if (stats.RobotKnockouts == 0) badges += "  [★ ROBOT BẤT BẠI]";
            _receiptBadgeText.text = badges;
        }

        private void ShowToast(string msg, Color color)
        {
            if (_toastText == null) return;
            _toastText.text = msg;
            _toastText.color = color;
            _toastTimer = 4.0f;
        }

        private void ShowHazardAlert(string msg, Color color)
        {
            if (_hazardAlertText == null) return;
            _hazardAlertText.text = msg;
            _hazardAlertText.color = color;
            _hazardAlertTimer = 3.8f;
        }

        // =========================================================================
        // BUILD UI PANELS
        // =========================================================================

        private void BuildHud(Transform root)
        {
            _hudRoot = new GameObject("HUD_Root");
            _hudRoot.transform.SetParent(root, false);
            StretchFull(_hudRoot.AddComponent<RectTransform>());

            // Viền chớp đỏ nhẹ khi Robot trúng sát thương
            GameObject flashObj = CreatePanel(_hudRoot.transform, "DamageFlash", new Color(0.95f, 0.12f, 0.10f, 0f));
            StretchFull(flashObj.GetComponent<RectTransform>());
            _damageFlashOverlay = flashObj.GetComponent<Image>();
            _damageFlashOverlay.raycastTarget = false;

            // Tâm ngắm chính giữa
            GameObject chObj = new GameObject("Crosshair");
            chObj.transform.SetParent(_hudRoot.transform, false);
            _crosshairImage = chObj.AddComponent<Image>();
            _crosshairImage.color = Color.white;
            _crosshairImage.raycastTarget = false;
            RectTransform chRt = chObj.GetComponent<RectTransform>();
            chRt.anchorMin = chRt.anchorMax = new Vector2(0.5f, 0.5f);
            chRt.sizeDelta = new Vector2(8f, 8f);

            _promptText = CreateText(_hudRoot.transform, "PromptText", "", 22, TextAnchor.MiddleCenter, Color.white);
            _promptText.raycastTarget = false;
            RectTransform prt = _promptText.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = new Vector2(0f, -58f);
            prt.sizeDelta = new Vector2(1260f, 54f);
            AddOutline(_promptText.gameObject);

            // Bảng trạng thái Robot góc trên trái (KHÔNG có đồng hồ đếm giờ!)
            GameObject tlBox = CreatePanel(_hudRoot.transform, "TopLeftRobotPanel", new Color(0.06f, 0.10f, 0.16f, 0.84f));
            tlBox.GetComponent<Image>().raycastTarget = false;
            RectTransform tlRt = tlBox.GetComponent<RectTransform>();
            tlRt.anchorMin = tlRt.anchorMax = new Vector2(0f, 1f);
            tlRt.pivot = new Vector2(0f, 1f);
            tlRt.anchoredPosition = new Vector2(22f, -20f);
            tlRt.sizeDelta = new Vector2(560f, 178f);

            // Thanh Giáp / Pin Robot
            GameObject barBg = CreatePanel(tlBox.transform, "ArmorBarBg", new Color(0.14f, 0.18f, 0.24f, 0.95f));
            PlaceRect(barBg.GetComponent<RectTransform>(), 18f, -14f, 524f, 26f, 0f, 1f);
            GameObject barFill = CreatePanel(barBg.transform, "ArmorBarFill", new Color(0.22f, 0.94f, 0.78f, 1f));
            StretchFull(barFill.GetComponent<RectTransform>());
            _armorBarFill = barFill.GetComponent<Image>();
            _armorBarFill.type = Image.Type.Filled;
            _armorBarFill.fillMethod = Image.FillMethod.Horizontal;
            _armorBarFill.fillAmount = 1f;

            _armorText = CreateText(barBg.transform, "ArmorTxt", "GIÁP ROBOT: 100 / 100", 16, TextAnchor.MiddleCenter, Color.white);
            StretchFull(_armorText.rectTransform);
            AddOutline(_armorText.gameObject);

            _moneyText = CreateText(tlBox.transform, "Money", "QUỸ CA ĐÊM: $0", 24, TextAnchor.MiddleLeft, new Color(0.42f, 1f, 0.58f));
            PlaceRect(_moneyText.rectTransform, 18f, -48f, 524f, 32f, 0f, 1f);

            _bagText = CreateText(tlBox.transform, "Bag", "KHOANG ROBOT: 0 / 12", 18, TextAnchor.MiddleLeft, new Color(0.95f, 0.92f, 0.65f));
            _bagText.supportRichText = true;
            PlaceRect(_bagText.rectTransform, 18f, -82f, 530f, 26f, 0f, 1f);

            _keyProgressText = CreateText(tlBox.transform, "KeyProg", "MẢNH CHÌA KHÓA: 0 / 3", 19, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.34f));
            PlaceRect(_keyProgressText.rectTransform, 18f, -112f, 524f, 28f, 0f, 1f);

            _toolStatusText = CreateText(tlBox.transform, "ToolStatus", "Đang gắn tay: Tay Kẹp Robot", 17, TextAnchor.MiddleLeft, new Color(0.76f, 0.90f, 1f));
            PlaceRect(_toolStatusText.rectTransform, 18f, -142f, 524f, 26f, 0f, 1f);

            // Hộp Radar Dò Chìa Khóa góc trên phải (chỉ hiện sau khi mua Trạm Radar cố định — TUYỆT ĐỐI KHÔNG CÓ ĐỒNG HỒ!)
            _radarBox = CreatePanel(_hudRoot.transform, "KeyRadarHudBox", new Color(0.08f, 0.14f, 0.22f, 0.86f));
            _radarBox.GetComponent<Image>().raycastTarget = false;
            RectTransform rrRt = _radarBox.GetComponent<RectTransform>();
            rrRt.anchorMin = rrRt.anchorMax = new Vector2(1f, 1f);
            rrRt.pivot = new Vector2(1f, 1f);
            rrRt.anchoredPosition = new Vector2(-22f, -20f);
            rrRt.sizeDelta = new Vector2(400f, 82f);

            _radarStatusText = CreateText(_radarBox.transform, "RadarTxt", "", 17, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.42f));
            _radarStatusText.supportRichText = true;
            StretchFull(_radarStatusText.rectTransform);
            _radarBox.SetActive(false);

            // Dòng cảnh báo Nguy Hiểm & Thông báo Toast phía trên giữa
            _hazardAlertText = CreateText(_hudRoot.transform, "HazardAlert", "", 25, TextAnchor.MiddleCenter, new Color(1f, 0.28f, 0.20f));
            _hazardAlertText.raycastTarget = false;
            RectTransform haRt = _hazardAlertText.rectTransform;
            haRt.anchorMin = haRt.anchorMax = new Vector2(0.5f, 1f);
            haRt.pivot = new Vector2(0.5f, 1f);
            haRt.anchoredPosition = new Vector2(0f, -26f);
            haRt.sizeDelta = new Vector2(1180f, 44f);
            AddOutline(_hazardAlertText.gameObject);

            _toastText = CreateText(_hudRoot.transform, "Toast", "", 21, TextAnchor.MiddleCenter, Color.white);
            _toastText.raycastTarget = false;
            RectTransform ttRt = _toastText.rectTransform;
            ttRt.anchorMin = ttRt.anchorMax = new Vector2(0.5f, 1f);
            ttRt.pivot = new Vector2(0.5f, 1f);
            ttRt.anchoredPosition = new Vector2(0f, -76f);
            ttRt.sizeDelta = new Vector2(1180f, 40f);
            AddOutline(_toastText.gameObject);

            // Thanh Hotbar 7 công cụ phía dưới
            GameObject hbBox = CreatePanel(_hudRoot.transform, "HotbarBox", new Color(0.06f, 0.10f, 0.16f, 0.85f));
            hbBox.GetComponent<Image>().raycastTarget = false;
            RectTransform hbRt = hbBox.GetComponent<RectTransform>();
            hbRt.anchorMin = hbRt.anchorMax = new Vector2(0.5f, 0f);
            hbRt.pivot = new Vector2(0.5f, 0f);
            hbRt.anchoredPosition = new Vector2(0f, 18f);
            hbRt.sizeDelta = new Vector2(1540f, 48f);
            _hotbarText = CreateText(hbBox.transform, "HotbarTxt", "", 19, TextAnchor.MiddleCenter, Color.white);
            _hotbarText.supportRichText = true;
            StretchFull(_hotbarText.rectTransform);

            Text controlsHint = CreateText(
                _hudRoot.transform,
                "ControlsHint",
                "WASD: Đi | Giữ Chuột Trái: Cầm & Kéo hộp/đồ | Chuột Phải (lúc cầm): NÉM | E: Tương tác | B: Cửa Hàng | G: Đặt Băng Chuyền | 1-7: Công cụ | Alt: Chuột | F1: Test",
                15,
                TextAnchor.MiddleCenter,
                new Color(0.84f, 0.92f, 0.98f));
            controlsHint.raycastTarget = false;
            RectTransform chHintRt = controlsHint.rectTransform;
            chHintRt.anchorMin = chHintRt.anchorMax = new Vector2(0.5f, 0f);
            chHintRt.pivot = new Vector2(0.5f, 0f);
            chHintRt.anchoredPosition = new Vector2(0f, 70f);
            chHintRt.sizeDelta = new Vector2(1820f, 26f);
            AddOutline(controlsHint.gameObject);
        }

        private void BuildMainMenu(Transform root)
        {
            _mainMenuPanel = CreatePanel(root, "MainMenuPanel", new Color(0.04f, 0.07f, 0.12f, 0.88f));
            StretchFull(_mainMenuPanel.GetComponent<RectTransform>());

            GameObject card = CreatePanel(_mainMenuPanel.transform, "MenuCard", new Color(0.10f, 0.16f, 0.25f, 0.97f));
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(960f, 610f);

            Text title = CreateText(card.transform, "Title", "UNBOX IT! — KHO HÀNG VÔ TẬN", 46, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.28f));
            PlaceRect(title.rectTransform, 0f, -34f, 900f, 64f, 0.5f, 1f);
            AddOutline(title.gameObject);

            Text sub = CreateText(
                card.transform,
                "SubTitle",
                "ROBOT KIỂM KÊ CA ĐÊM • BIỂN THÙNG HÀNG VÔ TẬN • BẪY NGUY HIỂM & SĂN CHÌA KHÓA\n" +
                "• Khui hàng trăm thùng hàng nhỏ để săn đủ 3 MẢNH CHÌA KHÓA VÀNG mở Cửa Thoát Kho.\n" +
                "• Cẩn thận BẪY BOM KÍP NỔ, THÙNG RÒ ĐIỆN và QUÁI THÙNG (MIMIC) ẩn bên trong!\n" +
                "• Bán đồ tại Cỗ Máy Ép Thủy Lực (bên trái) → Mua công cụ 3D giao tận tay qua Băng Chuyền (bên phải)!\n" +
                "• Thời gian hoàn thành được đếm âm thầm và chỉ công bố khi bạn mở Cửa Thoát Kho.",
                19,
                TextAnchor.MiddleCenter,
                new Color(0.88f, 0.94f, 1f));
            PlaceRect(sub.rectTransform, 0f, -118f, 880f, 178f, 0.5f, 1f);

            _mainMenuPbText = CreateText(card.transform, "PBText", "", 19, TextAnchor.MiddleCenter, new Color(0.45f, 1f, 0.72f));
            PlaceRect(_mainMenuPbText.rectTransform, 0f, -312f, 880f, 44f, 0.5f, 1f);

            Button playBtn = CreateButton(card.transform, "BtnStartShift", "BẮT ĐẦU KHUI KHO TÌM CHÌA KHÓA", new Color(0.16f, 0.64f, 0.36f), 25, () =>
            {
                UnboxItGameManager.Instance?.StartNewRun(false);
            });
            PlaceRect(playBtn.GetComponent<RectTransform>(), 0f, -388f, 620f, 76f, 0.5f, 1f);

            Text tip = CreateText(card.transform, "MenuTip", "Mẹo: Nhấn [B] mở nhanh Cửa Hàng Sáng có xem trước 3D • Nhấn [Alt] bất kỳ lúc nào để hiện chuột", 16, TextAnchor.MiddleCenter, new Color(0.74f, 0.86f, 0.96f));
            PlaceRect(tip.rectTransform, 0f, -492f, 880f, 40f, 0.5f, 1f);
        }

        private void BuildShopPanel(Transform root)
        {
            _shopPanel = CreatePanel(root, "ShopPanel", new Color(0.04f, 0.08f, 0.14f, 0.84f));
            StretchFull(_shopPanel.GetComponent<RectTransform>());

            // Khung Cửa Hàng SÁNG RỰC RỠ (viền neon cyan nổi bật!)
            GameObject outerRim = CreatePanel(_shopPanel.transform, "ShopNeonRim", new Color(0.24f, 0.86f, 1.0f, 0.95f));
            RectTransform rimRt = outerRim.GetComponent<RectTransform>();
            rimRt.anchorMin = rimRt.anchorMax = new Vector2(0.5f, 0.5f);
            rimRt.sizeDelta = new Vector2(1528f, 898f);

            GameObject board = CreatePanel(outerRim.transform, "ShopBoard", new Color(0.08f, 0.13f, 0.21f, 0.98f));
            RectTransform brt = board.GetComponent<RectTransform>();
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(1516f, 886f);

            // Thanh tiêu đề phát sáng
            GameObject headerBar = CreatePanel(board.transform, "HeaderBar", new Color(0.12f, 0.28f, 0.44f, 1f));
            PlaceRect(headerBar.GetComponent<RectTransform>(), 0f, 0f, 1516f, 88f, 0.5f, 1f);

            Text header = CreateText(headerBar.transform, "ShopTitle", "TRẠM MUA CÔNG CỤ & CỖ MÁY KHO HÀNG", 30, TextAnchor.MiddleLeft, new Color(0.88f, 0.98f, 1f));
            PlaceRect(header.rectTransform, 28f, -10f, 880f, 40f, 0f, 1f);

            _shopMoneyHeader = CreateText(headerBar.transform, "ShopMoney", "QUỸ HIỆN CÓ: $0", 19, TextAnchor.MiddleLeft, new Color(0.45f, 1f, 0.65f));
            PlaceRect(_shopMoneyHeader.rectTransform, 28f, -50f, 1120f, 30f, 0f, 1f);

            Button closeBtn = CreateButton(headerBar.transform, "BtnCloseShop", "ĐÓNG [ESC / B]", new Color(0.76f, 0.22f, 0.22f), 19, () =>
            {
                UnboxItGameManager.Instance?.CloseUpgradeShop();
            });
            PlaceRect(closeBtn.GetComponent<RectTransform>(), -24f, -18f, 220f, 52f, 1f, 1f);

            // === CỘT TRÁI: DANH SÁCH MÓN HÀNG (CUỘN MƯỢT) ===
            GameObject scrollObj = CreatePanel(board.transform, "ShopListContainer", new Color(0.06f, 0.10f, 0.17f, 0.95f));
            PlaceRect(scrollObj.GetComponent<RectTransform>(), 24f, -106f, 750f, 756f, 0f, 1f);

            ScrollRect sr = scrollObj.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.scrollSensitivity = 36f;
            scrollObj.AddComponent<RectMask2D>();

            GameObject content = new GameObject("Content");
            content.transform.SetParent(scrollObj.transform, false);
            RectTransform crt = content.AddComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            float rowHeight = 76f;
            float spacing = 8f;
            crt.sizeDelta = new Vector2(0f, GameBalanceConfig.Upgrades.Length * (rowHeight + spacing) + 20f);
            sr.content = crt;

            _shopRows.Clear();
            for (int i = 0; i < GameBalanceConfig.Upgrades.Length; i++)
            {
                UpgradeDefinition def = GameBalanceConfig.Upgrades[i];
                GameObject rowObj = CreatePanel(content.transform, $"ShopItem_{def.Id}", new Color(0.11f, 0.17f, 0.26f, 0.92f));
                RectTransform rrt = rowObj.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0f, 1f);
                rrt.anchorMax = new Vector2(1f, 1f);
                rrt.pivot = new Vector2(0.5f, 1f);
                rrt.anchoredPosition = new Vector2(0f, -(10f + i * (rowHeight + spacing)));
                rrt.sizeDelta = new Vector2(-18f, rowHeight);

                Button rowSelectBtn = rowObj.AddComponent<Button>();
                UpgradeId capturedId = def.Id;
                rowSelectBtn.onClick.AddListener(() => SelectShopUpgrade(capturedId));

                Text titleTxt = CreateText(rowObj.transform, "Title", def.DisplayName, 20, TextAnchor.MiddleLeft, Color.white);
                titleTxt.supportRichText = true;
                PlaceRect(titleTxt.rectTransform, 18f, -8f, 560f, 32f, 0f, 1f);

                Text tagTxt = CreateText(rowObj.transform, "Tag", "", 15, TextAnchor.MiddleLeft, new Color(0.76f, 0.88f, 0.96f));
                tagTxt.supportRichText = true;
                PlaceRect(tagTxt.rectTransform, 18f, -40f, 560f, 26f, 0f, 1f);

                Text priceTxt = CreateText(rowObj.transform, "Price", "$0", 22, TextAnchor.MiddleRight, new Color(0.45f, 1f, 0.62f));
                priceTxt.supportRichText = true;
                PlaceRect(priceTxt.rectTransform, -18f, -20f, 130f, 36f, 1f, 1f);

                _shopRows.Add(new ShopRowUi
                {
                    Id = def.Id,
                    RowBg = rowObj.GetComponent<Image>(),
                    TitleText = titleTxt,
                    TagText = tagTxt,
                    PriceText = priceTxt
                });
            }

            // === CỘT PHẢI: KHUNG XEM TRƯỚC HOẠT ẢNH 3D TRỰC TIẾP + MÔ TẢ TÁC DỤNG + NÚT MUA ===
            GameObject detailPanel = CreatePanel(board.transform, "Shop3DDetailPanel", new Color(0.09f, 0.16f, 0.25f, 0.98f));
            PlaceRect(detailPanel.GetComponent<RectTransform>(), -24f, -106f, 694f, 756f, 1f, 1f);

            // Viền sáng bao quanh màn hình Preview 3D
            GameObject previewFrame = CreatePanel(detailPanel.transform, "Preview3DFrame", new Color(0.22f, 0.82f, 1.0f, 0.92f));
            PlaceRect(previewFrame.GetComponent<RectTransform>(), 0f, -18f, 650f, 368f, 0.5f, 1f);

            GameObject rawObj = new GameObject("Live3DPreviewRawImage");
            rawObj.transform.SetParent(previewFrame.transform, false);
            RawImage rawImg = rawObj.AddComponent<RawImage>();
            rawImg.texture = _previewStudio != null ? _previewStudio.PreviewTexture : null;
            RectTransform rawRt = rawObj.GetComponent<RectTransform>();
            rawRt.anchorMin = Vector2.zero;
            rawRt.anchorMax = Vector2.one;
            rawRt.offsetMin = new Vector2(4f, 4f);
            rawRt.offsetMax = new Vector2(-4f, -4f);

            Text liveBadge = CreateText(previewFrame.transform, "LiveBadge", "● XEM TRƯỚC 3D TRỰC TIẾP", 14, TextAnchor.MiddleLeft, new Color(0.42f, 1f, 0.72f));
            PlaceRect(liveBadge.rectTransform, 14f, -10f, 260f, 24f, 0f, 1f);
            AddOutline(liveBadge.gameObject);

            _previewTitleText = CreateText(detailPanel.transform, "PrevTitle", "", 27, TextAnchor.MiddleLeft, new Color(1f, 0.90f, 0.36f));
            PlaceRect(_previewTitleText.rectTransform, 24f, -400f, 646f, 38f, 0f, 1f);

            _previewDeliveryTagText = CreateText(detailPanel.transform, "PrevDelivery", "", 16, TextAnchor.MiddleLeft, new Color(0.42f, 1f, 0.68f));
            PlaceRect(_previewDeliveryTagText.rectTransform, 24f, -440f, 646f, 28f, 0f, 1f);

            _previewSpecialText = CreateText(detailPanel.transform, "PrevSpecial", "", 18, TextAnchor.MiddleLeft, new Color(0.48f, 0.92f, 1f));
            PlaceRect(_previewSpecialText.rectTransform, 24f, -472f, 646f, 32f, 0f, 1f);

            _previewDescText = CreateText(detailPanel.transform, "PrevDesc", "", 18, TextAnchor.UpperLeft, new Color(0.92f, 0.96f, 1f));
            PlaceRect(_previewDescText.rectTransform, 24f, -510f, 646f, 108f, 0f, 1f);

            _previewLevelText = CreateText(detailPanel.transform, "PrevLevel", "", 18, TextAnchor.MiddleLeft, new Color(1f, 0.92f, 0.60f));
            PlaceRect(_previewLevelText.rectTransform, 24f, -624f, 646f, 30f, 0f, 1f);

            _previewBuyBtn = CreateButton(detailPanel.transform, "BtnBuySelected", "MUA NGAY", new Color(0.16f, 0.66f, 0.38f), 22, () =>
            {
                UnboxItGameManager.Instance?.TryBuyUpgrade(_selectedShopUpgrade);
                RefreshShopRows();
            });
            PlaceRect(_previewBuyBtn.GetComponent<RectTransform>(), 0f, -664f, 646f, 70f, 0.5f, 1f);
            _previewBuyBtnLabel = _previewBuyBtn.GetComponentInChildren<Text>();

            _shopPanel.SetActive(false);
        }

        private void BuildNotePanel(Transform root)
        {
            _notePanel = CreatePanel(root, "NotePanel", new Color(0.02f, 0.03f, 0.05f, 0.78f));
            StretchFull(_notePanel.GetComponent<RectTransform>());

            GameObject paper = CreatePanel(_notePanel.transform, "NotePaper", new Color(0.95f, 0.90f, 0.74f, 1f));
            RectTransform prt = paper.GetComponent<RectTransform>();
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(760f, 420f);

            _noteTitleText = CreateText(paper.transform, "NoteTitle", "GHI CHÚ", 24, TextAnchor.MiddleCenter, new Color(0.28f, 0.16f, 0.08f));
            PlaceRect(_noteTitleText.rectTransform, 0f, -24f, 700f, 44f, 0.5f, 1f);

            _noteBodyText = CreateText(paper.transform, "NoteBody", "", 21, TextAnchor.MiddleLeft, new Color(0.16f, 0.14f, 0.12f));
            PlaceRect(_noteBodyText.rectTransform, 36f, -84f, 688f, 240f, 0f, 1f);

            Button okBtn = CreateButton(paper.transform, "BtnCloseNote", "ĐÓNG [ESC]", new Color(0.26f, 0.22f, 0.18f), 20, CloseNoteModal);
            PlaceRect(okBtn.GetComponent<RectTransform>(), 0f, -346f, 300f, 52f, 0.5f, 1f);
            _notePanel.SetActive(false);
        }

        private void BuildReceiptPanel(Transform root)
        {
            _receiptPanel = CreatePanel(root, "DeliveryReceiptPanel", new Color(0.03f, 0.06f, 0.10f, 0.92f));
            StretchFull(_receiptPanel.GetComponent<RectTransform>());

            GameObject paper = CreatePanel(_receiptPanel.transform, "ThermalReceiptPaper", new Color(0.96f, 0.95f, 0.91f, 1f));
            RectTransform prt = paper.GetComponent<RectTransform>();
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(920f, 820f);

            Text header = CreateText(paper.transform, "ReceiptHeader", "BIÊN BẢN HOÀN THÀNH CA TRỰC — ĐÃ THOÁT KHO 1987", 27, TextAnchor.MiddleCenter, new Color(0.10f, 0.12f, 0.16f));
            PlaceRect(header.rectTransform, 0f, -24f, 860f, 48f, 0.5f, 1f);

            GameObject stampBg = CreatePanel(paper.transform, "RedStamp", new Color(0.14f, 0.68f, 0.34f, 0.95f));
            RectTransform stRt = stampBg.GetComponent<RectTransform>();
            stRt.anchorMin = stRt.anchorMax = new Vector2(1f, 1f);
            stRt.pivot = new Vector2(1f, 1f);
            stRt.anchoredPosition = new Vector2(-32f, -72f);
            stRt.sizeDelta = new Vector2(236f, 58f);
            stRt.localRotation = Quaternion.Euler(0f, 0f, -7f);
            Text stampTxt = CreateText(stampBg.transform, "StampTxt", "ĐÃ MỞ KHÓA!", 24, TextAnchor.MiddleCenter, Color.white);
            StretchFull(stampTxt.rectTransform);

            _receiptSummaryText = CreateText(paper.transform, "Summary", "", 22, TextAnchor.MiddleCenter, new Color(0.10f, 0.12f, 0.16f));
            _receiptSummaryText.supportRichText = true;
            PlaceRect(_receiptSummaryText.rectTransform, 0f, -100f, 840f, 130f, 0.5f, 1f);

            _receiptSplitsText = CreateText(paper.transform, "Splits", "", 20, TextAnchor.UpperLeft, new Color(0.15f, 0.16f, 0.18f));
            _receiptSplitsText.supportRichText = true;
            PlaceRect(_receiptSplitsText.rectTransform, 48f, -250f, 824f, 185f, 0f, 1f);

            _receiptFunStatsText = CreateText(paper.transform, "FunStats", "", 20, TextAnchor.UpperLeft, new Color(0.15f, 0.16f, 0.18f));
            _receiptFunStatsText.supportRichText = true;
            PlaceRect(_receiptFunStatsText.rectTransform, 48f, -455f, 824f, 165f, 0f, 1f);

            _receiptBadgeText = CreateText(paper.transform, "Badges", "", 19, TextAnchor.MiddleCenter, new Color(0.10f, 0.44f, 0.24f));
            PlaceRect(_receiptBadgeText.rectTransform, 0f, -640f, 840f, 52f, 0.5f, 1f);

            Button replayBtn = CreateButton(paper.transform, "BtnReplay", "CHƠI LẠI CA MỚI", new Color(0.16f, 0.58f, 0.32f), 22, () =>
            {
                UnboxItGameManager.Instance?.StartNewRun(false);
            });
            PlaceRect(replayBtn.GetComponent<RectTransform>(), -180f, -720f, 310f, 62f, 0.5f, 1f);

            Button menuBtn = CreateButton(paper.transform, "BtnMenu", "VỀ MENU CHÍNH", new Color(0.24f, 0.30f, 0.38f), 22, () =>
            {
                UnboxItGameManager.Instance?.ReturnToMainMenu();
            });
            PlaceRect(menuBtn.GetComponent<RectTransform>(), 180f, -720f, 310f, 62f, 0.5f, 1f);

            _receiptPanel.SetActive(false);
        }

        private GameObject CreatePanel(Transform parent, string name, Color bgColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            return go;
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private Button CreateButton(Transform parent, string name, string label, Color bgColor, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = CreatePanel(parent, name, bgColor);
            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.14f, 1.14f, 1.14f, 1f);
            cb.pressedColor = new Color(0.80f, 0.80f, 0.80f, 1f);
            cb.disabledColor = new Color(0.42f, 0.44f, 0.48f, 0.78f);
            btn.colors = cb;
            btn.onClick.AddListener(onClick);

            Text txt = CreateText(go.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, Color.white);
            StretchFull(txt.rectTransform);
            return btn;
        }

        private static void AddOutline(GameObject go)
        {
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void PlaceRect(RectTransform rt, float x, float y, float w, float h, float anchorX, float anchorY)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(anchorX, anchorY);
            rt.pivot = new Vector2(anchorX, anchorY);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}
