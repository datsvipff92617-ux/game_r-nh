using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UnboxIt
{
    public class PlacedConveyorPiece : MonoBehaviour
    {
        public bool IsRamp;
        public Vector3 EntryPointWorld;
        public Vector3 ExitPointWorld;
        public ConveyorBeltSegment Segment;
    }

    /// <summary>
    /// Hệ thống ĐẶT BĂNG CHUYỀN TỰ DO DO NGƯỜI CHƠI TỰ XÂY DỰNG ([Phím G]):
    /// - [G]: Bật/Tắt chế độ đặt băng chuyền có bóng ma 3D (Ghost Preview) + tự động hít khớp (Auto-Snap) giữa các đoạn!
    /// - [R]: Xoay hướng mũi tên chạy 90° (giữ Shift + R xoay mịn 15°).
    /// - [T]: Đổi giữa Đoạn Bằng Phẳng (Flat) và Đoạn Dốc Nâng Lên (Ramp) để dẫn thẳng hộp/rác rơi vào miệng phễu Máy Ép!
    /// - [Chuột Trái]: Đặt đoạn băng chuyền | [Chuột Phải]: Tháo gỡ & thu hồi lại đoạn đang nhắm (miễn phí!).
    /// </summary>
    public class PlayerConveyorBuilder : MonoBehaviour
    {
        public int Level { get; private set; }
        public bool IsBuildModeActive { get; private set; }
        public bool IsRampMode { get; private set; }
        public int MaxSegments => GameBalanceConfig.ConveyorQuotaByLevel[Mathf.Clamp(Level, 0, GameBalanceConfig.ConveyorQuotaByLevel.Length - 1)];
        public int PlacedCount => _placedPieces.Count;
        public int RemainingSegments => Mathf.Max(0, MaxSegments - _placedPieces.Count);

        private const float FlatLength = 2.80f;
        private const float RampLength = 3.20f;
        private const float BeltWidth = 1.56f;
        private const float RampAngleDeg = 27f;
        private const float SnapDistance = 1.65f;
        private const float BuildReach = 14.0f;

        private readonly List<PlacedConveyorPiece> _placedPieces = new List<PlacedConveyorPiece>(48);
        private Material _animatedBeltMat;
        private Material _railMat;
        private Material _ghostValidMat;
        private Material _ghostInvalidMat;
        private GameObject _ghostRoot;
        private MeshRenderer[] _ghostRenderers;
        private float _uvOffset;
        private float _buildYawDeg;
        private Vector3 _currentPreviewPos;
        private Quaternion _currentPreviewRot;
        private bool _currentPlacementValid;

        public void Initialize()
        {
            _animatedBeltMat = ProceduralMaterialLibrary.GetConveyorBeltMaterial();
            _railMat = ProceduralMaterialLibrary.GetHazardStripeMaterial();
            _ghostValidMat = ProceduralMaterialLibrary.GetXRayOverlayMaterial(false, false);
            _ghostInvalidMat = ProceduralMaterialLibrary.GetXRayOverlayMaterial(true, false);
            BuildGhostPreview();
        }

        public void SetUpgradeLevel(int level)
        {
            Level = Mathf.Clamp(level, 0, GameBalanceConfig.ConveyorQuotaByLevel.Length - 1);
            float speed = GameBalanceConfig.PlaceableConveyorSpeedByLevel[Level];
            for (int i = 0; i < _placedPieces.Count; i++)
            {
                if (_placedPieces[i] != null && _placedPieces[i].Segment != null)
                {
                    _placedPieces[i].Segment.SetSpeed(speed);
                }
            }
        }

        public void ClearAllPlacedConveyors()
        {
            ExitBuildMode();
            for (int i = 0; i < _placedPieces.Count; i++)
            {
                if (_placedPieces[i] != null) Destroy(_placedPieces[i].gameObject);
            }
            _placedPieces.Clear();
        }

        public void ToggleBuildMode()
        {
            if (IsBuildModeActive)
            {
                ExitBuildMode();
                return;
            }

            if (Level <= 0)
            {
                UnboxItEvents.RaiseToast("Chưa mở khóa Băng Chuyền Tự Đặt! Mua 'Băng Chuyền Tự Đặt [Phím G]' tại Cửa Hàng [B] (hoặc mở nhanh trong [F1]).", new Color(1f, 0.78f, 0.30f));
                return;
            }

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null)
            {
                gm.PeelMinigame?.ForceExitForHazard();
                gm.PlayerTools?.ForceReleaseCarried();
            }

            IsBuildModeActive = true;
            RebuildGhostShape();
            if (_ghostRoot != null) _ghostRoot.SetActive(true);
            UnboxItEvents.RaiseToast($"CHẾ ĐỘ ĐẶT BĂNG CHUYỀN ({RemainingSegments}/{MaxSegments} đoạn): [LMB] Đặt | [R] Xoay | [T] Bằng/Dốc | [RMB] Tháo | [G] Thoát", new Color(0.42f, 0.96f, 1f));
        }

        public void ExitBuildMode()
        {
            if (!IsBuildModeActive) return;
            IsBuildModeActive = false;
            if (_ghostRoot != null) _ghostRoot.SetActive(false);
        }

        public string GetBuildModePrompt()
        {
            string kind = IsRampMode ? "ĐOẠN DỐC LÊN (Vào Phễu)" : "ĐOẠN BẰNG PHẲNG";
            return $"[ĐẶT BĂNG CHUYỀN — {kind} | Còn: {RemainingSegments}/{MaxSegments}]  [LMB] Đặt | [R] Xoay | [T] Đổi Dốc | [RMB] Tháo đoạn | [G] Thoát";
        }

        /// <summary>
        /// Cung cấp điểm nạp băng chuyền gần biển 120K hộp nhất để Robot Bốc Vác tự thả hộp lên băng chuyền bạn đã xây!
        /// </summary>
        public bool TryGetNearestBeltEntryForRobot(Vector3 fromPos, out Vector3 dropPos)
        {
            dropPos = Vector3.zero;
            float bestScore = float.MaxValue;
            bool found = false;

            for (int i = 0; i < _placedPieces.Count; i++)
            {
                PlacedConveyorPiece p = _placedPieces[i];
                if (p == null || p.IsRamp) continue;
                float distToSea = Mathf.Abs(p.EntryPointWorld.z - GameBalanceConfig.MegaSeaStartZ);
                float distToBot = Vector3.Distance(p.EntryPointWorld, fromPos);
                float score = distToSea * 0.6f + distToBot * 0.4f;
                if (score < bestScore)
                {
                    bestScore = score;
                    dropPos = p.EntryPointWorld + Vector3.up * 0.65f;
                    found = true;
                }
            }
            return found;
        }

        private void Update()
        {
            // Chạy hoạt ảnh mũi tên vàng trượt dọc băng chuyền (texture chevron chạy theo trục X)
            if (Level > 0 && _animatedBeltMat != null && _placedPieces.Count > 0)
            {
                float speed = GameBalanceConfig.PlaceableConveyorSpeedByLevel[Level];
                _uvOffset = Mathf.Repeat(_uvOffset - speed * 0.42f * Time.deltaTime, 1f);
                _animatedBeltMat.SetTextureOffset("_BaseMap", new Vector2(_uvOffset, 0f));
            }

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null || gm.Phase != GamePhase.Playing) return;
            if (gm.IsAnyModalOpen() || (gm.PeelMinigame != null && gm.PeelMinigame.IsActive)) return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.gKey.wasPressedThisFrame)
            {
                ToggleBuildMode();
                return;
            }

            if (!IsBuildModeActive) return;

            if (gm.PlayerFps == null || !gm.PlayerFps.InputEnabled) return;

            Mouse mouse = Mouse.current;

            if (kb != null && kb.rKey.wasPressedThisFrame)
            {
                float step = kb.leftShiftKey.isPressed ? 15f : 90f;
                _buildYawDeg = Mathf.Repeat(_buildYawDeg + step, 360f);
                ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.SafeDialClick, 0.5f, 1.1f, 1.2f);
            }

            if (kb != null && kb.tKey.wasPressedThisFrame)
            {
                IsRampMode = !IsRampMode;
                RebuildGhostShape();
                ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.SafeDialClick, 0.55f, 0.92f, 1.05f);
            }

            UpdateGhostPlacement(gm.PlayerFps.PlayerCamera);

            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                TryPlaceCurrentSegment();
            }
            else if (mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                TryRemoveTargetedSegment(gm.PlayerFps.PlayerCamera);
            }
        }

        private void UpdateGhostPlacement(Camera cam)
        {
            if (cam == null || _ghostRoot == null) return;

            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            Plane floorPlane = new Plane(Vector3.up, Vector3.zero);
            Vector3 hitPoint;

            if (floorPlane.Raycast(ray, out float enter) && enter > 0.5f && enter <= BuildReach)
            {
                hitPoint = ray.GetPoint(enter);
            }
            else
            {
                hitPoint = cam.transform.position + cam.transform.forward * 5.0f;
                hitPoint.y = 0f;
            }

            // Làm tròn lưới nhẹ 0.5m để đặt thẳng hàng cực đẹp
            hitPoint.x = Mathf.Round(hitPoint.x * 2f) * 0.5f;
            hitPoint.z = Mathf.Round(hitPoint.z * 2f) * 0.5f;
            hitPoint.y = 0f;

            Quaternion yawRot = Quaternion.Euler(0f, _buildYawDeg, 0f);
            Vector3 fwd = yawRot * Vector3.forward;
            float len = IsRampMode ? RampLength : FlatLength;

            // AUTO-SNAP mượt mà vào đầu ra của đoạn băng chuyền đã đặt gần nhất!
            for (int i = 0; i < _placedPieces.Count; i++)
            {
                PlacedConveyorPiece existing = _placedPieces[i];
                if (existing == null) continue;
                float dist = Vector2.Distance(new Vector2(hitPoint.x, hitPoint.z), new Vector2(existing.ExitPointWorld.x, existing.ExitPointWorld.z));
                if (dist <= SnapDistance)
                {
                    float halfRun = IsRampMode ? (Mathf.Cos(RampAngleDeg * Mathf.Deg2Rad) * len * 0.5f) : (len * 0.5f);
                    hitPoint = new Vector3(existing.ExitPointWorld.x, 0f, existing.ExitPointWorld.z) + fwd * halfRun;
                    break;
                }
            }

            float centerY = IsRampMode ? (Mathf.Sin(RampAngleDeg * Mathf.Deg2Rad) * len * 0.5f + 0.14f) : 0.12f;
            _currentPreviewPos = new Vector3(hitPoint.x, centerY, hitPoint.z);
            _currentPreviewRot = IsRampMode
                ? (yawRot * Quaternion.Euler(-RampAngleDeg, 0f, 0f))
                : yawRot;

            bool insideWarehouse = hitPoint.x > -GameBalanceConfig.WarehouseHalfWidth + 1.5f
                && hitPoint.x < GameBalanceConfig.WarehouseHalfWidth - 1.5f
                && hitPoint.z > GameBalanceConfig.WarehouseMinZ + 1.5f
                && hitPoint.z < GameBalanceConfig.WarehouseMaxZ - 1.5f;

            _currentPlacementValid = insideWarehouse && RemainingSegments > 0;

            _ghostRoot.transform.SetPositionAndRotation(_currentPreviewPos, _currentPreviewRot);
            Material ghostMat = _currentPlacementValid ? _ghostValidMat : _ghostInvalidMat;
            if (_ghostRenderers != null)
            {
                for (int i = 0; i < _ghostRenderers.Length; i++)
                {
                    if (_ghostRenderers[i] != null) _ghostRenderers[i].sharedMaterial = ghostMat;
                }
            }
        }

        private void TryPlaceCurrentSegment()
        {
            if (RemainingSegments <= 0)
            {
                UnboxItEvents.RaiseToast($"Đã dùng hết {MaxSegments} đoạn Băng Chuyền! Bấm [Chuột Phải] tháo bớt đoạn cũ hoặc nâng cấp tại Cửa Hàng [B].", new Color(1f, 0.55f, 0.28f));
                return;
            }
            if (!_currentPlacementValid) return;

            float len = IsRampMode ? RampLength : FlatLength;
            GameObject pieceObj = new GameObject($"PlacedConveyor_{_placedPieces.Count}_{(IsRampMode ? "Ramp" : "Flat")}");
            pieceObj.transform.SetParent(transform, false);
            pieceObj.transform.SetPositionAndRotation(_currentPreviewPos, _currentPreviewRot);

            PlacedConveyorPiece piece = pieceObj.AddComponent<PlacedConveyorPiece>();
            piece.IsRamp = IsRampMode;

            // Khung băng chuyền & bề mặt chạy hướng theo trục +Z của đoạn băng chuyền!
            GameObject beltDeck = ProceduralMeshFactory.CreateBeveledBox("BeltDeck", Vector3.zero, new Vector3(BeltWidth, 0.18f, len), _animatedBeltMat, pieceObj.transform, true);
            // Xoay UV bề mặt băng chuyền (Texture chevron mặc định chạy theo X nên xoay 90° quanh Y trên 1 lớp phủ mỏng)
            GameObject beltSurface = ProceduralMeshFactory.CreateBeveledBox("BeltChevronSurface", new Vector3(0f, 0.098f, 0f), new Vector3(len * 0.98f, 0.015f, BeltWidth * 0.86f), _animatedBeltMat, pieceObj.transform);
            beltSurface.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // Hai thanh chắn ray hai bên (có collider mỏng giúp hộp bám thẳng tuyến không rơi khỏi băng chuyền!)
            ProceduralMeshFactory.CreateBeveledBox("RailLeft", new Vector3(-BeltWidth * 0.48f, 0.16f, 0f), new Vector3(0.09f, 0.24f, len), _railMat, pieceObj.transform, true);
            ProceduralMeshFactory.CreateBeveledBox("RailRight", new Vector3(BeltWidth * 0.48f, 0.16f, 0f), new Vector3(0.09f, 0.24f, len), _railMat, pieceObj.transform, true);

            // Chân chống thép cho đoạn dốc
            if (IsRampMode)
            {
                Material steel = ProceduralMaterialLibrary.GetSolid("BenchSteelFrame", new Color(0.16f, 0.19f, 0.24f), 0.52f, 0.78f);
                Vector3 highEndWorld = pieceObj.transform.TransformPoint(new Vector3(0f, -0.1f, len * 0.42f));
                float legH = Mathf.Max(0.2f, highEndWorld.y);
                GameObject legs = new GameObject("RampLegs");
                legs.transform.SetParent(pieceObj.transform, false);
                legs.transform.position = new Vector3(highEndWorld.x, legH * 0.5f, highEndWorld.z);
                legs.transform.rotation = Quaternion.Euler(0f, _buildYawDeg, 0f);
                ProceduralMeshFactory.CreateBeveledBox("LegL", new Vector3(-BeltWidth * 0.42f, 0f, 0f), new Vector3(0.12f, legH, 0.12f), steel, legs.transform);
                ProceduralMeshFactory.CreateBeveledBox("LegR", new Vector3(BeltWidth * 0.42f, 0f, 0f), new Vector3(0.12f, legH, 0.12f), steel, legs.transform);
            }

            // Vùng lực kéo trigger phía trên băng chuyền
            GameObject zoneObj = new GameObject("BeltForceZone");
            zoneObj.transform.SetParent(pieceObj.transform, false);
            zoneObj.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            BoxCollider trig = zoneObj.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.size = new Vector3(BeltWidth * 0.92f, 1.25f, len * 1.02f);

            ConveyorBeltSegment seg = zoneObj.AddComponent<ConveyorBeltSegment>();
            seg.OwnerPiece = piece;
            Vector3 pushDir = pieceObj.transform.forward;
            seg.Initialize(pushDir, pieceObj.transform.right, IsRampMode);
            seg.SetSpeed(GameBalanceConfig.PlaceableConveyorSpeedByLevel[Level]);
            piece.Segment = seg;

            piece.EntryPointWorld = pieceObj.transform.TransformPoint(new Vector3(0f, 0f, -len * 0.5f));
            piece.ExitPointWorld = pieceObj.transform.TransformPoint(new Vector3(0f, 0f, len * 0.5f));
            _placedPieces.Add(piece);

            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ScrapDrop, _currentPreviewPos, 0.72f, 0.95f, 1.08f);
        }

        private void TryRemoveTargetedSegment(Camera cam)
        {
            if (cam == null) return;
            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, BuildReach, ~0, QueryTriggerInteraction.Collide))
            {
                PlacedConveyorPiece piece = hit.collider.GetComponentInParent<PlacedConveyorPiece>();
                if (piece != null)
                {
                    _placedPieces.Remove(piece);
                    Destroy(piece.gameObject);
                    ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.ScrapPickup, 0.65f, 0.85f, 0.95f);
                    UnboxItEvents.RaiseToast($"Đã tháo đoạn băng chuyền! (Còn lại: {RemainingSegments}/{MaxSegments} đoạn)", new Color(0.75f, 0.94f, 1f));
                }
            }
        }

        private void BuildGhostPreview()
        {
            _ghostRoot = new GameObject("ConveyorGhostPreview");
            _ghostRoot.transform.SetParent(transform, false);
            RebuildGhostShape();
            _ghostRoot.SetActive(false);
        }

        private void RebuildGhostShape()
        {
            if (_ghostRoot == null) return;
            for (int i = _ghostRoot.transform.childCount - 1; i >= 0; i--)
            {
                Destroy(_ghostRoot.transform.GetChild(i).gameObject);
            }

            float len = IsRampMode ? RampLength : FlatLength;
            ProceduralMeshFactory.CreateBeveledBox("GhostDeck", Vector3.zero, new Vector3(BeltWidth, 0.18f, len), _ghostValidMat, _ghostRoot.transform);
            ProceduralMeshFactory.CreateBeveledBox("GhostRailL", new Vector3(-BeltWidth * 0.48f, 0.16f, 0f), new Vector3(0.09f, 0.24f, len), _ghostValidMat, _ghostRoot.transform);
            ProceduralMeshFactory.CreateBeveledBox("GhostRailR", new Vector3(BeltWidth * 0.48f, 0.16f, 0f), new Vector3(0.09f, 0.24f, len), _ghostValidMat, _ghostRoot.transform);
            // Mũi tên hướng chạy lớn nổi rõ trên bóng ma để nhìn phát biết ngay chiều đẩy!
            ProceduralMeshFactory.CreateBeveledBox("GhostArrowShaft", new Vector3(0f, 0.20f, -0.25f), new Vector3(0.24f, 0.08f, len * 0.45f), _ghostValidMat, _ghostRoot.transform);
            GameObject tipL = ProceduralMeshFactory.CreateBeveledBox("GhostArrowTipL", new Vector3(-0.22f, 0.20f, len * 0.18f), new Vector3(0.18f, 0.08f, 0.62f), _ghostValidMat, _ghostRoot.transform);
            tipL.transform.localRotation = Quaternion.Euler(0f, 40f, 0f);
            GameObject tipR = ProceduralMeshFactory.CreateBeveledBox("GhostArrowTipR", new Vector3(0.22f, 0.20f, len * 0.18f), new Vector3(0.18f, 0.08f, 0.62f), _ghostValidMat, _ghostRoot.transform);
            tipR.transform.localRotation = Quaternion.Euler(0f, -40f, 0f);

            _ghostRenderers = _ghostRoot.GetComponentsInChildren<MeshRenderer>(true);
        }
    }
}
