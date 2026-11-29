using System.Collections.Generic;
using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Mảnh phế liệu vật lý rơi xuống sàn kho sau khi bóc/phá. Hỗ trợ nhặt vào túi, bưng bằng lực lò xo, băng chuyền, máy hút & robot.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ScrapItem : MonoBehaviour, IInteractable
    {
        public static readonly List<ScrapItem> ActiveScraps = new List<ScrapItem>(160);

        public PieceKind SourceKind { get; private set; }
        public LayerType SourceLayer { get; private set; }
        public float WeightKg { get; private set; }
        public float BaseValue { get; private set; }
        public float EfficiencyMultiplier { get; private set; }
        public bool IsReservedByRobot { get; set; }
        public bool IsBeingCarried { get; set; }
        public bool IsConsumed { get; private set; }

        public Rigidbody Body { get; private set; }
        private Collider _collider;
        private float _spawnTime;

        public int EffectiveValue => Mathf.Max(1, Mathf.RoundToInt(BaseValue * EfficiencyMultiplier));

        public void Initialize(PieceKind kind, LayerType layer, float weightKg, float baseValue, float efficiencyMultiplier)
        {
            SourceKind = kind;
            SourceLayer = layer;
            WeightKg = weightKg;
            BaseValue = baseValue;
            EfficiencyMultiplier = Mathf.Max(1f, efficiencyMultiplier);
            _spawnTime = Time.time;

            Body = GetComponent<Rigidbody>();
            _collider = GetComponent<Collider>();
            Body.mass = Mathf.Clamp(weightKg * 0.45f, 0.25f, 4.5f);
            Body.linearDamping = 0.6f;
            Body.angularDamping = 1.1f;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            if (!ActiveScraps.Contains(this))
                ActiveScraps.Add(this);

            EnforceActiveLimit();
        }

        private void OnDestroy()
        {
            ActiveScraps.Remove(this);
        }

        public static void ClearAllActive()
        {
            ActiveScraps.Clear();
        }

        private static void EnforceActiveLimit()
        {
            if (ActiveScraps.Count <= GameBalanceConfig.MaxActiveScrapRigidbodies) return;

            ScrapItem oldest = null;
            float oldestTime = float.MaxValue;
            for (int i = 0; i < ActiveScraps.Count; i++)
            {
                ScrapItem s = ActiveScraps[i];
                if (s == null || s.IsConsumed || s.IsBeingCarried || s.IsReservedByRobot) continue;
                if (s._spawnTime < oldestTime)
                {
                    oldestTime = s._spawnTime;
                    oldest = s;
                }
            }

            if (oldest != null)
            {
                // Tự động gom giá trị vào mảnh khác gần đó để không mất tiền của người chơi khi sàn quá đầy
                ScrapItem recipient = null;
                for (int i = 0; i < ActiveScraps.Count; i++)
                {
                    ScrapItem s = ActiveScraps[i];
                    if (s != null && s != oldest && !s.IsConsumed)
                    {
                        recipient = s;
                        break;
                    }
                }
                if (recipient != null)
                {
                    recipient.WeightKg += oldest.WeightKg;
                    recipient.BaseValue += oldest.BaseValue * oldest.EfficiencyMultiplier;
                }
                oldest.ConsumeAndDestroy();
            }
        }

        public void ConsumeAndDestroy()
        {
            if (IsConsumed) return;
            IsConsumed = true;
            ActiveScraps.Remove(this);
            Destroy(gameObject);
        }

        public void SetCarriedState(bool carried)
        {
            IsBeingCarried = carried;
            if (Body != null)
            {
                Body.useGravity = !carried;
                Body.linearDamping = carried ? 4f : 0.6f;
            }
        }

        public string GetInteractionPrompt()
        {
            string eff = EfficiencyMultiplier > 1.05f ? $" (Gọn x{EfficiencyMultiplier:0.00})" : string.Empty;
            return $"[E] Nhặt phế liệu (~${EffectiveValue}{eff}) | [Chuột Phải] Bưng ném";
        }

        public bool CanInteract() => !IsConsumed;

        public void OnInteract(GameObject interactor)
        {
            if (IsConsumed) return;
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null) return;

            if (gm.TryCollectScrapToBag(this))
            {
                ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.ScrapPickup, 0.5f, 0.95f, 1.12f);
            }
            else
            {
                UnboxItEvents.RaiseToast("Túi rác đã đầy! Đưa sang Máy Ép Phế Liệu (bên trái) hoặc nâng cấp Túi.", new Color(1f, 0.78f, 0.25f));
            }
        }

        public void SetColliderEnabled(bool enabledState)
        {
            if (_collider != null) _collider.enabled = enabledState;
        }
    }
}
