using System.Collections.Generic;
using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Kiện hàng khổng lồ cao 3 tầng+ (12m x 12m x 11.4m, ~713 mảnh vật lý across 5 tầng bọc lồng nhau),
    /// tối ưu hiệu năng bằng kích hoạt theo tầng (active layer + tầng kế tiếp) để giữ 60+ FPS suốt 2.5 - 3 giờ chơi.
    /// </summary>
    public class GiantPackageController : MonoBehaviour
    {
        public LayerType[] LayerOrder { get; private set; } = new LayerType[5];
        public SafeVaultDoor VaultDoor { get; private set; }

        private readonly List<PackagePiece>[] _layerPieces = new List<PackagePiece>[5];
        private readonly GameObject[] _layerRoots = new GameObject[5];
        private readonly GameObject[] _layerInnerBlockers = new GameObject[5];
        private readonly int[] _initialCounts = new int[5];
        private readonly bool[] _layerDone = new bool[5];

        private Vector3 _baseOrigin;
        private float _coreKnockCooldown;
        private float _packageRumbleTimer;
        private bool _lampOn;
        private int _lampLevel;

        private static readonly (string Title, string Body)[] MysteryNotesByLayer =
        {
            (
                "GHI CHÚ TẦNG 1 — NHÉT DƯỚI NẮP THÙNG CARTON 12 MÉT",
                "\"Này nhân viên ca đêm, đừng bóc lớp màu đỏ... à mà khoan, bên trong thùng carton khổng lồ này là nguyên khối xốp nổ hơn 5.000 hạt! Bóp mỏi tay luôn nhé!\""
            ),
            (
                "GHI CHÚ TẦNG 2 — RƠI RA TỪ BIỂN XỐP NỔ",
                "\"Chúc mừng bạn đã đi qua gần nửa chặng đường. Lời khuyên chân thành từ ca trực trước: QUAY LẠI ĐI! (Nhớ mua Xà Beng [4] để phá thùng gỗ khổng lồ bên trong.)\""
            ),
            (
                "GHI CHÚ TẦNG 3 — KẸP GIỮA VÁN GỖ 1987",
                "\"Biên bản kho ngày 14/08/1987: Kiện hàng tự phát ra tiếng gõ 'cộc cộc' vào lúc 2 giờ sáng. Đã hàn thêm nguyên vỏ tôn công nghiệp cho yên tĩnh — bắt buộc Máy Cắt Góc [5]!\""
            ),
            (
                "GHI CHÚ TẦNG 4 — DÁN TRÊN TẤM TÔN HÀN",
                "\"Bạn cắt sạch cả lớp tôn khổng lồ này chứng tỏ rất kiên trì! Bên trong chỉ còn giấy gói quà cũ và Hầm Két Sắt 8 chốt (cần Bộ Phá Khóa [6]).\""
            ),
            (
                "GHI CHÚ TẦNG 5 — MẢNH BÁO NĂM 1987",
                "\"Mục rao vặt 1987: Xưởng đồ chơi tìm gấp 1 đơn quà sinh nhật bị đóng gói hơi... quá tay tại kho thanh lý...\""
            )
        };

        private static readonly string[] QuirkyClueItems =
        {
            "Cuộn băng cassette 1987 dán nhãn 'NHẠC CHÚC MỪNG SINH NHẬT'",
            "Huy hiệu giấy ghi 'GIAO HÀNG HỎA TỐC - 1987'",
            "Tờ biên lai cũ ghi: 'Khách yêu cầu đóng gói chống sốc cấp độ hầm ngầm!'"
        };

        public void BuildGiantPackage(bool randomizedOrder)
        {
            _baseOrigin = GameBalanceConfig.PackageCenterBase;
            transform.position = _baseOrigin;

            for (int i = 0; i < 5; i++)
            {
                _layerPieces[i] = new List<PackagePiece>(240);
                _initialCounts[i] = 0;
                _layerDone[i] = false;
                _layerInnerBlockers[i] = null;
                _layerRoots[i] = null;
            }

            LayerOrder[0] = LayerType.Soft;
            LayerOrder[1] = LayerType.Cushion;
            LayerOrder[2] = LayerType.Hard;
            LayerOrder[3] = LayerType.Industrial;
            LayerOrder[4] = LayerType.CoreMystery;

            if (randomizedOrder)
            {
                for (int i = 3; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    LayerType tmp = LayerOrder[i];
                    LayerOrder[i] = LayerOrder[j];
                    LayerOrder[j] = tmp;
                }
            }

            GameObject vaultObj = new GameObject("SafeVault_Core");
            vaultObj.transform.SetParent(transform, false);
            VaultDoor = vaultObj.AddComponent<SafeVaultDoor>();
            VaultDoor.BuildVault(this, 4, _baseOrigin);

            for (int slot = 0; slot < 5; slot++)
            {
                LayerSpec sizeSpec = GameBalanceConfig.LayerSpecs[slot];
                LayerType matLayer = LayerOrder[slot];
                LayerSpec matSpec = GameBalanceConfig.GetLayerSpec(matLayer);
                BuildRealisticLayerShell(slot, sizeSpec, matLayer, matSpec);
            }

            SpawnFrontWaybill1987();

            for (int i = 0; i < 5; i++)
            {
                _initialCounts[i] = Mathf.Max(1, _layerPieces[i].Count);
            }

            RefreshActiveLayerVisibility();
            _coreKnockCooldown = Random.Range(GameBalanceConfig.CoreReactionMinInterval, GameBalanceConfig.CoreReactionMaxInterval);
        }

        private void RefreshActiveLayerVisibility()
        {
            int active = GetCurrentActiveLayerSlot();
            for (int i = 0; i < 5; i++)
            {
                if (_layerRoots[i] != null)
                {
                    bool shouldShow = !_layerDone[i] && i <= active + 1;
                    _layerRoots[i].SetActive(shouldShow);
                }
            }
            if (VaultDoor != null)
            {
                VaultDoor.gameObject.SetActive(active >= 3);
            }
        }

        private void Update()
        {
            if (UnboxItGameManager.Instance == null || UnboxItGameManager.Instance.Phase != GamePhase.Playing) return;

            if (_packageRumbleTimer > 0f)
            {
                _packageRumbleTimer -= Time.deltaTime;
                if (_packageRumbleTimer <= 0f) transform.position = _baseOrigin;
                else transform.position = _baseOrigin + Random.insideUnitSphere * 0.040f;
            }

            _coreKnockCooldown -= Time.deltaTime;
            if (_coreKnockCooldown <= 0f)
            {
                _coreKnockCooldown = Random.Range(GameBalanceConfig.CoreReactionMinInterval, GameBalanceConfig.CoreReactionMaxInterval);
                TriggerCoreKnockReaction(false);
            }
        }

        public bool CanInteractWithLayerSlot(int slotIndex, out string blockingOuterLayerName)
        {
            blockingOuterLayerName = string.Empty;
            for (int i = 0; i < slotIndex; i++)
            {
                if (!_layerDone[i])
                {
                    blockingOuterLayerName = GameBalanceConfig.GetLayerSpec(LayerOrder[i]).DisplayName;
                    return false;
                }
            }
            return true;
        }

        public bool CanInteractWithSubStage(int slotIndex, int subStageOrder, out string outerWrapName)
        {
            outerWrapName = string.Empty;
            if (subStageOrder <= 0) return true;

            int remainingOuter = 0;
            List<PackagePiece> list = _layerPieces[slotIndex];
            for (int i = 0; i < list.Count; i++)
            {
                PackagePiece p = list[i];
                if (p != null && !p.IsDetached && p.SubStageOrder < subStageOrder)
                {
                    remainingOuter++;
                }
            }

            // Khi lớp niêm phong ngoài cùng còn <= 4 dải thì mở khóa thân thùng cho mượt tay
            if (remainingOuter <= 4) return true;

            LayerType lt = LayerOrder[slotIndex];
            if (lt == LayerType.Soft) outerWrapName = "Màng Bọc & Băng Dính Nâu (còn " + remainingOuter + " dải)";
            else if (lt == LayerType.Hard) outerWrapName = "Dây Đai Thép siết thùng gỗ (còn " + remainingOuter + " dây)";
            else if (lt == LayerType.Industrial) outerWrapName = "Màng Niêm Phong Chịu Nhiệt (còn " + remainingOuter + " dải)";
            else if (lt == LayerType.CoreMystery) outerWrapName = "Giấy Gói Quà & Báo 1987 (còn " + remainingOuter + " mảng)";
            else outerWrapName = "lớp bọc ngoài";
            return false;
        }

        public void TriggerCoreKnockReaction(bool triggeredByPlayerHit)
        {
            if (VaultDoor != null && VaultDoor.IsOpened) return;

            _packageRumbleTimer = 0.45f;
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.CoreKnock, _baseOrigin + Vector3.up * 3.0f, 0.92f);
            UnboxItEvents.RaiseCameraTrauma(0.15f);

            string msg = triggeredByPlayerHit
                ? "*CỘC... CỘC!* — Có thứ gì đó trong kiện hàng 12m vừa gõ đáp lại bạn!"
                : "*RÙNG... CỘC CỘC!* — Kiện hàng khổng lồ 1987 tự rung nhẹ từ bên trong lõi...";
            UnboxItEvents.RaiseToast(msg, new Color(0.85f, 0.78f, 1f));

            if (Random.value < 0.30f)
            {
                SpawnMysteryNoteAtFront(
                    "VẬT PHẨM LẠC QUẺ (1987)",
                    QuirkyClueItems[Random.Range(0, QuirkyClueItems.Length)] + "\n\n(Rơi ra từ khe hở của kiện hàng khi nó vừa rung lên!)",
                    new Color(0.85f, 0.72f, 1f)
                );
            }
        }

        public void RegisterPiece(int slotIndex, PackagePiece piece)
        {
            _layerPieces[slotIndex].Add(piece);
        }

        public void NotifyPieceDetached(PackagePiece piece)
        {
            int slot = piece.LayerSlotIndex;
            _layerPieces[slot].Remove(piece);

            if (_layerDone[slot]) return;

            if (slot == 4)
            {
                if (VaultDoor != null && VaultDoor.IsOpened) MarkLayerCompleted(slot);
                return;
            }

            float progress = GetLayerProgress01(slot);
            float threshold = GameBalanceConfig.GetLayerSpec(LayerOrder[slot]).AutoClearThreshold;

            if (progress >= threshold || _layerPieces[slot].Count == 0)
            {
                List<PackagePiece> remaining = new List<PackagePiece>(_layerPieces[slot]);
                for (int i = 0; i < remaining.Count; i++)
                {
                    if (remaining[i] != null && !remaining[i].IsDetached)
                    {
                        remaining[i].ForcePopCleanly();
                    }
                }
                MarkLayerCompleted(slot);
            }
        }

        public void MarkCoreLayerCompleted()
        {
            if (!_layerDone[4]) MarkLayerCompleted(4);
        }

        private void MarkLayerCompleted(int slot)
        {
            if (_layerDone[slot]) return;
            _layerDone[slot] = true;

            if (_layerInnerBlockers[slot] != null)
            {
                Destroy(_layerInnerBlockers[slot]);
                _layerInnerBlockers[slot] = null;
            }

            LayerType layerType = LayerOrder[slot];
            float splitTime = UnboxItGameManager.Instance != null ? UnboxItGameManager.Instance.RecordLayerSplit(slot, layerType) : 0f;
            UnboxItEvents.RaiseLayerCompleted(slot, layerType, splitTime);

            string layerName = GameBalanceConfig.GetLayerSpec(layerType).DisplayName;
            UnboxItEvents.RaiseToast($"BÓC SẠCH {layerName.ToUpper()} — Split: {SpeedrunFormatter.FormatTime(splitTime)}", new Color(0.35f, 1f, 0.55f));

            RefreshActiveLayerVisibility();

            if (slot < 4)
            {
                var note = MysteryNotesByLayer[slot];
                SpawnMysteryNoteAtFront(note.Title, note.Body, new Color(1f, 0.94f, 0.65f));
            }
        }

        public float GetLayerProgress01(int slot)
        {
            if (slot < 0 || slot >= 5) return 0f;
            if (_layerDone[slot]) return 1f;
            int init = Mathf.Max(1, _initialCounts[slot]);
            int remaining = _layerPieces[slot].Count;
            return Mathf.Clamp01(1f - (remaining / (float)init));
        }

        public int GetCurrentActiveLayerSlot()
        {
            for (int i = 0; i < 5; i++)
            {
                if (!_layerDone[i]) return i;
            }
            return 4;
        }

        public void ApplyWeakpointLamp(bool lampOn, int lampLevel)
        {
            _lampOn = lampOn;
            _lampLevel = lampLevel;
            for (int slot = 0; slot < 5; slot++)
            {
                List<PackagePiece> list = _layerPieces[slot];
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null) list[i].SetWeakpointLampHighlight(_lampOn, _lampLevel);
                }
            }
        }

        private void BuildRealisticLayerShell(int slot, LayerSpec sizeSpec, LayerType matLayer, LayerSpec matSpec)
        {
            GameObject layerRoot = new GameObject($"LayerSlot_{slot + 1}_{matLayer}");
            layerRoot.transform.SetParent(transform, false);
            _layerRoots[slot] = layerRoot;

            float hw = sizeSpec.HalfWidthX;
            float hd = sizeSpec.HalfDepthZ;
            float h = sizeSpec.HeightY;

            if (slot < 4)
            {
                GameObject blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blocker.name = $"InnerLayerBacking_{slot + 1}";
                blocker.transform.SetParent(layerRoot.transform, false);
                blocker.transform.localPosition = new Vector3(0f, (h - 0.16f) * 0.5f, 0f);
                blocker.transform.localScale = new Vector3((hw - 0.12f) * 2f, h - 0.16f, (hd - 0.12f) * 2f);
                blocker.GetComponent<MeshRenderer>().sharedMaterial = ProceduralMaterialLibrary.GetSolid(
                    $"InnerShadow_{slot}",
                    new Color(0.24f, 0.21f, 0.18f),
                    0.05f
                );
                _layerInnerBlockers[slot] = blocker;
            }

            switch (matLayer)
            {
                case LayerType.Soft:
                    BuildCardboardSoftLayer(layerRoot.transform, slot, hw, hd, h, matSpec);
                    break;
                case LayerType.Cushion:
                    BuildBubbleCushionLayer(layerRoot.transform, slot, hw, hd, h, matSpec);
                    break;
                case LayerType.Hard:
                    BuildWoodenCrateLayer(layerRoot.transform, slot, hw, hd, h, matSpec);
                    break;
                case LayerType.Industrial:
                    BuildIndustrialSteelLayer(layerRoot.transform, slot, hw, hd, h, matSpec);
                    break;
                case LayerType.CoreMystery:
                    BuildCoreGiftPaperLayer(layerRoot.transform, slot, hw, hd, h, matSpec);
                    break;
            }
        }

        /// <summary>
        /// Tầng 1 (12m x 12m x 11.4m): 216 mảnh vật lý — 6x6 tấm bìa carton/mặt + 4x4 cánh nắp trên đỉnh + băng dính chữ H + màng bọc thực phẩm!
        /// </summary>
        private void BuildCardboardSoftLayer(Transform root, int slot, float hw, float hd, float h, LayerSpec spec)
        {
            const float wallT = 0.10f;
            Vector3[] normals = { Vector3.back, Vector3.forward, Vector3.left, Vector3.right };

            for (int side = 0; side < 4; side++)
            {
                Vector3 n = normals[side];
                bool zFace = (side == 0 || side == 1);
                float faceW = (zFace ? hw : hd) * 2f;
                float faceDist = zFace ? hd : hw;

                // 6 cột x 6 hàng tấm bìa carton 5 lớp khít nhau trên mỗi mặt (144 tấm carton quanh thân!)
                int cols = 6;
                int rows = 6;
                float cellW = faceW / cols;
                float cellH = h / rows;

                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        float u = -faceW * 0.5f + cellW * (c + 0.5f);
                        float v = cellH * (r + 0.5f);
                        Vector3 pos = zFace
                            ? new Vector3(u, v, n.z * (faceDist + wallT * 0.5f))
                            : new Vector3(n.x * (faceDist + wallT * 0.5f), v, u);
                        Vector3 scale = zFace
                            ? new Vector3(cellW - 0.02f, cellH - 0.02f, wallT)
                            : new Vector3(wallT, cellH - 0.02f, cellW - 0.02f);

                        CreatePiece(root, slot, LayerType.Soft, PieceKind.Cardboard5Ply, false, pos, scale, n, spec.BasePieceHp, spec.PieceWeightKg, spec.BaseScrapValue, 1);
                    }
                }

                // SubStage 0: 8 dải băng dính nâu (ĐIỂM YẾU) chạy theo 2 đường ngang (33% & 66%) — 4 đoạn/đường
                float[] tapeYs = { h * 0.333f, h * 0.666f };
                int tapeSegs = 4;
                float segW = faceW / tapeSegs;
                for (int ty = 0; ty < tapeYs.Length; ty++)
                {
                    for (int s = 0; s < tapeSegs; s++)
                    {
                        float u = -faceW * 0.5f + segW * (s + 0.5f);
                        Vector3 tPos = zFace
                            ? new Vector3(u, tapeYs[ty], n.z * (faceDist + wallT + 0.022f))
                            : new Vector3(n.x * (faceDist + wallT + 0.022f), tapeYs[ty], u);
                        Vector3 tScale = zFace
                            ? new Vector3(segW - 0.03f, 0.34f, 0.030f)
                            : new Vector3(0.030f, 0.34f, segW - 0.03f);
                        CreatePiece(root, slot, LayerType.Soft, PieceKind.BrownTape, true, tPos, tScale, n, spec.BasePieceHp * 0.72f, spec.PieceWeightKg * 0.5f, spec.BaseScrapValue * 1.35f, 0);
                    }
                }

                // SubStage 0: 6 tấm Màng bọc thực phẩm trong suốt siêu mỏng quấn kín thân hộp (3 cột x 2 hàng)
                int filmCols = 3;
                int filmRows = 2;
                float fW = (faceW * 0.96f) / filmCols;
                float fH = (h * 0.78f) / filmRows;
                for (int fr = 0; fr < filmRows; fr++)
                {
                    for (int fc = 0; fc < filmCols; fc++)
                    {
                        float u = -(faceW * 0.48f) + fW * (fc + 0.5f);
                        float v = h * 0.11f + fH * (fr + 0.5f);
                        Vector3 fPos = zFace
                            ? new Vector3(u, v, n.z * (faceDist + wallT + 0.056f))
                            : new Vector3(n.x * (faceDist + wallT + 0.056f), v, u);
                        Vector3 fScale = zFace
                            ? new Vector3(fW - 0.04f, fH - 0.04f, 0.020f)
                            : new Vector3(0.020f, fH - 0.04f, fW - 0.04f);
                        CreatePiece(root, slot, LayerType.Soft, PieceKind.ClingFilm, false, fPos, fScale, n, spec.BasePieceHp * 0.60f, spec.PieceWeightKg * 0.45f, spec.BaseScrapValue * 0.95f, 0);
                    }
                }
            }

            // Mặt nóc 4x4 cánh bìa carton lớn + 4 dải băng dính chạy dọc khe giữa nắp đỉnh
            int topGrid = 4;
            float tCellX = (hw * 2f) / topGrid;
            float tCellZ = (hd * 2f) / topGrid;
            for (int ix = 0; ix < topGrid; ix++)
            {
                for (int iz = 0; iz < topGrid; iz++)
                {
                    Vector3 pos = new Vector3(-hw + tCellX * (ix + 0.5f), h + wallT * 0.5f, -hd + tCellZ * (iz + 0.5f));
                    CreatePiece(root, slot, LayerType.Soft, PieceKind.Cardboard5Ply, false, pos, new Vector3(tCellX - 0.025f, wallT, tCellZ - 0.025f), Vector3.up, spec.BasePieceHp, spec.PieceWeightKg, spec.BaseScrapValue * 1.2f, 1);
                }
            }
            for (int iz = 0; iz < topGrid; iz++)
            {
                Vector3 pos = new Vector3(0f, h + wallT + 0.022f, -hd + tCellZ * (iz + 0.5f));
                CreatePiece(root, slot, LayerType.Soft, PieceKind.BrownTape, true, pos, new Vector3(0.55f, 0.03f, tCellZ - 0.03f), Vector3.up, spec.BasePieceHp * 0.72f, spec.PieceWeightKg * 0.5f, spec.BaseScrapValue * 1.45f, 0);
            }
        }

        /// <summary>
        /// Tầng 2 (10.4m x 10.4m x 9.8m): 160 mảnh Xốp Nổ & Hạt Xốp Chống Sốc (~5,000+ hạt xốp nổ bóp tách tách!).
        /// </summary>
        private void BuildBubbleCushionLayer(Transform root, int slot, float hw, float hd, float h, LayerSpec spec)
        {
            const float wallT = 0.12f;
            Vector3[] normals = { Vector3.back, Vector3.forward, Vector3.left, Vector3.right };

            for (int side = 0; side < 4; side++)
            {
                Vector3 n = normals[side];
                bool zFace = (side == 0 || side == 1);
                float faceW = (zFace ? hw : hd) * 2f;
                float faceDist = zFace ? hd : hw;

                int cols = 6;
                int rows = 5;
                float cellW = faceW / cols;
                float cellH = h / rows;

                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        float u = -faceW * 0.5f + cellW * (c + 0.5f);
                        float v = cellH * (r + 0.5f);
                        Vector3 pos = zFace
                            ? new Vector3(u, v, n.z * (faceDist + wallT * 0.5f))
                            : new Vector3(n.x * (faceDist + wallT * 0.5f), v, u);
                        Vector3 scale = zFace
                            ? new Vector3(cellW - 0.025f, cellH - 0.025f, wallT)
                            : new Vector3(wallT, cellH - 0.025f, cellW - 0.025f);

                        bool isWp = (r == 2 && (c == 1 || c == 4));
                        CreatePiece(root, slot, LayerType.Cushion, PieceKind.BubbleWrapSheet, isWp, pos, scale, n, spec.BasePieceHp, spec.PieceWeightKg, spec.BaseScrapValue, 0);
                    }
                }
            }

            // Mặt nóc: 4x4 bọc Hạt Xốp Chống Sốc dày
            int topGrid = 4;
            float tCellX = (hw * 2f) / topGrid;
            float tCellZ = (hd * 2f) / topGrid;
            for (int ix = 0; ix < topGrid; ix++)
            {
                for (int iz = 0; iz < topGrid; iz++)
                {
                    Vector3 pos = new Vector3(-hw + tCellX * (ix + 0.5f), h + wallT * 0.7f, -hd + tCellZ * (iz + 0.5f));
                    CreatePiece(root, slot, LayerType.Cushion, PieceKind.FoamPeanutsPack, (ix + iz) == 3, pos, new Vector3(tCellX - 0.03f, wallT * 1.4f, tCellZ - 0.03f), Vector3.up, spec.BasePieceHp, spec.PieceWeightKg, spec.BaseScrapValue * 1.2f, 0);
                }
            }
        }

        /// <summary>
        /// Tầng 3 (8.8m x 8.8m x 8.2m): 140 mảnh Thùng Gỗ Đóng Đinh (có đầu đinh 3D rút ra!) + Dây Đai Thép Siết + Xốp Cứng.
        /// </summary>
        private void BuildWoodenCrateLayer(Transform root, int slot, float hw, float hd, float h, LayerSpec spec)
        {
            const float wallT = 0.14f;
            Vector3[] normals = { Vector3.back, Vector3.forward, Vector3.left, Vector3.right };
            Material nailMat = ProceduralMaterialLibrary.GetSolid("CrateNailSteel", new Color(0.75f, 0.78f, 0.82f), 0.7f, 0.9f);

            for (int side = 0; side < 4; side++)
            {
                Vector3 n = normals[side];
                bool zFace = (side == 0 || side == 1);
                float faceW = (zFace ? hw : hd) * 2f;
                float faceDist = zFace ? hd : hw;

                // 3 cột x 8 hàng thanh ván gỗ đóng đinh mỗi mặt (96 thanh ván gỗ!)
                int cols = 3;
                int rows = 8;
                float cellW = faceW / cols;
                float plankH = h / rows;

                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        float u = -faceW * 0.5f + cellW * (c + 0.5f);
                        float v = plankH * (r + 0.5f);
                        Vector3 pos = zFace
                            ? new Vector3(u, v, n.z * (faceDist + wallT * 0.5f))
                            : new Vector3(n.x * (faceDist + wallT * 0.5f), v, u);
                        Vector3 scale = zFace
                            ? new Vector3(cellW - 0.03f, plankH - 0.035f, wallT)
                            : new Vector3(wallT, plankH - 0.035f, cellW - 0.03f);

                        PackagePiece plank = CreatePiece(root, slot, LayerType.Hard, PieceKind.WoodPlank, false, pos, scale, n, spec.BasePieceHp, spec.PieceWeightKg, spec.BaseScrapValue, 1);
                        AttachNailHead(plank, zFace ? new Vector3(-0.42f, 0f, n.z * 0.58f) : new Vector3(n.x * 0.58f, 0f, -0.42f), nailMat);
                        AttachNailHead(plank, zFace ? new Vector3(0.42f, 0f, n.z * 0.58f) : new Vector3(n.x * 0.58f, 0f, 0.42f), nailMat);
                    }
                }

                // SubStage 0: 3 vòng Dây Đai Thép Đen (2 đoạn/vòng = 6 đoạn/mặt -> 24 dây đai thép!)
                float[] strapYs = { h * 0.22f, h * 0.50f, h * 0.78f };
                float segW = faceW * 0.5f;
                for (int sy = 0; sy < strapYs.Length; sy++)
                {
                    for (int s = 0; s < 2; s++)
                    {
                        float u = -faceW * 0.5f + segW * (s + 0.5f);
                        Vector3 strapPos = zFace
                            ? new Vector3(u, strapYs[sy], n.z * (faceDist + wallT + 0.032f))
                            : new Vector3(n.x * (faceDist + wallT + 0.032f), strapYs[sy], u);
                        Vector3 strapScale = zFace
                            ? new Vector3(segW - 0.02f, 0.22f, 0.045f)
                            : new Vector3(0.045f, 0.22f, segW - 0.02f);
                        CreatePiece(root, slot, LayerType.Hard, PieceKind.SteelStrap, true, strapPos, strapScale, n, spec.BasePieceHp * 0.75f, spec.PieceWeightKg * 0.6f, spec.BaseScrapValue * 1.3f, 0);
                    }
                }
            }

            // Nóc thùng gỗ 4x3 (xen kẽ ván gỗ và tấm xốp cứng cách nhiệt)
            int tx = 4;
            int tz = 3;
            float cw = (hw * 2f) / tx;
            float cd = (hd * 2f) / tz;
            for (int ix = 0; ix < tx; ix++)
            {
                for (int iz = 0; iz < tz; iz++)
                {
                    Vector3 pos = new Vector3(-hw + cw * (ix + 0.5f), h + wallT * 0.5f, -hd + cd * (iz + 0.5f));
                    PieceKind kind = (ix + iz) % 3 == 0 ? PieceKind.RigidFoamBlock : PieceKind.WoodPlank;
                    CreatePiece(root, slot, LayerType.Hard, kind, false, pos, new Vector3(cw - 0.03f, wallT, cd - 0.03f), Vector3.up, spec.BasePieceHp * (kind == PieceKind.RigidFoamBlock ? 0.65f : 1f), spec.PieceWeightKg, spec.BaseScrapValue * 1.15f, 1);
                }
            }
        }

        /// <summary>
        /// Tầng 4 (7.2m x 7.2m x 6.6m): 116 mảnh Tôn Hàn Công Nghiệp + Màng Niêm Phong Chịu Nhiệt + Bê Tông Mỏng.
        /// </summary>
        private void BuildIndustrialSteelLayer(Transform root, int slot, float hw, float hd, float h, LayerSpec spec)
        {
            const float wallT = 0.14f;
            Vector3[] normals = { Vector3.back, Vector3.forward, Vector3.left, Vector3.right };

            for (int side = 0; side < 4; side++)
            {
                Vector3 n = normals[side];
                bool zFace = (side == 0 || side == 1);
                float faceW = (zFace ? hw : hd) * 2f;
                float faceDist = zFace ? hd : hw;

                // 5 cột x 4 hàng tấm tôn hàn (80 tấm tôn!)
                int cols = 5;
                int rows = 4;
                float cellW = faceW / cols;
                float cellH = h / rows;

                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        float u = -faceW * 0.5f + cellW * (c + 0.5f);
                        float v = cellH * (r + 0.5f);
                        Vector3 pos = zFace
                            ? new Vector3(u, v, n.z * (faceDist + wallT * 0.5f))
                            : new Vector3(n.x * (faceDist + wallT * 0.5f), v, u);
                        Vector3 scale = zFace
                            ? new Vector3(cellW - 0.025f, cellH - 0.025f, wallT)
                            : new Vector3(wallT, cellH - 0.025f, cellW - 0.025f);
                        CreatePiece(root, slot, LayerType.Industrial, PieceKind.WeldedSheetMetal, false, pos, scale, n, spec.BasePieceHp, spec.PieceWeightKg, spec.BaseScrapValue, 1);
                    }
                }

                // SubStage 0: 5 đoạn Màng Niêm Phong Chịu Nhiệt màu cam chạy ngang giữa mặt (20 dải!)
                for (int s = 0; s < 5; s++)
                {
                    float u = -faceW * 0.5f + cellW * (s + 0.5f);
                    Vector3 sealPos = zFace
                        ? new Vector3(u, h * 0.5f, n.z * (faceDist + wallT + 0.032f))
                        : new Vector3(n.x * (faceDist + wallT + 0.032f), h * 0.5f, u);
                    Vector3 sealScale = zFace
                        ? new Vector3(cellW - 0.02f, 0.36f, 0.05f)
                        : new Vector3(0.05f, 0.36f, cellW - 0.02f);
                    CreatePiece(root, slot, LayerType.Industrial, PieceKind.HeatShrinkSeal, true, sealPos, sealScale, n, spec.BasePieceHp * 0.76f, spec.PieceWeightKg * 0.5f, spec.BaseScrapValue * 1.35f, 0);
                }
            }

            // Mặt nóc: 4x4 tấm Bê Tông Mỏng (16 tấm)
            int tg = 4;
            float cx = (hw * 2f) / tg;
            float cz = (hd * 2f) / tg;
            for (int ix = 0; ix < tg; ix++)
            {
                for (int iz = 0; iz < tg; iz++)
                {
                    Vector3 pos = new Vector3(-hw + cx * (ix + 0.5f), h + wallT * 0.5f, -hd + cz * (iz + 0.5f));
                    CreatePiece(root, slot, LayerType.Industrial, PieceKind.ThinConcretePanel, false, pos, new Vector3(cx - 0.03f, wallT, cz - 0.03f), Vector3.up, spec.BasePieceHp, spec.PieceWeightKg * 1.3f, spec.BaseScrapValue * 1.25f, 1);
                }
            }
        }

        /// <summary>
        /// Tầng 5 (5.6m x 5.6m x 4.8m): 73 mảng Giấy Gói Quà Sinh Nhật Cũ & Báo 1987 bọc quanh Hầm Két Sắt Lõi 3.8m!
        /// </summary>
        private void BuildCoreGiftPaperLayer(Transform root, int slot, float hw, float hd, float h, LayerSpec spec)
        {
            const float wallT = 0.07f;
            Vector3[] normals = { Vector3.back, Vector3.forward, Vector3.left, Vector3.right };

            for (int side = 0; side < 4; side++)
            {
                Vector3 n = normals[side];
                bool zFace = (side == 0 || side == 1);
                float faceW = (zFace ? hw : hd) * 2f;
                float faceDist = zFace ? hd : hw;

                int cols = 4;
                int rows = 4;
                float cellW = faceW / cols;
                float cellH = h / rows;

                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        float u = -faceW * 0.5f + cellW * (c + 0.5f);
                        float v = cellH * (r + 0.5f);
                        Vector3 pos = zFace
                            ? new Vector3(u, v, n.z * (faceDist + wallT * 0.5f))
                            : new Vector3(n.x * (faceDist + wallT * 0.5f), v, u);
                        Vector3 scale = zFace
                            ? new Vector3(cellW - 0.02f, cellH - 0.02f, wallT)
                            : new Vector3(wallT, cellH - 0.02f, cellW - 0.02f);

                        PieceKind kind = (side + r + c) % 2 == 0 ? PieceKind.BirthdayGiftWrap : PieceKind.Newspaper1987;
                        bool isWp = (r == 1 && c == 1);
                        CreatePiece(root, slot, LayerType.CoreMystery, kind, isWp, pos, scale, n, spec.BasePieceHp, spec.PieceWeightKg, spec.BaseScrapValue, 0);
                    }
                }
            }

            // Nóc 3x3 giấy gói quà sinh nhật
            int tg = 3;
            float cx = (hw * 2f) / tg;
            float cz = (hd * 2f) / tg;
            for (int ix = 0; ix < tg; ix++)
            {
                for (int iz = 0; iz < tg; iz++)
                {
                    Vector3 pos = new Vector3(-hw + cx * (ix + 0.5f), h + wallT * 0.5f, -hd + cz * (iz + 0.5f));
                    CreatePiece(root, slot, LayerType.CoreMystery, PieceKind.BirthdayGiftWrap, ix == 1 && iz == 1, pos, new Vector3(cx - 0.02f, wallT, cz - 0.02f), Vector3.up, spec.BasePieceHp, spec.PieceWeightKg, spec.BaseScrapValue, 0);
                }
            }
        }

        private PackagePiece CreatePiece(
            Transform parent,
            int slot,
            LayerType layerType,
            PieceKind kind,
            bool isWeakpoint,
            Vector3 localPos,
            Vector3 scale,
            Vector3 outwardNormal,
            float hp,
            float weightKg,
            float baseValue,
            int subStageOrder)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"Piece_S{slot + 1}_{kind}";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = ProceduralMaterialLibrary.GetPieceMaterial(kind, isWeakpoint);

            PackagePiece piece = go.AddComponent<PackagePiece>();
            piece.Setup(this, slot, layerType, kind, isWeakpoint, outwardNormal, hp, weightKg, baseValue, null, subStageOrder);
            RegisterPiece(slot, piece);
            return piece;
        }

        private static void AttachNailHead(PackagePiece plank, Vector3 localOffset, Material nailMat)
        {
            GameObject nail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            nail.name = "NailHead";
            Destroy(nail.GetComponent<Collider>());
            nail.transform.SetParent(plank.transform, false);
            nail.transform.localPosition = localOffset;
            nail.transform.localScale = new Vector3(0.032f, 0.24f, 0.24f);
            nail.GetComponent<MeshRenderer>().sharedMaterial = nailMat;
            plank.RegisterNailVisual(nail.transform);
        }

        private void SpawnFrontWaybill1987()
        {
            LayerSpec outer = GameBalanceConfig.LayerSpecs[0];
            GameObject waybillObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            waybillObj.name = "Waybill_1987";
            waybillObj.transform.position = _baseOrigin + new Vector3(1.2f, 1.65f, -(outer.HalfDepthZ + 0.22f));
            waybillObj.transform.localScale = new Vector3(0.75f, 0.56f, 0.03f);
            waybillObj.GetComponent<MeshRenderer>().sharedMaterial = ProceduralMaterialLibrary.GetSolid(
                "WaybillPaper",
                new Color(0.96f, 0.91f, 0.74f),
                0.15f,
                0f,
                new Color(0.18f, 0.14f, 0.04f)
            );

            MysteryNotePickup note = waybillObj.AddComponent<MysteryNotePickup>();
            note.Initialize(
                "VẬN ĐƠN KHO THANH LÝ — NĂM 1987",
                "NGƯỜI GỬI: [ĐÃ BỊ XÉ RÁCH]\nNGƯỜI NHẬN: Nhân viên trực kho ca đêm\n\nGHI CHÚ ĐẶC BIỆT:\n\"Mở ra. Đừng hỏi nhiều.\"\n\nQUY ĐỊNH CA TRỰC DÀI (2.5 - 3 GIỜ):\n• Bóc sạch 5 tầng bọc khổng lồ cao 11.4m (Màng bọc & Băng dính → Bìa Carton → Xốp Nổ → Thùng Gỗ → Tôn Hàn → Hầm Két Sắt 8 Chốt).\n• Bán phế liệu tại MÁY ÉP (bên trái) để liên tục nâng cấp Đồ Nghề, Giàn Giáo 11m, Sàn Nâng Điện, Băng Chuyền và Đội 4 Robot Dọn Sàn (bên phải hoặc phím [B])!",
                false
            );
        }

        private void SpawnMysteryNoteAtFront(string title, string body, Color tint)
        {
            GameObject noteObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            noteObj.name = "MysteryNotePickup";
            noteObj.transform.position = _baseOrigin + new Vector3(Random.Range(-2.5f, 2.5f), 2.2f, -7.2f);
            noteObj.transform.localScale = new Vector3(0.52f, 0.03f, 0.36f);
            noteObj.GetComponent<MeshRenderer>().sharedMaterial = ProceduralMaterialLibrary.GetSolid(
                $"NoteMat_{tint.r:0.0}{tint.g:0.0}",
                tint,
                0.2f,
                0f,
                tint * 0.28f
            );

            Rigidbody rb = noteObj.AddComponent<Rigidbody>();
            rb.mass = 0.2f;
            rb.linearDamping = 1.5f;
            rb.AddForce(new Vector3(Random.Range(-0.8f, 0.8f), 1.8f, -2.5f), ForceMode.Impulse);

            MysteryNotePickup pickup = noteObj.AddComponent<MysteryNotePickup>();
            pickup.Initialize(title, body, true);
        }
    }
}
