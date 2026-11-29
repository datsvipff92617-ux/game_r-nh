using System.Collections.Generic;
using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Băng chuyền giao hàng đặt ngay sát Quầy Mua:
    /// Khi người chơi mua dụng cụ cầm tay (Dao, X-Quang, Xà Beng, Găng Từ Tính, Máy Cắt Plasma, Súng EMP),
    /// cửa hầm bật sáng và mô hình 3D thực tế của món đồ chạy dọc băng chuyền con lăn tới khay nhận để người chơi ra nhặt [E]!
    /// </summary>
    public class DeliveryConveyor : MonoBehaviour
    {
        private const float BeltLength = 5.6f;
        private const float BeltHeight = 0.92f;
        private const float DeliverySpeed = 2.6f;

        private readonly List<Transform> _rollers = new List<Transform>();
        private readonly List<DeliveredToolPickup> _activeDeliveries = new List<DeliveredToolPickup>();
        private Material _beltMat;
        private Light _chuteBeaconLight;
        private float _uvOffset;
        private float _beaconFlashTimer;

        private Vector3 StartLocalPos => new Vector3(0f, BeltHeight + 0.16f, BeltLength * 0.45f);
        private Vector3 EndLocalPos => new Vector3(0f, BeltHeight + 0.16f, -BeltLength * 0.42f);

        public void BuildDeliveryConveyor(Vector3 worldPos)
        {
            transform.position = worldPos;

            Material frameDark = ProceduralMaterialLibrary.GetSolid("DelivFrameDark", new Color(0.15f, 0.18f, 0.22f), 0.45f, 0.72f);
            Material chrome = ProceduralMaterialLibrary.GetSolid("ToolChromeSteel", new Color(0.84f, 0.88f, 0.92f), 0.85f, 0.94f);
            Material hazard = ProceduralMaterialLibrary.GetHazardStripeMaterial();
            Material greenGlow = ProceduralMaterialLibrary.GetSolid("ToolGreenGlow", new Color(0.25f, 1.0f, 0.55f), 0.9f, 0f, new Color(0.35f, 2.0f, 0.85f));
            _beltMat = ProceduralMaterialLibrary.GetConveyorBeltMaterial();

            // Chân đỡ & khung sườn băng chuyền
            ProceduralMeshFactory.CreateBeveledBox("LegBack", new Vector3(0f, BeltHeight * 0.46f, BeltLength * 0.36f), new Vector3(1.15f, BeltHeight * 0.92f, 0.24f), frameDark, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("LegFront", new Vector3(0f, BeltHeight * 0.46f, -BeltLength * 0.36f), new Vector3(1.15f, BeltHeight * 0.92f, 0.24f), frameDark, transform, true);

            ProceduralMeshFactory.CreateBeveledBox("BeltBed", new Vector3(0f, BeltHeight - 0.04f, 0f), new Vector3(1.12f, 0.12f, BeltLength), _beltMat, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("RailLeft", new Vector3(-0.62f, BeltHeight + 0.08f, 0f), new Vector3(0.10f, 0.24f, BeltLength), hazard, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("RailRight", new Vector3(0.62f, BeltHeight + 0.08f, 0f), new Vector3(0.10f, 0.24f, BeltLength), hazard, transform, true);

            // Dãy con lăn thép quay dọc theo băng chuyền
            _rollers.Clear();
            int rollerCount = 11;
            for (int i = 0; i < rollerCount; i++)
            {
                float z = Mathf.Lerp(-BeltLength * 0.45f, BeltLength * 0.45f, i / (float)(rollerCount - 1));
                GameObject r = ProceduralMeshFactory.CreateCylinder($"Roller_{i}", new Vector3(0f, BeltHeight + 0.02f, z), new Vector3(0.08f, 1.06f, 0.08f), chrome, transform, Quaternion.Euler(0f, 0f, 90f));
                _rollers.Add(r.transform);
            }

            // Cổng hầm xuất hàng ở đầu băng chuyền (+Z)
            ProceduralMeshFactory.CreateBeveledBox("DeliveryTunnel", new Vector3(0f, BeltHeight + 0.56f, BeltLength * 0.48f), new Vector3(1.48f, 1.18f, 0.72f), frameDark, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("TunnelArchGlow", new Vector3(0f, BeltHeight + 1.02f, BeltLength * 0.40f), new Vector3(1.12f, 0.12f, 0.12f), greenGlow, transform);

            GameObject beaconObj = new GameObject("DeliveryBeaconLight");
            beaconObj.transform.SetParent(transform, false);
            beaconObj.transform.localPosition = new Vector3(-0.4f, BeltHeight + 1.35f, BeltLength * 0.35f);
            _chuteBeaconLight = beaconObj.AddComponent<Light>();
            _chuteBeaconLight.type = LightType.Point;
            _chuteBeaconLight.color = new Color(0.32f, 1f, 0.58f);
            _chuteBeaconLight.range = 7.5f;
            _chuteBeaconLight.intensity = 5.0f;

            // Khay đón hàng cuối băng chuyền (-Z)
            ProceduralMeshFactory.CreateBeveledBox("PickupStopBumper", new Vector3(0f, BeltHeight + 0.12f, -BeltLength * 0.50f), new Vector3(1.26f, 0.30f, 0.16f), hazard, transform, true);

            GameObject signObj = new GameObject("DeliverySign");
            signObj.transform.SetParent(transform, false);
            signObj.transform.localPosition = new Vector3(-0.75f, BeltHeight + 1.65f, 0f);
            signObj.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            TextMesh tm = signObj.AddComponent<TextMesh>();
            tm.text = "BĂNG CHUYỀN GIAO HÀNG\nCông cụ mua xong sẽ chạy tới đây — bấm [E] nhận!";
            tm.fontSize = 32;
            tm.characterSize = 0.068f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.55f, 1f, 0.76f);
        }

        public void DispatchToolDelivery(ToolId tool, int newLevel, string displayName)
        {
            GameObject pkgObj = new GameObject($"Delivery_{tool}_Lv{newLevel}");
            pkgObj.transform.SetParent(transform, false);
            pkgObj.transform.localPosition = StartLocalPos;

            DeliveredToolPickup pickup = pkgObj.AddComponent<DeliveredToolPickup>();
            pickup.Initialize(this, tool, newLevel, displayName, StartLocalPos, EndLocalPos);
            _activeDeliveries.Add(pickup);

            _beaconFlashTimer = 3.2f;
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ConveyorDeliveryChime, transform.position, 0.9f);
        }

        public void ClearAllDeliveries()
        {
            for (int i = 0; i < _activeDeliveries.Count; i++)
            {
                if (_activeDeliveries[i] != null) Destroy(_activeDeliveries[i].gameObject);
            }
            _activeDeliveries.Clear();
        }

        internal void NotifyPickedUp(DeliveredToolPickup pickup)
        {
            _activeDeliveries.Remove(pickup);
        }

        private void Update()
        {
            // Dọn các phần tử null
            for (int i = _activeDeliveries.Count - 1; i >= 0; i--)
            {
                if (_activeDeliveries[i] == null) _activeDeliveries.RemoveAt(i);
            }

            bool movingAny = false;
            for (int i = 0; i < _activeDeliveries.Count; i++)
            {
                // Xếp hàng gọn nếu có nhiều món giao liên tiếp
                float slotOffsetZ = i * 0.82f;
                Vector3 targetLocal = EndLocalPos + new Vector3(0f, 0f, slotOffsetZ);
                if (_activeDeliveries[i].AdvanceAlongBelt(targetLocal, DeliverySpeed * Time.deltaTime))
                {
                    movingAny = true;
                }
            }

            float spinRate = movingAny ? 260f : 32f;
            for (int i = 0; i < _rollers.Count; i++)
            {
                if (_rollers[i] != null) _rollers[i].Rotate(Vector3.up, spinRate * Time.deltaTime, Space.Self);
            }

            if (_beltMat != null)
            {
                _uvOffset = Mathf.Repeat(_uvOffset + (movingAny ? 0.85f : 0.10f) * Time.deltaTime, 1f);
                _beltMat.SetTextureOffset("_BaseMap", new Vector2(_uvOffset, 0f));
            }

            if (_beaconFlashTimer > 0f)
            {
                _beaconFlashTimer -= Time.deltaTime;
                if (_chuteBeaconLight != null)
                {
                    _chuteBeaconLight.intensity = 6.5f + Mathf.Sin(Time.time * 16f) * 5.5f;
                }
            }
            else if (_chuteBeaconLight != null)
            {
                _chuteBeaconLight.intensity = _activeDeliveries.Count > 0 ? 7.5f : 3.5f;
            }
        }
    }

    /// <summary>
    /// Món công cụ 3D thực tế đang nằm trên khay chạy dọc Băng Chuyền Giao Hàng. Người chơi nhấn [E] để nhận & gắn lên Tay Robot!
    /// </summary>
    public class DeliveredToolPickup : MonoBehaviour, IInteractable
    {
        private DeliveryConveyor _conveyor;
        private ToolId _tool;
        private int _level;
        private string _displayName;
        private Transform _modelPivot;
        private bool _arrived;

        public void Initialize(DeliveryConveyor conveyor, ToolId tool, int level, string displayName, Vector3 startLocal, Vector3 endLocal)
        {
            _conveyor = conveyor;
            _tool = tool;
            _level = level;
            _displayName = displayName;
            transform.localPosition = startLocal;

            Material trayMat = ProceduralMaterialLibrary.GetSolid("DeliveryTray", new Color(0.22f, 0.26f, 0.32f), 0.55f, 0.72f);
            Material ringMat = ProceduralMaterialLibrary.GetSolid("ToolGreenGlow", new Color(0.25f, 1.0f, 0.55f), 0.9f, 0f, new Color(0.35f, 2.0f, 0.85f));

            // Khay vận chuyển thép có viền sáng + mô hình 3D thật của dụng cụ nằm nổi trên khay
            ProceduralMeshFactory.CreateBeveledBox("CarryTray", new Vector3(0f, 0.04f, 0f), new Vector3(0.68f, 0.08f, 0.68f), trayMat, transform);
            ProceduralMeshFactory.CreateTorus("PickupRingGlow", 0.36f, 0.022f, new Vector3(0f, 0.09f, 0f), Vector3.one, ringMat, transform);

            GameObject pivot = new GameObject("DeliveredModelPivot");
            pivot.transform.SetParent(transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0.34f, 0f);
            pivot.transform.localScale = Vector3.one * 1.45f;
            ProceduralMeshFactory.BuildRealisticToolModel(tool, pivot.transform, out _);
            _modelPivot = pivot.transform;

            BoxCollider col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.30f, 0f);
            col.size = new Vector3(0.80f, 0.68f, 0.80f);
        }

        public bool AdvanceAlongBelt(Vector3 targetLocal, float maxStep)
        {
            Vector3 cur = transform.localPosition;
            Vector3 next = Vector3.MoveTowards(cur, targetLocal, maxStep);
            transform.localPosition = next;
            bool stillMoving = (targetLocal - next).sqrMagnitude > 0.0004f;
            if (!stillMoving && !_arrived)
            {
                _arrived = true;
                UnboxItEvents.RaiseToast($"Hàng đã tới băng chuyền: {_displayName}! Ra khay nhận nhấn [E].", new Color(0.45f, 1f, 0.68f));
            }
            return stillMoving;
        }

        private void Update()
        {
            if (_modelPivot != null)
            {
                _modelPivot.Rotate(Vector3.up, 72f * Time.deltaTime, Space.Self);
                _modelPivot.localPosition = new Vector3(0f, 0.34f + Mathf.Sin(Time.time * 3.5f) * 0.04f, 0f);
            }
        }

        public string GetInteractionPrompt()
        {
            return $"[E] Nhận & Lắp lên Tay Robot: {_displayName} (Lv.{_level})";
        }

        public bool CanInteract() => true;

        public void OnInteract(GameObject interactor)
        {
            UnboxItGameManager gm = UnboxItGameManager.Instance;
            gm?.ClaimDeliveredTool(_tool, _level, _displayName);
            _conveyor?.NotifyPickedUp(this);
            Destroy(gameObject);
        }
    }
}
