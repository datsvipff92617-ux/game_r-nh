using System.Collections.Generic;
using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Hầm Két Sắt Lõi khổng lồ (3.8m x 3.8m x 3.8m) với 8 chốt khóa cơ bằng đồng:
    /// tạo tương phản hài hước cực mạnh khi mở cánh cửa thép đồ sộ ra chỉ để thấy chú đồ chơi lên dây cót đội mũ sinh nhật!
    /// </summary>
    public class SafeVaultDoor : MonoBehaviour
    {
        private Transform _doorPivot;
        private Transform _dialTransform;
        private readonly List<PackagePiece> _bolts = new List<PackagePiece>();
        private bool _isOpened;
        private float _openProgress;
        private float _dialSpinVelocity;
        private Light _interiorWarmLight;

        public bool IsOpened => _isOpened;

        public void BuildVault(GiantPackageController packageController, int coreLayerSlotIndex, Vector3 baseCenter)
        {
            transform.position = baseCenter;
            Material vaultBodyMat = ProceduralMaterialLibrary.GetSolid("VaultSteel", new Color(0.18f, 0.20f, 0.24f), 0.55f, 0.85f);
            Material brassMat = ProceduralMaterialLibrary.GetSolid("VaultBrass", new Color(0.86f, 0.68f, 0.24f), 0.80f, 0.92f);

            float w = 3.8f;
            float h = 3.8f;
            float d = 3.8f;
            float t = 0.26f;

            CreateBox("VaultFloor", new Vector3(0f, t * 0.5f, 0f), new Vector3(w, t, d), vaultBodyMat, transform);
            CreateBox("VaultTop", new Vector3(0f, h - t * 0.5f, 0f), new Vector3(w, t, d), vaultBodyMat, transform);
            CreateBox("VaultBack", new Vector3(0f, h * 0.5f, d * 0.5f - t * 0.5f), new Vector3(w, h, t), vaultBodyMat, transform);
            CreateBox("VaultLeft", new Vector3(-w * 0.5f + t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d), vaultBodyMat, transform);
            CreateBox("VaultRight", new Vector3(w * 0.5f - t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d), vaultBodyMat, transform);

            // Đèn vàng ấm bên trong két sắt bừng sáng khi cánh cửa mở ra
            GameObject lightObj = new GameObject("VaultInteriorLight");
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = new Vector3(0f, h * 0.72f, 0f);
            _interiorWarmLight = lightObj.AddComponent<Light>();
            _interiorWarmLight.type = LightType.Point;
            _interiorWarmLight.color = new Color(1f, 0.84f, 0.52f);
            _interiorWarmLight.range = 11f;
            _interiorWarmLight.intensity = 0.4f;

            // Bản lề cánh cửa két ở cạnh trái phía trước (-Z)
            GameObject pivotObj = new GameObject("VaultDoorPivot");
            pivotObj.transform.SetParent(transform, false);
            pivotObj.transform.localPosition = new Vector3(-w * 0.5f + 0.14f, h * 0.5f, -d * 0.5f + 0.10f);
            _doorPivot = pivotObj.transform;

            GameObject doorLeaf = CreateBox("VaultDoorLeaf", new Vector3(w * 0.5f - 0.14f, 0f, 0f), new Vector3(w - 0.28f, h - 0.28f, 0.26f), vaultBodyMat, _doorPivot);

            // Bánh vô-lăng khóa cơ bằng đồng lớn ở giữa cửa két
            GameObject dialObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            dialObj.name = "SafeCombinationDial";
            dialObj.transform.SetParent(doorLeaf.transform, false);
            dialObj.transform.localPosition = new Vector3(0f, 0f, -0.62f);
            dialObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            dialObj.transform.localScale = new Vector3(0.32f, 0.50f, 0.32f);
            dialObj.GetComponent<MeshRenderer>().sharedMaterial = brassMat;
            Destroy(dialObj.GetComponent<Collider>());
            _dialTransform = dialObj.transform;

            // 8 chốt khóa cơ nặng (mỗi chốt 18,000 HP — buộc dùng Bộ Phá Khóa & Kích Thủy Lực [6]!)
            Vector3[] boltOffsets =
            {
                new Vector3(-1.15f,  1.15f, -0.20f),
                new Vector3( 0.00f,  1.25f, -0.20f),
                new Vector3( 1.15f,  1.15f, -0.20f),
                new Vector3(-1.25f,  0.00f, -0.20f),
                new Vector3( 1.25f,  0.00f, -0.20f),
                new Vector3(-1.15f, -1.15f, -0.20f),
                new Vector3( 0.00f, -1.25f, -0.20f),
                new Vector3( 1.15f, -1.15f, -0.20f)
            };

            LayerSpec coreSpec = GameBalanceConfig.GetLayerSpec(LayerType.CoreMystery);
            for (int i = 0; i < boltOffsets.Length; i++)
            {
                GameObject boltObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                boltObj.name = $"SafeVaultBolt_{i + 1}";
                boltObj.transform.SetParent(_doorPivot, false);
                boltObj.transform.localPosition = new Vector3(w * 0.5f - 0.14f + boltOffsets[i].x, boltOffsets[i].y, boltOffsets[i].z);
                boltObj.transform.localScale = new Vector3(0.42f, 0.36f, 0.24f);
                boltObj.GetComponent<MeshRenderer>().sharedMaterial = ProceduralMaterialLibrary.GetPieceMaterial(PieceKind.SafeVaultBolt, true);

                PackagePiece boltPiece = boltObj.AddComponent<PackagePiece>();
                boltPiece.Setup(
                    packageController,
                    coreLayerSlotIndex,
                    LayerType.CoreMystery,
                    PieceKind.SafeVaultBolt,
                    true,
                    Vector3.back,
                    18000f,
                    coreSpec.PieceWeightKg,
                    coreSpec.BaseScrapValue,
                    this,
                    1
                );
                _bolts.Add(boltPiece);
                packageController.RegisterPiece(coreLayerSlotIndex, boltPiece);
            }

            // Đặt bệ nhung & Lõi 1987 (Chú đồ chơi lên dây cót + Thiệp 1987 + Chìa khóa tan ca) trên bục giữa hầm két sắt!
            GameObject pedestal = CreateBox("CorePedestal", new Vector3(0f, t + 0.45f, 0.15f), new Vector3(1.5f, 0.90f, 1.35f), vaultBodyMat, transform);
            GameObject coreFinaleObj = new GameObject("CoreSurpriseFinale");
            coreFinaleObj.transform.SetParent(transform, false);
            coreFinaleObj.transform.localPosition = new Vector3(0f, t + 0.90f, 0.15f);
            CoreSurpriseFinale finale = coreFinaleObj.AddComponent<CoreSurpriseFinale>();
            finale.BuildSurpriseObjects();
        }

        private void Update()
        {
            if (_dialSpinVelocity > 1f && _dialTransform != null)
            {
                _dialTransform.Rotate(Vector3.up, _dialSpinVelocity * Time.deltaTime, Space.Self);
                _dialSpinVelocity = Mathf.Lerp(_dialSpinVelocity, 0f, Time.deltaTime * 5f);
            }

            if (_isOpened && _openProgress < 1f)
            {
                _openProgress = Mathf.MoveTowards(_openProgress, 1f, Time.deltaTime * 0.72f);
                float eased = 1f - Mathf.Pow(1f - _openProgress, 3f);
                if (_doorPivot != null)
                {
                    _doorPivot.localRotation = Quaternion.Euler(0f, Mathf.Lerp(0f, 118f, eased), 0f);
                }
                if (_interiorWarmLight != null)
                {
                    _interiorWarmLight.intensity = Mathf.Lerp(0.4f, 18f, eased);
                }
            }
        }

        public void SpinDialBrief()
        {
            _dialSpinVelocity = 420f;
        }

        public void NotifyBoltCracked(PackagePiece bolt)
        {
            _bolts.Remove(bolt);
            SpinDialBrief();

            if (_bolts.Count == 0 && !_isOpened)
            {
                OpenVaultDoor();
            }
            else if (!_isOpened)
            {
                UnboxItEvents.RaiseToast($"Đã bật chốt khóa cơ! Còn {_bolts.Count}/8 chốt két sắt.", new Color(1f, 0.86f, 0.35f));
            }
        }

        public void OpenVaultDoor()
        {
            if (_isOpened) return;
            _isOpened = true;
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.VaultDoorOpen, transform.position, 0.95f);
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.WindUpToyChime, transform.position, 0.92f);
            UnboxItEvents.RaiseCameraTrauma(0.50f);
            UnboxItGameManager.Instance?.NotifyCoreVaultOpened();
        }

        private static GameObject CreateBox(string name, Vector3 localPos, Vector3 scale, Material mat, Transform parent)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
