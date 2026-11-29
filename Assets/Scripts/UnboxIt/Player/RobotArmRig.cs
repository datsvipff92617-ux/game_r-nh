using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Cánh tay cơ khí Robot góc nhìn thứ nhất chi tiết cao (không còn khối vuông thô):
    /// Gồm khuỷu cầu servo, cẳng tay giáp vát cạnh, 2 thanh pít-tông thủy lực chrome, dây cáp đen,
    /// dải LED hiển thị trạng thái Giáp/Pin trực tiếp trên tay, cổ tay xoay và bàn tay kẹp 3 ngón nhiều đốt có hoạt ảnh gập mở thật!
    /// </summary>
    public class RobotArmRig : MonoBehaviour
    {
        public Transform ToolMountPoint { get; private set; }
        public Transform LeftArmRoot { get; private set; }
        public Transform RightArmRoot { get; private set; }

        private Transform _rightFingerL;
        private Transform _rightFingerR;
        private Transform _rightThumb;
        private Transform _rightPistonL;
        private Transform _rightPistonR;
        private Transform _leftFingerL;
        private Transform _leftFingerR;
        private MeshRenderer _armorLedRenderer;

        private float _pinchAmount;
        private float _targetPinch;

        public void BuildRobotArms()
        {
            Material armorYellow = ProceduralMaterialLibrary.GetSolid("RobotArmorYellow", new Color(0.92f, 0.70f, 0.14f), 0.56f, 0.35f);
            Material titanium = ProceduralMaterialLibrary.GetSolid("RobotTitanium", new Color(0.54f, 0.59f, 0.65f), 0.72f, 0.85f);
            Material darkFrame = ProceduralMaterialLibrary.GetSolid("RobotFrameDark", new Color(0.15f, 0.17f, 0.21f), 0.42f, 0.72f);
            Material chrome = ProceduralMaterialLibrary.GetSolid("ToolChromeSteel", new Color(0.84f, 0.88f, 0.92f), 0.88f, 0.95f);
            Material rubberCable = ProceduralMaterialLibrary.GetSolid("RobotCableRubber", new Color(0.10f, 0.11f, 0.13f), 0.20f, 0.10f);
            Material ledHealthy = ProceduralMaterialLibrary.GetSolid("RobotLedHealthy", new Color(0.22f, 0.96f, 0.85f), 0.9f, 0f, new Color(0.35f, 1.9f, 1.8f));

            // === CÁNH TAY ROBOT PHẢI (TAY CHÍNH CẦM CÔNG CỤ & KẸP THÙNG — ĐƯA CAO VỪA TẦM MẮT ĐỂ THẤY RÕ KHỚP & PÍT-TÔNG) ===
            GameObject rightRoot = new GameObject("RobotRightArm");
            rightRoot.transform.SetParent(transform, false);
            rightRoot.transform.localPosition = new Vector3(0.28f, -0.20f, 0.42f);
            RightArmRoot = rightRoot.transform;

            // Khớp khuỷu cầu servo & vòng kẹp cổ khuỷu
            ProceduralMeshFactory.CreateSphere("ElbowServoBall", new Vector3(0.06f, -0.10f, -0.36f), Vector3.one * 0.12f, darkFrame, rightRoot.transform);
            ProceduralMeshFactory.CreateTorus("ElbowServoRing", 0.062f, 0.012f, new Vector3(0.05f, -0.09f, -0.32f), Vector3.one, chrome, rightRoot.transform, Quaternion.Euler(90f, 0f, 0f));

            // Khung xương cẳng tay + vỏ giáp vát cạnh màu vàng công nghiệp
            ProceduralMeshFactory.CreateCylinder("ForearmCoreBone", new Vector3(0.02f, -0.04f, -0.17f), new Vector3(0.072f, 0.34f, 0.072f), darkFrame, rightRoot.transform, Quaternion.Euler(84f, -8f, 0f));
            ProceduralMeshFactory.CreateBeveledBox("ForearmArmorTop", new Vector3(0.02f, 0.018f, -0.16f), new Vector3(0.092f, 0.046f, 0.25f), armorYellow, rightRoot.transform, false, Quaternion.Euler(-5f, -6f, 0f));
            ProceduralMeshFactory.CreateBeveledBox("ForearmArmorBottom", new Vector3(0.02f, -0.058f, -0.17f), new Vector3(0.082f, 0.036f, 0.22f), titanium, rightRoot.transform, false, Quaternion.Euler(-5f, -6f, 0f));

            // Dải đèn LED hiển thị Giáp/Pin Robot gắn trực tiếp trên mu cẳng tay!
            GameObject ledStrip = ProceduralMeshFactory.CreateBeveledBox("ArmorStatusLedStrip", new Vector3(0.02f, 0.044f, -0.15f), new Vector3(0.032f, 0.012f, 0.14f), ledHealthy, rightRoot.transform, false, Quaternion.Euler(-5f, -6f, 0f));
            _armorLedRenderer = ledStrip.GetComponent<MeshRenderer>();

            // 2 Xi-lanh pít-tông thủy lực chrome bóng chạy dọc hai bên cẳng tay
            GameObject pL = ProceduralMeshFactory.CreateCylinder("HydraulicStrutL", new Vector3(-0.032f, -0.015f, -0.15f), new Vector3(0.018f, 0.23f, 0.018f), chrome, rightRoot.transform, Quaternion.Euler(84f, -6f, 0f));
            GameObject pR = ProceduralMeshFactory.CreateCylinder("HydraulicStrutR", new Vector3(0.072f, -0.015f, -0.15f), new Vector3(0.018f, 0.23f, 0.018f), chrome, rightRoot.transform, Quaternion.Euler(84f, -6f, 0f));
            _rightPistonL = pL.transform;
            _rightPistonR = pR.transform;

            // Dây cáp nguồn ôm dưới cẳng tay
            ProceduralMeshFactory.CreateTorus("PowerCableLoop", 0.058f, 0.010f, new Vector3(0.02f, -0.045f, -0.08f), Vector3.one, rubberCable, rightRoot.transform, Quaternion.Euler(90f, 0f, 0f));

            // Khớp cầu cổ tay & hộp bàn tay cơ khí
            ProceduralMeshFactory.CreateSphere("WristBallJoint", new Vector3(0f, -0.01f, -0.01f), Vector3.one * 0.082f, darkFrame, rightRoot.transform);
            ProceduralMeshFactory.CreateTorus("WristCollar", 0.048f, 0.010f, new Vector3(0f, -0.01f, 0.015f), Vector3.one, chrome, rightRoot.transform, Quaternion.Euler(90f, 0f, 0f));
            ProceduralMeshFactory.CreateBeveledBox("MechanicalPalm", new Vector3(0f, -0.006f, 0.068f), new Vector3(0.095f, 0.052f, 0.105f), titanium, rightRoot.transform);

            // 3 Ngón tay kẹp cơ khí nhiều đốt (có khớp trục & mũi kẹp vát cao su bám)
            _rightFingerL = BuildArticulatedFinger("FingerL", new Vector3(-0.038f, 0.008f, 0.115f), -1f, darkFrame, armorYellow, chrome, rightRoot.transform);
            _rightFingerR = BuildArticulatedFinger("FingerR", new Vector3(0.038f, 0.008f, 0.115f), 1f, darkFrame, armorYellow, chrome, rightRoot.transform);
            _rightThumb = BuildArticulatedFinger("Thumb", new Vector3(-0.046f, -0.022f, 0.092f), -1f, darkFrame, titanium, chrome, rightRoot.transform);

            // Điểm gắn công cụ ngay giữa lòng bàn tay cơ khí (ngón tay robot sẽ gập lại ôm chặt cán công cụ!)
            GameObject mount = new GameObject("ToolMountPoint");
            mount.transform.SetParent(rightRoot.transform, false);
            mount.transform.localPosition = new Vector3(0f, 0.012f, 0.135f);
            ToolMountPoint = mount.transform;

            // === CÁNH TAY ROBOT TRÁI PHỤ (HIỆN KHI DÙNG TAY KHÔNG / BÓC BĂNG DÍNH / BƯNG THÙNG) ===
            GameObject leftRoot = new GameObject("RobotLeftArm");
            leftRoot.transform.SetParent(transform, false);
            leftRoot.transform.localPosition = new Vector3(-0.29f, -0.22f, 0.40f);
            LeftArmRoot = leftRoot.transform;

            ProceduralMeshFactory.CreateSphere("LElbowBall", new Vector3(-0.05f, -0.10f, -0.34f), Vector3.one * 0.11f, darkFrame, leftRoot.transform);
            ProceduralMeshFactory.CreateCylinder("LForearmCore", new Vector3(-0.02f, -0.04f, -0.16f), new Vector3(0.068f, 0.32f, 0.068f), darkFrame, leftRoot.transform, Quaternion.Euler(84f, 8f, 0f));
            ProceduralMeshFactory.CreateBeveledBox("LForearmArmor", new Vector3(-0.02f, 0.015f, -0.15f), new Vector3(0.088f, 0.042f, 0.24f), armorYellow, leftRoot.transform, false, Quaternion.Euler(-5f, 6f, 0f));
            ProceduralMeshFactory.CreateCylinder("LPiston", new Vector3(0.032f, -0.01f, -0.14f), new Vector3(0.016f, 0.22f, 0.016f), chrome, leftRoot.transform, Quaternion.Euler(84f, 6f, 0f));
            ProceduralMeshFactory.CreateSphere("LWristBall", new Vector3(0f, -0.01f, -0.01f), Vector3.one * 0.078f, darkFrame, leftRoot.transform);
            ProceduralMeshFactory.CreateBeveledBox("LPalm", new Vector3(0f, -0.006f, 0.064f), new Vector3(0.092f, 0.048f, 0.10f), titanium, leftRoot.transform);
            _leftFingerL = BuildArticulatedFinger("LFingerL", new Vector3(-0.036f, 0.008f, 0.110f), -1f, darkFrame, armorYellow, chrome, leftRoot.transform);
            _leftFingerR = BuildArticulatedFinger("LFingerR", new Vector3(0.036f, 0.008f, 0.110f), 1f, darkFrame, armorYellow, chrome, leftRoot.transform);
        }

        private static Transform BuildArticulatedFinger(string name, Vector3 baseLocalPos, float sideSign, Material jointMat, Material plateMat, Material pinMat, Transform parent)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = baseLocalPos;

            ProceduralMeshFactory.CreateCylinder("KnucklePin", Vector3.zero, new Vector3(0.020f, 0.034f, 0.020f), pinMat, pivot.transform, Quaternion.Euler(0f, 0f, 90f));
            ProceduralMeshFactory.CreateBeveledBox("PhalanxProx", new Vector3(0f, 0.004f, 0.034f), new Vector3(0.022f, 0.022f, 0.056f), plateMat, pivot.transform);
            ProceduralMeshFactory.CreateSphere("MidJoint", new Vector3(0f, 0.004f, 0.064f), Vector3.one * 0.022f, jointMat, pivot.transform);
            ProceduralMeshFactory.CreateBeveledBox("PhalanxTip", new Vector3(-sideSign * 0.010f, -0.004f, 0.092f), new Vector3(0.018f, 0.020f, 0.052f), jointMat, pivot.transform, false, Quaternion.Euler(14f, -sideSign * 18f, 0f));
            return pivot.transform;
        }

        public void SetArmorHealthRatio(float ratio)
        {
            if (_armorLedRenderer == null) return;
            if (ratio > 0.55f)
            {
                _armorLedRenderer.sharedMaterial = ProceduralMaterialLibrary.GetSolid("RobotLedHealthy", new Color(0.22f, 0.96f, 0.85f), 0.9f, 0f, new Color(0.35f, 1.9f, 1.8f));
            }
            else if (ratio > 0.28f)
            {
                _armorLedRenderer.sharedMaterial = ProceduralMaterialLibrary.GetSolid("RobotLedWarn", new Color(1.0f, 0.78f, 0.16f), 0.9f, 0f, new Color(2.0f, 1.25f, 0.15f));
            }
            else
            {
                _armorLedRenderer.sharedMaterial = ProceduralMaterialLibrary.GetSolid("RobotLedCrit", new Color(1.0f, 0.18f, 0.14f), 0.9f, 0f, new Color(2.6f, 0.25f, 0.18f));
            }
        }

        public void SetGripPose(bool showLeftArm, float pinchTarget)
        {
            _targetPinch = Mathf.Clamp01(pinchTarget);
            if (LeftArmRoot != null) LeftArmRoot.gameObject.SetActive(showLeftArm);
        }

        private void Update()
        {
            _pinchAmount = Mathf.Lerp(_pinchAmount, _targetPinch, Time.deltaTime * 16f);
            float jawAngle = Mathf.Lerp(16f, -18f, _pinchAmount);

            if (_rightFingerL != null) _rightFingerL.localRotation = Quaternion.Euler(0f, -jawAngle, 0f);
            if (_rightFingerR != null) _rightFingerR.localRotation = Quaternion.Euler(0f, jawAngle, 0f);
            if (_rightThumb != null) _rightThumb.localRotation = Quaternion.Euler(-jawAngle * 0.8f, -jawAngle * 0.6f, 0f);

            if (_leftFingerL != null) _leftFingerL.localRotation = Quaternion.Euler(0f, -jawAngle, 0f);
            if (_leftFingerR != null) _leftFingerR.localRotation = Quaternion.Euler(0f, jawAngle, 0f);

            float pistonSlide = _pinchAmount * 0.018f;
            if (_rightPistonL != null) _rightPistonL.localPosition = new Vector3(-0.032f, -0.015f, -0.15f + pistonSlide);
            if (_rightPistonR != null) _rightPistonR.localPosition = new Vector3(0.072f, -0.015f, -0.15f + pistonSlide);
        }
    }
}
