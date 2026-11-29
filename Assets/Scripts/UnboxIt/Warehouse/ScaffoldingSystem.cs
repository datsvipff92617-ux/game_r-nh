using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Utility cho kiện hàng khổng lồ 12m x 12m x 11.4m:
    /// Cầu thang bộ khởi đầu 2 nhịp (cao tới 7.4m) + Lv1 Giàn giáo 3 tầng bao 4 mặt (cao 10.8m) + Lv2/Lv3 Sàn nâng điện 11.1m có khung kéo X hoạt ảnh!
    /// </summary>
    public class ScaffoldingSystem : MonoBehaviour
    {
        private GameObject _lv1ScaffoldingRoot;
        private GameObject _lv2LiftRoot;
        private Transform _liftPlatformTransform;
        private Transform _scissorArmA;
        private Transform _scissorArmB;
        private Rigidbody _liftRb;
        private float _liftTargetHeight = GameBalanceConfig.LiftMinHeight;
        private int _level;

        public bool IsElectricLiftUnlocked => _level >= 2;

        public void BuildScaffolding()
        {
            Material railYellow = ProceduralMaterialLibrary.GetSolid("StairSafetyYellow", new Color(0.95f, 0.72f, 0.14f), 0.35f, 0.25f);
            Material stepSteel = ProceduralMaterialLibrary.GetSolid("StairStepSteel", new Color(0.38f, 0.41f, 0.46f), 0.45f, 0.65f);
            Material frameOrange = ProceduralMaterialLibrary.GetSolid("ScaffoldOrange", new Color(0.84f, 0.38f, 0.12f), 0.4f, 0.6f);
            Material deckMat = ProceduralMaterialLibrary.GetSolid("ScaffoldDeck", new Color(0.33f, 0.36f, 0.40f), 0.3f, 0.45f);

            // 0. Xe cầu thang bộ khởi đầu 2 nhịp bên phải kiện hàng (đi êm từ đất -> 3.8m -> 7.4m để không bao giờ bị kẹt tầm với!)
            GameObject starterStairs = new GameObject("StarterRollingStairs");
            starterStairs.transform.SetParent(transform, false);
            BuildStarterStairsGeometry(starterStairs.transform, stepSteel, railYellow, deckMat);

            // 1. Lv1: Giàn giáo 3 tầng bao quanh 4 mặt kiện hàng 12m x 12m (tầng 2: 3.8m, tầng 3: 7.4m, tầng nóc: 10.8m!)
            _lv1ScaffoldingRoot = new GameObject("Scaffolding_Lv1");
            _lv1ScaffoldingRoot.transform.SetParent(transform, false);

            float ring = 7.55f;
            float[] deckYs = { 3.8f, 7.4f, 10.8f };
            for (int d = 0; d < deckYs.Length; d++)
            {
                float y = deckYs[d];
                MakeBox($"DeckFront_{d}", new Vector3(0f, y, -ring), new Vector3(16.7f, 0.18f, 1.65f), deckMat, _lv1ScaffoldingRoot.transform);
                MakeBox($"DeckBack_{d}", new Vector3(0f, y, ring), new Vector3(16.7f, 0.18f, 1.65f), deckMat, _lv1ScaffoldingRoot.transform);
                MakeBox($"DeckLeft_{d}", new Vector3(-ring, y, 0f), new Vector3(1.65f, 0.18f, 13.5f), deckMat, _lv1ScaffoldingRoot.transform);
                MakeBox($"DeckRight_{d}", new Vector3(ring, y, 0f), new Vector3(1.65f, 0.18f, 13.5f), deckMat, _lv1ScaffoldingRoot.transform);

                // Lan can bảo vệ ngoài rìa hành lang
                MakeBox($"GuardBack_{d}", new Vector3(0f, y + 0.92f, ring + 0.78f), new Vector3(16.7f, 0.09f, 0.09f), railYellow, _lv1ScaffoldingRoot.transform, false);
                MakeBox($"GuardLeft_{d}", new Vector3(-ring - 0.78f, y + 0.92f, 0f), new Vector3(0.09f, 0.09f, 15.2f), railYellow, _lv1ScaffoldingRoot.transform, false);
                MakeBox($"GuardRight_{d}", new Vector3(ring + 0.78f, y + 0.92f, 0f), new Vector3(0.09f, 0.09f, 15.2f), railYellow, _lv1ScaffoldingRoot.transform, false);
            }

            // 8 cột trụ thép cao 11.8m nâng đỡ khung giàn giáo 3 tầng
            Vector3[] posts =
            {
                new Vector3(-8.32f, 5.9f, -8.32f),
                new Vector3( 8.32f, 5.9f, -8.32f),
                new Vector3(-8.32f, 5.9f,  8.32f),
                new Vector3( 8.32f, 5.9f,  8.32f),
                new Vector3( 0.00f, 5.9f,  8.32f),
                new Vector3(-8.32f, 5.9f,  0.00f),
                new Vector3( 8.32f, 5.9f,  0.00f)
            };
            for (int i = 0; i < posts.Length; i++)
            {
                MakeBox($"Post_{i}", posts[i], new Vector3(0.22f, 11.8f, 0.22f), frameOrange, _lv1ScaffoldingRoot.transform);
            }

            // 3 nhịp cầu thang bộ đi siêu êm bên trái kiện hàng: Đất -> 3.8m -> 7.4m -> 10.8m (tới thẳng mặt nóc 11.4m!)
            BuildWalkableStaircase(_lv1ScaffoldingRoot.transform, new Vector3(-9.35f, 0f, -13.2f), new Vector3(-9.35f, 3.8f, -7.55f), 1.5f, 16, stepSteel, railYellow);
            MakeBox("Bridge1", new Vector3(-8.55f, 3.8f, -7.55f), new Vector3(1.8f, 0.18f, 1.8f), deckMat, _lv1ScaffoldingRoot.transform);

            BuildWalkableStaircase(_lv1ScaffoldingRoot.transform, new Vector3(-9.35f, 3.8f, -6.2f), new Vector3(-9.35f, 7.4f, -0.4f), 1.5f, 16, stepSteel, railYellow);
            MakeBox("Bridge2", new Vector3(-8.55f, 7.4f, 0.2f), new Vector3(1.8f, 0.18f, 1.8f), deckMat, _lv1ScaffoldingRoot.transform);

            BuildWalkableStaircase(_lv1ScaffoldingRoot.transform, new Vector3(-9.35f, 7.4f, 1.4f), new Vector3(-9.35f, 10.8f, 7.0f), 1.5f, 15, stepSteel, railYellow);
            MakeBox("Bridge3", new Vector3(-8.55f, 10.8f, 7.55f), new Vector3(1.8f, 0.18f, 1.8f), deckMat, _lv1ScaffoldingRoot.transform);

            _lv1ScaffoldingRoot.SetActive(false);

            // 2. Lv2 / Lv3: Sàn nâng thủy lực điện trước kiện hàng (rộng 7.4m, nâng từ 0.24m lên thẳng nóc 11.1m!)
            _lv2LiftRoot = new GameObject("ScaffoldingLift_Lv2");
            _lv2LiftRoot.transform.SetParent(transform, false);

            Vector3 liftBase = new Vector3(0f, 0f, -9.85f);
            MakeBox("LiftChassisBase", liftBase + new Vector3(0f, 0.12f, 0f), new Vector3(7.6f, 0.24f, 2.3f), frameOrange, _lv2LiftRoot.transform);

            GameObject armA = MakeBox("ScissorArmA", liftBase + new Vector3(0f, 0.5f, 0f), new Vector3(6.2f, 0.18f, 0.20f), railYellow, _lv2LiftRoot.transform, false);
            GameObject armB = MakeBox("ScissorArmB", liftBase + new Vector3(0f, 0.5f, 0f), new Vector3(6.2f, 0.18f, 0.20f), railYellow, _lv2LiftRoot.transform, false);
            _scissorArmA = armA.transform;
            _scissorArmB = armB.transform;

            GameObject liftPlatform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            liftPlatform.name = "ElectricScissorLiftPlatform";
            liftPlatform.transform.SetParent(_lv2LiftRoot.transform, false);
            liftPlatform.transform.position = new Vector3(0f, GameBalanceConfig.LiftMinHeight, -9.85f);
            liftPlatform.transform.localScale = new Vector3(7.4f, 0.24f, 2.2f);
            liftPlatform.GetComponent<MeshRenderer>().sharedMaterial = railYellow;

            _liftRb = liftPlatform.AddComponent<Rigidbody>();
            _liftRb.isKinematic = true;
            _liftRb.interpolation = RigidbodyInterpolation.Interpolate;
            _liftPlatformTransform = liftPlatform.transform;

            MakeBox("LiftGuardBack", new Vector3(0f, 2.6f, -0.46f), new Vector3(1f, 0.35f, 0.05f), frameOrange, _liftPlatformTransform, false);
            GameObject btn = GameObject.CreatePrimitive(PrimitiveType.Cube);
            btn.name = "LiftControlPanel";
            btn.transform.SetParent(_liftPlatformTransform, false);
            btn.transform.localPosition = new Vector3(0.45f, 2.8f, -0.35f);
            btn.transform.localScale = new Vector3(0.06f, 3.0f, 0.18f);
            btn.GetComponent<MeshRenderer>().sharedMaterial = ProceduralMaterialLibrary.GetSolid("LiftPanelGlow", new Color(0.15f, 0.85f, 0.95f), 0.5f, 0f, new Color(0.15f, 0.8f, 1f));
            CoreInteractableProxy liftBtn = btn.AddComponent<CoreInteractableProxy>();
            liftBtn.Setup("[E] hoặc [R] Nâng / Hạ Sàn Nâng Điện (Đáy → 3.8m → 7.4m → Đỉnh 11.1m)", CycleLiftHeightPreset);

            _lv2LiftRoot.SetActive(false);
        }

        public static void BuildStarterStairsGeometry(Transform parent, Material stepSteel, Material railYellow, Material deckMat)
        {
            // Nhịp 1: Từ đất (z=-12.8) lên chiếu nghỉ Tầng 2 (y=3.8m, z=-6.6)
            BuildWalkableStaircase(parent, new Vector3(9.4f, 0f, -12.8f), new Vector3(9.4f, 3.8f, -6.6f), 1.5f, 16, stepSteel, railYellow);
            MakeBox("StarterLandingMid", new Vector3(8.6f, 3.76f, -5.2f), new Vector3(3.1f, 0.16f, 2.8f), deckMat, parent);

            // Nhịp 2: Từ chiếu nghỉ Tầng 2 lên chiếu nghỉ Tầng 3 (y=7.4m, z=2.4) để tiếp cận tầng cao ngay từ đầu!
            BuildWalkableStaircase(parent, new Vector3(9.4f, 3.8f, -3.8f), new Vector3(9.4f, 7.4f, 2.4f), 1.5f, 16, stepSteel, railYellow);
            MakeBox("StarterLandingTop", new Vector3(8.6f, 7.36f, 3.8f), new Vector3(3.1f, 0.16f, 2.8f), deckMat, parent);
            MakeBox("StarterRailTopOut", new Vector3(10.1f, 7.95f, 3.8f), new Vector3(0.08f, 1.0f, 2.8f), railYellow, parent);
        }

        public void SetUpgradeLevel(int level)
        {
            _level = Mathf.Clamp(level, 0, 3);
            if (_lv1ScaffoldingRoot != null) _lv1ScaffoldingRoot.SetActive(_level >= 1);
            if (_lv2LiftRoot != null) _lv2LiftRoot.SetActive(_level >= 2);
            UpdateScissorArmsVisual(_liftPlatformTransform != null ? _liftPlatformTransform.position.y : GameBalanceConfig.LiftMinHeight);
        }

        public void CycleLiftHeightPreset()
        {
            if (_level < 2) return;
            if (_liftTargetHeight < 2.5f) _liftTargetHeight = 3.85f;
            else if (_liftTargetHeight < 6.0f) _liftTargetHeight = 7.45f;
            else if (_liftTargetHeight < 9.8f) _liftTargetHeight = GameBalanceConfig.LiftMaxHeight;
            else _liftTargetHeight = GameBalanceConfig.LiftMinHeight;

            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.SafeDialClick, _liftPlatformTransform.position, 0.75f, 0.7f, 0.85f);
            UnboxItEvents.RaiseToast($"Sàn nâng điện đang di chuyển tới độ cao {_liftTargetHeight:0.0}m", new Color(0.4f, 0.9f, 1f));
        }

        private void FixedUpdate()
        {
            if (_level < 2 || _liftRb == null) return;
            float speed = _level >= 3 ? GameBalanceConfig.LiftTurboMoveSpeed : GameBalanceConfig.LiftBaseMoveSpeed;
            Vector3 currentPos = _liftRb.position;
            float nextY = Mathf.MoveTowards(currentPos.y, _liftTargetHeight, speed * Time.fixedDeltaTime);
            if (Mathf.Abs(nextY - currentPos.y) > 0.0001f)
            {
                _liftRb.MovePosition(new Vector3(currentPos.x, nextY, currentPos.z));
                UpdateScissorArmsVisual(nextY);
            }
        }

        private void UpdateScissorArmsVisual(float currentHeight)
        {
            if (_scissorArmA == null || _scissorArmB == null) return;
            float h = Mathf.Max(0.24f, currentHeight - 0.12f);
            float midY = 0.12f + h * 0.5f;
            float baseLen = 6.2f;
            float diagLen = Mathf.Sqrt(baseLen * baseLen + h * h);
            float angleDeg = Mathf.Atan2(h, baseLen) * Mathf.Rad2Deg;

            Vector3 center = new Vector3(0f, midY, -9.85f);
            _scissorArmA.position = center + new Vector3(0f, 0f, -0.65f);
            _scissorArmA.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            _scissorArmA.localScale = new Vector3(diagLen, 0.18f, 0.18f);

            _scissorArmB.position = center + new Vector3(0f, 0f, 0.65f);
            _scissorArmB.rotation = Quaternion.Euler(0f, 0f, -angleDeg);
            _scissorArmB.localScale = new Vector3(diagLen, 0.18f, 0.18f);
        }

        public static void BuildWalkableStaircase(
            Transform parent,
            Vector3 bottomCenter,
            Vector3 topCenter,
            float width,
            int stepCount,
            Material stepMat,
            Material railMat)
        {
            GameObject stairRoot = new GameObject("WalkableStaircase");
            stairRoot.transform.SetParent(parent, false);

            Vector3 delta = topCenter - bottomCenter;
            Vector3 horiz = new Vector3(delta.x, 0f, delta.z);
            float horizLen = horiz.magnitude;
            float height = delta.y;
            float slopeLen = Mathf.Sqrt(horizLen * horizLen + height * height);
            float slopeAngle = Mathf.Atan2(height, horizLen) * Mathf.Rad2Deg;

            Quaternion yawRot = horiz.sqrMagnitude > 0.001f ? Quaternion.LookRotation(horiz.normalized, Vector3.up) : Quaternion.identity;

            GameObject rampColObj = new GameObject("SmoothWalkCollider");
            rampColObj.transform.SetParent(stairRoot.transform, false);
            rampColObj.transform.position = (bottomCenter + topCenter) * 0.5f - Vector3.up * 0.08f;
            rampColObj.transform.rotation = yawRot * Quaternion.Euler(-slopeAngle, 0f, 0f);
            BoxCollider rampCol = rampColObj.AddComponent<BoxCollider>();
            rampCol.size = new Vector3(width, 0.20f, slopeLen + 0.18f);

            float stepDepth = horizLen / stepCount;
            for (int i = 0; i < stepCount; i++)
            {
                float t = (i + 0.5f) / stepCount;
                Vector3 stepPos = Vector3.Lerp(bottomCenter, topCenter, t);
                GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.name = $"Step_{i + 1}";
                step.transform.SetParent(stairRoot.transform, false);
                step.transform.position = stepPos;
                step.transform.rotation = yawRot;
                step.transform.localScale = new Vector3(width, 0.11f, stepDepth * 1.15f);
                step.GetComponent<MeshRenderer>().sharedMaterial = stepMat;
                SafeRemoveCollider(step);
            }

            float halfW = width * 0.5f + 0.04f;
            Vector3 rightDir = yawRot * Vector3.right;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 sideOff = rightDir * (halfW * side);

                GameObject stringer = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stringer.name = side < 0 ? "StringerL" : "StringerR";
                stringer.transform.SetParent(stairRoot.transform, false);
                stringer.transform.position = (bottomCenter + topCenter) * 0.5f + sideOff - Vector3.up * 0.08f;
                stringer.transform.rotation = yawRot * Quaternion.Euler(-slopeAngle, 0f, 0f);
                stringer.transform.localScale = new Vector3(0.09f, 0.22f, slopeLen);
                stringer.GetComponent<MeshRenderer>().sharedMaterial = stepMat;
                SafeRemoveCollider(stringer);

                GameObject handrail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                handrail.name = side < 0 ? "HandrailL" : "HandrailR";
                handrail.transform.SetParent(stairRoot.transform, false);
                handrail.transform.position = (bottomCenter + topCenter) * 0.5f + sideOff + Vector3.up * 0.94f;
                handrail.transform.rotation = yawRot * Quaternion.Euler(-slopeAngle, 0f, 0f);
                handrail.transform.localScale = new Vector3(0.08f, 0.09f, slopeLen);
                handrail.GetComponent<MeshRenderer>().sharedMaterial = railMat;

                MakeBox("RailPostBot", bottomCenter + sideOff + Vector3.up * 0.48f, new Vector3(0.08f, 0.96f, 0.08f), railMat, stairRoot.transform, false);
                MakeBox("RailPostTop", topCenter + sideOff + Vector3.up * 0.48f, new Vector3(0.08f, 0.96f, 0.08f), railMat, stairRoot.transform, false);
            }
        }

        private static void SafeRemoveCollider(GameObject go)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
        }

        private static GameObject MakeBox(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent, bool keepCollider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCollider) SafeRemoveCollider(go);
            return go;
        }
    }
}
