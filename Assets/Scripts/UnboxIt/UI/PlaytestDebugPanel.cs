using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UnboxIt
{
    /// <summary>
    /// Bảng Công Cụ Test Nhanh (QA Playtest Panel) bật/tắt bằng phím [F1] (và [F2] cộng nhanh +$1,000):
    /// Cho phép thử ngay lập tức Tiền, mở khóa tất cả Công Cụ & Cỗ Máy cố định, Băng Chuyền Giao Hàng,
    /// thả từng loại Hộp/Bẫy (Bom, Rò Điện, Quái Mimic, Chìa Khóa, Băng Dính rác), Giáp Robot & Dịch chuyển nhanh.
    /// </summary>
    public class PlaytestDebugPanel : MonoBehaviour
    {
        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        private Font _uiFont;
        private GameObject _panelRoot;
        private Text _liveSummaryText;

        public void BuildPanel()
        {
            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_uiFont == null) _uiFont = Font.CreateDynamicFontFromOSFont("Arial", 18);

            GameObject canvasObj = new GameObject("UnboxIt_DebugCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 140;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            _panelRoot = CreateRectPanel(canvasObj.transform, "DebugOverlayBackdrop", new Color(0.03f, 0.05f, 0.08f, 0.72f));
            StretchFull(_panelRoot.GetComponent<RectTransform>());

            GameObject card = CreateRectPanel(_panelRoot.transform, "DebugWindow", new Color(0.08f, 0.12f, 0.18f, 0.97f));
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(1420f, 760f);

            // Header bar
            GameObject header = CreateRectPanel(card.transform, "HeaderBar", new Color(0.12f, 0.24f, 0.36f, 1f));
            PlaceTopLeft(header.GetComponent<RectTransform>(), 0f, 0f, 1420f, 76f);

            Text title = CreateText(header.transform, "Title", "BẢNG CÔNG CỤ TEST NHANH (QA PLAYTEST) — [F1] Đóng/Mở  |  [F2] +$1,000 Nhanh", 24, TextAnchor.MiddleLeft, new Color(0.45f, 0.96f, 1f));
            PlaceTopLeft(title.rectTransform, 24f, -10f, 1180f, 34f);

            _liveSummaryText = CreateText(header.transform, "LiveSummary", "Đang tải trạng thái...", 16, TextAnchor.MiddleLeft, new Color(0.92f, 0.96f, 1f));
            PlaceTopLeft(_liveSummaryText.rectTransform, 24f, -44f, 1180f, 24f);

            Button closeBtn = CreateButton(header.transform, "ĐÓNG [F1]", new Color(0.75f, 0.22f, 0.20f, 1f), ClosePanel);
            PlaceTopLeft(closeBtn.GetComponent<RectTransform>(), 1230f, -14f, 168f, 48f);

            // 4 Cột nút chức năng gọn gàng
            const float colW = 326f;
            const float colGap = 20f;
            const float startX = 28f;
            const float colTopY = -98f;

            // --- CỘT 1: TIỀN & CỬA HÀNG ---
            Transform c1 = CreateColumn(card.transform, "1. TIỀN & CỬA HÀNG", new Color(0.32f, 0.95f, 0.55f), startX, colTopY, colW);
            float y = -46f;
            AddColBtn(c1, "+$500 Tiền mặt", new Color(0.14f, 0.52f, 0.28f), ref y, () => GiveMoney(500));
            AddColBtn(c1, "+$5,000 Tiền mặt", new Color(0.14f, 0.58f, 0.30f), ref y, () => GiveMoney(5000));
            AddColBtn(c1, "+$50,000 (Mua sạch Shop)", new Color(0.16f, 0.64f, 0.34f), ref y, () => GiveMoney(50000));
            AddColBtn(c1, "Reset Tiền về $0", new Color(0.38f, 0.24f, 0.24f), ref y, () =>
            {
                UnboxItGameManager.Instance?.DebugSetMoney(0);
                UnboxItEvents.RaiseToast("[TEST] Đã đặt lại Tiền về $0.", Color.white);
            });
            AddColBtn(c1, "Mở Cửa Hàng 3D Preview [B]", new Color(0.16f, 0.44f, 0.66f), ref y, () =>
            {
                ClosePanel();
                UnboxItGameManager.Instance?.OpenUpgradeShop();
            });
            AddColBtn(c1, "Test Băng Chuyền Giao Hàng", new Color(0.22f, 0.52f, 0.72f), ref y, () =>
            {
                UnboxItGameManager gm = UnboxItGameManager.Instance;
                if (gm == null) return;
                ClosePanel();
                gm.DebugTeleportPlayer(GameBalanceConfig.DeliveryConveyorOrigin + new Vector3(-3.8f, 0.1f, 0.5f), 90f);
                gm.DeliveryBelt?.DispatchToolDelivery(ToolId.XRayScanner, 1, "Máy Quét X-Quang (Test)");
                UnboxItEvents.RaiseToast("[TEST] Đang gửi Máy X-Quang chạy trên Băng Chuyền Giao Hàng ngay trước mặt!", new Color(0.45f, 1f, 0.72f));
            });

            // --- CỘT 2: CÔNG CỤ, CỖ MÁY & KHOANG ---
            Transform c2 = CreateColumn(card.transform, "2. CÔNG CỤ & CỖ MÁY", new Color(0.38f, 0.86f, 1f), startX + (colW + colGap) * 1, colTopY, colW);
            y = -46f;
            AddColBtn(c2, "Mở khóa MAX 6 Công Cụ [2..7]", new Color(0.16f, 0.48f, 0.68f), ref y, () =>
            {
                UnboxItGameManager.Instance?.DebugUnlockAllToolsMax();
            });
            AddColBtn(c2, "Lắp MAX Máy Bóc + Robot + Cỗ Máy", new Color(0.20f, 0.44f, 0.64f), ref y, () =>
            {
                UnboxItGameManager.Instance?.DebugMaxAllFixedMachines();
            });
            AddColBtn(c2, "Bật Chế Độ Tự Đặt Băng Chuyền [G]", new Color(0.18f, 0.52f, 0.58f), ref y, () =>
            {
                UnboxItGameManager gm = UnboxItGameManager.Instance;
                if (gm == null) return;
                if (gm.ConveyorBuilder != null && gm.ConveyorBuilder.Level <= 0)
                {
                    gm.ConveyorBuilder.SetUpgradeLevel(3);
                }
                ClosePanel();
                gm.ConveyorBuilder?.ToggleBuildMode();
            });
            AddColBtn(c2, "Kéo / Hạ Rèm Sắt Chắn Kho", new Color(0.62f, 0.34f, 0.14f), ref y, () =>
            {
                ClosePanel();
                UnboxItGameManager.Instance?.ShutterGate?.ToggleShutterInstantForDebug();
            });
            AddColBtn(c2, "Thả 20 Tờ Băng Dính Rác Sàn", new Color(0.52f, 0.32f, 0.16f), ref y, SpawnFloorWasteBatch);
            AddColBtn(c2, "Dọn sạch toàn bộ Rác & Vỏ Sàn", new Color(0.22f, 0.46f, 0.42f), ref y, () =>
            {
                UnboxItGameManager.Instance?.DebugClearAllFloorWaste();
            });

            // --- CỘT 3: THẢ HỘP & MỐI NGUY HIỂM ---
            Transform c3 = CreateColumn(card.transform, "3. THẢ HỘP & BẪY TEST", new Color(1f, 0.56f, 0.30f), startX + (colW + colGap) * 2, colTopY, colW);
            y = -46f;
            AddColBtn(c3, "Đặt Hộp Thường lên Bàn (Test Bóc)", new Color(0.18f, 0.48f, 0.72f), ref y, () =>
            {
                SpawnAndMountOnWorkbench(CrateType.CardboardSmall, CrateHazardType.None, false);
            });
            AddColBtn(c3, "Thả Hộp BOM NỔ trước mặt", new Color(0.72f, 0.20f, 0.16f), ref y, () =>
            {
                SpawnCrateInFront(CrateType.AnomalousHazard, CrateHazardType.FuseBomb, false, "Hộp BOM BẪY (3.2s) — Mở rồi ném Chuột Phải hoặc gỡ bằng Plasma [6]!");
            });
            AddColBtn(c3, "Thả Hộp RÒ ĐIỆN trước mặt", new Color(0.22f, 0.46f, 0.76f), ref y, () =>
            {
                SpawnCrateInFront(CrateType.AnomalousHazard, CrateHazardType.ElectricShock, false, "Hộp RÒ ĐIỆN — Xả điện bằng Súng EMP [7] hoặc mở thử để test giật điện!");
            });
            AddColBtn(c3, "Thả QUÁI THÙNG MIMIC", new Color(0.68f, 0.14f, 0.28f), ref y, () =>
            {
                UnboxItGameManager gm = UnboxItGameManager.Instance;
                if (gm == null || gm.CrateSea == null) return;
                Vector3 pos = GetSafeFrontSpawnPos(4.5f, 0.6f);
                gm.CrateSea.SpawnCrateMimic(pos);
                ClosePanel();
                UnboxItEvents.RaiseHazardAlert("[TEST] Đã thả QUÁI THÙNG MIMIC phía trước! Dùng Xà Beng [4], Găng [5] hoặc EMP [7]!", new Color(1f, 0.25f, 0.35f));
            });
            AddColBtn(c3, "Thả Hộp CHÌA KHÓA VÀNG trước mặt", new Color(0.72f, 0.56f, 0.12f), ref y, () =>
            {
                SpawnCrateInFront(CrateType.FragileLoot, CrateHazardType.None, true, "Hộp giấu MẢNH CHÌA KHÓA VÀNG ngay trước mặt — nhấn [E] đặt lên bàn khui lấy ngay!");
            });
            AddColBtn(c3, "Thả Hòm Sắt + Kiện Gỗ trước mặt", new Color(0.34f, 0.38f, 0.46f), ref y, () =>
            {
                UnboxItGameManager gm = UnboxItGameManager.Instance;
                if (gm == null || gm.CrateSea == null) return;
                Vector3 p = GetSafeFrontSpawnPos(2.8f, 0.9f);
                gm.CrateSea.SpawnDebugCrate(p - Vector3.right * 0.7f, CrateType.WoodLocked, CrateHazardType.None, false);
                gm.CrateSea.SpawnDebugCrate(p + Vector3.right * 0.7f, CrateType.SteelSealed, CrateHazardType.None, false);
                ClosePanel();
                UnboxItEvents.RaiseToast("[TEST] Đã thả Kiện Gỗ (cần Xà Beng 4) & Hòm Sắt (cần Plasma 6) ngay trước mặt!", new Color(0.85f, 0.94f, 1f));
            });

            // --- CỘT 4: ROBOT, CHÌA KHÓA & DỊCH CHUYỂN ---
            Transform c4 = CreateColumn(card.transform, "4. ROBOT & DỊCH CHUYỂN", new Color(1f, 0.84f, 0.26f), startX + (colW + colGap) * 3, colTopY, colW);
            y = -46f;
            AddColBtn(c4, "Nhận ngay CHIẾC CHÌA KHÓA VÀNG", new Color(0.74f, 0.58f, 0.12f), ref y, () =>
            {
                UnboxItGameManager.Instance?.CollectKeyShard();
            });
            AddColBtn(c4, "Trừ -40 Giáp (Test Bị Thương/Reboot)", new Color(0.68f, 0.24f, 0.18f), ref y, () =>
            {
                ClosePanel();
                UnboxItGameManager.Instance?.DamageRobotArmor(40f, Vector3.back * 3.5f, "[TEST] Thử sát thương Giáp Robot");
            });
            AddColBtn(c4, "Hồi đầy 100% Giáp Robot", new Color(0.16f, 0.56f, 0.44f), ref y, () =>
            {
                UnboxItGameManager gm = UnboxItGameManager.Instance;
                if (gm != null) gm.HealRobotArmor(gm.MaxRobotArmor);
                UnboxItEvents.RaiseToast("[TEST] Đã hồi đầy 100% Giáp Robot!", new Color(0.42f, 1f, 0.70f));
            });
            AddColBtn(c4, "Tới → Bàn Khui & Biển 120K Hộp", new Color(0.22f, 0.30f, 0.42f), ref y, () =>
            {
                ClosePanel();
                UnboxItGameManager.Instance?.DebugTeleportPlayer(GameBalanceConfig.PlayerSpawnPosition, 0f);
            });
            AddColBtn(c4, "Tới → Cỗ Máy Ép Thủy Lực", new Color(0.22f, 0.30f, 0.42f), ref y, () =>
            {
                ClosePanel();
                UnboxItGameManager.Instance?.DebugTeleportPlayer(GameBalanceConfig.CompactorPosition + new Vector3(4.5f, 0.1f, 0f), -90f);
            });
            AddColBtn(c4, "Tới → Cửa Thoát Kho (Phía Nam)", new Color(0.22f, 0.30f, 0.42f), ref y, () =>
            {
                ClosePanel();
                UnboxItGameManager.Instance?.DebugTeleportPlayer(GameBalanceConfig.ExitDoorPosition + new Vector3(0f, 0.1f, 4.8f), 180f);
            });

            _panelRoot.SetActive(false);
        }

        private void Update()
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null) return;
            if (gm.Phase != GamePhase.Playing && gm.Phase != GamePhase.CoreRevealedShowcase) return;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame)
                {
                    if (IsOpen) ClosePanel();
                    else OpenPanel();
                    return;
                }

                if (kb.f2Key.wasPressedThisFrame)
                {
                    GiveMoney(1000);
                }
            }

            if (IsOpen && _liveSummaryText != null)
            {
                int rem = gm.CrateSea != null ? gm.CrateSea.ActiveCrateCount : 0;
                int live = gm.CrateSea != null ? gm.CrateSea.LivePhysicsCrateCount : 0;
                _liveSummaryText.text =
                    $"Tiền: ${gm.Money:N0}   |   Giáp: {Mathf.CeilToInt(gm.CurrentRobotArmor)}/{Mathf.CeilToInt(gm.MaxRobotArmor)}   |   " +
                    $"Chìa Khóa: {gm.KeyShardsFound}/{GameBalanceConfig.RequiredKeyShards}   |   Kho còn: {rem:N0} hộp (Vật lý sống: {live})   |   Rác sàn: {gm.TotalFloorWasteCount}";
            }
        }

        public void OpenPanel()
        {
            if (_panelRoot == null) return;
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null)
            {
                gm.PeelMinigame?.ForceExitForHazard();
                if (gm.Ui != null && gm.Ui.IsShopOpen) gm.Ui.CloseShop();
            }

            _panelRoot.SetActive(true);
            gm?.SetModalCursorState(true);
        }

        public void ClosePanel()
        {
            if (_panelRoot == null || !_panelRoot.activeSelf) return;
            _panelRoot.SetActive(false);

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null && (gm.Phase == GamePhase.Playing || gm.Phase == GamePhase.CoreRevealedShowcase) && !gm.IsAnyModalOpen())
            {
                gm.SetGameplayCursorState(true);
            }
        }

        private void GiveMoney(int amount)
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null) return;
            gm.AddMoney(amount, true);
            ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.CashRegister, 0.75f);
            UnboxItEvents.RaiseToast($"[TEST] Đã cộng +${amount:N0}! (Tổng: ${gm.Money:N0})", new Color(0.45f, 1f, 0.62f));
        }

        private void SpawnCrateInFront(CrateType type, CrateHazardType hazard, bool isKey, string toastMsg)
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null || gm.CrateSea == null) return;
            Vector3 pos = GetSafeFrontSpawnPos(2.5f, 1.05f);
            gm.CrateSea.SpawnDebugCrate(pos, type, hazard, isKey);
            ClosePanel();
            UnboxItEvents.RaiseToast($"[TEST] {toastMsg}", new Color(1f, 0.90f, 0.42f));
        }

        private void SpawnAndMountOnWorkbench(CrateType type, CrateHazardType hazard, bool isKey)
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null || gm.CrateSea == null || gm.Workbench == null) return;

            ClosePanel();
            gm.DebugTeleportPlayer(GameBalanceConfig.WorkbenchPosition + new Vector3(0f, 0.05f, -2.2f), 0f);
            if (gm.Workbench.HasCrate)
            {
                gm.Workbench.TossMountedCrateAside(false);
            }
            UnboxingCrate spawned = gm.CrateSea.SpawnDebugCrate(gm.Workbench.MountSurfacePoint + Vector3.up * 0.5f, type, hazard, isKey);
            gm.Workbench.TryMountCrate(spawned);
        }

        private void SpawnFloorWasteBatch()
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null) return;
            Vector3 center = GetSafeFrontSpawnPos(2.2f, 1.0f);
            Material blueTape = ProceduralMaterialLibrary.GetBluePackingTapeMaterial();
            for (int i = 0; i < 20; i++)
            {
                Vector3 offset = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.1f, 0.9f), Random.Range(-1.4f, 1.4f));
                Vector3 sideDir = new Vector3(Random.Range(-1f, 1f), 0.3f, Random.Range(-1f, 1f)).normalized;
                PeeledWasteStrip.SpawnPeelingRibbon(center + offset, Random.rotation, sideDir, blueTape, 4.5f, 0.2f, false);
            }
            ClosePanel();
            UnboxItEvents.RaiseToast("[TEST] Đã thả 20 tờ băng dính xanh xuống sàn! Thử đi lại & bấm [E] gom ném vào Máy Phân Hủy.", new Color(1f, 0.72f, 0.35f));
        }

        private Vector3 GetSafeFrontSpawnPos(float forwardDist, float heightY)
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            Vector3 origin = GameBalanceConfig.PlayerSpawnPosition;
            Vector3 fwd = Vector3.forward;

            if (gm != null && gm.PlayerFps != null)
            {
                origin = gm.PlayerFps.transform.position;
                fwd = gm.PlayerFps.transform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                fwd.Normalize();
            }

            Vector3 target = origin + fwd * forwardDist;
            target.x = Mathf.Clamp(target.x, -GameBalanceConfig.WarehouseHalfWidth + 2f, GameBalanceConfig.WarehouseHalfWidth - 2f);
            target.z = Mathf.Clamp(target.z, GameBalanceConfig.WarehouseMinZ + 2f, GameBalanceConfig.WarehouseMaxZ - 2f);
            target.y = heightY;
            return target;
        }

        private Transform CreateColumn(Transform parent, string title, Color headerColor, float x, float y, float width)
        {
            GameObject col = CreateRectPanel(parent, $"Col_{title}", new Color(0.05f, 0.08f, 0.13f, 0.92f));
            PlaceTopLeft(col.GetComponent<RectTransform>(), x, y, width, 634f);

            Text header = CreateText(col.transform, "ColHeader", title, 18, TextAnchor.MiddleCenter, headerColor);
            PlaceTopLeft(header.rectTransform, 8f, -8f, width - 16f, 30f);
            return col.transform;
        }

        private void AddColBtn(Transform column, string label, Color bgColor, ref float yCursor, UnityEngine.Events.UnityAction onClick)
        {
            Button btn = CreateButton(column, label, bgColor, onClick);
            PlaceTopLeft(btn.GetComponent<RectTransform>(), 14f, yCursor, 298f, 76f);
            yCursor -= 92f;
        }

        private Button CreateButton(Transform parent, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = CreateRectPanel(parent, $"Btn_{label}", color);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = Color.Lerp(color, Color.white, 0.22f);
            cb.pressedColor = Color.Lerp(color, Color.black, 0.20f);
            btn.colors = cb;
            btn.onClick.AddListener(onClick);

            Text txt = CreateText(go.transform, "Label", label, 16, TextAnchor.MiddleCenter, Color.white);
            StretchFull(txt.rectTransform);
            txt.rectTransform.offsetMin = new Vector2(10f, 4f);
            txt.rectTransform.offsetMax = new Vector2(-10f, -4f);
            return btn;
        }

        private GameObject CreateRectPanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor align, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            return txt;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void PlaceTopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}
