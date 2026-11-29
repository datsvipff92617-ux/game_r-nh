using System.Collections.Generic;
using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Băng chuyền thu gom phế liệu đặt CỐ ĐỊNH nối chân biển thùng hàng sang Cỗ Máy Ép Thủy Lực bên trái (-13m, 0, -1.5m).
    /// </summary>
    public class ConveyorSystem : MonoBehaviour
    {
        private int _level;
        private readonly List<ConveyorBeltSegment> _segments = new List<ConveyorBeltSegment>();
        private GameObject _visualRoot;
        private Material _animatedBeltMat;
        private float _uvOffset;

        public void BuildConveyor(Vector3 crateSeaCenter, Vector3 compactorPos)
        {
            _visualRoot = new GameObject("ConveyorVisuals");
            _visualRoot.transform.SetParent(transform, false);

            _animatedBeltMat = ProceduralMaterialLibrary.GetConveyorBeltMaterial();
            Material railMat = ProceduralMaterialLibrary.GetHazardStripeMaterial();

            // Nhánh gom dọc từ cạnh trái biển thùng hàng (X = -3.8 -> -11.2, Z = 1.2) không vướng Bàn Khui Hàng!
            CreateSegment("BeltCollectMain", new Vector3(-7.2f, 0.12f, 0.6f), new Vector3(7.6f, 0.18f, 1.75f), Vector3.left, _animatedBeltMat, railMat);
            // Nhánh dốc nâng rác & vỏ hộp lên miệng phễu Máy Ép Thủy Lực
            GameObject ramp = CreateSegment("BeltHopperRamp", new Vector3(-11.4f, 0.86f, -0.8f), new Vector3(2.9f, 0.18f, 1.75f), new Vector3(-0.78f, 0.45f, -0.42f).normalized, _animatedBeltMat, railMat);
            ramp.transform.localRotation = Quaternion.Euler(0f, 22f, -29f);

            _visualRoot.SetActive(false);
        }

        public void SetUpgradeLevel(int level)
        {
            _level = Mathf.Clamp(level, 0, GameBalanceConfig.ConveyorSpeedByLevel.Length - 1);
            if (_visualRoot != null) _visualRoot.SetActive(_level > 0);

            float speed = GameBalanceConfig.ConveyorSpeedByLevel[_level];
            for (int i = 0; i < _segments.Count; i++)
            {
                _segments[i].SetSpeed(speed);
            }
        }

        private void Update()
        {
            if (_level <= 0 || _animatedBeltMat == null) return;
            float speed = GameBalanceConfig.ConveyorSpeedByLevel[_level];
            _uvOffset = Mathf.Repeat(_uvOffset + speed * 0.42f * Time.deltaTime, 1f);
            _animatedBeltMat.SetTextureOffset("_BaseMap", new Vector2(_uvOffset, 0f));
        }

        private GameObject CreateSegment(string name, Vector3 pos, Vector3 scale, Vector3 pushDir, Material beltMat, Material railMat)
        {
            GameObject go = ProceduralMeshFactory.CreateBeveledBox(name, pos, scale, beltMat, _visualRoot.transform, true);

            GameObject triggerObj = new GameObject(name + "_Zone");
            triggerObj.transform.SetParent(go.transform, false);
            triggerObj.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            BoxCollider col = triggerObj.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1.05f, 3.6f, 1.05f);

            ConveyorBeltSegment seg = triggerObj.AddComponent<ConveyorBeltSegment>();
            seg.Initialize(pushDir);
            _segments.Add(seg);

            ProceduralMeshFactory.CreateBeveledBox("RailL", new Vector3(0f, 0.55f, 0.48f), new Vector3(1f, 0.36f, 0.08f), railMat, go.transform);
            ProceduralMeshFactory.CreateBeveledBox("RailR", new Vector3(0f, 0.55f, -0.48f), new Vector3(1f, 0.36f, 0.08f), railMat, go.transform);
            return go;
        }
    }
}
