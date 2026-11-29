using System.Collections.Generic;
using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Tờ băng dính cuộn cong (hoặc thanh nẹp gỗ / dây đai thép) vừa được lột khỏi nắp thùng theo kiểu gọt khoai tây:
    /// - Pha 1 (0.24s): Cuộn cong bóc lên mượt mà ngay trên mặt hộp theo nhát rọc của người chơi!
    /// - Pha 2: Rơi vật lý xuống mặt bàn / sàn nhà bên dưới và chất đống nếu không dọn!
    /// - Dọn siêu dễ: Nhấn [E] quét gom toàn bộ tờ băng dính trong bán kính 1.85m vào khoang Robot để đổ vào Máy Phân Hủy,
    ///   hoặc bấm [Chuột Phải] bưng ném thẳng vào phễu Máy Phân Hủy bên trái!
    /// </summary>
    public class PeeledWasteStrip : MonoBehaviour, IInteractable
    {
        public static readonly List<PeeledWasteStrip> ActiveStrips = new List<PeeledWasteStrip>(80);

        public bool IsConsumed { get; private set; }
        public bool IsBeingCarried { get; private set; }
        public float CashValue { get; private set; }
        public float WeightKg { get; private set; }
        public Rigidbody Body { get; private set; }

        private bool _isPeelingAnim;
        private float _peelTimer;
        private const float PeelAnimDuration = 0.24f;
        private Vector3 _peelStartPos;
        private Vector3 _peelEndPos;
        private Quaternion _peelStartRot;
        private Quaternion _peelEndRot;
        private Vector3 _launchVelocity;
        private BoxCollider _collider;

        public static void ClearAllActive()
        {
            ActiveStrips.Clear();
        }

        public static PeeledWasteStrip SpawnPeelingRibbon(
            Vector3 startWorldPos,
            Quaternion startWorldRot,
            Vector3 peelSideDir,
            Material stripMat,
            float cashValue,
            float weightKg,
            bool isRigidSlat = false)
        {
            GameObject go = new GameObject(isRigidSlat ? "PeeledSealSlat" : "PeeledTapeRibbon");
            go.transform.position = startWorldPos;
            go.transform.rotation = startWorldRot;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = isRigidSlat
                ? ProceduralMeshFactory.GetBeveledBoxMesh(0.12f)
                : ProceduralMeshFactory.GetCurledTapeRibbonMesh(12);

            if (isRigidSlat)
            {
                go.transform.localScale = new Vector3(0.11f, 0.032f, 0.44f);
            }

            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = stripMat;

            PeeledWasteStrip strip = go.AddComponent<PeeledWasteStrip>();
            strip.Initialize(startWorldPos, startWorldRot, peelSideDir, cashValue, weightKg, isRigidSlat);
            return strip;
        }

        private void Initialize(Vector3 startPos, Quaternion startRot, Vector3 peelSideDir, float cashValue, float weightKg, bool isRigidSlat)
        {
            CashValue = Mathf.Max(2f, cashValue);
            WeightKg = Mathf.Max(0.15f, weightKg);

            _isPeelingAnim = true;
            _peelTimer = 0f;
            _peelStartPos = startPos;
            Vector3 side = peelSideDir.sqrMagnitude > 0.01f ? peelSideDir.normalized : Vector3.right;
            _peelEndPos = startPos + Vector3.up * 0.24f + side * 0.34f;
            _peelStartRot = startRot;
            _peelEndRot = startRot * Quaternion.Euler(-52f, Random.Range(-35f, 35f), Random.Range(-45f, 45f));
            _launchVelocity = side * Random.Range(1.4f, 2.6f) + Vector3.up * Random.Range(0.8f, 1.5f) + Vector3.back * Random.Range(0.2f, 0.9f);

            _collider = gameObject.AddComponent<BoxCollider>();
            _collider.size = isRigidSlat ? Vector3.one : new Vector3(0.22f, 0.14f, 0.44f);
            _collider.enabled = false; // Bật collider sau khi lột rời khỏi nắp hộp để không vướng hộp

            if (!ActiveStrips.Contains(this)) ActiveStrips.Add(this);
            EnforceLimit();
        }

        private static void EnforceLimit()
        {
            while (ActiveStrips.Count > GameBalanceConfig.MaxActiveWasteStripsOnFloor)
            {
                PeeledWasteStrip oldest = ActiveStrips[0];
                ActiveStrips.RemoveAt(0);
                if (oldest != null && !oldest.IsBeingCarried && !oldest.IsConsumed)
                {
                    oldest.ConsumeAndDestroy();
                }
            }
        }

        private void Update()
        {
            if (!_isPeelingAnim || IsConsumed) return;

            _peelTimer += Time.deltaTime;
            float t = Mathf.Clamp01(_peelTimer / PeelAnimDuration);
            // Đường cong lột cong lên như gọt vỏ khoai tây rồi tung nhẹ rơi xuống bàn/sàn!
            float arc = Mathf.Sin(t * Mathf.PI) * 0.12f;
            transform.position = Vector3.Lerp(_peelStartPos, _peelEndPos, t) + Vector3.up * arc;
            transform.rotation = Quaternion.Slerp(_peelStartRot, _peelEndRot, t);

            if (t >= 1f)
            {
                _isPeelingAnim = false;
                if (_collider != null) _collider.enabled = true;
                Body = gameObject.AddComponent<Rigidbody>();
                Body.mass = 0.25f;
                Body.linearDamping = 1.2f;
                Body.angularDamping = 1.6f;
                Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                Body.AddForce(_launchVelocity, ForceMode.Impulse);
                Body.AddTorque(Random.insideUnitSphere * 3.5f, ForceMode.Impulse);
            }
        }

        public void SetCarriedState(bool carried)
        {
            IsBeingCarried = carried;
            if (Body != null)
            {
                Body.useGravity = !carried;
                Body.linearDamping = carried ? 4.5f : 1.2f;
            }
        }

        public void ConsumeAndDestroy()
        {
            if (IsConsumed) return;
            IsConsumed = true;
            ActiveStrips.Remove(this);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            ActiveStrips.Remove(this);
        }

        public string GetInteractionPrompt()
        {
            return $"[E] Quét gom tờ băng dính xung quanh (đem bỏ Máy Phân Hủy) | [Chuột Phải] Cầm ném";
        }

        public bool CanInteract() => !IsConsumed && !_isPeelingAnim;

        public void OnInteract(GameObject interactor)
        {
            if (!CanInteract()) return;
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null) return;

            // Quét gom nhanh bản thân & toàn bộ tờ băng dính nằm gần trong bán kính 1.85m!
            int swept = gm.SweepNearbyWasteStrips(transform.position, GameBalanceConfig.WasteSweepPickupRadius);
            if (swept > 0)
            {
                ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.ScrapPickup, 0.55f, 1.05f, 1.22f);
                if (swept > 1)
                {
                    UnboxItEvents.RaiseToast($"Đã quét gọn {swept} tờ băng dính vào khoang — mang sang Máy Phân Hủy bên trái!", new Color(0.65f, 0.96f, 0.78f));
                }
            }
            else
            {
                UnboxItEvents.RaiseToast("Khoang chứa Robot đã đầy! Trút sang Máy Phân Hủy bên trái [E] trước.", new Color(1f, 0.78f, 0.25f));
            }
        }
    }
}
