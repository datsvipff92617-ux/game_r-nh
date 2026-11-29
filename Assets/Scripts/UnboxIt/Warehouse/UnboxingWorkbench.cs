using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Bàn Kiểm Kê & Khui Thùng Hàng Công Nghiệp (KHÔNG có đèn thừa trên bàn):
    /// - Cơ chế KÉO VÀO LÀ MỞ LUÔN (Auto-Dock): Khi đang cầm/kéo hộp chưa mở [Chuột Phải] và đưa lại gần mặt bàn,
    ///   bàn tự động hít hộp vào chính giữa & bật ngay màn hình mở hộp mà không cần bấm thêm nút!
    /// - Nếu ném hộp chưa mở rơi đúng mặt bàn (lúc đứng gần bàn) cũng tự đón & mở ngay.
    /// </summary>
    public class UnboxingWorkbench : MonoBehaviour, IInteractable
    {
        public UnboxingCrate MountedCrate { get; private set; }
        public Vector3 MountSurfacePoint => transform.position + new Vector3(0f, TableHeight + 0.04f, 0f);
        public bool HasCrate => MountedCrate != null && !MountedCrate.IsDestroyedOrConsumed;

        private const float TableHeight = 0.84f;
        private const float AutoDockHorizontalRadius = 1.90f;
        private const float AutoDockCooldownSeconds = 0.75f;

        private TextMesh _statusSign;
        private GameObject _dockGuideFrame;
        private float _reDockCooldown;

        public void BuildWorkbench(Vector3 worldPos)
        {
            transform.position = worldPos;

            Material steelFrame = ProceduralMaterialLibrary.GetSolid("BenchSteelFrame", new Color(0.16f, 0.19f, 0.24f), 0.52f, 0.78f);
            Material woodTop = ProceduralMaterialLibrary.GetSolid("BenchWoodTop", new Color(0.48f, 0.34f, 0.20f), 0.28f, 0.05f);
            Material cuttingMatGreen = ProceduralMaterialLibrary.GetSolid("CuttingMatGreen", new Color(0.11f, 0.34f, 0.26f), 0.22f, 0.05f);
            Material hazard = ProceduralMaterialLibrary.GetHazardStripeMaterial();
            Material chrome = ProceduralMaterialLibrary.GetSolid("ToolChromeSteel", new Color(0.84f, 0.88f, 0.92f), 0.85f, 0.94f);
            Material dockCyan = ProceduralMaterialLibrary.GetSolid("BenchDockCyan", new Color(0.28f, 0.96f, 1.0f), 0.9f, 0f, new Color(0.25f, 1.35f, 1.55f));

            // 4 chân thép công nghiệp + kệ đáy (KHÔNG gắn đèn hay nguồn sáng trên bàn!)
            float legX = 1.24f;
            float legZ = 0.66f;
            ProceduralMeshFactory.CreateBeveledBox("LegFL", new Vector3(-legX, TableHeight * 0.46f, -legZ), new Vector3(0.12f, TableHeight * 0.92f, 0.12f), steelFrame, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("LegFR", new Vector3(legX, TableHeight * 0.46f, -legZ), new Vector3(0.12f, TableHeight * 0.92f, 0.12f), steelFrame, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("LegBL", new Vector3(-legX, TableHeight * 0.46f, legZ), new Vector3(0.12f, TableHeight * 0.92f, 0.12f), steelFrame, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("LegBR", new Vector3(legX, TableHeight * 0.46f, legZ), new Vector3(0.12f, TableHeight * 0.92f, 0.12f), steelFrame, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("BottomShelf", new Vector3(0f, 0.24f, 0f), new Vector3(2.45f, 0.08f, 1.28f), steelFrame, transform, true);

            // Mặt bàn gỗ vững chắc + Tấm thảm cắt rọc màu xanh lá (đủ rộng cho hộp cỡ lớn 0.92-0.96m)
            ProceduralMeshFactory.CreateBeveledBox("TableTopWood", new Vector3(0f, TableHeight - 0.04f, 0f), new Vector3(2.80f, 0.10f, 1.62f), woodTop, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("CuttingMat", new Vector3(0f, TableHeight + 0.015f, 0f), new Vector3(1.85f, 0.025f, 1.34f), cuttingMatGreen, transform);
            ProceduralMeshFactory.CreateBeveledBox("FrontEdgeGuard", new Vector3(0f, TableHeight - 0.04f, -0.83f), new Vector3(2.80f, 0.11f, 0.06f), hazard, transform);

            // Gờ cữ định vị giữ hộp vuông vắn ngay giữa bàn
            ProceduralMeshFactory.CreateBeveledBox("GuideBack", new Vector3(0f, TableHeight + 0.045f, 0.62f), new Vector3(1.28f, 0.05f, 0.05f), chrome, transform);
            ProceduralMeshFactory.CreateBeveledBox("GuideLeft", new Vector3(-0.78f, TableHeight + 0.045f, 0f), new Vector3(0.05f, 0.05f, 1.02f), chrome, transform);
            ProceduralMeshFactory.CreateBeveledBox("GuideRight", new Vector3(0.78f, TableHeight + 0.045f, 0f), new Vector3(0.05f, 0.05f, 1.02f), chrome, transform);

            // Khung dẫn hướng mảnh trên thảm cắt — chỉ hiện lên khi bạn đang cầm hộp chưa mở kéo lại gần bàn!
            _dockGuideFrame = new GameObject("AutoDockGuideFrame");
            _dockGuideFrame.transform.SetParent(transform, false);
            _dockGuideFrame.transform.localPosition = new Vector3(0f, TableHeight + 0.036f, 0f);
            ProceduralMeshFactory.CreateBeveledBox("DockBarF", new Vector3(0f, 0f, -0.52f), new Vector3(1.06f, 0.018f, 0.035f), dockCyan, _dockGuideFrame.transform);
            ProceduralMeshFactory.CreateBeveledBox("DockBarB", new Vector3(0f, 0f, 0.52f), new Vector3(1.06f, 0.018f, 0.035f), dockCyan, _dockGuideFrame.transform);
            ProceduralMeshFactory.CreateBeveledBox("DockBarL", new Vector3(-0.52f, 0f, 0f), new Vector3(0.035f, 0.018f, 1.06f), dockCyan, _dockGuideFrame.transform);
            ProceduralMeshFactory.CreateBeveledBox("DockBarR", new Vector3(0.52f, 0f, 0f), new Vector3(0.035f, 0.018f, 1.06f), dockCyan, _dockGuideFrame.transform);
            _dockGuideFrame.SetActive(false);

            // Cảm biến đón hộp nếu người chơi ném hộp chưa mở rơi thẳng lên mặt bàn
            GameObject sensorObj = new GameObject("WorkbenchAutoCatchSensor");
            sensorObj.transform.SetParent(transform, false);
            sensorObj.transform.localPosition = new Vector3(0f, TableHeight + 0.45f, 0f);
            BoxCollider trigger = sensorObj.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(2.35f, 0.95f, 1.45f);
            WorkbenchDropCatcher catcher = sensorObj.AddComponent<WorkbenchDropCatcher>();
            catcher.Workbench = this;

            GameObject sign = new GameObject("WorkbenchSign");
            sign.transform.SetParent(transform, false);
            sign.transform.localPosition = new Vector3(0f, TableHeight + 1.25f, 0.72f);
            _statusSign = sign.AddComponent<TextMesh>();
            _statusSign.fontSize = 30;
            _statusSign.characterSize = 0.056f;
            _statusSign.anchor = TextAnchor.MiddleCenter;
            _statusSign.alignment = TextAlignment.Center;
            _statusSign.color = new Color(0.86f, 0.96f, 0.90f);
            RefreshSign();
        }

        private void Update()
        {
            if (_reDockCooldown > 0f) _reDockCooldown -= Time.deltaTime;

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null || gm.Phase != GamePhase.Playing || gm.PlayerTools == null) return;
            if (gm.PeelMinigame != null && gm.PeelMinigame.IsActive)
            {
                if (_dockGuideFrame != null && _dockGuideFrame.activeSelf) _dockGuideFrame.SetActive(false);
                return;
            }

            UnboxingCrate carried = gm.PlayerTools.CarriedCrate;
            bool carryingUnopened = carried != null && !carried.IsDestroyedOrConsumed && !carried.IsFlapsOpen && !carried.IsBombArmed;
            bool canAcceptNew = !HasCrate || MountedCrate.IsEmptyReadyToDiscard;

            if (_dockGuideFrame != null)
            {
                bool showGuide = carryingUnopened && canAcceptNew;
                if (_dockGuideFrame.activeSelf != showGuide) _dockGuideFrame.SetActive(showGuide);
                if (showGuide)
                {
                    float pulse = 1.0f + Mathf.Sin(Time.time * 6.0f) * 0.035f;
                    _dockGuideFrame.transform.localScale = new Vector3(pulse, 1f, pulse);
                }
            }

            // CƠ CHẾ KÉO VÀO BÀN LÀ MỞ HỘP NGAY LẬP TỨC (không cần ngắm bấm [E] rườm rà!)
            if (carryingUnopened && canAcceptNew && _reDockCooldown <= 0f)
            {
                Vector3 cratePos = carried.transform.position;
                Vector3 surf = MountSurfacePoint;
                float horizDist = Vector2.Distance(new Vector2(cratePos.x, cratePos.z), new Vector2(surf.x, surf.z));
                if (horizDist <= AutoDockHorizontalRadius && cratePos.y >= 0.25f && cratePos.y <= 2.65f)
                {
                    gm.PlayerTools.TryPlaceCarriedCrateOnWorkbench(this);
                }
            }
        }

        public void NotifyCrateEnteredDropZone(UnboxingCrate crate)
        {
            if (crate == null || crate.IsDestroyedOrConsumed || crate.IsFlapsOpen || crate.IsBombArmed || crate.IsMountedOnWorkbench) return;
            if (_reDockCooldown > 0f) return;

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null || gm.Phase != GamePhase.Playing) return;
            if (gm.PeelMinigame != null && gm.PeelMinigame.IsActive) return;

            // Chỉ tự động mở khi người chơi đứng ở khu vực gần bàn (< 6.0m) để tránh hộp rơi xa kéo camera đột ngột!
            if (gm.PlayerFps != null && Vector3.Distance(gm.PlayerFps.transform.position, transform.position) > 6.0f) return;

            if (gm.PlayerTools != null && gm.PlayerTools.CarriedCrate == crate)
            {
                gm.PlayerTools.TryPlaceCarriedCrateOnWorkbench(this);
            }
            else if (!HasCrate || MountedCrate.IsEmptyReadyToDiscard)
            {
                TryMountCrate(crate);
            }
        }

        public void StartRedockCooldown()
        {
            _reDockCooldown = AutoDockCooldownSeconds;
        }

        public bool TryMountCrate(UnboxingCrate crate)
        {
            if (crate == null || crate.IsDestroyedOrConsumed) return false;

            if (HasCrate)
            {
                if (MountedCrate.IsEmptyReadyToDiscard)
                {
                    TossMountedCrateAside(false);
                }
                else
                {
                    UnboxItEvents.RaiseToast("Bàn khui đang có hộp chưa mở xong! Hãy bóc/lấy đồ hoặc nhấn [E] vứt hộp cũ trước.", new Color(1f, 0.80f, 0.32f));
                    return false;
                }
            }

            MountedCrate = crate;
            Vector3 targetPos = MountSurfacePoint + new Vector3(0f, crate.BoxSize.y * 0.5f, 0f);
            crate.MountOnWorkbench(this, targetPos, Quaternion.identity);
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ScrapDrop, targetPos, 0.65f, 0.95f, 1.08f);
            RefreshSign();

            // Vào thẳng chế độ mở hộp cận cảnh ngay lập tức!
            if (!crate.IsFlapsOpen)
            {
                UnboxItGameManager.Instance?.PeelMinigame?.EnterMinigame(this, crate);
            }
            return true;
        }

        public void ReleaseCrate(UnboxingCrate crate)
        {
            if (MountedCrate == crate)
            {
                MountedCrate = null;
                RefreshSign();
            }
        }

        public void TossMountedCrateAside(bool towardCompactor)
        {
            if (!HasCrate) return;
            UnboxingCrate crate = MountedCrate;
            MountedCrate = null;

            Vector3 tossDir = towardCompactor
                ? (GameBalanceConfig.CompactorPosition - transform.position).normalized + Vector3.up * 0.52f
                : (Vector3.left * 0.85f + Vector3.back * 0.25f + Vector3.up * 0.42f);

            float speed = towardCompactor ? 14.5f : 6.8f;
            crate.DetachFromWorkbench(tossDir.normalized * speed);
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ScrapDrop, transform.position, 0.75f, 1.05f, 1.18f);
            RefreshSign();
        }

        public void RefreshSign()
        {
            if (_statusSign == null) return;
            if (!HasCrate)
            {
                _statusSign.text = "BÀN KHUI HÀNG TỰ ĐỘNG\nGiữ [Chuột Trái] cầm hộp kéo lại đây → TỰ ĐỘNG ĐẶT & MỞ LUÔN!";
            }
            else if (!MountedCrate.IsFlapsOpen)
            {
                _statusSign.text = "BÀN KHUI HÀNG — ĐANG CÓ THÙNG\n[E] Mở cận cảnh | Đổi công cụ [1..7] ngay trên bàn!";
            }
            else if (!MountedCrate.IsEmptyReadyToDiscard)
            {
                _statusSign.text = "NẮP ĐÃ MỞ! Kiểm tra bên trong hộp\n[E] Lấy đồ bên trong  |  Cẩn thận bẫy!";
            }
            else
            {
                _statusSign.text = "HỘP RỖNG — ĐÃ LẤY HẾT ĐỒ\nKéo hộp mới vào bàn để tự đẩy vỏ cũ ra, hoặc [Chuột Phải] ném Máy Ép!";
            }
        }

        public string GetInteractionPrompt()
        {
            if (!HasCrate) return "Bàn Khui Hàng — Cầm hộp [Chuột Phải] kéo thẳng vào đây để TỰ ĐỘNG MỞ LUÔN!";
            if (MountedCrate.IsEmptyReadyToDiscard) return "[E] Vứt vỏ hộp rỗng sang 1 bên (hoặc kéo hộp mới thẳng vào bàn!)";
            return "[E] Vào chế độ mở hộp trên Bàn Khui (hỗ trợ đổi công cụ [1..7] trực tiếp)";
        }

        public bool CanInteract() => true;

        public void OnInteract(GameObject interactor)
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null && gm.PlayerTools != null && gm.PlayerTools.TryPlaceCarriedCrateOnWorkbench(this))
            {
                return;
            }

            if (HasCrate && !MountedCrate.IsFlapsOpen)
            {
                gm?.PeelMinigame?.EnterMinigame(this, MountedCrate);
            }
            else if (HasCrate && MountedCrate.IsEmptyReadyToDiscard)
            {
                TossMountedCrateAside(false);
            }
            else if (!HasCrate)
            {
                UnboxItEvents.RaiseToast("Chỉ cần bấm [Chuột Phải] cầm hộp rồi kéo lại gần mặt Bàn Khui là tự động mở luôn!", new Color(0.85f, 0.95f, 1f));
            }
        }
    }

    public class WorkbenchDropCatcher : MonoBehaviour
    {
        public UnboxingWorkbench Workbench;

        private void OnTriggerEnter(Collider other)
        {
            if (Workbench == null || other == null) return;
            UnboxingCrate crate = other.GetComponentInParent<UnboxingCrate>();
            if (crate != null)
            {
                Workbench.NotifyCrateEnteredDropZone(crate);
            }
        }
    }
}
