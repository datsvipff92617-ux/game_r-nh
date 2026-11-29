using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Trạm Kiosk Mua Đồ & Nâng Cấp phát sáng rực rỡ đặt CỐ ĐỊNH bên phải kho:
    /// Màn hình lớn hiển thị giao diện phát sáng rõ nét (không còn là tấm bảng trống tối màu),
    /// khung viền LED cyan, đèn chiếu điểm rọi thẳng bàn điều khiển và liên kết liền kề với Băng Chuyền Giao Hàng.
    /// </summary>
    public class UpgradeStation : MonoBehaviour, IInteractable
    {
        private Light _screenGlowLight;
        private Transform _holoTopRing;

        public void BuildStation(Vector3 worldPos)
        {
            transform.position = worldPos;

            Material bodyDark = ProceduralMaterialLibrary.GetSolid("KioskChassis", new Color(0.16f, 0.21f, 0.29f), 0.48f, 0.62f);
            Material chrome = ProceduralMaterialLibrary.GetSolid("ToolChromeSteel", new Color(0.84f, 0.88f, 0.92f), 0.85f, 0.94f);
            Material cyanTrim = ProceduralMaterialLibrary.GetSolid("KioskCyanNeon", new Color(0.24f, 0.90f, 1.0f), 0.85f, 0.1f, new Color(0.45f, 1.75f, 2.20f));
            Material goldTrim = ProceduralMaterialLibrary.GetSolid("KioskGoldNeon", new Color(1.0f, 0.82f, 0.22f), 0.8f, 0.2f, new Color(1.1f, 0.78f, 0.12f));
            Material screenMat = ProceduralMaterialLibrary.GetIlluminatedKioskScreenMaterial();

            // 1. Bệ Kiosk vát cạnh công nghiệp & bàn điều khiển nghiêng
            ProceduralMeshFactory.CreateBeveledBox("KioskPlinth", new Vector3(0f, 0.12f, 0f), new Vector3(2.15f, 0.24f, 4.10f), bodyDark, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("KioskPedestal", new Vector3(0.22f, 0.82f, 0f), new Vector3(1.55f, 1.25f, 3.60f), bodyDark, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("ControlDeck", new Vector3(-0.48f, 1.28f, 0f), new Vector3(0.75f, 0.18f, 3.45f), bodyDark, transform, true, Quaternion.Euler(0f, 0f, 16f));

            // Các nút bấm phát sáng trên bàn điều khiển
            for (int i = -3; i <= 3; i++)
            {
                Material btnMat = (i % 2 == 0) ? cyanTrim : goldTrim;
                ProceduralMeshFactory.CreateBeveledBox($"ConsoleKey_{i}", new Vector3(-0.62f, 1.38f, i * 0.36f), new Vector3(0.16f, 0.06f, 0.22f), btnMat, transform, false, Quaternion.Euler(0f, 0f, 16f));
            }

            // 2. Khung màn hình Kiosk ngang tầm mắt Robot (Y = 2.08m), phát sáng rực rỡ hướng về phía người chơi (-X)
            ProceduralMeshFactory.CreateBeveledBox("MonitorFrameOuter", new Vector3(0.18f, 2.08f, 0f), new Vector3(0.32f, 1.85f, 3.25f), bodyDark, transform, true);
            ProceduralMeshFactory.CreateBeveledBox("MonitorNeonRim", new Vector3(0.04f, 2.08f, 0f), new Vector3(0.08f, 1.72f, 3.10f), cyanTrim, transform);

            // Mặt màn hình phát sáng sử dụng Quad mỏng với Texture UI cửa hàng sáng rực!
            GameObject screenQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screenQuad.name = "IlluminatedShopDisplay";
            DestroyCollider(screenQuad);
            screenQuad.transform.SetParent(transform, false);
            screenQuad.transform.localPosition = new Vector3(-0.02f, 2.08f, 0f);
            screenQuad.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            screenQuad.transform.localScale = new Vector3(2.94f, 1.58f, 1f);
            screenQuad.GetComponent<MeshRenderer>().sharedMaterial = screenMat;

            // 3. Mái che Kiosk + Cột đèn LED & Vòng sáng định vị phía trên
            ProceduralMeshFactory.CreateCylinder("CanopyPostL", new Vector3(0.18f, 3.22f, -1.55f), new Vector3(0.14f, 0.55f, 0.14f), chrome, transform);
            ProceduralMeshFactory.CreateCylinder("CanopyPostR", new Vector3(0.18f, 3.22f, 1.55f), new Vector3(0.14f, 0.55f, 0.14f), chrome, transform);
            ProceduralMeshFactory.CreateBeveledBox("CanopyHeader", new Vector3(-0.08f, 3.52f, 0f), new Vector3(1.45f, 0.24f, 3.55f), bodyDark, transform);
            ProceduralMeshFactory.CreateBeveledBox("CanopyNeonStrip", new Vector3(-0.78f, 3.52f, 0f), new Vector3(0.08f, 0.12f, 3.35f), goldTrim, transform);

            GameObject ring = ProceduralMeshFactory.CreateTorus("HoloShopRing", 0.42f, 0.035f, new Vector3(-0.15f, 4.02f, 0f), Vector3.one, cyanTrim, transform, Quaternion.Euler(90f, 0f, 0f));
            _holoTopRing = ring.transform;

            // 4. Đèn chiếu sáng mặt màn hình & sàn trước quầy để quầy mua luôn sáng rực nổi bật
            GameObject lightObj = new GameObject("KioskScreenLight");
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = new Vector3(-1.35f, 2.35f, 0f);
            _screenGlowLight = lightObj.AddComponent<Light>();
            _screenGlowLight.type = LightType.Point;
            _screenGlowLight.color = new Color(0.55f, 0.92f, 1.0f);
            _screenGlowLight.range = 11.5f;
            _screenGlowLight.intensity = 14.0f;

            GameObject signObj = new GameObject("KioskSign");
            signObj.transform.SetParent(transform, false);
            signObj.transform.localPosition = new Vector3(-0.82f, 3.92f, 0f);
            signObj.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            TextMesh tm = signObj.AddComponent<TextMesh>();
            tm.text = "TRẠM MUA CÔNG CỤ & CỖ MÁY\n[E] Mở Màn Hình Mua (hoặc nhấn [B])";
            tm.fontSize = 36;
            tm.characterSize = 0.082f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.76f, 0.98f, 1f);
        }

        private void Update()
        {
            if (_holoTopRing != null)
            {
                _holoTopRing.Rotate(Vector3.forward, 48f * Time.deltaTime, Space.Self);
            }
            if (_screenGlowLight != null)
            {
                _screenGlowLight.intensity = 13.5f + Mathf.Sin(Time.time * 2.4f) * 1.2f;
            }
        }

        public string GetInteractionPrompt()
        {
            return "[E] Mở Màn Hình Mua Công Cụ (Giao qua Băng Chuyền) & Nâng Cấp Cố Định";
        }

        public bool CanInteract() => true;

        public void OnInteract(GameObject interactor)
        {
            UnboxItGameManager.Instance?.OpenUpgradeShop();
        }

        private static void DestroyCollider(GameObject go)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
        }
    }
}
