using System.Collections.Generic;
using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Nhánh B: Robot Dọn Sàn Tự Động có chức năng rõ ràng:
    /// Tự chạy khắp sàn kho, quét chổi & bắn tia hút màu xanh gom phế liệu chất lên thùng xe, rồi chở thẳng đổ vào Máy Ép để tự động sinh tiền liên tục!
    /// </summary>
    public class FloorCleanerRobot : MonoBehaviour
    {
        private enum RobotState { SeekingScrap, ReturningToCompactor, DumpingIntoHopper }

        private ScrapCompactor _compactor;
        private int _level;
        private int _robotIndex;
        private RobotState _state = RobotState.SeekingScrap;
        private ScrapItem _targetScrap;

        private int _carriedCount;
        private float _carriedKg;
        private float _carriedCash;
        private float _dumpTimer;

        private Transform _beaconTransform;
        private Transform _brushLeft;
        private Transform _brushRight;
        private Transform _binPivot;
        private readonly List<Transform> _wheels = new List<Transform>();
        private readonly List<GameObject> _binScrapVisuals = new List<GameObject>();
        private Transform _suctionBeam;
        private TextMesh _statusLabel;

        private float MoveSpeed => GameBalanceConfig.RobotMoveSpeedByLevel[Mathf.Clamp(_level, 0, GameBalanceConfig.RobotMoveSpeedByLevel.Length - 1)];
        private int CarryCap => GameBalanceConfig.RobotCarryCapByLevel[Mathf.Clamp(_level, 0, GameBalanceConfig.RobotCarryCapByLevel.Length - 1)];

        public void Initialize(ScrapCompactor compactor, int level, Vector3 startPos, int robotIndex = 1)
        {
            _compactor = compactor;
            _level = Mathf.Max(1, level);
            _robotIndex = robotIndex;
            transform.position = startPos;

            Material bodyYellow = ProceduralMaterialLibrary.GetSolid("RobotYellow", new Color(0.96f, 0.74f, 0.14f), 0.45f, 0.35f);
            Material darkMetal = ProceduralMaterialLibrary.GetSolid("RobotDark", new Color(0.14f, 0.16f, 0.20f), 0.25f, 0.55f);
            Material brushOrange = ProceduralMaterialLibrary.GetSolid("RobotBrush", new Color(0.95f, 0.42f, 0.10f), 0.3f);
            Material beaconCyan = ProceduralMaterialLibrary.GetSolid("RobotBeacon", new Color(0.2f, 0.90f, 1f), 0.6f, 0f, new Color(0.25f, 1.25f, 1.6f));
            Material scrapPreviewMat = ProceduralMaterialLibrary.GetSolid("RobotScrapStack", new Color(0.68f, 0.50f, 0.32f), 0.2f);

            // Thân xe robot công nghiệp
            MakePart(PrimitiveType.Cube, "Chassis", new Vector3(0f, 0.26f, 0f), new Vector3(0.92f, 0.26f, 1.15f), bodyYellow, transform);
            MakePart(PrimitiveType.Cube, "FrontBumper", new Vector3(0f, 0.18f, 0.62f), new Vector3(0.98f, 0.14f, 0.14f), darkMetal, transform);

            // 4 bánh xe quay thật
            Vector3[] wheelOff =
            {
                new Vector3(-0.50f, 0.16f, 0.36f),
                new Vector3(0.50f, 0.16f, 0.36f),
                new Vector3(-0.50f, 0.16f, -0.36f),
                new Vector3(0.50f, 0.16f, -0.36f)
            };
            for (int i = 0; i < wheelOff.Length; i++)
            {
                GameObject w = MakePart(PrimitiveType.Cylinder, $"Wheel_{i}", wheelOff[i], new Vector3(0.30f, 0.08f, 0.30f), darkMetal, transform);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                _wheels.Add(w.transform);
            }

            // 2 chổi quét tròn xoay phía trước
            GameObject bL = MakePart(PrimitiveType.Cylinder, "SweeperBrushL", new Vector3(-0.36f, 0.08f, 0.72f), new Vector3(0.38f, 0.05f, 0.38f), brushOrange, transform);
            GameObject bR = MakePart(PrimitiveType.Cylinder, "SweeperBrushR", new Vector3(0.36f, 0.08f, 0.72f), new Vector3(0.38f, 0.05f, 0.38f), brushOrange, transform);
            _brushLeft = bL.transform;
            _brushRight = bR.transform;

            // Đèn xoay cảnh báo trên nóc
            GameObject beacon = MakePart(PrimitiveType.Cylinder, "Beacon", new Vector3(0f, 0.62f, 0.36f), new Vector3(0.18f, 0.16f, 0.18f), beaconCyan, transform);
            _beaconTransform = beacon.transform;

            // Thùng chở rác sau lưng có bản lề nghiêng đổ rác + các cục rác hiện dần lên khi robot nhặt!
            GameObject binPivotObj = new GameObject("DumpBinPivot");
            binPivotObj.transform.SetParent(transform, false);
            binPivotObj.transform.localPosition = new Vector3(0f, 0.40f, -0.42f);
            _binPivot = binPivotObj.transform;

            MakePart(PrimitiveType.Cube, "BinBody", new Vector3(0f, 0.18f, 0.25f), new Vector3(0.76f, 0.34f, 0.72f), darkMetal, _binPivot);

            for (int i = 0; i < 6; i++)
            {
                float gx = (i % 2 == 0 ? -0.16f : 0.16f);
                float gy = 0.24f + (i / 2) * 0.11f;
                float gz = 0.12f + ((i % 3) * 0.12f);
                GameObject vis = MakePart(PrimitiveType.Cube, $"BinScrap_{i}", new Vector3(gx, gy, gz), new Vector3(0.24f, 0.10f, 0.24f), scrapPreviewMat, _binPivot);
                vis.SetActive(false);
                _binScrapVisuals.Add(vis);
            }

            // Tia hút màu xanh cyan khi robot hút mảnh rác vào thùng
            GameObject beam = MakePart(PrimitiveType.Cube, "SuctionBeam", new Vector3(0f, 0.35f, 1.0f), new Vector3(0.08f, 0.08f, 1f), beaconCyan, transform);
            beam.SetActive(false);
            _suctionBeam = beam.transform;

            // Biển trạng thái nổi phía trên Robot luôn quay về phía người chơi
            GameObject lblObj = new GameObject("RobotStatusSign");
            lblObj.transform.SetParent(transform, false);
            lblObj.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            _statusLabel = lblObj.AddComponent<TextMesh>();
            _statusLabel.fontSize = 30;
            _statusLabel.characterSize = 0.055f;
            _statusLabel.anchor = TextAnchor.MiddleCenter;
            _statusLabel.alignment = TextAlignment.Center;
            _statusLabel.color = new Color(0.55f, 0.96f, 1f);
            UpdateStatusText("Đang quét tìm phế liệu...");
        }

        public void SetLevel(int level)
        {
            _level = Mathf.Max(1, level);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_beaconTransform != null) _beaconTransform.Rotate(Vector3.up, 320f * dt, Space.Self);
            if (_brushLeft != null) _brushLeft.Rotate(Vector3.up, 540f * dt, Space.Self);
            if (_brushRight != null) _brushRight.Rotate(Vector3.up, -540f * dt, Space.Self);

            if (_statusLabel != null && Camera.main != null)
            {
                Vector3 lookDir = _statusLabel.transform.position - Camera.main.transform.position;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.01f)
                {
                    _statusLabel.transform.rotation = Quaternion.LookRotation(lookDir);
                }
            }

            if (UnboxItGameManager.Instance == null || UnboxItGameManager.Instance.Phase != GamePhase.Playing) return;
            if (_compactor == null) return;

            if (_suctionBeam != null) _suctionBeam.gameObject.SetActive(false);

            if (_state == RobotState.DumpingIntoHopper)
            {
                _dumpTimer += dt;
                float tilt = Mathf.Sin(Mathf.Clamp01(_dumpTimer / 0.65f) * Mathf.PI) * 52f;
                if (_binPivot != null) _binPivot.localRotation = Quaternion.Euler(-tilt, 0f, 0f);

                if (_dumpTimer >= 0.65f)
                {
                    if (_binPivot != null) _binPivot.localRotation = Quaternion.identity;
                    _compactor.FeedFromBatch(_carriedCount, _carriedKg, _carriedCash);
                    ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ScrapDrop, _compactor.HopperDropPoint, 0.65f, 1.05f, 1.2f);
                    _carriedCount = 0;
                    _carriedKg = 0f;
                    _carriedCash = 0f;
                    RefreshBinScrapVisuals();
                    _state = RobotState.SeekingScrap;
                    UpdateStatusText("Đang tìm phế liệu mới...");
                }
                return;
            }

            if (_state == RobotState.SeekingScrap)
            {
                if (_carriedCount >= CarryCap)
                {
                    _state = RobotState.ReturningToCompactor;
                    ReleaseTarget();
                    UpdateStatusText($"Đầy thùng ({_carriedCount}/{CarryCap}) — Chở về Máy Ép!");
                    return;
                }

                if (_targetScrap == null || _targetScrap.IsConsumed || _targetScrap.IsBeingCarried)
                {
                    _targetScrap = FindNearestAvailableScrap();
                    if (_targetScrap == null)
                    {
                        if (_carriedCount > 0)
                        {
                            _state = RobotState.ReturningToCompactor;
                            UpdateStatusText($"Chở {_carriedCount} mảnh về Máy Ép!");
                        }
                        else
                        {
                            UpdateStatusText("Đang chờ phế liệu rơi xuống sàn...");
                        }
                        return;
                    }
                    _targetScrap.IsReservedByRobot = true;
                }

                Vector3 targetPos = new Vector3(_targetScrap.transform.position.x, 0f, _targetScrap.transform.position.z);
                MoveWithAvoidance(targetPos);
                UpdateStatusText($"Đang gom rác ({_carriedCount}/{CarryCap})");

                float dist = Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z), targetPos);
                if (dist < 2.2f && _suctionBeam != null)
                {
                    // Hiện tia hút màu xanh nối từ đầu robot tới mảnh rác!
                    Vector3 beamStart = transform.position + Vector3.up * 0.35f;
                    Vector3 beamEnd = _targetScrap.transform.position;
                    _suctionBeam.gameObject.SetActive(true);
                    _suctionBeam.position = (beamStart + beamEnd) * 0.5f;
                    _suctionBeam.LookAt(beamEnd);
                    _suctionBeam.localScale = new Vector3(0.08f, 0.08f, Vector3.Distance(beamStart, beamEnd));
                }

                if (dist < 1.25f)
                {
                    CollectTargetScrap();
                }
            }
            else if (_state == RobotState.ReturningToCompactor)
            {
                Vector3 dropApproach = new Vector3(_compactor.transform.position.x + 2.25f, 0f, _compactor.transform.position.z);
                MoveWithAvoidance(dropApproach);
                UpdateStatusText($"Chở {_carriedCount} mảnh về Máy Ép!");

                if (Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z), dropApproach) < 1.25f)
                {
                    _state = RobotState.DumpingIntoHopper;
                    _dumpTimer = 0f;
                    UpdateStatusText("Đang đổ rác vào Máy Ép!");
                }
            }
        }

        private void MoveWithAvoidance(Vector3 destination)
        {
            Vector3 pos = transform.position;
            pos.y = 0f;
            Vector3 toTarget = destination - pos;
            if (toTarget.sqrMagnitude < 0.001f) return;

            Vector3 dir = toTarget.normalized;

            // Tránh vùng chân kiện hàng khổng lồ 12m trung tâm (bán kính 7.6m)
            float distToCenter = pos.magnitude;
            if (distToCenter < 7.6f && distToCenter > 0.01f)
            {
                Vector3 pushOut = pos.normalized;
                Vector3 tangent = new Vector3(-pushOut.z, 0f, pushOut.x);
                if (Vector3.Dot(tangent, dir) < 0f) tangent = -tangent;
                dir = (dir + pushOut * 1.5f + tangent * 0.9f).normalized;
            }

            float step = MoveSpeed * Time.deltaTime;
            Vector3 nextPos = pos + dir * step;
            nextPos.x = Mathf.Clamp(nextPos.x, -GameBalanceConfig.WarehouseHalfWidth + 3.6f, GameBalanceConfig.WarehouseHalfWidth - 3.6f);
            nextPos.z = Mathf.Clamp(nextPos.z, -GameBalanceConfig.WarehouseHalfDepth + 3.6f, GameBalanceConfig.WarehouseHalfDepth - 3.6f);
            transform.position = nextPos;

            for (int i = 0; i < _wheels.Count; i++)
            {
                _wheels[i].Rotate(Vector3.up, step * 280f, Space.Self);
            }

            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 8f);
            }
        }

        private ScrapItem FindNearestAvailableScrap()
        {
            ScrapItem best = null;
            float bestDistSq = float.MaxValue;
            Vector3 myPos = transform.position;

            List<ScrapItem> list = ScrapItem.ActiveScraps;
            for (int i = 0; i < list.Count; i++)
            {
                ScrapItem s = list[i];
                if (s == null || s.IsConsumed || s.IsBeingCarried || s.IsReservedByRobot) continue;
                if (s.transform.position.y > 2.2f) continue;

                float dSq = (s.transform.position - myPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = s;
                }
            }
            return best;
        }

        private void CollectTargetScrap()
        {
            if (_targetScrap == null || _targetScrap.IsConsumed) return;
            _carriedCount++;
            _carriedKg += _targetScrap.WeightKg;
            _carriedCash += _targetScrap.BaseValue * _targetScrap.EfficiencyMultiplier;
            _targetScrap.ConsumeAndDestroy();
            _targetScrap = null;
            RefreshBinScrapVisuals();
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ScrapPickup, transform.position, 0.38f, 1.15f, 1.35f);
        }

        private void RefreshBinScrapVisuals()
        {
            int visibleCount = Mathf.Min(_binScrapVisuals.Count, _carriedCount);
            for (int i = 0; i < _binScrapVisuals.Count; i++)
            {
                _binScrapVisuals[i].SetActive(i < visibleCount);
            }
        }

        private void UpdateStatusText(string line)
        {
            if (_statusLabel != null)
            {
                _statusLabel.text = $"ROBOT DỌN SÀN #{_robotIndex}\n{line}";
            }
        }

        private void ReleaseTarget()
        {
            if (_targetScrap != null)
            {
                _targetScrap.IsReservedByRobot = false;
                _targetScrap = null;
            }
        }

        private void OnDestroy()
        {
            ReleaseTarget();
        }

        private static GameObject MakePart(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Destroy(go.GetComponent<Collider>());
            return go;
        }
    }
}
