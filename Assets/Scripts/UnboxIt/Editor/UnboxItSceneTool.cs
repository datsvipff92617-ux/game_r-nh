#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnboxIt.Editor
{
    /// <summary>
    /// Công cụ Unity Editor dựng sẵn Nhà Kho Vô Tận 44x44m (không còn đồ trang trí thừa),
    /// Cỗ Máy Ép Thủy Lực thật, Quầy Mua Sáng + Băng Chuyền Giao Hàng, Trạm Sạc, Bệ Radar & Cửa Thoát Kho.
    /// </summary>
    public static class UnboxItSceneTool
    {
        private const string MainScenePath = "Assets/Scenes/UnboxIt_Main.unity";
        private const string GeneratedMatFolder = "Assets/Generated/UnboxIt/Materials";

        [MenuItem("Unbox It/1. Tạo & Mở Scene Hoàn Chỉnh (UnboxIt_Main)")]
        public static void CreateAndOpenMainScene()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            PopulateCurrentSceneInternal();

            EnsureFolderExists("Assets/Scenes");
            EditorSceneManager.SaveScene(newScene, MainScenePath);

            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            bool alreadyInBuild = false;
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i].path == MainScenePath)
                {
                    alreadyInBuild = true;
                    break;
                }
            }

            if (!alreadyInBuild)
            {
                EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[existing.Length + 1];
                updated[0] = new EditorBuildSettingsScene(MainScenePath, true);
                for (int i = 0; i < existing.Length; i++) updated[i + 1] = existing[i];
                EditorBuildSettings.scenes = updated;
            }

            Debug.Log("[UnboxIt] Đã dựng Nhà Kho Vô Tận 44x44m + Máy Ép Công Nghiệp + Trạm Mua Sáng & Băng Chuyền Giao Hàng tại " + MainScenePath + ". Bấm Play để chơi ngay!");
        }

        [MenuItem("Unbox It/2. Dựng Nhà Kho & Vật Thể 3D Vào Scene Đang Mở")]
        public static void PopulateCurrentScene()
        {
            PopulateCurrentSceneInternal();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[UnboxIt] Đã cập nhật Nhà Kho Vô Tận vào Scene hiện tại. Bấm Play để chơi thử!");
        }

        private static void PopulateCurrentSceneInternal()
        {
            ProceduralMaterialLibrary.ClearCache();
            ProceduralMeshFactory.ClearCache();

            DestroyExistingByName("UnboxItGameManager");
            DestroyExistingByName("WarehouseEnvironment");
            DestroyExistingByName("UnboxIt_EditorPreview");

            GameObject gmObj = new GameObject("UnboxItGameManager");
            gmObj.AddComponent<UnboxItGameManager>();

            GameObject env = WarehouseWorldBuilder.BuildWarehouseEnvironment(null);

            GameObject previewRoot = new GameObject("UnboxIt_EditorPreview");
            BuildVisualWorkbenchPreview(previewRoot.transform);
            BuildVisualCrateSeaPreview(previewRoot.transform);
            BuildVisualCompactorPreview(previewRoot.transform);
            BuildVisualShopAndConveyorPreview(previewRoot.transform);

            PersistMaterialsInRoots(env, previewRoot);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.farClipPlane = 240f;
                mainCam.transform.position = new Vector3(0f, 3.8f, -15.5f);
                mainCam.transform.LookAt(new Vector3(0f, 3.2f, 8.0f));
            }

            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.LookAt(new Vector3(0f, 2.8f, 1.5f), Quaternion.Euler(24f, 18f, 0f), 22.0f);
                SceneView.lastActiveSceneView.Repaint();
            }
        }

        private static void BuildVisualWorkbenchPreview(Transform parent)
        {
            GameObject benchObj = new GameObject("UnboxingWorkbench_Preview");
            benchObj.transform.SetParent(parent, false);
            UnboxingWorkbench bench = benchObj.AddComponent<UnboxingWorkbench>();
            bench.BuildWorkbench(GameBalanceConfig.WorkbenchPosition);
            Object.DestroyImmediate(bench);
        }

        private static void BuildVisualCrateSeaPreview(Transform parent)
        {
            GameObject sea = new GameObject("CrateSea_Preview");
            sea.transform.SetParent(parent, false);
            System.Random rng = new System.Random(1987);
            CrateType[] types = { CrateType.CardboardSmall, CrateType.FragileLoot, CrateType.WoodLocked, CrateType.SteelSealed, CrateType.AnomalousHazard };

            // Preview mặt tiền cỡ lớn trong Edit Mode (vào Play Mode sẽ dựng đủ 120.000 hộp tương tác thật bằng GPU Instancing!)
            const int previewCols = 22;
            const int previewRows = 3;
            const int previewTiers = 8;
            float startX = -((previewCols - 1) * GameBalanceConfig.MegaSeaCellWidth) * 0.5f;
            float startZ = GameBalanceConfig.MegaSeaStartZ + GameBalanceConfig.MegaSeaCellDepth * 0.5f;

            for (int row = 0; row < previewRows; row++)
            {
                for (int col = 0; col < previewCols; col++)
                {
                    for (int t = 0; t < previewTiers; t++)
                    {
                        CrateType type = types[rng.Next(types.Length)];
                        Vector3 sz = EndlessCrateSeaManager.GetSquaredBoxSize(type);
                        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        box.name = $"PreviewCrate_{row}_{col}_{t}";
                        Object.DestroyImmediate(box.GetComponent<Collider>());
                        box.transform.SetParent(sea.transform, false);
                        box.transform.localPosition = new Vector3(
                            startX + col * GameBalanceConfig.MegaSeaCellWidth,
                            (t + 0.5f) * GameBalanceConfig.MegaSeaCellHeight,
                            startZ + row * GameBalanceConfig.MegaSeaCellDepth);
                        box.transform.localScale = sz;
                        box.GetComponent<MeshRenderer>().sharedMaterial = ProceduralMaterialLibrary.GetCrateMaterial(type);
                    }
                }
            }
        }

        private static void BuildVisualCompactorPreview(Transform parent)
        {
            GameObject compObj = new GameObject("ScrapCompactor_Preview");
            compObj.transform.SetParent(parent, false);
            ScrapCompactor comp = compObj.AddComponent<ScrapCompactor>();
            comp.BuildMachine(GameBalanceConfig.CompactorPosition);
            Object.DestroyImmediate(comp);
        }

        private static void BuildVisualShopAndConveyorPreview(Transform parent)
        {
            GameObject kioskObj = new GameObject("UpgradeStation_Preview");
            kioskObj.transform.SetParent(parent, false);
            UpgradeStation kiosk = kioskObj.AddComponent<UpgradeStation>();
            kiosk.BuildStation(GameBalanceConfig.UpgradeStationPosition);
            Object.DestroyImmediate(kiosk);

            GameObject delivObj = new GameObject("DeliveryConveyor_Preview");
            delivObj.transform.SetParent(parent, false);
            DeliveryConveyor deliv = delivObj.AddComponent<DeliveryConveyor>();
            deliv.BuildDeliveryConveyor(GameBalanceConfig.DeliveryConveyorOrigin);
            Object.DestroyImmediate(deliv);
        }

        private static void PersistMaterialsInRoots(params GameObject[] roots)
        {
            EnsureFolderExists(GeneratedMatFolder);

            Dictionary<Material, Material> savedMap = new Dictionary<Material, Material>();
            int index = 0;

            for (int r = 0; r < roots.Length; r++)
            {
                GameObject root = roots[r];
                if (root == null) continue;

                MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    MeshRenderer mr = renderers[i];
                    Material mat = mr.sharedMaterial;
                    if (mat == null || AssetDatabase.Contains(mat)) continue;

                    if (!savedMap.TryGetValue(mat, out Material persisted))
                    {
                        index++;
                        string safeName = SanitizeAssetName($"UnboxMat_{index:00}_{mr.gameObject.name}");
                        string matPath = $"{GeneratedMatFolder}/{safeName}.mat";

                        Texture baseTex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                        if (baseTex is Texture2D tex2D && !AssetDatabase.Contains(tex2D))
                        {
                            string texPath = $"{GeneratedMatFolder}/{safeName}_Tex.asset";
                            Texture2D existingTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                            if (existingTex != null) AssetDatabase.DeleteAsset(texPath);
                            AssetDatabase.CreateAsset(tex2D, texPath);
                            mat.SetTexture("_BaseMap", tex2D);
                            if (mat.HasProperty("_EmissionMap") && mat.GetTexture("_EmissionMap") == tex2D)
                            {
                                mat.SetTexture("_EmissionMap", tex2D);
                            }
                        }

                        Material existingMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                        if (existingMat != null) AssetDatabase.DeleteAsset(matPath);
                        AssetDatabase.CreateAsset(mat, matPath);
                        persisted = mat;
                        savedMap[mat] = persisted;
                    }

                    mr.sharedMaterial = persisted;
                }
            }
        }

        private static string SanitizeAssetName(string raw)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string clean = raw.Replace(' ', '_').Replace('/', '_').Replace('(', '_').Replace(')', '_');
            for (int i = 0; i < invalid.Length; i++)
            {
                clean = clean.Replace(invalid[i], '_');
            }
            return clean;
        }

        private static void EnsureFolderExists(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static void DestroyExistingByName(string name)
        {
            int guard = 0;
            GameObject existing;
            while ((existing = GameObject.Find(name)) != null && guard++ < 8)
            {
                Object.DestroyImmediate(existing);
            }
        }
    }
}
#endif
