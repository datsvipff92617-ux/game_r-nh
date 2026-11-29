using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Dựng Nhà Kho Siêu Đại (112m x 135m x 18m) chứa trọn Biển 120.000 Hộp Hàng Vật Lý Tương Tác phía sau:
    /// - Không chứa hộp giả tĩnh; 100% 120.000 hộp đều do EndlessCrateSeaManager quản lý & tương tác trực tiếp.
    /// - Sàn bê tông rộng 112x135m, 4 tường kín, trần cao 18m, hệ thống đèn trần công nghiệp & sương mù chiều sâu nhẹ.
    /// </summary>
    public static class WarehouseWorldBuilder
    {
        public static GameObject BuildWarehouseEnvironment(Transform parent)
        {
            GameObject envRoot = new GameObject("WarehouseEnvironment");
            if (parent != null) envRoot.transform.SetParent(parent, false);

            float hw = GameBalanceConfig.WarehouseHalfWidth;
            float minZ = GameBalanceConfig.WarehouseMinZ;
            float maxZ = GameBalanceConfig.WarehouseMaxZ;
            float totalW = hw * 2f;
            float totalD = maxZ - minZ;
            float midZ = (minZ + maxZ) * 0.5f;
            float h = GameBalanceConfig.WarehouseHeight;

            Material floorMat = ProceduralMaterialLibrary.GetWarehouseFloorMaterial();
            floorMat.SetTextureScale("_BaseMap", new Vector2(44f, 54f));
            Material wallMat = ProceduralMaterialLibrary.GetWarehouseWallMaterial();
            wallMat.SetTextureScale("_BaseMap", new Vector2(32f, 5f));
            Material steelDark = ProceduralMaterialLibrary.GetSolid("WarehouseSteelDark", new Color(0.16f, 0.19f, 0.23f), 0.45f, 0.72f);
            Material lampBulbMat = ProceduralMaterialLibrary.GetSolid("WarmLampBulb", new Color(1f, 0.94f, 0.82f), 0.85f, 0f, new Color(2.2f, 1.9f, 1.35f));

            // 1. Sàn bê tông siêu đại 112m x 135m & Trần nhà kho 18m
            MakeStaticBox("WarehouseFloor", new Vector3(0f, -0.25f, midZ), new Vector3(totalW, 0.5f, totalD), floorMat, envRoot.transform, true);
            MakeStaticBox("WarehouseCeiling", new Vector3(0f, h + 0.25f, midZ), new Vector3(totalW, 0.5f, totalD), steelDark, envRoot.transform, true);

            // 2. 4 Tường bao kín nhà kho siêu đại
            MakeStaticBox("WallNorth", new Vector3(0f, h * 0.5f, maxZ), new Vector3(totalW, h, 0.8f), wallMat, envRoot.transform, true);
            MakeStaticBox("WallSouth", new Vector3(0f, h * 0.5f, minZ), new Vector3(totalW, h, 0.8f), wallMat, envRoot.transform, true);
            MakeStaticBox("WallWest", new Vector3(-hw, h * 0.5f, midZ), new Vector3(0.8f, h, totalD), wallMat, envRoot.transform, true);
            MakeStaticBox("WallEast", new Vector3(hw, h * 0.5f, midZ), new Vector3(0.8f, h, totalD), wallMat, envRoot.transform, true);

            // Marker phiên bản nhà kho siêu đại 120.000 hộp để tự động nâng cấp Scene cũ khi Play!
            GameObject versionMarker = new GameObject("WarehouseMega120KV5");
            versionMarker.transform.SetParent(envRoot.transform, false);

            // 3. Hệ thống đèn trần công nghiệp dọc khu làm việc & phía trên biển 120.000 hộp
            Vector3[] lampPositions =
            {
                // Khu vực làm việc phía trước
                new Vector3(0f, h - 1.2f, -10.0f),
                new Vector3(-13.0f, h - 1.2f, -2.0f),
                new Vector3(13.0f, h - 1.2f, -2.0f),
                // Dãy đèn chiếu sáng biển 120.000 hộp hàng trải dài sâu 100m
                new Vector3(0f, h - 1.2f, 12.0f),
                new Vector3(-28.0f, h - 1.2f, 18.0f),
                new Vector3(28.0f, h - 1.2f, 18.0f),
                new Vector3(0f, h - 1.2f, 46.0f),
                new Vector3(-28.0f, h - 1.2f, 52.0f),
                new Vector3(28.0f, h - 1.2f, 52.0f),
                new Vector3(0f, h - 1.2f, 86.0f)
            };

            for (int i = 0; i < lampPositions.Length; i++)
            {
                Vector3 lp = lampPositions[i];
                ProceduralMeshFactory.CreateBeveledBox($"LampHousing_{i}", lp + new Vector3(0f, 0.25f, 0f), new Vector3(3.4f, 0.26f, 1.4f), steelDark, envRoot.transform);
                ProceduralMeshFactory.CreateBeveledBox($"LampGlow_{i}", lp, new Vector3(3.0f, 0.12f, 1.1f), lampBulbMat, envRoot.transform);

                // Chỉ đặt 6 nguồn sáng PointLight chính để tối ưu GPU trong URP (tối đa 8 additional lights/object)
                if (i < 4 || i == 6 || i == 9)
                {
                    GameObject lightGo = new GameObject($"WarehouseLight_{i}");
                    lightGo.transform.SetParent(envRoot.transform, false);
                    lightGo.transform.position = lp - new Vector3(0f, 0.8f, 0f);
                    Light l = lightGo.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = i < 3 ? new Color(1f, 0.95f, 0.88f) : new Color(0.92f, 0.96f, 1f);
                    l.range = i >= 3 ? 62f : 38f;
                    l.intensity = i == 3 ? 58f : (i >= 4 ? 52f : 34f);
                    l.shadows = LightShadows.None;
                }
            }

            // Sương mù chiều sâu tinh tế để dãy 100 hàng sâu 120.000 hộp có độ hút mắt khổng lồ
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.45f, 0.50f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.14f, 0.17f, 0.21f);
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 148f;

            // Ánh sáng Directional nghiêng góc rõ khối giúp từng chiếc hộp trong 120.000 hộp nổi khối tách bạch!
            Light[] existingLights = Object.FindObjectsByType<Light>();
            bool foundDir = false;
            for (int i = 0; i < existingLights.Length; i++)
            {
                if (existingLights[i].type == LightType.Directional)
                {
                    existingLights[i].transform.rotation = Quaternion.Euler(46f, -32f, 0f);
                    existingLights[i].intensity = 0.92f;
                    existingLights[i].color = new Color(0.96f, 0.97f, 1f);
                    foundDir = true;
                }
            }

            if (!foundDir)
            {
                GameObject dirGo = new GameObject("WarehouseKeyDirectionalLight");
                dirGo.transform.SetParent(envRoot.transform, false);
                dirGo.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
                Light dir = dirGo.AddComponent<Light>();
                dir.type = LightType.Directional;
                dir.intensity = 0.92f;
                dir.color = new Color(0.96f, 0.97f, 1f);
            }

            return envRoot;
        }

        private static GameObject MakeStaticBox(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                {
                    if (Application.isPlaying) Object.Destroy(col);
                    else Object.DestroyImmediate(col);
                }
            }
            return go;
        }
    }
}
