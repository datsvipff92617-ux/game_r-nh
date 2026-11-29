using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnboxIt
{
    /// <summary>
    /// Kết quả bắn tia 3D DDA chính xác vào 1 chiếc hộp bất kỳ trong Biển 120.000 Hộp Hàng.
    /// </summary>
    public struct VirtualCrateHit
    {
        public int Col;
        public int Row;
        public int Tier;
        public int SerialNumber;
        public int ColumnHeight;
        public CrateType CrateType;
        public CrateHazardType HazardType;
        public bool ContainsKeyShard;
        public Vector3 HitPoint;
        public Vector3 CellCenter;
        public float Distance;
    }

    /// <summary>
    /// Thẻ đánh dấu BoxCollider tường cột của biển 120.000 hộp (chặn người chơi & hộp rơi không đi xuyên).
    /// </summary>
    public class VirtualCrateColliderTag : MonoBehaviour
    {
        public int Col;
        public int Row;
    }

    /// <summary>
    /// QUẢN LÝ BIỂN 120.000 CHIẾC HỘP HÀNG THẬT 100% (100 cột × 100 hàng sâu × 12 tầng = 120,000 hộp):
    /// - Kiến trúc Hybrid AAA (Zero-GC GPU Instancing + Exposed Surface Culling + 3D DDA Raycast + Pool Collider Động):
    ///   + Toàn bộ 120.000 hộp kích thước lớn vuông vắn (0.92-0.96m × 0.80-0.84m) đều TƯƠNG TÁC ĐƯỢC 100%!
    ///   + Không tạo 120.000 GameObject gây đứng máy — vẽ cực mượt 60+ FPS chỉ ~16 draw calls bằng Graphics.DrawMeshInstanced.
    ///   + Bấm [E] hoặc [Chuột Phải] rút BẤT KỲ hộp nào ở tầng dưới → hộp đó hóa thành UnboxingCrate rỗng ruột đầy đủ
    ///     và TOÀN BỘ chồng hộp phía trên (tới 11 hộp) lập tức hóa thành VẬT LÝ THẬT CÓ TRỌNG LỰC đổ sụp rầm rầm xuống sàn!
    /// </summary>
    public class EndlessCrateSeaManager : MonoBehaviour
    {
        private const int MaxEmptyBoxesOnFloor = 24;
        private const int ProxyColliderPoolSize = 200;
        private const int MaxInstancedPerChunk = 1023;

        private const int Cols = GameBalanceConfig.MegaSeaCols;       // 100
        private const int Rows = GameBalanceConfig.MegaSeaRows;       // 100
        private const int Tiers = GameBalanceConfig.MegaSeaTiers;     // 12  => 100 * 100 * 12 = 120,000 hộp!
        private const int TotalGridCells = Cols * Rows * Tiers;

        private const float CellW = GameBalanceConfig.MegaSeaCellWidth;
        private const float CellD = GameBalanceConfig.MegaSeaCellDepth;
        private const float CellH = GameBalanceConfig.MegaSeaCellHeight;
        private const float OriginX = -Cols * CellW * 0.5f;
        private const float OriginZ = GameBalanceConfig.MegaSeaStartZ;

        private const byte FlagHighValue = 1 << 0;
        private const byte FlagKeyShard = 1 << 1;

        private sealed class InstancedBatchBuffer
        {
            public readonly List<Matrix4x4[]> Chunks = new List<Matrix4x4[]>(8);
            public int Count;

            public void Clear() => Count = 0;

            public void Add(in Matrix4x4 matrix)
            {
                int chunkIdx = Count / MaxInstancedPerChunk;
                int localIdx = Count - chunkIdx * MaxInstancedPerChunk;
                while (Chunks.Count <= chunkIdx)
                {
                    Chunks.Add(new Matrix4x4[MaxInstancedPerChunk]);
                }
                Chunks[chunkIdx][localIdx] = matrix;
                Count++;
            }

            public void DrawAll(Mesh mesh, Material mat)
            {
                if (Count <= 0 || mesh == null || mat == null) return;
                int remaining = Count;
                for (int i = 0; i < Chunks.Count && remaining > 0; i++)
                {
                    int batch = remaining > MaxInstancedPerChunk ? MaxInstancedPerChunk : remaining;
                    Graphics.DrawMeshInstanced(mesh, 0, mat, Chunks[i], batch, null, ShadowCastingMode.Off, true);
                    remaining -= batch;
                }
            }
        }

        private struct VirtualXRayEntry
        {
            public int Col;
            public int Row;
            public int Tier;
            public float RemainingTime;
            public bool IsHazard;
            public bool IsKeyOrRare;
        }

        // Dữ liệu phẳng siêu nhẹ (< 400 KB RAM cho toàn bộ 120.000 hộp!)
        private byte[] _gridTypes;
        private byte[] _gridHazards;
        private byte[] _gridFlags;
        private byte[] _columnHeights;
        private int _virtualCrateCount;

        // Theo dõi vị trí Mảnh Chìa Khóa Vàng đang giấu trong biển 120.000 hộp
        private bool _hasVirtualKey;
        private int _virtualKeyCol;
        private int _virtualKeyRow;
        private int _virtualKeyTier;

        // GPU Instancing buffers (Zero-GC mỗi frame)
        private Mesh _unitCubeMesh;
        private Material[] _crateMaterials;
        private Material _blueTapeMaterial;
        private InstancedBatchBuffer[] _crateBatches;
        private InstancedBatchBuffer _blueTapeBatch;
        private InstancedBatchBuffer _xrayHazardBatch;
        private InstancedBatchBuffer _xrayKeyBatch;
        private InstancedBatchBuffer _xraySafeBatch;
        private bool _instancesDirty;

        // Pool Collider động chặn người chơi & hộp rơi (không tạo 120.000 collider!)
        private GameObject _proxyRoot;
        private BoxCollider[] _proxyColliders;
        private VirtualCrateColliderTag[] _proxyTags;
        private int[] _proxyStamp;
        private int _currentStampId;
        private bool _proxiesDirty;
        private int _lastPlayerCol = int.MinValue;
        private int _lastPlayerRow = int.MinValue;
        private int _lastTapePlayerCol = int.MinValue;
        private int _lastTapePlayerRow = int.MinValue;
        private readonly Vector2Int[] _recentCollapseSites = new Vector2Int[8];
        private int _recentCollapseWriteIdx;
        private int _recentCollapseCount;

        // Danh sách hộp vật lý sống & thực thể liên quan
        private readonly List<UnboxingCrate> _unopenedCrates = new List<UnboxingCrate>(180);
        private readonly List<UnboxingCrate> _emptyOpenedCrates = new List<UnboxingCrate>(32);
        private readonly List<CrateMimicHazard> _activeMimics = new List<CrateMimicHazard>(8);
        private readonly List<KeyShardPickup> _activeKeyShards = new List<KeyShardPickup>(4);
        private readonly List<VirtualXRayEntry> _xrayVirtualEntries = new List<VirtualXRayEntry>(64);
        private PhysicsMaterial _crateGripMaterial;
        private float _collapseSoundCooldown;

        public int ActiveCrateCount => _virtualCrateCount + _unopenedCrates.Count;
        public int TotalVirtualCrates => _virtualCrateCount;
        public int LivePhysicsCrateCount => _unopenedCrates.Count;

        public int LiveUnopenedCrateCount => _unopenedCrates.Count;

        public int EmptyFloorBoxCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _emptyOpenedCrates.Count; i++)
                {
                    if (_emptyOpenedCrates[i] != null && !_emptyOpenedCrates[i].IsDestroyedOrConsumed) count++;
                }
                return count;
            }
        }

        private static int CellIdx(int col, int row, int tier) => (row * Cols + col) * Tiers + tier;
        private static int ColIdx(int col, int row) => row * Cols + col;

        public Vector3 GetCellWorldCenter(int col, int row, int tier)
        {
            return new Vector3(
                OriginX + (col + 0.5f) * CellW,
                (tier + 0.5f) * CellH,
                OriginZ + (row + 0.5f) * CellD);
        }

        private void EnsureInfrastructure()
        {
            if (_gridTypes == null)
            {
                _gridTypes = new byte[TotalGridCells];
                _gridHazards = new byte[TotalGridCells];
                _gridFlags = new byte[TotalGridCells];
                _columnHeights = new byte[Cols * Rows];
                _proxyStamp = new int[Cols * Rows];
            }

            if (_unitCubeMesh == null)
            {
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _unitCubeMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(temp);
            }

            if (_crateBatches == null)
            {
                _crateBatches = new InstancedBatchBuffer[5];
                for (int i = 0; i < 5; i++) _crateBatches[i] = new InstancedBatchBuffer();
                _blueTapeBatch = new InstancedBatchBuffer();
                _xrayHazardBatch = new InstancedBatchBuffer();
                _xrayKeyBatch = new InstancedBatchBuffer();
                _xraySafeBatch = new InstancedBatchBuffer();
            }

            if (_crateMaterials == null || _crateMaterials[0] == null)
            {
                _crateMaterials = new Material[5];
                _crateMaterials[0] = ProceduralMaterialLibrary.GetCrateMaterial(CrateType.CardboardSmall);
                _crateMaterials[1] = ProceduralMaterialLibrary.GetCrateMaterial(CrateType.FragileLoot);
                _crateMaterials[2] = ProceduralMaterialLibrary.GetCrateMaterial(CrateType.WoodLocked);
                _crateMaterials[3] = ProceduralMaterialLibrary.GetCrateMaterial(CrateType.SteelSealed);
                _crateMaterials[4] = ProceduralMaterialLibrary.GetCrateMaterial(CrateType.AnomalousHazard);
                _blueTapeMaterial = ProceduralMaterialLibrary.GetBluePackingTapeMaterial();
            }

            if (_crateGripMaterial == null)
            {
                _crateGripMaterial = new PhysicsMaterial("CrateCardboardFriction")
                {
                    staticFriction = 0.72f,
                    dynamicFriction = 0.62f,
                    bounciness = 0.02f,
                    frictionCombine = PhysicsMaterialCombine.Average,
                    bounceCombine = PhysicsMaterialCombine.Minimum
                };
            }

            if (_proxyRoot == null)
            {
                _proxyRoot = new GameObject("VirtualCrateColumnProxies");
                _proxyRoot.transform.SetParent(transform, false);
                _proxyColliders = new BoxCollider[ProxyColliderPoolSize];
                _proxyTags = new VirtualCrateColliderTag[ProxyColliderPoolSize];

                for (int i = 0; i < ProxyColliderPoolSize; i++)
                {
                    GameObject go = new GameObject($"ColProxy_{i}");
                    go.transform.SetParent(_proxyRoot.transform, false);
                    BoxCollider bc = go.AddComponent<BoxCollider>();
                    bc.sharedMaterial = _crateGripMaterial;
                    VirtualCrateColliderTag tag = go.AddComponent<VirtualCrateColliderTag>();
                    go.SetActive(false);
                    _proxyColliders[i] = bc;
                    _proxyTags[i] = tag;
                }
            }
        }

        public void BuildInitialCrateSea()
        {
            ClearAll();
            EnsureInfrastructure();

            // Khởi tạo ĐÚNG 120.000 CHIẾC HỘP (100 cột × 100 hàng sâu × 12 tầng cao) bằng bộ sinh ngẫu nhiên siêu nhanh!
            System.Random rng = new System.Random(System.Environment.TickCount ^ 198700);
            _virtualCrateCount = TotalGridCells;
            _hasVirtualKey = false;
            _recentCollapseCount = 0;
            _recentCollapseWriteIdx = 0;
            _lastPlayerCol = int.MinValue;
            _lastPlayerRow = int.MinValue;
            _lastTapePlayerCol = Cols / 2;
            _lastTapePlayerRow = 0;

            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < Cols; col++)
                {
                    _columnHeights[ColIdx(col, row)] = (byte)Tiers;
                    for (int tier = 0; tier < Tiers; tier++)
                    {
                        CrateType type = PickCrateTypeFast(rng, row, tier);
                        CrateHazardType hazard = PickHazardFast(rng, type);
                        bool highVal = rng.NextDouble() < 0.24;

                        int idx = CellIdx(col, row, tier);
                        _gridTypes[idx] = (byte)((int)type + 1);
                        _gridHazards[idx] = (byte)hazard;
                        _gridFlags[idx] = highVal ? FlagHighValue : (byte)0;
                    }
                }
            }

            EnsureAtLeastOneActiveKeyCrate();
            _instancesDirty = true;
            _proxiesDirty = true;
            RebuildVisibleInstances();
            RefreshLocalProxyColliders();
        }

        public void ClearAll()
        {
            for (int i = 0; i < _unopenedCrates.Count; i++)
            {
                if (_unopenedCrates[i] != null) Destroy(_unopenedCrates[i].gameObject);
            }
            _unopenedCrates.Clear();

            for (int i = 0; i < _emptyOpenedCrates.Count; i++)
            {
                if (_emptyOpenedCrates[i] != null) Destroy(_emptyOpenedCrates[i].gameObject);
            }
            _emptyOpenedCrates.Clear();

            for (int i = 0; i < _activeMimics.Count; i++)
            {
                if (_activeMimics[i] != null) Destroy(_activeMimics[i].gameObject);
            }
            _activeMimics.Clear();

            for (int i = 0; i < _activeKeyShards.Count; i++)
            {
                if (_activeKeyShards[i] != null) Destroy(_activeKeyShards[i].gameObject);
            }
            _activeKeyShards.Clear();

            _xrayVirtualEntries.Clear();
            _virtualCrateCount = 0;
            _hasVirtualKey = false;

            if (_columnHeights != null)
            {
                System.Array.Clear(_columnHeights, 0, _columnHeights.Length);
            }
            if (_crateBatches != null)
            {
                for (int i = 0; i < _crateBatches.Length; i++) _crateBatches[i]?.Clear();
                _blueTapeBatch?.Clear();
            }
            if (_proxyColliders != null)
            {
                for (int i = 0; i < _proxyColliders.Length; i++)
                {
                    if (_proxyColliders[i] != null) _proxyColliders[i].gameObject.SetActive(false);
                }
            }
        }

        private void Update()
        {
            if (_unitCubeMesh == null || _crateBatches == null) return;

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (_collapseSoundCooldown > 0f) _collapseSoundCooldown -= Time.deltaTime;

            // Dọn các tham chiếu hộp sống đã bị mở / hủy
            for (int i = _unopenedCrates.Count - 1; i >= 0; i--)
            {
                if (_unopenedCrates[i] == null || _unopenedCrates[i].IsDestroyedOrConsumed || _unopenedCrates[i].IsSealBroken)
                    _unopenedCrates.RemoveAt(i);
            }
            for (int i = _emptyOpenedCrates.Count - 1; i >= 0; i--)
            {
                if (_emptyOpenedCrates[i] == null || _emptyOpenedCrates[i].IsDestroyedOrConsumed)
                    _emptyOpenedCrates.RemoveAt(i);
            }
            for (int i = _activeMimics.Count - 1; i >= 0; i--)
            {
                if (_activeMimics[i] == null || _activeMimics[i].IsDead)
                    _activeMimics.RemoveAt(i);
            }
            for (int i = _activeKeyShards.Count - 1; i >= 0; i--)
            {
                if (_activeKeyShards[i] == null)
                    _activeKeyShards.RemoveAt(i);
            }

            // Theo dõi vị trí người chơi để bám sát Pool Collider & chi tiết băng dính xanh
            if (gm != null && gm.PlayerFps != null)
            {
                Vector3 pp = gm.PlayerFps.transform.position;
                int pCol = Mathf.Clamp(Mathf.FloorToInt((pp.x - OriginX) / CellW), 0, Cols - 1);
                int pRow = Mathf.Clamp(Mathf.FloorToInt((pp.z - OriginZ) / CellD), -4, Rows - 1);

                if (pCol != _lastPlayerCol || pRow != _lastPlayerRow)
                {
                    _lastPlayerCol = pCol;
                    _lastPlayerRow = pRow;
                    _proxiesDirty = true;

                    if (Mathf.Abs(pCol - _lastTapePlayerCol) + Mathf.Abs(pRow - _lastTapePlayerRow) >= 8)
                    {
                        _lastTapePlayerCol = pCol;
                        _lastTapePlayerRow = pRow;
                        _instancesDirty = true;
                    }
                }
            }

            if (_instancesDirty)
            {
                _instancesDirty = false;
                RebuildVisibleInstances();
            }

            if (_proxiesDirty)
            {
                _proxiesDirty = false;
                RefreshLocalProxyColliders();
            }

            // Vẽ toàn bộ mặt lộ thiên của 120.000 hộp bằng GPU Instancing siêu mượt (Zero-GC!)
            for (int t = 0; t < 5; t++)
            {
                _crateBatches[t].DrawAll(_unitCubeMesh, _crateMaterials[t]);
            }
            _blueTapeBatch.DrawAll(_unitCubeMesh, _blueTapeMaterial);

            // Vẽ khung phát sáng X-Quang lên các hộp đang bị quét trong biển 120.000 hộp
            UpdateAndDrawVirtualXRay();
        }

        private void RebuildVisibleInstances()
        {
            for (int i = 0; i < 5; i++) _crateBatches[i].Clear();
            _blueTapeBatch.Clear();

            int focusCol = _lastTapePlayerCol;
            int focusRow = Mathf.Max(0, _lastTapePlayerRow);

            for (int row = 0; row < Rows; row++)
            {
                int rowOffset = row * Cols;
                for (int col = 0; col < Cols; col++)
                {
                    int h = _columnHeights[rowOffset + col];
                    if (h <= 0) continue;

                    // Occlusion Culling kiểu Voxel: chỉ vẽ những hộp có ít nhất 1 mặt tiếp xúc không khí!
                    int hL = col > 0 ? _columnHeights[rowOffset + col - 1] : 0;
                    int hR = col < Cols - 1 ? _columnHeights[rowOffset + col + 1] : 0;
                    int hF = row > 0 ? _columnHeights[(row - 1) * Cols + col] : 0;
                    int hB = row < Rows - 1 ? _columnHeights[(row + 1) * Cols + col] : 0;

                    int minNeighbor = hL;
                    if (hR < minNeighbor) minNeighbor = hR;
                    if (hF < minNeighbor) minNeighbor = hF;
                    if (hB < minNeighbor) minNeighbor = hB;

                    int startTier = minNeighbor < h ? minNeighbor : (h - 1);
                    float cx = OriginX + (col + 0.5f) * CellW;
                    float cz = OriginZ + (row + 0.5f) * CellD;
                    bool nearForTape = (Mathf.Abs(col - focusCol) + Mathf.Abs(row - focusRow)) <= 26;

                    for (int tier = startTier; tier < h; tier++)
                    {
                        int idx = (rowOffset + col) * Tiers + tier;
                        byte rawType = _gridTypes[idx];
                        if (rawType == 0) continue;

                        CrateType type = (CrateType)(rawType - 1);
                        Vector3 size = GetSquaredBoxSize(type);
                        float cy = (tier + 0.5f) * CellH - (CellH - size.y) * 0.5f;
                        float yaw = (((col * 73 + row * 37 + tier * 19) & 7) - 3.5f) * 0.48f;
                        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                        Vector3 pos = new Vector3(cx, cy, cz);

                        Matrix4x4 m = Matrix4x4.TRS(pos, rot, size);
                        _crateBatches[(int)type].Add(in m);

                        // Vẽ dải băng dính xanh dương liền mạch trên các hộp gần người chơi để đồng nhất 100% với hộp thật!
                        if (nearForTape && type != CrateType.WoodLocked && type != CrateType.SteelSealed)
                        {
                            if (tier == h - 1)
                            {
                                Vector3 topTapePos = pos + new Vector3(0f, size.y * 0.5f + 0.008f, 0f);
                                Matrix4x4 tm = Matrix4x4.TRS(topTapePos, rot, new Vector3(size.x * 0.22f, 0.014f, size.z * 1.005f));
                                _blueTapeBatch.Add(in tm);
                            }
                            if (hF <= tier)
                            {
                                Vector3 frontTapePos = pos + rot * new Vector3(0f, size.y * 0.5f - 0.07f, -size.z * 0.505f);
                                Matrix4x4 fm = Matrix4x4.TRS(frontTapePos, rot, new Vector3(size.x * 0.22f, 0.14f, 0.014f));
                                _blueTapeBatch.Add(in fm);
                            }
                        }
                    }
                }
            }
        }

        private void RefreshLocalProxyColliders()
        {
            if (_proxyColliders == null || _proxyStamp == null) return;
            _currentStampId++;
            if (_currentStampId <= 0)
            {
                System.Array.Clear(_proxyStamp, 0, _proxyStamp.Length);
                _currentStampId = 1;
            }

            int used = 0;
            int pCol = _lastPlayerCol == int.MinValue ? Cols / 2 : _lastPlayerCol;
            int pRow = _lastPlayerRow == int.MinValue ? 0 : _lastPlayerRow;

            // 1. Bao bọc các cột lộ thiên gần người chơi nhất (bán kính 8 ô) để chặn va chạm 100%
            AddExposedColumnCollidersAround(pCol, pRow, 8, ref used);

            // 2. Bao bọc các cột lộ thiên quanh những vị trí vừa bị rút hộp làm đổ để hộp rơi bật nảy thật
            for (int i = 0; i < _recentCollapseCount && used < ProxyColliderPoolSize; i++)
            {
                Vector2Int site = _recentCollapseSites[i];
                AddExposedColumnCollidersAround(site.x, site.y, 2, ref used);
            }

            for (int i = used; i < ProxyColliderPoolSize; i++)
            {
                if (_proxyColliders[i].gameObject.activeSelf)
                {
                    _proxyColliders[i].gameObject.SetActive(false);
                }
            }

            Physics.SyncTransforms();
        }

        private void AddExposedColumnCollidersAround(int centerCol, int centerRow, int radius, ref int used)
        {
            int minC = Mathf.Max(0, centerCol - radius);
            int maxC = Mathf.Min(Cols - 1, centerCol + radius);
            int minR = Mathf.Max(0, centerRow - radius);
            int maxR = Mathf.Min(Rows - 1, centerRow + radius);

            for (int r = minR; r <= maxR && used < ProxyColliderPoolSize; r++)
            {
                int rowOff = r * Cols;
                for (int c = minC; c <= maxC && used < ProxyColliderPoolSize; c++)
                {
                    int ci = rowOff + c;
                    if (_proxyStamp[ci] == _currentStampId) continue;

                    int h = _columnHeights[ci];
                    if (h <= 0) continue;

                    int hL = c > 0 ? _columnHeights[ci - 1] : 0;
                    int hR = c < Cols - 1 ? _columnHeights[ci + 1] : 0;
                    int hF = r > 0 ? _columnHeights[(r - 1) * Cols + c] : 0;
                    int hB = r < Rows - 1 ? _columnHeights[(r + 1) * Cols + c] : 0;

                    bool exposedSide = hL < h || hR < h || hF < h || hB < h;
                    bool playerVeryClose = Mathf.Abs(c - centerCol) <= 2 && Mathf.Abs(r - centerRow) <= 2;
                    if (!exposedSide && !playerVeryClose) continue;

                    _proxyStamp[ci] = _currentStampId;
                    BoxCollider bc = _proxyColliders[used];
                    Transform tf = bc.transform;
                    float colHeightWorld = h * CellH;
                    tf.position = new Vector3(OriginX + (c + 0.5f) * CellW, colHeightWorld * 0.5f, OriginZ + (r + 0.5f) * CellD);
                    bc.size = new Vector3(CellW * 0.96f, colHeightWorld, CellD * 0.96f);
                    _proxyTags[used].Col = c;
                    _proxyTags[used].Row = r;
                    if (!bc.gameObject.activeSelf) bc.gameObject.SetActive(true);
                    used++;
                }
            }
        }

        /// <summary>
        /// Bắn tia 3D DDA (Amanatides-Woo) chính xác tuyệt đối tới từng chiếc hộp trong toàn bộ Biển 120.000 Hộp!
        /// Thời gian thực thi O(distance) ~ 0.002ms, không cần 120.000 Collider!
        /// </summary>
        public bool RaycastVirtualCrate(Ray ray, float maxDistance, out VirtualCrateHit hit)
        {
            hit = default;
            if (_columnHeights == null || _virtualCrateCount <= 0 || maxDistance <= 0f) return false;

            Vector3 minB = new Vector3(OriginX, 0f, OriginZ);
            Vector3 maxB = new Vector3(OriginX + Cols * CellW, Tiers * CellH, OriginZ + Rows * CellD);

            if (!IntersectRayAabb(ray, minB, maxB, out float tEnter, out float tExit)) return false;
            if (tEnter > maxDistance || tExit < 0f) return false;

            float t = Mathf.Max(0f, tEnter) + 0.001f;
            float tLimit = Mathf.Min(maxDistance, tExit);
            if (t > tLimit) return false;

            Vector3 p = ray.origin + ray.direction * t;
            int cx = Mathf.Clamp(Mathf.FloorToInt((p.x - OriginX) / CellW), 0, Cols - 1);
            int cy = Mathf.Clamp(Mathf.FloorToInt(p.y / CellH), 0, Tiers - 1);
            int cz = Mathf.Clamp(Mathf.FloorToInt((p.z - OriginZ) / CellD), 0, Rows - 1);

            float dx = ray.direction.x;
            float dy = ray.direction.y;
            float dz = ray.direction.z;

            int stepX = dx > 1e-6f ? 1 : (dx < -1e-6f ? -1 : 0);
            int stepY = dy > 1e-6f ? 1 : (dy < -1e-6f ? -1 : 0);
            int stepZ = dz > 1e-6f ? 1 : (dz < -1e-6f ? -1 : 0);

            float tDeltaX = stepX != 0 ? Mathf.Abs(CellW / dx) : float.PositiveInfinity;
            float tDeltaY = stepY != 0 ? Mathf.Abs(CellH / dy) : float.PositiveInfinity;
            float tDeltaZ = stepZ != 0 ? Mathf.Abs(CellD / dz) : float.PositiveInfinity;

            float nextBoundaryX = OriginX + (stepX > 0 ? (cx + 1) : cx) * CellW;
            float nextBoundaryY = (stepY > 0 ? (cy + 1) : cy) * CellH;
            float nextBoundaryZ = OriginZ + (stepZ > 0 ? (cz + 1) : cz) * CellD;

            float tMaxX = stepX != 0 ? t + (nextBoundaryX - p.x) / dx : float.PositiveInfinity;
            float tMaxY = stepY != 0 ? t + (nextBoundaryY - p.y) / dy : float.PositiveInfinity;
            float tMaxZ = stepZ != 0 ? t + (nextBoundaryZ - p.z) / dz : float.PositiveInfinity;

            for (int step = 0; step < 56; step++)
            {
                int colHeight = _columnHeights[ColIdx(cx, cz)];
                if (cy < colHeight)
                {
                    int idx = CellIdx(cx, cz, cy);
                    byte rawType = _gridTypes[idx];
                    if (rawType > 0)
                    {
                        hit.Col = cx;
                        hit.Row = cz;
                        hit.Tier = cy;
                        hit.ColumnHeight = colHeight;
                        hit.SerialNumber = idx + 1;
                        hit.CrateType = (CrateType)(rawType - 1);
                        hit.HazardType = (CrateHazardType)_gridHazards[idx];
                        hit.ContainsKeyShard = (_gridFlags[idx] & FlagKeyShard) != 0;
                        hit.Distance = t;
                        hit.HitPoint = ray.origin + ray.direction * t;
                        hit.CellCenter = GetCellWorldCenter(cx, cz, cy);
                        return true;
                    }
                }

                if (tMaxX < tMaxY && tMaxX < tMaxZ)
                {
                    t = tMaxX;
                    tMaxX += tDeltaX;
                    cx += stepX;
                    if (cx < 0 || cx >= Cols || t > tLimit) break;
                }
                else if (tMaxY < tMaxZ)
                {
                    t = tMaxY;
                    tMaxY += tDeltaY;
                    cy += stepY;
                    if (cy < 0 || cy >= Tiers || t > tLimit) break;
                }
                else
                {
                    t = tMaxZ;
                    tMaxZ += tDeltaZ;
                    cz += stepZ;
                    if (cz < 0 || cz >= Rows || t > tLimit) break;
                }
            }

            return false;
        }

        private static bool IntersectRayAabb(Ray ray, Vector3 minB, Vector3 maxB, out float tEnter, out float tExit)
        {
            tEnter = float.NegativeInfinity;
            tExit = float.PositiveInfinity;

            for (int axis = 0; axis < 3; axis++)
            {
                float o = ray.origin[axis];
                float d = ray.direction[axis];
                float mn = minB[axis];
                float mx = maxB[axis];

                if (Mathf.Abs(d) < 1e-7f)
                {
                    if (o < mn || o > mx) return false;
                }
                else
                {
                    float invD = 1f / d;
                    float t1 = (mn - o) * invD;
                    float t2 = (mx - o) * invD;
                    if (t1 > t2)
                    {
                        float tmp = t1;
                        t1 = t2;
                        t2 = tmp;
                    }
                    if (t1 > tEnter) tEnter = t1;
                    if (t2 < tExit) tExit = t2;
                    if (tEnter > tExit) return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Rút trực tiếp 1 chiếc hộp bất kỳ trong 120.000 hộp:
        /// - Hộp được rút hóa thành UnboxingCrate rỗng ruột đầy đủ (băng dính xanh liền mạch + nắp bản lề).
        /// - TOÀN BỘ các hộp nằm phía trên cùng cột lập tức hóa thành VẬT LÝ THẬT CÓ TRỌNG LỰC đổ sụp rầm rầm xuống sàn!
        /// </summary>
        public UnboxingCrate ExtractVirtualCrate(int col, int row, int tier, Vector3 outwardDirection)
        {
            if (_columnHeights == null || col < 0 || col >= Cols || row < 0 || row >= Rows || tier < 0 || tier >= Tiers)
                return null;

            int ci = ColIdx(col, row);
            int oldHeight = _columnHeights[ci];
            if (tier >= oldHeight) return null;

            // 1. Hiện thực hóa chiếc hộp vừa được rút
            UnboxingCrate extracted = MaterializeCellAsLiveCrate(col, row, tier);
            if (extracted == null) return null;

            // 2. Cập nhật chiều cao cột ảo (chỉ giữ lại các hộp bên dưới tầng vừa rút!)
            _columnHeights[ci] = (byte)tier;

            // 3. TRỌNG LỰC ĐỔ SỤP: Toàn bộ hộp phía trên (tier+1 .. oldHeight-1) lập tức hóa thành Rigidbody sống & đổ nhào!
            Vector3 spillDir = new Vector3(outwardDirection.x, 0f, outwardDirection.z);
            if (spillDir.sqrMagnitude < 0.01f) spillDir = Vector3.back;
            spillDir.Normalize();

            int collapsedCount = 0;
            for (int t = tier + 1; t < oldHeight; t++)
            {
                UnboxingCrate above = MaterializeCellAsLiveCrate(col, row, t);
                if (above != null && above.Body != null)
                {
                    collapsedCount++;
                    above.Body.WakeUp();
                    float heightFactor = (t - tier) * 0.22f;
                    Vector3 tumbleNudge = spillDir * (0.45f + heightFactor) + new Vector3(Random.Range(-0.45f, 0.45f), 0.1f, Random.Range(-0.35f, 0.35f));
                    above.Body.AddForce(tumbleNudge, ForceMode.Impulse);
                    above.Body.AddTorque(new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(-0.8f, 0.8f), Random.Range(-1.8f, 1.8f)), ForceMode.Impulse);
                }
            }

            // Đánh thức luôn mọi hộp vật lý đang nằm sẵn xung quanh vị trí vừa rút
            Vector3 pulledPos = GetCellWorldCenter(col, row, tier);
            WakeCratesAbove(pulledPos);

            // Ghi nhớ vị trí đổ để giữ Collider cột hàng xóm cho hộp rơi va đập thật
            _recentCollapseSites[_recentCollapseWriteIdx] = new Vector2Int(col, row);
            _recentCollapseWriteIdx = (_recentCollapseWriteIdx + 1) % _recentCollapseSites.Length;
            if (_recentCollapseCount < _recentCollapseSites.Length) _recentCollapseCount++;

            _instancesDirty = true;
            _proxiesDirty = true;

            if (collapsedCount > 0 && _collapseSoundCooldown <= 0f)
            {
                _collapseSoundCooldown = 0.25f;
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ScrapDrop, pulledPos + Vector3.up, 0.72f, 0.78f, 0.94f);
            }

            EnforceLivePhysicsCrateCap();
            return extracted;
        }

        private UnboxingCrate MaterializeCellAsLiveCrate(int col, int row, int tier)
        {
            int idx = CellIdx(col, row, tier);
            byte rawType = _gridTypes[idx];
            if (rawType == 0) return null;

            CrateType type = (CrateType)(rawType - 1);
            CrateHazardType hazard = (CrateHazardType)_gridHazards[idx];
            byte flags = _gridFlags[idx];
            bool highVal = (flags & FlagHighValue) != 0;
            bool isKey = (flags & FlagKeyShard) != 0;

            _gridTypes[idx] = 0;
            _gridHazards[idx] = 0;
            _gridFlags[idx] = 0;
            _virtualCrateCount = Mathf.Max(0, _virtualCrateCount - 1);

            if (isKey && _hasVirtualKey && _virtualKeyCol == col && _virtualKeyRow == row && _virtualKeyTier == tier)
            {
                _hasVirtualKey = false;
            }

            Vector3 size = GetSquaredBoxSize(type);
            Vector3 pos = GetCellWorldCenter(col, row, tier);
            pos.y -= (CellH - size.y) * 0.5f;
            float yaw = (((col * 73 + row * 37 + tier * 19) & 7) - 3.5f) * 0.48f;
            return SpawnSingleCrate(pos, Quaternion.Euler(0f, yaw, 0f), type, hazard, isKey, highVal, size);
        }

        private void EnforceLivePhysicsCrateCap()
        {
            int maxLive = GameBalanceConfig.MaxLivePhysicsCrates;
            if (_unopenedCrates.Count <= maxLive) return;

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            Vector3 playerPos = gm != null && gm.PlayerFps != null ? gm.PlayerFps.transform.position : Vector3.zero;
            HashSet<UnboxingCrate> botReserved = gm != null && gm.HelperRobots != null ? gm.HelperRobots.ReservedCrates : null;

            while (_unopenedCrates.Count > maxLive)
            {
                int worstIdx = -1;
                float worstDistSqr = -1f;
                for (int i = 0; i < _unopenedCrates.Count; i++)
                {
                    UnboxingCrate c = _unopenedCrates[i];
                    if (c == null || c.IsDestroyedOrConsumed) { worstIdx = i; break; }
                    if (c.ContainsKeyShard || c.IsMountedOnWorkbench || c.IsBeingCarried || c.IsBombArmed) continue;
                    if (botReserved != null && botReserved.Contains(c)) continue;
                    float sq = (c.transform.position - playerPos).sqrMagnitude;
                    if (sq > worstDistSqr)
                    {
                        worstDistSqr = sq;
                        worstIdx = i;
                    }
                }

                if (worstIdx < 0) break;
                UnboxingCrate victim = _unopenedCrates[worstIdx];
                _unopenedCrates.RemoveAt(worstIdx);
                if (victim != null && !victim.IsDestroyedOrConsumed)
                {
                    victim.ConsumeAndDestroyCrate();
                }
            }
        }

        /// <summary>
        /// Đánh thức toàn bộ các hộp vật lý nằm phía trên / sát cạnh vị trí hộp vừa bị rút ra.
        /// </summary>
        public void WakeCratesAbove(Vector3 removedWorldPos)
        {
            for (int i = 0; i < _unopenedCrates.Count; i++)
            {
                UnboxingCrate c = _unopenedCrates[i];
                if (c == null || c.IsDestroyedOrConsumed || c.IsMountedOnWorkbench || c.IsBeingCarried || c.Body == null) continue;

                Vector3 delta = c.transform.position - removedWorldPos;
                float horizDist = new Vector2(delta.x, delta.z).magnitude;
                if (horizDist <= 1.75f && delta.y >= -0.35f)
                {
                    c.Body.WakeUp();
                    if (delta.y > 0.2f && horizDist <= 1.05f)
                    {
                        c.Body.AddTorque(new Vector3(Random.Range(-1.1f, 1.1f), 0f, Random.Range(-1.1f, 1.1f)), ForceMode.Impulse);
                    }
                }
            }
        }

        public void NotifyCrateOpened(UnboxingCrate crate)
        {
            _unopenedCrates.Remove(crate);
            if (crate != null && !crate.IsDestroyedOrConsumed && !_emptyOpenedCrates.Contains(crate))
            {
                _emptyOpenedCrates.Add(crate);
                EnforceEmptyBoxLimit();
            }
            EnsureAtLeastOneActiveKeyCrate();
        }

        public void NotifyCrateDestroyed(UnboxingCrate crate)
        {
            _unopenedCrates.Remove(crate);
            _emptyOpenedCrates.Remove(crate);
            EnsureAtLeastOneActiveKeyCrate();
        }

        private void EnforceEmptyBoxLimit()
        {
            while (_emptyOpenedCrates.Count > MaxEmptyBoxesOnFloor)
            {
                UnboxingCrate oldest = _emptyOpenedCrates[0];
                _emptyOpenedCrates.RemoveAt(0);
                if (oldest != null && !oldest.IsMountedOnWorkbench && !oldest.IsBeingCarried && oldest.IsEmptyReadyToDiscard)
                {
                    oldest.ConsumeAndDestroyCrate();
                }
            }
        }

        public void EnsureAtLeastOneActiveKeyCrate()
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            int found = gm != null ? gm.KeyShardsFound : 0;
            if (found >= GameBalanceConfig.RequiredKeyShards) return;
            if (_activeKeyShards.Count > 0) return;

            for (int i = 0; i < _unopenedCrates.Count; i++)
            {
                if (_unopenedCrates[i] != null && !_unopenedCrates[i].IsDestroyedOrConsumed && _unopenedCrates[i].ContainsKeyShard)
                {
                    return;
                }
            }

            if (_hasVirtualKey && _columnHeights != null && _virtualKeyTier < _columnHeights[ColIdx(_virtualKeyCol, _virtualKeyRow)])
            {
                return;
            }

            // Giấu ĐÚNG 1 CHIẾC CHÌA KHÓA VÀNG DUY NHẤT ở độ sâu vừa đẹp (hàng 12..25 trong 60 hàng sâu của 30.000 hộp!)
            // Để người chơi có động lực dùng Trạm Radar, X-Quang, Băng Chuyền & Đội Robot đào xuyên tới đúng tọa độ!
            int minCol = Mathf.Clamp(Cols / 2 - 12, 0, Cols - 1);
            int maxCol = Mathf.Clamp(Cols / 2 + 12, 0, Cols - 1);
            int minRow = Mathf.Clamp(12, 0, Rows - 1);
            int maxRow = Mathf.Clamp(25, 0, Rows - 1);

            for (int attempt = 0; attempt < 90; attempt++)
            {
                int col = Random.Range(minCol, maxCol + 1);
                int row = Random.Range(minRow, maxRow + 1);
                int h = _columnHeights != null ? _columnHeights[ColIdx(col, row)] : 0;
                if (h <= 0) continue;

                int tier = Random.Range(0, Mathf.Min(h, 5));
                int idx = CellIdx(col, row, tier);
                if (_gridTypes[idx] == 0) continue;

                _gridHazards[idx] = (byte)CrateHazardType.None;
                _gridFlags[idx] |= (byte)(FlagKeyShard | FlagHighValue);
                _hasVirtualKey = true;
                _virtualKeyCol = col;
                _virtualKeyRow = row;
                _virtualKeyTier = tier;
                _instancesDirty = true;
                return;
            }

            // Fallback nếu toàn bộ vùng mặt tiền đã bị đào trống: thả 1 hộp Chìa Khóa sống
            Vector3 size = GetSquaredBoxSize(CrateType.CardboardSmall);
            SpawnSingleCrate(new Vector3(Random.Range(-3.5f, 3.5f), 4.8f, OriginZ + 1.5f), Quaternion.identity, CrateType.CardboardSmall, CrateHazardType.None, true, true, size);
        }

        /// <summary>
        /// Kích thước hộp lớn, vuông vắn, đầm tay (cao 0.80-0.84m, rộng 0.92-0.96m) cân đối với mắt Robot 2.05m & Bàn Khui.
        /// </summary>
        public static Vector3 GetSquaredBoxSize(CrateType type)
        {
            switch (type)
            {
                case CrateType.CardboardSmall: return new Vector3(0.92f, 0.80f, 0.92f);
                case CrateType.FragileLoot: return new Vector3(0.92f, 0.80f, 0.92f);
                case CrateType.WoodLocked: return new Vector3(0.96f, 0.84f, 0.96f);
                case CrateType.SteelSealed: return new Vector3(0.96f, 0.84f, 0.96f);
                case CrateType.AnomalousHazard: return new Vector3(0.92f, 0.80f, 0.92f);
                default: return new Vector3(0.92f, 0.80f, 0.92f);
            }
        }

        public static string GetVirtualCratePrompt(in VirtualCrateHit hit)
        {
            string label = hit.CrateType switch
            {
                CrateType.CardboardSmall => "Thùng Carton",
                CrateType.FragileLoot => "Thùng Hàng Dễ Vỡ",
                CrateType.WoodLocked => "Thùng Gia Cố Gỗ",
                CrateType.SteelSealed => "Thùng Đai Thép",
                CrateType.AnomalousHazard => "Thùng Cảnh Báo",
                _ => "Thùng Hàng"
            };

            string stackWarning = hit.Tier < hit.ColumnHeight - 1
                ? $" (Tầng {hit.Tier + 1}/{hit.ColumnHeight} — rút sẽ làm ĐỔ {hit.ColumnHeight - 1 - hit.Tier} hộp trên!)"
                : "";

            return $"{label} #{hit.SerialNumber:N0}{stackWarning} — [Giữ Chuột Trái] Cầm kéo vào Bàn để mở | [Chuột Phải lúc cầm] Ném";
        }

        private static CrateType PickCrateTypeFast(System.Random rng, int row, int tier)
        {
            // Đồng bộ chủ yếu là Thùng Carton & Thùng Hàng tiêu chuẩn — KHÔNG bắt buộc phân tầng khóa cứng!
            double r = rng.NextDouble();
            if (r < 0.62) return CrateType.CardboardSmall;
            if (r < 0.78) return CrateType.FragileLoot;
            if (r < 0.87) return CrateType.WoodLocked;
            if (r < 0.93) return CrateType.SteelSealed;
            return CrateType.AnomalousHazard;
        }

        private static CrateHazardType PickHazardFast(System.Random rng, CrateType type)
        {
            if (type == CrateType.AnomalousHazard)
            {
                double roll = rng.NextDouble();
                if (roll < 0.44) return CrateHazardType.FuseBomb;
                if (roll < 0.72) return CrateHazardType.ElectricShock;
                return CrateHazardType.CrateMimic;
            }
            if (rng.NextDouble() < 0.10)
            {
                return rng.NextDouble() < 0.65 ? CrateHazardType.FuseBomb : CrateHazardType.ElectricShock;
            }
            return CrateHazardType.None;
        }

        private UnboxingCrate SpawnSingleCrate(Vector3 worldPos, Quaternion rot, CrateType type, CrateHazardType hazard, bool isKeyCrate, bool highValue, Vector3 size)
        {
            GameObject go = new GameObject($"Crate_{type}_{_unopenedCrates.Count}");
            go.transform.SetParent(transform, false);
            go.transform.position = worldPos;
            go.transform.rotation = rot;

            UnboxingCrate crate = go.AddComponent<UnboxingCrate>();
            crate.Initialize(this, type, hazard, isKeyCrate, highValue, size, _crateGripMaterial);
            _unopenedCrates.Add(crate);
            return crate;
        }

        /// <summary>
        /// Thả 1 hộp test theo đúng loại/bẫy/chìa khóa ngay trước mặt người chơi để kiểm thử nhanh (Bảng Test [F1]).
        /// </summary>
        public UnboxingCrate SpawnDebugCrate(Vector3 worldPos, CrateType type, CrateHazardType hazard, bool isKeyCrate)
        {
            EnsureInfrastructure();
            Vector3 size = GetSquaredBoxSize(type);
            UnboxingCrate spawned = SpawnSingleCrate(worldPos, Quaternion.identity, type, hazard, isKeyCrate, isKeyCrate || type != CrateType.CardboardSmall, size);
            if (spawned.Body != null) spawned.Body.WakeUp();
            return spawned;
        }

        /// <summary>
        /// Chọn NGẪU NHIÊN 1 ô hộp lộ mặt bất kỳ trên toàn bộ tường 30.000 hộp (kể cả tầng ĐÁY tier = 0 làm đổ sụp chồng trên!),
        /// đảm bảo TUYỆT ĐỐI KHÔNG TRÙNG cột/hộp với các Robot khác (Zero-GC Reservoir Sampling).
        /// </summary>
        public bool TryFindRandomExposedCell(
            HashSet<int> reservedCols,
            int minColSpacing,
            float bottomTierWeight,
            out int col,
            out int row,
            out int tier,
            out Vector3 worldPos,
            int skipCol = -1)
        {
            col = 0; row = 0; tier = 0; worldPos = Vector3.zero;
            if (_columnHeights == null || _virtualCrateCount <= 0) return false;

            // Lượt 1: giữ khoảng cách cột tối thiểu minColSpacing so với các Robot khác để không ai dẫm vào đống đổ của nhau
            if (TryPickRandomExposedInRange(1, Cols - 2, reservedCols, minColSpacing, bottomTierWeight, skipCol, out col, out row, out tier, out worldPos))
            {
                return true;
            }

            // Lượt 2 (fallback khi kho đã gần trống): chỉ cần không trùng đúng cột đang bị giữ chỗ
            return TryPickRandomExposedInRange(1, Cols - 2, reservedCols, 0, bottomTierWeight, skipCol, out col, out row, out tier, out worldPos);
        }

        private bool TryPickRandomExposedInRange(
            int cMin,
            int cMax,
            HashSet<int> reservedCols,
            int minColSpacing,
            float bottomTierWeight,
            int skipCol,
            out int col,
            out int row,
            out int tier,
            out Vector3 worldPos)
        {
            col = 0; row = 0; tier = 0; worldPos = Vector3.zero;
            int chosenCol = -1;
            int chosenRow = 0;
            int chosenHeight = 0;
            int candidateCount = 0;

            for (int c = cMin; c <= cMax; c++)
            {
                if (c == skipCol) continue;
                if (IsColumnConflict(c, reservedCols, minColSpacing)) continue;

                for (int r = 0; r < Rows; r++)
                {
                    int h = _columnHeights[ColIdx(c, r)];
                    if (h <= 0) continue;

                    // Tìm thấy hàng lộ mặt đầu tiên của cột c -> chọn ngẫu nhiên đồng đều toàn bộ các cột khả dụng!
                    candidateCount++;
                    if (Random.Range(0, candidateCount) == 0)
                    {
                        chosenCol = c;
                        chosenRow = r;
                        chosenHeight = h;
                    }
                    break;
                }
            }

            if (chosenCol < 0) return false;

            col = chosenCol;
            row = chosenRow;
            int maxReachableTier = Mathf.Min(chosenHeight - 1, 3);
            // Tỷ lệ cao rút ngay hộp ĐÁY (tier = 0) để toàn bộ chồng hộp phía trên đổ sụp thật sự, hoặc rút ngẫu nhiên tầng 0..3!
            tier = (maxReachableTier <= 0 || Random.value < bottomTierWeight)
                ? 0
                : Random.Range(0, maxReachableTier + 1);
            worldPos = GetCellWorldCenter(col, row, tier);
            return true;
        }

        private static bool IsColumnConflict(int col, HashSet<int> reservedCols, int minColSpacing)
        {
            if (reservedCols == null || reservedCols.Count == 0) return false;
            if (reservedCols.Contains(col)) return true;
            if (minColSpacing <= 0) return false;

            for (int offset = 1; offset <= minColSpacing; offset++)
            {
                if (reservedCols.Contains(col - offset) || reservedCols.Contains(col + offset))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Tìm 1 ô hộp lộ mặt ở hàng nông nhất (front-to-back) trong phân khu cột riêng (minCol..maxCol),
        /// chưa bị Robot khác giữ chỗ, giúp đội Robot đào khoang rộng rãi không tạo hẻm kẹt!
        /// </summary>
        public bool TryFindFrontCellInSector(int minCol, int maxCol, HashSet<int> reservedCols, out int col, out int row, out int tier, out Vector3 worldPos, int skipCol = -1)
        {
            col = 0; row = 0; tier = 0; worldPos = Vector3.zero;
            if (_columnHeights == null || _virtualCrateCount <= 0) return false;

            int cMin = Mathf.Clamp(minCol, 1, Cols - 2);
            int cMax = Mathf.Clamp(maxCol, cMin, Cols - 2);

            if (TryPickShallowestColumnInRange(cMin, cMax, reservedCols, skipCol, out col, out row, out tier, out worldPos))
            {
                return true;
            }

            // Fallback toàn tường nếu phân khu riêng đã đào hết
            return TryPickShallowestColumnInRange(1, Cols - 2, reservedCols, skipCol, out col, out row, out tier, out worldPos);
        }

        private bool TryPickShallowestColumnInRange(int cMin, int cMax, HashSet<int> reservedCols, int skipCol, out int col, out int row, out int tier, out Vector3 worldPos)
        {
            col = 0; row = 0; tier = 0; worldPos = Vector3.zero;
            int bestRow = int.MaxValue;
            int chosenCol = -1;
            int chosenHeight = 0;
            int tieCount = 0;

            for (int c = cMin; c <= cMax; c++)
            {
                if (c == skipCol) continue;
                if (reservedCols != null && reservedCols.Contains(c)) continue;

                for (int r = 0; r < Rows; r++)
                {
                    int h = _columnHeights[ColIdx(c, r)];
                    if (h <= 0) continue;

                    if (r < bestRow)
                    {
                        bestRow = r;
                        chosenCol = c;
                        chosenHeight = h;
                        tieCount = 1;
                    }
                    else if (r == bestRow)
                    {
                        tieCount++;
                        if (Random.Range(0, tieCount) == 0)
                        {
                            chosenCol = c;
                            chosenHeight = h;
                        }
                    }
                    break;
                }
            }

            if (chosenCol < 0) return false;

            col = chosenCol;
            row = bestRow;
            tier = Random.Range(0, Mathf.Min(chosenHeight, 2));
            worldPos = GetCellWorldCenter(col, row, tier);
            return true;
        }

        public bool TryFindFrontCellForRobot(int preferredColOffset, out int col, out int row, out int tier, out Vector3 worldPos)
        {
            int center = Mathf.Clamp(Cols / 2 + preferredColOffset, 4, Cols - 5);
            return TryFindFrontCellInSector(center - 6, center + 6, null, out col, out row, out tier, out worldPos);
        }

        /// <summary>
        /// Chọn NGẪU NHIÊN 1 hộp vật lý rơi bất kỳ (kể cả hộp nằm dưới đáy chồng hộp đổ!),
        /// đảm bảo TUYỆT ĐỐI KHÔNG TRÙNG với các hộp đang được Robot khác giữ chỗ (Zero-GC Reservoir Sampling).
        /// </summary>
        public UnboxingCrate FindRandomLooseCrateForRobot(
            Vector3 fromPos,
            bool wantEmptyShell,
            float maxRange,
            HashSet<UnboxingCrate> reservedCrates = null,
            UnboxingCrate skipCrate = null)
        {
            List<UnboxingCrate> list = wantEmptyShell ? _emptyOpenedCrates : _unopenedCrates;
            UnboxingCrate chosen = null;
            float maxRangeSqr = maxRange * maxRange;
            int totalWeight = 0;

            for (int i = 0; i < list.Count; i++)
            {
                UnboxingCrate c = list[i];
                if (c == null || c == skipCrate || c.IsDestroyedOrConsumed || c.IsBeingCarried || c.IsMountedOnWorkbench || c.IsBombArmed) continue;
                if (reservedCrates != null && reservedCrates.Contains(c)) continue;
                if (wantEmptyShell && !c.IsEmptyReadyToDiscard) continue;
                if (!wantEmptyShell && c.IsFlapsOpen) continue;
                if (c.transform.position.y > 2.6f) continue;

                float sq = (c.transform.position - fromPos).sqrMagnitude;
                if (sq > maxRangeSqr) continue;

                // Cho phép rút bất kỳ hộp nào — kể cả hộp sát sàn dưới đáy đống đổ (trọng số 2 cho hộp đáy, 1 cho hộp trên)
                int weight = c.transform.position.y <= 0.78f ? 2 : 1;
                totalWeight += weight;
                if (Random.Range(0, totalWeight) < weight)
                {
                    chosen = c;
                }
            }
            return chosen;
        }

        public UnboxingCrate FindLooseCrateForRobot(Vector3 fromPos, bool wantEmptyShell, HashSet<UnboxingCrate> reservedCrates = null, UnboxingCrate skipCrate = null)
        {
            List<UnboxingCrate> list = wantEmptyShell ? _emptyOpenedCrates : _unopenedCrates;
            UnboxingCrate best = null;
            float bestSqr = 900f; // bán kính tối đa 30m

            for (int i = 0; i < list.Count; i++)
            {
                UnboxingCrate c = list[i];
                if (c == null || c == skipCrate || c.IsDestroyedOrConsumed || c.IsBeingCarried || c.IsMountedOnWorkbench || c.IsBombArmed) continue;
                if (reservedCrates != null && reservedCrates.Contains(c)) continue;
                if (wantEmptyShell && !c.IsEmptyReadyToDiscard) continue;
                if (!wantEmptyShell && c.IsFlapsOpen) continue;
                if (c.transform.position.y > 1.85f) continue;

                float sq = (c.transform.position - fromPos).sqrMagnitude;
                if (sq < bestSqr)
                {
                    bestSqr = sq;
                    best = c;
                }
            }
            return best;
        }

        /// <summary>
        /// Giải va chạm hình tròn 2D (O(1)) giữa Robot Trợ Lý và toàn bộ Biển 30.000 Hộp Ảo:
        /// Bảo đảm tuyệt đối không có con Robot nào xuyên qua bất kỳ cột hộp nào ở mọi vị trí trong kho!
        /// </summary>
        public bool ResolveCircleAgainstVirtualSea(ref Vector3 worldPos, float radius)
        {
            if (_columnHeights == null || _virtualCrateCount <= 0) return false;

            float minX = OriginX - radius;
            float maxX = OriginX + Cols * CellW + radius;
            float minZ = OriginZ - radius;
            float maxZ = OriginZ + Rows * CellD + radius;
            if (worldPos.x < minX || worldPos.x > maxX || worldPos.z < minZ || worldPos.z > maxZ) return false;

            int cMin = Mathf.Clamp(Mathf.FloorToInt((worldPos.x - radius - OriginX) / CellW), 0, Cols - 1);
            int cMax = Mathf.Clamp(Mathf.FloorToInt((worldPos.x + radius - OriginX) / CellW), 0, Cols - 1);
            int rMin = Mathf.Clamp(Mathf.FloorToInt((worldPos.z - radius - OriginZ) / CellD), 0, Rows - 1);
            int rMax = Mathf.Clamp(Mathf.FloorToInt((worldPos.z + radius - OriginZ) / CellD), 0, Rows - 1);

            bool pushed = false;
            float rSqr = radius * radius;

            for (int r = rMin; r <= rMax; r++)
            {
                float cellMinZ = OriginZ + r * CellD;
                float cellMaxZ = cellMinZ + CellD;
                for (int c = cMin; c <= cMax; c++)
                {
                    if (_columnHeights[ColIdx(c, r)] <= 0) continue;

                    float cellMinX = OriginX + c * CellW;
                    float cellMaxX = cellMinX + CellW;

                    float closestX = Mathf.Clamp(worldPos.x, cellMinX, cellMaxX);
                    float closestZ = Mathf.Clamp(worldPos.z, cellMinZ, cellMaxZ);
                    float dx = worldPos.x - closestX;
                    float dz = worldPos.z - closestZ;
                    float distSqr = dx * dx + dz * dz;

                    if (distSqr < rSqr)
                    {
                        pushed = true;
                        if (distSqr > 1e-6f)
                        {
                            float dist = Mathf.Sqrt(distSqr);
                            float overlap = radius - dist;
                            worldPos.x += (dx / dist) * overlap;
                            worldPos.z += (dz / dist) * overlap;
                        }
                        else
                        {
                            // Tâm robot nằm lọt bên trong ô -> đẩy ra cạnh gần nhất
                            float pushLeft = Mathf.Abs(worldPos.x - cellMinX) + radius;
                            float pushRight = Mathf.Abs(cellMaxX - worldPos.x) + radius;
                            float pushFront = Mathf.Abs(worldPos.z - cellMinZ) + radius;
                            float pushBack = Mathf.Abs(cellMaxZ - worldPos.z) + radius;

                            float best = pushFront;
                            int side = 0; // 0:front(-Z), 1:back(+Z), 2:left(-X), 3:right(+X)
                            if (pushBack < best) { best = pushBack; side = 1; }
                            if (pushLeft < best) { best = pushLeft; side = 2; }
                            if (pushRight < best) { side = 3; }

                            if (side == 0) worldPos.z = cellMinZ - radius;
                            else if (side == 1) worldPos.z = cellMaxZ + radius;
                            else if (side == 2) worldPos.x = cellMinX - radius;
                            else worldPos.x = cellMaxX + radius;
                        }
                    }
                }
            }
            return pushed;
        }

        public bool IsPointBlockedByVirtualSea(Vector3 worldPos, float radius)
        {
            Vector3 probe = worldPos;
            return ResolveCircleAgainstVirtualSea(ref probe, radius);
        }

        public void SpawnCrateMimic(Vector3 worldPos)
        {
            if (_activeMimics.Count >= 4) return;
            GameObject go = new GameObject($"CrateMimic_{_activeMimics.Count}");
            go.transform.SetParent(transform, false);
            go.transform.position = worldPos;
            CrateMimicHazard mimic = go.AddComponent<CrateMimicHazard>();
            mimic.Initialize();
            _activeMimics.Add(mimic);
        }

        public void SpawnKeyShardPickup(Vector3 worldPos)
        {
            GameObject go = new GameObject("GoldenKeyShardPickup");
            go.transform.SetParent(transform, false);
            go.transform.position = worldPos;
            KeyShardPickup pickup = go.AddComponent<KeyShardPickup>();
            pickup.Initialize();
            _activeKeyShards.Add(pickup);

            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.KeyFoundChime, worldPos, 1.0f);
            UnboxItEvents.RaiseToast("TÌM THẤY CHIẾC CHÌA KHÓA VÀNG!! Nhấn [E] lấy ngay!", new Color(1f, 0.88f, 0.22f));
        }

        public UnboxingCrate FindNearestKeyCrate(Vector3 fromPos)
        {
            UnboxingCrate best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _unopenedCrates.Count; i++)
            {
                UnboxingCrate c = _unopenedCrates[i];
                if (c == null || c.IsDestroyedOrConsumed || !c.ContainsKeyShard) continue;
                float sq = (c.transform.position - fromPos).sqrMagnitude;
                if (sq < bestSqr)
                {
                    bestSqr = sq;
                    best = c;
                }
            }
            return best;
        }

        /// <summary>
        /// Trả về tọa độ hộp chứa Mảnh Chìa Khóa gần nhất (kể cả đang là hộp sống HAY đang giấu trong Biển 120.000 Hộp!).
        /// </summary>
        public bool TryGetNearestKeyWorldPosition(Vector3 fromPos, out Vector3 keyWorldPos, out UnboxingCrate liveCrate)
        {
            liveCrate = FindNearestKeyCrate(fromPos);
            if (liveCrate != null)
            {
                keyWorldPos = liveCrate.transform.position;
                return true;
            }

            if (_hasVirtualKey && _columnHeights != null && _virtualKeyTier < _columnHeights[ColIdx(_virtualKeyCol, _virtualKeyRow)])
            {
                keyWorldPos = GetCellWorldCenter(_virtualKeyCol, _virtualKeyRow, _virtualKeyTier);
                return true;
            }

            keyWorldPos = Vector3.zero;
            return false;
        }

        public int NeutralizeHazardsInEmpRadius(Vector3 center, float radius)
        {
            int affected = 0;
            float rSqr = radius * radius;

            for (int i = _activeMimics.Count - 1; i >= 0; i--)
            {
                CrateMimicHazard m = _activeMimics[i];
                if (m != null && !m.IsDead && (m.transform.position - center).sqrMagnitude <= rSqr)
                {
                    m.VaporizeByEmp();
                    affected++;
                }
            }

            for (int i = 0; i < _unopenedCrates.Count; i++)
            {
                UnboxingCrate c = _unopenedCrates[i];
                if (c != null && !c.IsDestroyedOrConsumed && (c.transform.position - center).sqrMagnitude <= rSqr)
                {
                    if (c.TryNeutralizeHazard(ToolId.EmpCannon)) affected++;
                }
            }
            return affected;
        }

        public int ScanCratesInCone(Vector3 origin, Vector3 forward, float range, float minDot, float duration)
        {
            int scanned = 0;
            float rSqr = range * range;

            // 1. Quét toàn bộ hộp vật lý sống
            for (int i = 0; i < _unopenedCrates.Count; i++)
            {
                UnboxingCrate c = _unopenedCrates[i];
                if (c == null || c.IsDestroyedOrConsumed) continue;
                Vector3 toCrate = c.transform.position - origin;
                float sq = toCrate.sqrMagnitude;
                if (sq > rSqr || sq < 0.01f) continue;
                if (Vector3.Dot(forward, toCrate.normalized) >= minDot)
                {
                    c.ApplyXRayScan(duration);
                    scanned++;
                }
            }

            // 2. Quét trực tiếp vào Biển 120.000 Hộp trong tầm quét (soi xuyên thấy Đỏ Nguy Hiểm / Vàng Chìa Khóa!)
            if (_columnHeights != null)
            {
                int minC = Mathf.Clamp(Mathf.FloorToInt((origin.x - range - OriginX) / CellW), 0, Cols - 1);
                int maxC = Mathf.Clamp(Mathf.FloorToInt((origin.x + range - OriginX) / CellW), 0, Cols - 1);
                int minR = Mathf.Clamp(Mathf.FloorToInt((origin.z - range - OriginZ) / CellD), 0, Rows - 1);
                int maxR = Mathf.Clamp(Mathf.FloorToInt((origin.z + range - OriginZ) / CellD), 0, Rows - 1);

                for (int r = minR; r <= maxR; r++)
                {
                    for (int c = minC; c <= maxC; c++)
                    {
                        int h = _columnHeights[ColIdx(c, r)];
                        for (int t = 0; t < h; t++)
                        {
                            int idx = CellIdx(c, r, t);
                            if (_gridTypes[idx] == 0) continue;

                            bool isKey = (_gridFlags[idx] & FlagKeyShard) != 0;
                            bool isHazard = _gridHazards[idx] != (byte)CrateHazardType.None;
                            if (!isKey && !isHazard) continue;

                            Vector3 pos = GetCellWorldCenter(c, r, t);
                            Vector3 toCell = pos - origin;
                            float sq = toCell.sqrMagnitude;
                            if (sq > rSqr || sq < 0.01f) continue;
                            if (Vector3.Dot(forward, toCell.normalized) < minDot) continue;

                            AddOrRefreshVirtualXRay(c, r, t, duration, isHazard, isKey);
                            scanned++;
                        }
                    }
                }
            }

            return scanned;
        }

        private void AddOrRefreshVirtualXRay(int col, int row, int tier, float duration, bool isHazard, bool isKeyOrRare)
        {
            for (int i = 0; i < _xrayVirtualEntries.Count; i++)
            {
                VirtualXRayEntry e = _xrayVirtualEntries[i];
                if (e.Col == col && e.Row == row && e.Tier == tier)
                {
                    e.RemainingTime = Mathf.Max(e.RemainingTime, duration);
                    _xrayVirtualEntries[i] = e;
                    return;
                }
            }
            if (_xrayVirtualEntries.Count >= 64) _xrayVirtualEntries.RemoveAt(0);
            _xrayVirtualEntries.Add(new VirtualXRayEntry
            {
                Col = col,
                Row = row,
                Tier = tier,
                RemainingTime = duration,
                IsHazard = isHazard,
                IsKeyOrRare = isKeyOrRare
            });
        }

        private void UpdateAndDrawVirtualXRay()
        {
            if (_xrayVirtualEntries.Count == 0) return;

            _xrayHazardBatch.Clear();
            _xrayKeyBatch.Clear();
            _xraySafeBatch.Clear();

            float dt = Time.deltaTime;
            for (int i = _xrayVirtualEntries.Count - 1; i >= 0; i--)
            {
                VirtualXRayEntry e = _xrayVirtualEntries[i];
                e.RemainingTime -= dt;
                if (e.RemainingTime <= 0f || _columnHeights == null || e.Tier >= _columnHeights[ColIdx(e.Col, e.Row)])
                {
                    _xrayVirtualEntries.RemoveAt(i);
                    continue;
                }
                _xrayVirtualEntries[i] = e;

                Vector3 pos = GetCellWorldCenter(e.Col, e.Row, e.Tier);
                Matrix4x4 m = Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(0.99f, 0.85f, 0.99f));
                if (e.IsHazard) _xrayHazardBatch.Add(in m);
                else if (e.IsKeyOrRare) _xrayKeyBatch.Add(in m);
                else _xraySafeBatch.Add(in m);
            }

            _xrayHazardBatch.DrawAll(_unitCubeMesh, ProceduralMaterialLibrary.GetXRayOverlayMaterial(true, false));
            _xrayKeyBatch.DrawAll(_unitCubeMesh, ProceduralMaterialLibrary.GetXRayOverlayMaterial(false, true));
            _xraySafeBatch.DrawAll(_unitCubeMesh, ProceduralMaterialLibrary.GetXRayOverlayMaterial(false, false));
        }
    }

    public class KeyShardPickup : MonoBehaviour, IInteractable
    {
        private UnboxingCrate _parentCrate;
        private Transform _visualPivot;
        private bool _insideCrate;

        public void Initialize()
        {
            _insideCrate = false;
            Vector3 p = transform.position;
            if (p.y < 0.65f) p.y = 0.65f;
            transform.position = p;
            BuildKeyVisual();
        }

        public void InitializeInsideCrate(UnboxingCrate parentCrate)
        {
            _parentCrate = parentCrate;
            _insideCrate = true;
            BuildKeyVisual();
        }

        private void BuildKeyVisual()
        {
            GameObject pivot = new GameObject("KeyVisualPivot");
            pivot.transform.SetParent(transform, false);
            ProceduralMeshFactory.BuildGoldenKeyModel(pivot.transform, true);
            _visualPivot = pivot.transform;

            GameObject glow = new GameObject("KeyShardLight");
            glow.transform.SetParent(transform, false);
            Light l = glow.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.85f, 0.25f);
            l.range = 6.0f;
            l.intensity = 9.0f;

            SphereCollider col = gameObject.AddComponent<SphereCollider>();
            col.radius = _insideCrate ? 0.42f : 0.58f;
        }

        private void Update()
        {
            if (_visualPivot != null)
            {
                _visualPivot.Rotate(Vector3.up, 110f * Time.deltaTime, Space.Self);
                float bob = _insideCrate ? 0.06f : 0.14f;
                _visualPivot.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 4.2f) * bob, 0f);
            }
        }

        public string GetInteractionPrompt() => "[E] Lấy CHIẾC CHÌA KHÓA VÀNG!";
        public bool CanInteract() => true;

        public void OnInteract(GameObject interactor)
        {
            _parentCrate?.NotifyInsideItemCollected();
            UnboxItGameManager.Instance?.CollectKeyShard();
            Destroy(gameObject);
        }
    }
}
