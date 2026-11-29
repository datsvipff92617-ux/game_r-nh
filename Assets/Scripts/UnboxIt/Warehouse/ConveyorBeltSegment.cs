using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Vùng lực kéo vật lý trên mỗi đoạn Băng Chuyền:
    /// Hỗ trợ đẩy mượt Hộp Hàng (UnboxingCrate), Phế Liệu (ScrapItem) và Băng Dính Rác (PeeledWasteStrip),
    /// đồng thời tự cân giữa tim băng chuyền để hộp không văng lệch khỏi ray chắn khi leo dốc vào Máy Ép / Máy Bóc!
    /// </summary>
    public class ConveyorBeltSegment : MonoBehaviour
    {
        public PlacedConveyorPiece OwnerPiece { get; set; }

        private Vector3 _pushDirection = Vector3.forward;
        private Vector3 _beltRight = Vector3.right;
        private float _speed;
        private bool _isRamp;

        public void Initialize(Vector3 pushDir, Vector3 beltRight = default, bool isRamp = false)
        {
            _pushDirection = pushDir.sqrMagnitude > 0.001f ? pushDir.normalized : Vector3.forward;
            _beltRight = beltRight.sqrMagnitude > 0.001f ? beltRight.normalized : Vector3.Cross(Vector3.up, _pushDirection).normalized;
            _isRamp = isRamp;
        }

        public void SetSpeed(float speed)
        {
            _speed = speed;
        }

        private void OnTriggerStay(Collider other)
        {
            if (_speed <= 0.01f || other == null) return;

            Rigidbody targetBody = null;
            if (other.TryGetComponent(out ScrapItem scrap) && !scrap.IsConsumed && !scrap.IsBeingCarried)
            {
                targetBody = scrap.Body;
            }
            else if (other.TryGetComponent(out PeeledWasteStrip strip) && !strip.IsConsumed && !strip.IsBeingCarried)
            {
                targetBody = strip.Body;
            }
            else
            {
                UnboxingCrate crate = other.GetComponentInParent<UnboxingCrate>();
                if (crate != null && !crate.IsDestroyedOrConsumed && !crate.IsBeingCarried && !crate.IsMountedOnWorkbench && crate.Body != null && !crate.Body.isKinematic)
                {
                    targetBody = crate.Body;
                }
            }

            if (targetBody == null) return;
            targetBody.WakeUp();

            // Lực kéo chính theo hướng mũi tên + lực cân nhẹ về giữa tim băng chuyền tránh rơi ra 2 mép
            Vector3 offset = targetBody.position - transform.position;
            float sideOff = Vector3.Dot(offset, _beltRight);
            Vector3 centerPull = -_beltRight * Mathf.Clamp(sideOff * 2.4f, -2.2f, 2.2f);

            Vector3 desired = _pushDirection * _speed + centerPull;
            Vector3 current = targetBody.linearVelocity;
            float nextY = _isRamp ? Mathf.Lerp(current.y, desired.y + 0.55f, Time.fixedDeltaTime * 11f) : Mathf.Max(current.y, desired.y);
            targetBody.linearVelocity = new Vector3(
                Mathf.Lerp(current.x, desired.x, Time.fixedDeltaTime * 10f),
                nextY,
                Mathf.Lerp(current.z, desired.z, Time.fixedDeltaTime * 10f));
        }
    }
}
