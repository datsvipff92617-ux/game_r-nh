using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Studio 3D tách biệt (đặt ngầm tại Y = -120m) xuất RenderTexture 512x512 trực tiếp lên Bảng Mua Đồ:
    /// Hiển thị mô hình 3D thực tế đang xoay & chạy hoạt ảnh động của đúng món công cụ / cỗ máy người chơi đang chọn!
    /// Chỉ bật Camera khi mở Cửa Hàng để tiết kiệm 100% GPU lúc đang chơi.
    /// </summary>
    public class ShopPreviewStudio : MonoBehaviour
    {
        public RenderTexture PreviewTexture { get; private set; }

        private Camera _previewCam;
        private Transform _turntablePivot;
        private GameObject _currentModel;
        private Transform _animPartA;
        private Transform _animPartB;
        private GameObject _effectVisual;
        private UpgradeId _currentShownId;
        private bool _hasShownAny;

        public void Initialize()
        {
            transform.position = new Vector3(0f, -120f, 0f);

            PreviewTexture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32)
            {
                name = "Shop3DPreviewRT",
                antiAliasing = 2
            };
            PreviewTexture.Create();

            // Đế xoay trưng bày phát sáng nhẹ
            Material baseMat = ProceduralMaterialLibrary.GetSolid("PreviewStageBase", new Color(0.10f, 0.16f, 0.24f), 0.72f, 0.65f);
            Material ringGlow = ProceduralMaterialLibrary.GetSolid("PreviewStageRing", new Color(0.22f, 0.88f, 1.0f), 0.9f, 0f, new Color(0.4f, 1.8f, 2.2f));
            ProceduralMeshFactory.CreateCylinder("StagePedestal", new Vector3(0f, -0.44f, 0f), new Vector3(0.95f, 0.12f, 0.95f), baseMat, transform);
            ProceduralMeshFactory.CreateTorus("StageHaloRing", 0.48f, 0.022f, new Vector3(0f, -0.37f, 0f), Vector3.one, ringGlow, transform);

            GameObject pivot = new GameObject("TurntablePivot");
            pivot.transform.SetParent(transform, false);
            pivot.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            _turntablePivot = pivot.transform;

            // Camera Studio riêng chiếu vào bàn xoay
            GameObject camObj = new GameObject("PreviewCamera");
            camObj.transform.SetParent(transform, false);
            camObj.transform.localPosition = new Vector3(0f, 0.34f, -1.28f);
            camObj.transform.LookAt(transform.position + new Vector3(0f, -0.04f, 0f));
            _previewCam = camObj.AddComponent<Camera>();
            _previewCam.targetTexture = PreviewTexture;
            _previewCam.clearFlags = CameraClearFlags.SolidColor;
            _previewCam.backgroundColor = new Color(0.06f, 0.11f, 0.19f, 1f);
            _previewCam.fieldOfView = 36f;
            _previewCam.nearClipPlane = 0.05f;
            _previewCam.farClipPlane = 8f;
            _previewCam.enabled = false;

            // Đèn chiếu chính + đèn viền làm nổi bật khối kim loại PBR của món đồ
            AddStudioLight("KeyLight", new Vector3(1.2f, 1.4f, -1.3f), new Color(1.0f, 0.96f, 0.90f), 7.5f);
            AddStudioLight("RimLight", new Vector3(-1.3f, 0.9f, 1.2f), new Color(0.35f, 0.88f, 1.0f), 6.0f);
        }

        private void AddStudioLight(string name, Vector3 localPos, Color color, float intensity)
        {
            GameObject lo = new GameObject(name);
            lo.transform.SetParent(transform, false);
            lo.transform.localPosition = localPos;
            Light l = lo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = 6.5f;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        public void SetStudioActive(bool active)
        {
            if (_previewCam != null) _previewCam.enabled = active;
        }

        public void ShowUpgradeItem(UpgradeId id)
        {
            if (_hasShownAny && _currentShownId == id && _currentModel != null) return;
            _hasShownAny = true;
            _currentShownId = id;

            if (_currentModel != null)
            {
                Destroy(_currentModel);
                _currentModel = null;
            }
            _animPartA = null;
            _animPartB = null;
            _effectVisual = null;

            UpgradeDefinition def = GameBalanceConfig.GetUpgradeDefinition(id);
            if (def.DeliveryMode == ShopItemDeliveryMode.ConveyorTool && def.LinkedTool != ToolId.BareHands)
            {
                _currentModel = ProceduralMeshFactory.BuildRealisticToolModel(def.LinkedTool, _turntablePivot, out ToolVisualRefs refs);
                _currentModel.transform.localScale = Vector3.one * 1.45f;
                _currentModel.transform.localRotation = Quaternion.Euler(10f, -35f, 0f);
                _animPartA = refs.AnimatedPartA;
                _animPartB = refs.AnimatedPartB;
                _effectVisual = refs.EffectVisual;
                if (_effectVisual != null) _effectVisual.SetActive(true);
            }
            else
            {
                _currentModel = ProceduralMeshFactory.BuildFixedMachinePreview(id, _turntablePivot, out _animPartA, out _animPartB);
                _currentModel.transform.localScale = Vector3.one * 1.05f;
            }
        }

        private void Update()
        {
            if (_previewCam == null || !_previewCam.enabled) return;
            float dt = Time.unscaledDeltaTime;

            if (_turntablePivot != null)
            {
                _turntablePivot.Rotate(Vector3.up, 42f * dt, Space.World);
                _turntablePivot.localPosition = new Vector3(0f, -0.02f + Mathf.Sin(Time.unscaledTime * 2.6f) * 0.035f, 0f);
            }

            if (_animPartA != null)
            {
                if (_currentShownId == UpgradeId.IndustrialKitUpgrade || _currentShownId == UpgradeId.CompactorUpgrade)
                    _animPartA.Rotate(Vector3.up, 340f * dt, Space.Self);
                else if (_currentShownId == UpgradeId.XRayScannerTool || _currentShownId == UpgradeId.RobotArmorStation)
                    _animPartA.Rotate(Vector3.forward, 180f * dt, Space.Self);
                else if (_currentShownId == UpgradeId.KeyRadarStation)
                    _animPartA.Rotate(Vector3.up, 95f * dt, Space.Self);
                else
                    _animPartA.Rotate(Vector3.up, 140f * dt, Space.Self);
            }

            if (_animPartB != null)
            {
                _animPartB.Rotate(Vector3.up, -340f * dt, Space.Self);
            }
        }

        private void OnDestroy()
        {
            if (PreviewTexture != null)
            {
                PreviewTexture.Release();
                Destroy(PreviewTexture);
            }
        }
    }
}
