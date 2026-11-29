using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Kết thúc duy nhất của game (GDD Mục 5): Chú đồ chơi lên dây cót đội mũ sinh nhật + Thiệp 1987 + Chìa khóa cửa kho tan ca.
    /// </summary>
    public class CoreSurpriseFinale : MonoBehaviour
    {
        private Transform _toyRoot;
        private Transform _windUpKey;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _exitKeyTransform;
        private float _jumpImpulse;

        public void BuildSurpriseObjects()
        {
            // Bệ nhung đỏ đặt bên trong két sắt
            GameObject cushion = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cushion.name = "VelvetCushion1987";
            cushion.transform.SetParent(transform, false);
            cushion.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            cushion.transform.localScale = new Vector3(1.1f, 0.16f, 0.95f);
            cushion.GetComponent<MeshRenderer>().sharedMaterial = ProceduralMaterialLibrary.GetSolid("VelvetRed", new Color(0.62f, 0.10f, 0.15f), 0.25f);

            // 1. Chú đồ chơi lên dây cót đội mũ sinh nhật (thủ phạm gõ cộc cộc suốt game!)
            GameObject toyObj = new GameObject("WindUpBirthdayToy");
            toyObj.transform.SetParent(transform, false);
            toyObj.transform.localPosition = new Vector3(0f, 0.16f, 0.04f);
            _toyRoot = toyObj.transform;

            Material bodyMat = ProceduralMaterialLibrary.GetSolid("ToyBody", new Color(0.24f, 0.68f, 0.92f), 0.65f);
            Material bellyMat = ProceduralMaterialLibrary.GetSolid("ToyBelly", new Color(0.98f, 0.92f, 0.68f), 0.4f);
            Material hatMat = ProceduralMaterialLibrary.GetSolid("ToyPartyHat", new Color(0.95f, 0.28f, 0.45f), 0.5f, 0f, new Color(0.2f, 0.05f, 0.08f));
            Material goldMat = ProceduralMaterialLibrary.GetSolid("ToyGoldKey", new Color(0.95f, 0.78f, 0.22f), 0.82f, 0.9f, new Color(0.25f, 0.18f, 0.02f));
            Material darkMat = ProceduralMaterialLibrary.GetSolid("ToyEyes", new Color(0.08f, 0.08f, 0.10f), 0.9f);

            // Thân & đầu chú đồ chơi
            MakePart(PrimitiveType.Capsule, "Body", new Vector3(0f, 0.30f, 0f), new Vector3(0.38f, 0.26f, 0.34f), bodyMat, _toyRoot, true);
            MakePart(PrimitiveType.Sphere, "Belly", new Vector3(0f, 0.26f, -0.14f), new Vector3(0.24f, 0.24f, 0.12f), bellyMat, _toyRoot, false);
            MakePart(PrimitiveType.Sphere, "Head", new Vector3(0f, 0.64f, 0f), new Vector3(0.34f, 0.32f, 0.32f), bodyMat, _toyRoot, false);
            MakePart(PrimitiveType.Sphere, "EyeL", new Vector3(-0.08f, 0.68f, -0.14f), Vector3.one * 0.055f, darkMat, _toyRoot, false);
            MakePart(PrimitiveType.Sphere, "EyeR", new Vector3(0.08f, 0.68f, -0.14f), Vector3.one * 0.055f, darkMat, _toyRoot, false);

            // Mũ sinh nhật chóp sọc (xếp tầng chóp + cục bông vàng trên đỉnh)
            MakePart(PrimitiveType.Cylinder, "HatBase", new Vector3(0f, 0.84f, 0f), new Vector3(0.24f, 0.08f, 0.24f), hatMat, _toyRoot, false);
            MakePart(PrimitiveType.Cylinder, "HatMid", new Vector3(0f, 0.96f, 0f), new Vector3(0.15f, 0.08f, 0.15f), goldMat, _toyRoot, false);
            MakePart(PrimitiveType.Sphere, "HatPom", new Vector3(0f, 1.07f, 0f), Vector3.one * 0.09f, bellyMat, _toyRoot, false);

            // Hai tay gõ cộc cộc
            GameObject leftArmObj = MakePart(PrimitiveType.Cube, "LeftArm", new Vector3(-0.24f, 0.38f, -0.12f), new Vector3(0.09f, 0.24f, 0.09f), goldMat, _toyRoot, false);
            GameObject rightArmObj = MakePart(PrimitiveType.Cube, "RightArm", new Vector3(0.24f, 0.38f, -0.12f), new Vector3(0.09f, 0.24f, 0.09f), goldMat, _toyRoot, false);
            _leftArm = leftArmObj.transform;
            _rightArm = rightArmObj.transform;

            // Chìa vặn dây cót xoay sau lưng
            GameObject keyPivot = new GameObject("WindUpKeyPivot");
            keyPivot.transform.SetParent(_toyRoot, false);
            keyPivot.transform.localPosition = new Vector3(0f, 0.32f, 0.20f);
            MakePart(PrimitiveType.Cylinder, "KeyStem", new Vector3(0f, 0f, 0.06f), new Vector3(0.05f, 0.08f, 0.05f), goldMat, keyPivot.transform, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            MakePart(PrimitiveType.Cube, "KeyWing", new Vector3(0f, 0f, 0.14f), new Vector3(0.26f, 0.12f, 0.03f), goldMat, keyPivot.transform, false);
            _windUpKey = keyPivot.transform;

            CoreInteractableProxy toyInteract = toyObj.AddComponent<CoreInteractableProxy>();
            BoxCollider toyCol = toyObj.AddComponent<BoxCollider>();
            toyCol.center = new Vector3(0f, 0.52f, 0f);
            toyCol.size = new Vector3(0.55f, 1.05f, 0.55f);
            toyInteract.Setup("[E] Chạm Chú Đồ Chơi Lên Dây Cót (thủ phạm gõ cộc cộc!)", () =>
            {
                _jumpImpulse = 1f;
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.WindUpToyChime, transform.position, 0.95f, 1.0f, 1.15f);
                UnboxItEvents.RaiseToast("CHÚ ĐỒ CHƠI 1987: *CỘC CỘC! TÍT TÍT!* — Thì ra là cậu làm rung cả nhà kho!", new Color(0.45f, 0.95f, 1f));
            });

            // 2. Tấm thiệp năm 1987 ("Xin lỗi vì giao hơi trễ!")
            GameObject cardObj = MakePart(PrimitiveType.Cube, "BirthdayCard1987", new Vector3(-0.38f, 0.26f, -0.25f), new Vector3(0.28f, 0.22f, 0.025f), bellyMat, transform, true);
            cardObj.transform.localRotation = Quaternion.Euler(-15f, 22f, 0f);
            CoreInteractableProxy cardInteract = cardObj.AddComponent<CoreInteractableProxy>();
            cardInteract.Setup("[E] Đọc Tấm Thiệp Năm 1987", () =>
            {
                UnboxItEvents.RaiseNoteOpened(
                    "THIỆP SINH NHẬT — NĂM 1987",
                    "\"Chúc mừng sinh nhật!\nXin lỗi vì giao hơi trễ!\n(Trễ đúng... 39 năm trong kho thanh lý ca đêm.)\"\n\n— Kèm theo chìa khóa cửa kho để bạn tan ca!"
                );
            });

            // 3. Chìa khóa cửa kho để tan ca
            GameObject exitKeyObj = new GameObject("WarehouseExitKey");
            exitKeyObj.transform.SetParent(transform, false);
            exitKeyObj.transform.localPosition = new Vector3(0.38f, 0.30f, -0.24f);
            _exitKeyTransform = exitKeyObj.transform;

            MakePart(PrimitiveType.Cylinder, "KeyHead", new Vector3(0f, 0.08f, 0f), new Vector3(0.16f, 0.025f, 0.16f), goldMat, _exitKeyTransform, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            MakePart(PrimitiveType.Cube, "KeyBlade", new Vector3(0f, -0.07f, 0f), new Vector3(0.045f, 0.22f, 0.03f), goldMat, _exitKeyTransform, false);
            MakePart(PrimitiveType.Cube, "KeyTooth", new Vector3(0.04f, -0.14f, 0f), new Vector3(0.06f, 0.04f, 0.03f), goldMat, _exitKeyTransform, false);
            BoxCollider keyCol = exitKeyObj.AddComponent<BoxCollider>();
            keyCol.size = new Vector3(0.35f, 0.42f, 0.35f);

            CoreInteractableProxy keyInteract = exitKeyObj.AddComponent<CoreInteractableProxy>();
            keyInteract.Setup("[E] Lấy Chìa Khóa Cửa Kho Tan Ca & In Phiếu Xác Nhận!", () =>
            {
                ProceduralAsmrAudio.Instance?.Play2D(AsmrSoundId.CashRegister, 0.85f);
                UnboxItGameManager.Instance?.FinishShowcaseAndPrintReceipt();
            });
        }

        private void Update()
        {
            float t = Time.time;
            if (_windUpKey != null)
            {
                _windUpKey.Rotate(Vector3.forward, 210f * Time.deltaTime, Space.Self);
            }

            if (_leftArm != null && _rightArm != null)
            {
                float tap = Mathf.Sin(t * 14f) * 32f;
                _leftArm.localRotation = Quaternion.Euler(-45f + tap, 0f, 0f);
                _rightArm.localRotation = Quaternion.Euler(-45f - tap, 0f, 0f);
            }

            if (_toyRoot != null)
            {
                float bounce = Mathf.Abs(Mathf.Sin(t * 7f)) * 0.035f;
                if (_jumpImpulse > 0f)
                {
                    _jumpImpulse = Mathf.MoveTowards(_jumpImpulse, 0f, Time.deltaTime * 2.8f);
                    bounce += Mathf.Sin(_jumpImpulse * Mathf.PI) * 0.25f;
                }
                _toyRoot.localPosition = new Vector3(0f, 0.16f + bounce, 0.04f);
            }

            if (_exitKeyTransform != null)
            {
                _exitKeyTransform.Rotate(Vector3.up, 75f * Time.deltaTime, Space.World);
                _exitKeyTransform.localPosition = new Vector3(0.38f, 0.32f + Mathf.Sin(t * 3.5f) * 0.04f, -0.24f);
            }
        }

        private static GameObject MakePart(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Transform parent, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Destroy(c);
            }
            return go;
        }
    }
}
