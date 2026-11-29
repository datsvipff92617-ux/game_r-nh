using UnityEngine;

namespace UnboxIt
{
    public enum PeelAnimStyle
    {
        FlapSwingOpen, // Cánh bìa carton gập bản lề bung mở ra ngoài
        TapeCurlPeel,  // Dải băng dính / màng bọc cuộn xoăn lật ra ngoài
        PlankPrySnap,  // Ván gỗ bật ngửa bung đinh ra ngoài
        PopBurst       // Xốp nổ / tôn hàn / giấy gói bật bung
    }

    /// <summary>
    /// Thực hiện hoạt ảnh bóc/lật/mở nắp vật lý 0.35s trước khi tách hẳn thành phế liệu rơi xuống sàn.
    /// </summary>
    public class PeelOffAnimator : MonoBehaviour
    {
        private PeelAnimStyle _style;
        private Vector3 _outwardNormal;
        private Vector3 _startPos;
        private Quaternion _startRot;
        private Vector3 _startScale;
        private Vector3 _hingeAxis;
        private Vector3 _hingePoint;
        private float _duration;
        private float _elapsed;

        private PieceKind _kind;
        private LayerType _layerType;
        private float _weightKg;
        private float _baseValue;
        private float _efficiencyMult;
        private Material _scrapMaterial;
        private bool _spawnedScrap;

        public void BeginPeel(
            PeelAnimStyle style,
            Vector3 outwardNormal,
            PieceKind kind,
            LayerType layerType,
            float weightKg,
            float baseValue,
            float efficiencyMult,
            Material scrapMat)
        {
            _style = style;
            _outwardNormal = outwardNormal.normalized;
            _kind = kind;
            _layerType = layerType;
            _weightKg = weightKg;
            _baseValue = baseValue;
            _efficiencyMult = efficiencyMult;
            _scrapMaterial = scrapMat;

            // Tắt collider ngay để không cản tia raycast hoặc nhân vật trong lúc đang lật bung ra
            Collider[] cols = GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;

            transform.SetParent(null, true);
            _startPos = transform.position;
            _startRot = transform.rotation;
            _startScale = transform.lossyScale;

            // Tính trục bản lề ở mép dưới (hoặc mép bên) để tấm bìa/ván gập ngửa ra ngoài giống thật!
            Vector3 sideAxis = Vector3.Cross(Vector3.up, _outwardNormal);
            if (sideAxis.sqrMagnitude < 0.01f) sideAxis = Vector3.right;
            _hingeAxis = sideAxis.normalized;

            float halfHeight = Mathf.Abs(Vector3.Dot(_outwardNormal, Vector3.up)) > 0.7f
                ? _startScale.z * 0.5f
                : _startScale.y * 0.5f;
            Vector3 downDir = Mathf.Abs(Vector3.Dot(_outwardNormal, Vector3.up)) > 0.7f
                ? Vector3.back
                : Vector3.down;
            _hingePoint = _startPos + downDir * halfHeight;

            _duration = style == PeelAnimStyle.FlapSwingOpen ? 0.38f : 0.30f;
            _elapsed = 0f;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);

            switch (_style)
            {
                case PeelAnimStyle.FlapSwingOpen:
                {
                    float angle = Mathf.Lerp(0f, 108f, easeOut);
                    Quaternion swing = Quaternion.AngleAxis(angle, _hingeAxis);
                    Vector3 offset = swing * (_startPos - _hingePoint);
                    transform.position = _hingePoint + offset + _outwardNormal * (0.14f * easeOut);
                    transform.rotation = swing * _startRot;
                    break;
                }
                case PeelAnimStyle.TapeCurlPeel:
                {
                    float angle = Mathf.Lerp(0f, 145f, easeOut);
                    Quaternion curl = Quaternion.AngleAxis(angle, _hingeAxis);
                    transform.position = _startPos + _outwardNormal * (0.42f * easeOut) + Vector3.up * (0.12f * Mathf.Sin(t * Mathf.PI));
                    transform.rotation = curl * _startRot;
                    transform.localScale = new Vector3(
                        _startScale.x * Mathf.Lerp(1f, 0.55f, easeOut),
                        _startScale.y * Mathf.Lerp(1f, 0.45f, easeOut),
                        _startScale.z * Mathf.Lerp(1f, 1.8f, easeOut)
                    );
                    break;
                }
                case PeelAnimStyle.PlankPrySnap:
                {
                    float angle = Mathf.Lerp(0f, 75f, easeOut);
                    Quaternion pry = Quaternion.AngleAxis(angle, _hingeAxis);
                    transform.position = _startPos + _outwardNormal * (0.55f * easeOut) + Vector3.up * (0.22f * Mathf.Sin(t * Mathf.PI));
                    transform.rotation = pry * _startRot;
                    break;
                }
                default:
                {
                    transform.position = _startPos + _outwardNormal * (0.45f * easeOut) + Vector3.up * (0.18f * Mathf.Sin(t * Mathf.PI));
                    transform.rotation = Quaternion.Euler(25f * easeOut, 35f * easeOut, 0f) * _startRot;
                    transform.localScale = _startScale * Mathf.Lerp(1f, 0.82f, easeOut);
                    break;
                }
            }

            if (t >= 1f && !_spawnedScrap)
            {
                _spawnedScrap = true;
                SpawnFinalScrapItem();
                Destroy(gameObject);
            }
        }

        private void SpawnFinalScrapItem()
        {
            GameObject scrapObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            scrapObj.name = $"Scrap_{_kind}";
            scrapObj.transform.position = transform.position + _outwardNormal * 0.12f;
            scrapObj.transform.rotation = transform.rotation;

            scrapObj.transform.localScale = new Vector3(
                Mathf.Clamp(_startScale.x * 0.48f, 0.22f, 0.68f),
                Mathf.Clamp(_startScale.y * 0.48f, 0.14f, 0.58f),
                Mathf.Clamp(_startScale.z * 0.65f, 0.06f, 0.34f)
            );

            MeshRenderer mr = scrapObj.GetComponent<MeshRenderer>();
            if (mr != null && _scrapMaterial != null) mr.sharedMaterial = _scrapMaterial;

            Rigidbody rb = scrapObj.AddComponent<Rigidbody>();
            ScrapItem scrap = scrapObj.AddComponent<ScrapItem>();
            scrap.Initialize(_kind, _layerType, _weightKg, _baseValue, _efficiencyMult);

            Vector3 popImpulse = _outwardNormal * Random.Range(2.0f, 3.8f) + Vector3.up * Random.Range(0.8f, 1.8f);
            rb.AddForce(popImpulse, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 3.0f, ForceMode.Impulse);
        }
    }
}
