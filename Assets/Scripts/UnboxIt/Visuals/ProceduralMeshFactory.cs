using System.Collections.Generic;
using UnityEngine;

namespace UnboxIt
{
    public struct ToolVisualRefs
    {
        public Transform AnimatedPartA;
        public Transform AnimatedPartB;
        public GameObject EffectVisual;
    }

    /// <summary>
    /// Thư viện sinh Mesh 3D tham số mượt (vát cạnh Bevel, hình trụ 20 cạnh, phễu vát, bánh răng nghiền, vòng dây đồng Torus, Chìa Khóa 3D)
    /// và các bộ dựng mô hình thực tế dùng chung cho Tay Robot, Băng Chuyền Giao Hàng và Khung Preview 3D trên Bảng Mua.
    /// </summary>
    public static class ProceduralMeshFactory
    {
        private static readonly Dictionary<string, Mesh> MeshCache = new Dictionary<string, Mesh>();

        public static void ClearCache()
        {
            MeshCache.Clear();
        }

        public static GameObject CreateMeshPart(
            string name,
            Mesh mesh,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            Material mat,
            Transform parent,
            bool addBoxCollider = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            if (addBoxCollider)
            {
                go.AddComponent<BoxCollider>();
            }
            return go;
        }

        public static GameObject CreateBeveledBox(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent, bool collider = false, Quaternion? rot = null)
        {
            return CreateMeshPart(name, GetBeveledBoxMesh(0.10f), pos, rot ?? Quaternion.identity, scale, mat, parent, collider);
        }

        public static GameObject CreateCylinder(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent, Quaternion? rot = null, bool collider = false)
        {
            return CreateMeshPart(name, GetCylinderMesh(20), pos, rot ?? Quaternion.identity, scale, mat, parent, collider);
        }

        public static GameObject CreateFrustum(string name, float topRadius, float bottomRadius, Vector3 pos, Vector3 scale, Material mat, Transform parent, Quaternion? rot = null)
        {
            return CreateMeshPart(name, GetFrustumMesh(topRadius, bottomRadius, 20), pos, rot ?? Quaternion.identity, scale, mat, parent, false);
        }

        public static GameObject CreateTorus(string name, float majorRadius, float minorRadius, Vector3 pos, Vector3 scale, Material mat, Transform parent, Quaternion? rot = null)
        {
            return CreateMeshPart(name, GetTorusMesh(majorRadius, minorRadius, 22, 10), pos, rot ?? Quaternion.identity, scale, mat, parent, false);
        }

        public static GameObject CreateSphere(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
        {
            return CreateMeshPart(name, GetSphereMesh(16, 12), pos, Quaternion.identity, scale, mat, parent, false);
        }

        public static GameObject CreateToothedRoller(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent, Quaternion? rot = null)
        {
            return CreateMeshPart(name, GetToothedRollerMesh(10), pos, rot ?? Quaternion.identity, scale, mat, parent, false);
        }

        // =========================================================================
        // MESH GENERATORS (CACHED, ZERO RUNTIME GC)
        // =========================================================================

        public static Mesh GetBeveledBoxMesh(float bevel = 0.10f)
        {
            string key = $"BevelBox_{bevel:0.00}";
            if (MeshCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;

            float b = Mathf.Clamp(bevel, 0.02f, 0.28f);
            float o = 0.5f;
            float i = 0.5f - b;

            // 6 mặt chính + 12 mặt vát cạnh + 8 tam giác vát góc (24 đỉnh vát siêu gọn & bắt sáng cạnh cực đẹp!)
            Vector3[] cornerDirs =
            {
                new Vector3(-1, -1, -1), new Vector3(1, -1, -1), new Vector3(1, -1, 1), new Vector3(-1, -1, 1),
                new Vector3(-1,  1, -1), new Vector3(1,  1, -1), new Vector3(1,  1, 1), new Vector3(-1,  1, 1)
            };

            List<Vector3> verts = new List<Vector3>(144);
            List<Vector2> uvs = new List<Vector2>(144);
            List<int> tris = new List<int>(240);

            void AddQuad(Vector3 a, Vector3 bPt, Vector3 c, Vector3 d)
            {
                int start = verts.Count;
                verts.Add(a); verts.Add(bPt); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(0f, 1f));
                tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
                tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
            }

            void AddTri(Vector3 a, Vector3 bPt, Vector3 c)
            {
                int start = verts.Count;
                verts.Add(a); verts.Add(bPt); verts.Add(c);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(0.5f, 1f));
                tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
            }

            // 6 mặt phẳng chính
            AddQuad(new Vector3(-i, o, -i), new Vector3(-i, o, i), new Vector3(i, o, i), new Vector3(i, o, -i));      // +Y
            AddQuad(new Vector3(-i, -o, i), new Vector3(-i, -o, -i), new Vector3(i, -o, -i), new Vector3(i, -o, i));  // -Y
            AddQuad(new Vector3(o, -i, -i), new Vector3(o, i, -i), new Vector3(o, i, i), new Vector3(o, -i, i));      // +X
            AddQuad(new Vector3(-o, -i, i), new Vector3(-o, i, i), new Vector3(-o, i, -i), new Vector3(-o, -i, -i));  // -X
            AddQuad(new Vector3(i, -i, o), new Vector3(i, i, o), new Vector3(-i, i, o), new Vector3(-i, -i, o));      // +Z
            AddQuad(new Vector3(-i, -i, -o), new Vector3(-i, i, -o), new Vector3(i, i, -o), new Vector3(i, -i, -o));  // -Z

            // 12 cạnh vát 45 độ
            // 4 cạnh trên (+Y với ±X, ±Z)
            AddQuad(new Vector3(-i, o, -i), new Vector3(i, o, -i), new Vector3(i, i, -o), new Vector3(-i, i, -o));
            AddQuad(new Vector3(i, o, i), new Vector3(-i, o, i), new Vector3(-i, i, o), new Vector3(i, i, o));
            AddQuad(new Vector3(i, o, -i), new Vector3(i, o, i), new Vector3(o, i, i), new Vector3(o, i, -i));
            AddQuad(new Vector3(-i, o, i), new Vector3(-i, o, -i), new Vector3(-o, i, -i), new Vector3(-o, i, i));

            // 4 cạnh dưới (-Y với ±X, ±Z)
            AddQuad(new Vector3(i, -o, -i), new Vector3(-i, -o, -i), new Vector3(-i, -i, -o), new Vector3(i, -i, -o));
            AddQuad(new Vector3(-i, -o, i), new Vector3(i, -o, i), new Vector3(i, -i, o), new Vector3(-i, -i, o));
            AddQuad(new Vector3(i, -o, i), new Vector3(i, -o, -i), new Vector3(o, -i, -i), new Vector3(o, -i, i));
            AddQuad(new Vector3(-i, -o, -i), new Vector3(-i, -o, i), new Vector3(-o, -i, i), new Vector3(-o, -i, -i));

            // 4 cạnh đứng (±X với ±Z)
            AddQuad(new Vector3(o, -i, -i), new Vector3(i, -i, -o), new Vector3(i, i, -o), new Vector3(o, i, -i));
            AddQuad(new Vector3(i, -i, o), new Vector3(o, -i, i), new Vector3(o, i, i), new Vector3(i, i, o));
            AddQuad(new Vector3(-o, -i, i), new Vector3(-i, -i, o), new Vector3(-i, i, o), new Vector3(-o, i, i));
            AddQuad(new Vector3(-i, -i, -o), new Vector3(-o, -i, -i), new Vector3(-o, i, -i), new Vector3(-i, i, -o));

            // 8 góc vát tam giác
            for (int c = 0; c < cornerDirs.Length; c++)
            {
                Vector3 d = cornerDirs[c];
                Vector3 px = new Vector3(d.x * o, d.y * i, d.z * i);
                Vector3 py = new Vector3(d.x * i, d.y * o, d.z * i);
                Vector3 pz = new Vector3(d.x * i, d.y * i, d.z * o);
                // Đảm bảo mặt hướng ra ngoài
                Vector3 n = Vector3.Cross(py - px, pz - px);
                if (Vector3.Dot(n, d) >= 0f) AddTri(px, py, pz);
                else AddTri(px, pz, py);
            }

            Mesh mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            MeshCache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Mesh dải băng dính cuộn cong 2 mặt (giống vỏ khoai tây/dải băng dính vừa lột khỏi thùng carton):
        /// Thấy rõ từ mọi góc nhìn cả trên lẫn dưới khi bay cuộn và chất đống trên sàn!
        /// </summary>
        public static Mesh GetCurledTapeRibbonMesh(int lengthSegments = 12)
        {
            string key = $"CurledTapeRibbon_{lengthSegments}";
            if (MeshCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            float halfWidth = 0.062f;
            float thickness = 0.008f;

            // Tính đường cong 3D hình cuộn lột băng dính (đầu sau phẳng, đầu trước cuộn cong vòng lên!)
            Vector3[] centers = new Vector3[lengthSegments + 1];
            Vector3[] ups = new Vector3[lengthSegments + 1];
            for (int i = 0; i <= lengthSegments; i++)
            {
                float t = i / (float)lengthSegments;
                float z = (t - 0.5f) * 0.42f;
                float curl = Mathf.Pow(t, 2.2f);
                float y = Mathf.Sin(t * Mathf.PI) * 0.055f + curl * 0.085f;
                float zBend = z - curl * 0.09f;
                float twistX = Mathf.Sin(t * Mathf.PI * 1.5f) * 0.018f;
                centers[i] = new Vector3(twistX, y, zBend);
                ups[i] = Vector3.up;
            }

            // Mặt trên
            int topStart = verts.Count;
            for (int i = 0; i <= lengthSegments; i++)
            {
                float v = i / (float)lengthSegments;
                Vector3 c = centers[i] + ups[i] * (thickness * 0.5f);
                verts.Add(c + new Vector3(-halfWidth, 0f, 0f));
                uvs.Add(new Vector2(0f, v));
                verts.Add(c + new Vector3(halfWidth, 0f, 0f));
                uvs.Add(new Vector2(1f, v));
            }
            for (int i = 0; i < lengthSegments; i++)
            {
                int idx = topStart + i * 2;
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
                tris.Add(idx); tris.Add(idx + 3); tris.Add(idx + 1);
            }

            // Mặt dưới (để không bao giờ bị xuyên thấu khi lật ngược trên sàn!)
            int botStart = verts.Count;
            for (int i = 0; i <= lengthSegments; i++)
            {
                float v = i / (float)lengthSegments;
                Vector3 c = centers[i] - ups[i] * (thickness * 0.5f);
                verts.Add(c + new Vector3(-halfWidth, 0f, 0f));
                uvs.Add(new Vector2(0f, v));
                verts.Add(c + new Vector3(halfWidth, 0f, 0f));
                uvs.Add(new Vector2(1f, v));
            }
            for (int i = 0; i < lengthSegments; i++)
            {
                int idx = botStart + i * 2;
                tris.Add(idx); tris.Add(idx + 3); tris.Add(idx + 2);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 3);
            }

            Mesh mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            MeshCache[key] = mesh;
            return mesh;
        }


        public static Mesh GetCylinderMesh(int segments = 20)
        {
            return GetFrustumMesh(0.5f, 0.5f, segments);
        }

        public static Mesh GetFrustumMesh(float topRadius, float bottomRadius, int segments = 20)
        {
            string key = $"Frustum_{topRadius:0.00}_{bottomRadius:0.00}_{segments}";
            if (MeshCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            float halfH = 0.5f;

            // Thân bên mượt
            int sideStart = verts.Count;
            for (int s = 0; s <= segments; s++)
            {
                float u = s / (float)segments;
                float ang = u * Mathf.PI * 2f;
                float cs = Mathf.Cos(ang);
                float sn = Mathf.Sin(ang);
                verts.Add(new Vector3(cs * bottomRadius, -halfH, sn * bottomRadius));
                uvs.Add(new Vector2(u, 0f));
                verts.Add(new Vector3(cs * topRadius, halfH, sn * topRadius));
                uvs.Add(new Vector2(u, 1f));
            }
            for (int s = 0; s < segments; s++)
            {
                int idx = sideStart + s * 2;
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 3);
                tris.Add(idx); tris.Add(idx + 3); tris.Add(idx + 2);
            }

            // Nắp trên
            if (topRadius > 0.001f)
            {
                int centerIdx = verts.Count;
                verts.Add(new Vector3(0f, halfH, 0f));
                uvs.Add(new Vector2(0.5f, 0.5f));
                for (int s = 0; s <= segments; s++)
                {
                    float ang = (s / (float)segments) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * topRadius, halfH, Mathf.Sin(ang) * topRadius));
                    uvs.Add(new Vector2(Mathf.Cos(ang) * 0.5f + 0.5f, Mathf.Sin(ang) * 0.5f + 0.5f));
                }
                for (int s = 0; s < segments; s++)
                {
                    tris.Add(centerIdx);
                    tris.Add(centerIdx + 1 + s + 1);
                    tris.Add(centerIdx + 1 + s);
                }
            }

            // Nắp dưới
            if (bottomRadius > 0.001f)
            {
                int centerIdx = verts.Count;
                verts.Add(new Vector3(0f, -halfH, 0f));
                uvs.Add(new Vector2(0.5f, 0.5f));
                for (int s = 0; s <= segments; s++)
                {
                    float ang = (s / (float)segments) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * bottomRadius, -halfH, Mathf.Sin(ang) * bottomRadius));
                    uvs.Add(new Vector2(Mathf.Cos(ang) * 0.5f + 0.5f, Mathf.Sin(ang) * 0.5f + 0.5f));
                }
                for (int s = 0; s < segments; s++)
                {
                    tris.Add(centerIdx);
                    tris.Add(centerIdx + 1 + s);
                    tris.Add(centerIdx + 1 + s + 1);
                }
            }

            Mesh mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            MeshCache[key] = mesh;
            return mesh;
        }



        public static Mesh GetToothedRollerMesh(int teeth = 10)
        {
            string key = $"ToothedRoller_{teeth}";
            if (MeshCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;

            int samples = teeth * 4;
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();
            float halfH = 0.5f;

            for (int s = 0; s <= samples; s++)
            {
                float u = s / (float)samples;
                float ang = u * Mathf.PI * 2f;
                int phase = s % 4;
                float r = (phase == 1 || phase == 2) ? 0.50f : 0.36f;
                float cs = Mathf.Cos(ang);
                float sn = Mathf.Sin(ang);
                verts.Add(new Vector3(cs * r, -halfH, sn * r));
                uvs.Add(new Vector2(u * 4f, 0f));
                verts.Add(new Vector3(cs * r, halfH, sn * r));
                uvs.Add(new Vector2(u * 4f, 1f));
            }
            for (int s = 0; s < samples; s++)
            {
                int idx = s * 2;
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 3);
                tris.Add(idx); tris.Add(idx + 3); tris.Add(idx + 2);
            }

            // Hai nắp đầu trục
            int topC = verts.Count;
            verts.Add(new Vector3(0f, halfH, 0f)); uvs.Add(Vector2.one * 0.5f);
            for (int s = 0; s <= samples; s++)
            {
                float ang = (s / (float)samples) * Mathf.PI * 2f;
                float r = ((s % 4) == 1 || (s % 4) == 2) ? 0.50f : 0.36f;
                verts.Add(new Vector3(Mathf.Cos(ang) * r, halfH, Mathf.Sin(ang) * r));
                uvs.Add(Vector2.one * 0.5f);
            }
            for (int s = 0; s < samples; s++)
            {
                tris.Add(topC); tris.Add(topC + 1 + s + 1); tris.Add(topC + 1 + s);
            }

            int botC = verts.Count;
            verts.Add(new Vector3(0f, -halfH, 0f)); uvs.Add(Vector2.one * 0.5f);
            for (int s = 0; s <= samples; s++)
            {
                float ang = (s / (float)samples) * Mathf.PI * 2f;
                float r = ((s % 4) == 1 || (s % 4) == 2) ? 0.50f : 0.36f;
                verts.Add(new Vector3(Mathf.Cos(ang) * r, -halfH, Mathf.Sin(ang) * r));
                uvs.Add(Vector2.one * 0.5f);
            }
            for (int s = 0; s < samples; s++)
            {
                tris.Add(botC); tris.Add(botC + 1 + s); tris.Add(botC + 1 + s + 1);
            }

            Mesh mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            MeshCache[key] = mesh;
            return mesh;
        }



        public static Mesh GetTorusMesh(float majorR, float minorR, int majSeg = 22, int minSeg = 10)
        {
            string key = $"Torus_{majorR:0.00}_{minorR:0.00}_{majSeg}_{minSeg}";
            if (MeshCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int i = 0; i <= majSeg; i++)
            {
                float u = i / (float)majSeg;
                float theta = u * Mathf.PI * 2f;
                float ct = Mathf.Cos(theta);
                float st = Mathf.Sin(theta);

                for (int j = 0; j <= minSeg; j++)
                {
                    float v = j / (float)minSeg;
                    float phi = v * Mathf.PI * 2f;
                    float cp = Mathf.Cos(phi);
                    float sp = Mathf.Sin(phi);

                    float r = majorR + minorR * cp;
                    verts.Add(new Vector3(r * ct, minorR * sp, r * st));
                    uvs.Add(new Vector2(u * 4f, v));
                }
            }

            int stride = minSeg + 1;
            for (int i = 0; i < majSeg; i++)
            {
                for (int j = 0; j < minSeg; j++)
                {
                    int a = i * stride + j;
                    int b = (i + 1) * stride + j;
                    int c = (i + 1) * stride + (j + 1);
                    int d = i * stride + (j + 1);
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(a); tris.Add(d); tris.Add(c);
                }
            }

            Mesh mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            MeshCache[key] = mesh;
            return mesh;
        }



        public static Mesh GetSphereMesh(int lonSeg = 16, int latSeg = 12)
        {
            string key = $"Sphere_{lonSeg}_{latSeg}";
            if (MeshCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;

            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int lat = 0; lat <= latSeg; lat++)
            {
                float v = lat / (float)latSeg;
                float phi = v * Mathf.PI;
                float sp = Mathf.Sin(phi);
                float cp = Mathf.Cos(phi);

                for (int lon = 0; lon <= lonSeg; lon++)
                {
                    float u = lon / (float)lonSeg;
                    float theta = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(theta) * sp * 0.5f, cp * 0.5f, Mathf.Sin(theta) * sp * 0.5f));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = lonSeg + 1;
            for (int lat = 0; lat < latSeg; lat++)
            {
                for (int lon = 0; lon < lonSeg; lon++)
                {
                    int a = lat * stride + lon;
                    int b = (lat + 1) * stride + lon;
                    int c = (lat + 1) * stride + (lon + 1);
                    int d = lat * stride + (lon + 1);
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(d);
                }
            }

            Mesh mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            MeshCache[key] = mesh;
            return mesh;
        }



        // =========================================================================
        // SHARED REALISTIC 3D TOOL & MACHINE BUILDERS (TAY ROBOT + BĂNG CHUYỀN + SHOP PREVIEW)
        // =========================================================================

        public static GameObject BuildRealisticToolModel(ToolId tool, Transform parent, out ToolVisualRefs refs)
        {
            refs = new ToolVisualRefs();
            GameObject root = new GameObject($"ToolModel_{tool}");
            root.transform.SetParent(parent, false);

            Material yellowBody = ProceduralMaterialLibrary.GetSolid("ToolYellowPBR", new Color(0.95f, 0.72f, 0.12f), 0.48f, 0.22f);
            Material darkGrip = ProceduralMaterialLibrary.GetSolid("ToolRubberGrip", new Color(0.14f, 0.16f, 0.19f), 0.25f, 0.12f);
            Material chromeSteel = ProceduralMaterialLibrary.GetSolid("ToolChromeSteel", new Color(0.84f, 0.88f, 0.92f), 0.85f, 0.94f);
            Material gunmetal = ProceduralMaterialLibrary.GetSolid("ToolGunmetal", new Color(0.32f, 0.36f, 0.41f), 0.58f, 0.82f);
            Material copperCoil = ProceduralMaterialLibrary.GetSolid("ToolCopperCoil", new Color(0.84f, 0.45f, 0.18f), 0.78f, 0.90f);
            Material redAlloy = ProceduralMaterialLibrary.GetSolid("ToolRedAlloy", new Color(0.82f, 0.18f, 0.16f), 0.52f, 0.48f);
            Material orangeHousing = ProceduralMaterialLibrary.GetSolid("ToolOrangeInd", new Color(0.94f, 0.42f, 0.10f), 0.52f, 0.32f);
            Material cyanGlow = ProceduralMaterialLibrary.GetSolid("ToolCyanGlow", new Color(0.20f, 0.92f, 1.0f), 0.9f, 0f, new Color(0.35f, 1.85f, 2.30f));
            Material greenGlow = ProceduralMaterialLibrary.GetSolid("ToolGreenGlow", new Color(0.25f, 1.0f, 0.55f), 0.9f, 0f, new Color(0.35f, 2.0f, 0.85f));
            Material plasmaGlow = ProceduralMaterialLibrary.GetSolid("ToolPlasmaGlow", new Color(1.0f, 0.58f, 0.12f), 0.95f, 0f, new Color(3.4f, 1.45f, 0.25f));
            Material purpleGlow = ProceduralMaterialLibrary.GetSolid("ToolEmpGlow", new Color(0.55f, 0.72f, 1.0f), 0.95f, 0f, new Color(0.85f, 1.45f, 3.2f));

            switch (tool)
            {
                case ToolId.UtilityKnife:
                {
                    // Dao rọc công nghiệp thân vát cong ôm tay, gờ cao su chống trượt, nút đẩy lưỡi và lưỡi thép chia đốt sắc lẹm
                    CreateBeveledBox("BodyShell", new Vector3(0f, 0f, -0.02f), new Vector3(0.044f, 0.068f, 0.21f), yellowBody, root.transform);
                    CreateBeveledBox("RubberGrip", new Vector3(0f, -0.008f, -0.05f), new Vector3(0.048f, 0.050f, 0.125f), darkGrip, root.transform);
                    CreateBeveledBox("BladeRail", new Vector3(0f, 0.004f, 0.09f), new Vector3(0.024f, 0.048f, 0.085f), gunmetal, root.transform);
                    CreateBeveledBox("ThumbSlider", new Vector3(0f, 0.042f, 0.02f), new Vector3(0.028f, 0.018f, 0.048f), darkGrip, root.transform);
                    GameObject blade = CreateBeveledBox("SnapBlade", new Vector3(0f, 0.005f, 0.165f), new Vector3(0.006f, 0.036f, 0.115f), chromeSteel, root.transform);
                    CreateBeveledBox("BladeTipBevel", new Vector3(0f, 0.002f, 0.215f), new Vector3(0.005f, 0.026f, 0.045f), chromeSteel, root.transform, false, Quaternion.Euler(28f, 0f, 0f));
                    refs.AnimatedPartA = blade.transform;
                    break;
                }

                case ToolId.XRayScanner:
                {
                    // Máy quét X-Quang cầm tay: khung hợp kim vát cạnh, màn hình radar phát sáng xanh, ống kính cảm biến và vòng ăng-ten quay!
                    CreateBeveledBox("ScannerChassis", new Vector3(0f, 0.02f, 0.02f), new Vector3(0.16f, 0.11f, 0.18f), gunmetal, root.transform);
                    CreateBeveledBox("ScannerGrip", new Vector3(0f, -0.07f, -0.02f), new Vector3(0.052f, 0.11f, 0.065f), darkGrip, root.transform, false, Quaternion.Euler(14f, 0f, 0f));
                    CreateBeveledBox("ScannerScreen", new Vector3(0f, 0.035f, -0.072f), new Vector3(0.125f, 0.072f, 0.014f), greenGlow, root.transform);
                    CreateFrustum("EmitterBarrel", 0.5f, 0.34f, new Vector3(0f, 0.02f, 0.15f), new Vector3(0.11f, 0.11f, 0.11f), chromeSteel, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    GameObject dishRing = CreateTorus("XRayPulseRing", 0.065f, 0.011f, new Vector3(0f, 0.02f, 0.21f), Vector3.one, greenGlow, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    GameObject scanCone = CreateFrustum("ScanBeamCone", 0.45f, 0.08f, new Vector3(0f, 0.02f, 0.46f), new Vector3(0.45f, 0.45f, 0.45f), ProceduralMaterialLibrary.GetXRayBeamMaterial(), root.transform, Quaternion.Euler(90f, 0f, 0f));
                    scanCone.SetActive(false);
                    refs.AnimatedPartA = dishRing.transform;
                    refs.EffectVisual = scanCone;
                    break;
                }

                case ToolId.CrowbarAndCutters:
                {
                    // Xà beng trợ lực thép rèn: trục lục giác dài, ốp cao su cầm chắc, mỏ nhổ đinh uốn cong 2 đầu & chốt thủy lực
                    CreateCylinder("MainShaft", new Vector3(0f, 0f, 0.06f), new Vector3(0.034f, 0.48f, 0.034f), redAlloy, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    CreateCylinder("GripSleeve", new Vector3(0f, 0f, -0.07f), new Vector3(0.046f, 0.18f, 0.046f), darkGrip, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    CreateBeveledBox("PowerCollar", new Vector3(0f, 0.008f, 0.18f), new Vector3(0.056f, 0.054f, 0.09f), gunmetal, root.transform);
                    CreateBeveledBox("ClawNeck", new Vector3(0f, 0.036f, 0.295f), new Vector3(0.046f, 0.026f, 0.11f), chromeSteel, root.transform, false, Quaternion.Euler(-28f, 0f, 0f));
                    CreateBeveledBox("ClawForkL", new Vector3(-0.016f, 0.062f, 0.34f), new Vector3(0.014f, 0.016f, 0.075f), chromeSteel, root.transform, false, Quaternion.Euler(-48f, 0f, 0f));
                    CreateBeveledBox("ClawForkR", new Vector3(0.016f, 0.062f, 0.34f), new Vector3(0.014f, 0.016f, 0.075f), chromeSteel, root.transform, false, Quaternion.Euler(-48f, 0f, 0f));
                    break;
                }

                case ToolId.MagnetGauntlet:
                {
                    // Găng Từ Tính: 2 cuộn đồng điện từ kép, 3 ngàm hướng từ trường hình móng vuốt + lõi phát sáng xanh cyan xoay!
                    CreateBeveledBox("GauntletBody", new Vector3(0f, 0f, 0.01f), new Vector3(0.14f, 0.12f, 0.22f), gunmetal, root.transform);
                    CreateTorus("CopperCoil1", 0.068f, 0.016f, new Vector3(0f, 0f, 0.11f), Vector3.one, copperCoil, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    CreateTorus("CopperCoil2", 0.062f, 0.015f, new Vector3(0f, 0f, 0.16f), Vector3.one, copperCoil, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    GameObject core = CreateSphere("MagnetCoreOrb", new Vector3(0f, 0f, 0.20f), Vector3.one * 0.075f, cyanGlow, root.transform);

                    for (int p = 0; p < 3; p++)
                    {
                        float ang = p * 120f * Mathf.Deg2Rad;
                        Vector3 off = new Vector3(Mathf.Cos(ang) * 0.072f, Mathf.Sin(ang) * 0.072f, 0.22f);
                        CreateBeveledBox($"Prong_{p}", off, new Vector3(0.022f, 0.022f, 0.14f), chromeSteel, root.transform, false, Quaternion.Euler(0f, 0f, p * 120f));
                    }

                    GameObject beam = CreateFrustum("MagnetFieldCone", 0.42f, 0.07f, new Vector3(0f, 0f, 0.48f), new Vector3(0.40f, 0.40f, 0.50f), ProceduralMaterialLibrary.GetMagnetFieldMaterial(), root.transform, Quaternion.Euler(90f, 0f, 0f));
                    beam.SetActive(false);
                    refs.AnimatedPartA = core.transform;
                    refs.EffectVisual = beam;
                    break;
                }

                case ToolId.AngleGrinderAndTorch:
                {
                    // Máy cắt Plasma & Gỡ Kíp: thân cam công nghiệp, bình khí trụ tròn, đầu cắt quay tốc độ cao + đầu khò plasma nóng sáng!
                    CreateBeveledBox("MotorHousing", new Vector3(0f, 0f, -0.02f), new Vector3(0.11f, 0.105f, 0.24f), orangeHousing, root.transform);
                    CreateCylinder("GasCanister", new Vector3(-0.072f, -0.02f, -0.02f), new Vector3(0.055f, 0.20f, 0.055f), yellowBody, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    CreateBeveledBox("SafetyGuard", new Vector3(0.015f, 0.032f, 0.16f), new Vector3(0.038f, 0.115f, 0.15f), gunmetal, root.transform);
                    GameObject disc = CreateToothedRoller("PlasmaBladeDisc", new Vector3(0f, 0f, 0.18f), new Vector3(0.21f, 0.016f, 0.21f), chromeSteel, root.transform, Quaternion.Euler(0f, 0f, 90f));
                    CreateFrustum("DefuseNozzle", 0.18f, 0.45f, new Vector3(-0.072f, 0.025f, 0.16f), new Vector3(0.042f, 0.11f, 0.042f), copperCoil, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    GameObject flame = CreateFrustum("PlasmaArcJet", 0.05f, 0.48f, new Vector3(-0.072f, 0.025f, 0.28f), new Vector3(0.065f, 0.18f, 0.065f), plasmaGlow, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    flame.SetActive(false);
                    refs.AnimatedPartA = disc.transform;
                    refs.EffectVisual = flame;
                    break;
                }

                case ToolId.EmpCannon:
                {
                    // Súng Xung Điện EMP: nòng trụ đôi + 3 vòng tụ Tesla đồng phát sáng + lõi cầu năng lượng tím xanh!
                    CreateBeveledBox("EmpReceiver", new Vector3(0f, 0f, -0.03f), new Vector3(0.13f, 0.12f, 0.24f), darkGrip, root.transform);
                    CreateCylinder("EmpBarrelCore", new Vector3(0f, 0.01f, 0.17f), new Vector3(0.052f, 0.28f, 0.052f), chromeSteel, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    CreateTorus("TeslaRing1", 0.076f, 0.014f, new Vector3(0f, 0.01f, 0.12f), Vector3.one, copperCoil, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    CreateTorus("TeslaRing2", 0.068f, 0.014f, new Vector3(0f, 0.01f, 0.19f), Vector3.one, purpleGlow, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    CreateTorus("TeslaRing3", 0.058f, 0.014f, new Vector3(0f, 0.01f, 0.26f), Vector3.one, copperCoil, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    GameObject orb = CreateSphere("EmpPulseOrb", new Vector3(0f, 0.01f, 0.31f), Vector3.one * 0.078f, purpleGlow, root.transform);
                    GameObject wave = CreateSphere("EmpFlashSphere", new Vector3(0f, 0.01f, 0.34f), Vector3.one * 0.28f, ProceduralMaterialLibrary.GetMagnetFieldMaterial(), root.transform);
                    wave.SetActive(false);
                    refs.AnimatedPartA = orb.transform;
                    refs.EffectVisual = wave;
                    break;
                }

                default:
                {
                    // Mô hình bàn tay kẹp robot trưng bày
                    CreateBeveledBox("ClawBase", Vector3.zero, new Vector3(0.12f, 0.08f, 0.16f), gunmetal, root.transform);
                    CreateBeveledBox("FingerL", new Vector3(-0.045f, 0f, 0.12f), new Vector3(0.025f, 0.03f, 0.11f), yellowBody, root.transform);
                    CreateBeveledBox("FingerR", new Vector3(0.045f, 0f, 0.12f), new Vector3(0.025f, 0.03f, 0.11f), yellowBody, root.transform);
                    break;
                }
            }

            return root;
        }

        public static GameObject BuildFixedMachinePreview(UpgradeId id, Transform parent, out Transform animA, out Transform animB)
        {
            animA = null;
            animB = null;
            GameObject root = new GameObject($"MachinePreview_{id}");
            root.transform.SetParent(parent, false);

            Material bodyTeal = ProceduralMaterialLibrary.GetSolid("CompactorTealPBR", new Color(0.15f, 0.42f, 0.36f), 0.45f, 0.58f);
            Material hazardStripe = ProceduralMaterialLibrary.GetHazardStripeMaterial();
            Material chrome = ProceduralMaterialLibrary.GetSolid("ToolChromeSteel", new Color(0.84f, 0.88f, 0.92f), 0.85f, 0.94f);
            Material gunmetal = ProceduralMaterialLibrary.GetSolid("ToolGunmetal", new Color(0.32f, 0.36f, 0.41f), 0.58f, 0.82f);
            Material cyanGlow = ProceduralMaterialLibrary.GetSolid("ToolCyanGlow", new Color(0.20f, 0.92f, 1.0f), 0.9f, 0f, new Color(0.35f, 1.85f, 2.30f));
            Material greenGlow = ProceduralMaterialLibrary.GetSolid("ToolGreenGlow", new Color(0.25f, 1.0f, 0.55f), 0.9f, 0f, new Color(0.35f, 2.0f, 0.85f));
            Material goldGlow = ProceduralMaterialLibrary.GetSolid("KeyGoldPBR", new Color(1.0f, 0.82f, 0.22f), 0.86f, 0.92f, new Color(0.55f, 0.38f, 0.05f));

            switch (id)
            {
                case UpgradeId.CompactorUpgrade:
                {
                    CreateBeveledBox("Base", new Vector3(0f, -0.18f, 0f), new Vector3(0.52f, 0.22f, 0.44f), bodyTeal, root.transform);
                    CreateFrustum("Hopper", 0.58f, 0.36f, new Vector3(0f, 0.08f, 0f), new Vector3(0.52f, 0.24f, 0.44f), hazardStripe, root.transform);
                    GameObject r1 = CreateToothedRoller("RollerL", new Vector3(-0.09f, -0.02f, 0f), new Vector3(0.14f, 0.36f, 0.14f), chrome, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    GameObject r2 = CreateToothedRoller("RollerR", new Vector3(0.09f, -0.02f, 0f), new Vector3(0.14f, 0.36f, 0.14f), chrome, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    CreateCylinder("RamL", new Vector3(-0.20f, 0.16f, 0f), new Vector3(0.06f, 0.36f, 0.06f), chrome, root.transform);
                    CreateCylinder("RamR", new Vector3(0.20f, 0.16f, 0f), new Vector3(0.06f, 0.36f, 0.06f), chrome, root.transform);
                    CreateBeveledBox("TopArch", new Vector3(0f, 0.34f, 0f), new Vector3(0.52f, 0.08f, 0.26f), gunmetal, root.transform);
                    animA = r1.transform;
                    animB = r2.transform;
                    break;
                }
                case UpgradeId.KeyRadarStation:
                {
                    CreateCylinder("Pedestal", new Vector3(0f, -0.16f, 0f), new Vector3(0.32f, 0.26f, 0.32f), gunmetal, root.transform);
                    CreateCylinder("Mast", new Vector3(0f, 0.06f, 0f), new Vector3(0.09f, 0.24f, 0.09f), chrome, root.transform);
                    GameObject dishPivot = new GameObject("DishPivot");
                    dishPivot.transform.SetParent(root.transform, false);
                    dishPivot.transform.localPosition = new Vector3(0f, 0.20f, 0f);
                    CreateFrustum("RadarDish", 0.50f, 0.10f, Vector3.zero, new Vector3(0.46f, 0.14f, 0.46f), chrome, dishPivot.transform, Quaternion.Euler(55f, 0f, 0f));
                    CreateSphere("BeaconTip", new Vector3(0f, 0.06f, 0.12f), Vector3.one * 0.09f, goldGlow, dishPivot.transform);
                    animA = dishPivot.transform;
                    break;
                }
                case UpgradeId.ConveyorBelt:
                {
                    CreateBeveledBox("Frame", new Vector3(0f, -0.05f, 0f), new Vector3(0.68f, 0.10f, 0.28f), hazardStripe, root.transform);
                    CreateBeveledBox("BeltSurface", new Vector3(0f, 0.01f, 0f), new Vector3(0.64f, 0.04f, 0.22f), ProceduralMaterialLibrary.GetConveyorBeltMaterial(), root.transform);
                    for (int i = -2; i <= 2; i++)
                    {
                        GameObject rol = CreateCylinder($"R_{i}", new Vector3(i * 0.14f, -0.02f, 0f), new Vector3(0.07f, 0.24f, 0.07f), chrome, root.transform, Quaternion.Euler(90f, 0f, 0f));
                        if (i == 0) animA = rol.transform;
                    }
                    break;
                }
                case UpgradeId.AutoUnboxerStation:
                {
                    CreateBeveledBox("UnboxerBase", new Vector3(0f, -0.16f, 0f), new Vector3(0.58f, 0.22f, 0.44f), bodyTeal, root.transform);
                    CreateBeveledBox("IntakeChute", new Vector3(0.28f, -0.02f, 0f), new Vector3(0.18f, 0.14f, 0.34f), hazardStripe, root.transform);
                    CreateBeveledBox("ChamberHood", new Vector3(0f, 0.14f, 0f), new Vector3(0.46f, 0.24f, 0.42f), gunmetal, root.transform);
                    GameObject cutterL = CreateToothedRoller("AutoCutterL", new Vector3(-0.08f, 0.04f, 0f), new Vector3(0.13f, 0.34f, 0.13f), chrome, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    GameObject cutterR = CreateToothedRoller("AutoCutterR", new Vector3(0.08f, 0.04f, 0f), new Vector3(0.13f, 0.34f, 0.13f), chrome, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    CreateSphere("BeaconTop", new Vector3(0f, 0.32f, 0f), Vector3.one * 0.11f, cyanGlow, root.transform);
                    animA = cutterL.transform;
                    animB = cutterR.transform;
                    break;
                }
                case UpgradeId.CarrierHelperBot:
                {
                    Material yellowBot = ProceduralMaterialLibrary.GetSolid("ToolYellowPBR", new Color(0.95f, 0.72f, 0.12f), 0.48f, 0.22f);
                    CreateBeveledBox("BotBody", new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.24f, 0.40f), yellowBot, root.transform);
                    CreateBeveledBox("BotVisor", new Vector3(0f, 0.08f, 0.205f), new Vector3(0.24f, 0.07f, 0.03f), cyanGlow, root.transform);
                    CreateBeveledBox("ForkL", new Vector3(-0.14f, -0.06f, 0.28f), new Vector3(0.05f, 0.04f, 0.24f), chrome, root.transform);
                    CreateBeveledBox("ForkR", new Vector3(0.14f, -0.06f, 0.28f), new Vector3(0.05f, 0.04f, 0.24f), chrome, root.transform);
                    GameObject wheel = CreateCylinder("WheelPreview", new Vector3(0f, -0.14f, 0f), new Vector3(0.14f, 0.44f, 0.14f), gunmetal, root.transform, Quaternion.Euler(0f, 0f, 90f));
                    animA = wheel.transform;
                    break;
                }
                case UpgradeId.UnboxerHelperBot:
                {
                    CreateBeveledBox("UnboxBotChassis", new Vector3(0f, -0.02f, 0f), new Vector3(0.34f, 0.28f, 0.34f), bodyTeal, root.transform);
                    GameObject head = CreateCylinder("ScannerHead", new Vector3(0f, 0.22f, 0f), new Vector3(0.24f, 0.16f, 0.24f), gunmetal, root.transform);
                    CreateSphere("LaserEye", new Vector3(0f, 0.22f, 0.12f), Vector3.one * 0.09f, goldGlow, root.transform);
                    CreateBeveledBox("BladeArmL", new Vector3(-0.22f, 0.04f, 0.14f), new Vector3(0.06f, 0.06f, 0.26f), chrome, root.transform);
                    CreateBeveledBox("BladeArmR", new Vector3(0.22f, 0.04f, 0.14f), new Vector3(0.06f, 0.06f, 0.26f), chrome, root.transform);
                    animA = head.transform;
                    break;
                }
                case UpgradeId.RobotArmorStation:
                {
                    CreateCylinder("PadBase", new Vector3(0f, -0.22f, 0f), new Vector3(0.56f, 0.09f, 0.56f), gunmetal, root.transform);
                    CreateTorus("PadGlowRing", 0.24f, 0.025f, new Vector3(0f, -0.17f, 0f), Vector3.one, greenGlow, root.transform);
                    CreateBeveledBox("ChargerPillar", new Vector3(0f, 0.08f, -0.18f), new Vector3(0.28f, 0.52f, 0.14f), bodyTeal, root.transform);
                    GameObject shield = CreateTorus("ArmorHoloRing", 0.16f, 0.022f, new Vector3(0f, 0.06f, 0.04f), Vector3.one, cyanGlow, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    animA = shield.transform;
                    break;
                }
                default:
                {
                    // Khoang chứa lưng Robot
                    CreateBeveledBox("PackShell", Vector3.zero, new Vector3(0.36f, 0.42f, 0.22f), bodyTeal, root.transform);
                    CreateBeveledBox("PackTrim", new Vector3(0f, 0.14f, 0.11f), new Vector3(0.30f, 0.08f, 0.04f), hazardStripe, root.transform);
                    GameObject core = CreateCylinder("PackGauge", new Vector3(0f, -0.02f, 0.12f), new Vector3(0.11f, 0.04f, 0.11f), cyanGlow, root.transform, Quaternion.Euler(90f, 0f, 0f));
                    animA = core.transform;
                    break;
                }
            }

            return root;
        }

        public static GameObject BuildGoldenKeyModel(Transform parent, bool isShard)
        {
            GameObject keyRoot = new GameObject(isShard ? "GoldenKeyShard" : "GoldenMasterKey");
            keyRoot.transform.SetParent(parent, false);

            Material gold = ProceduralMaterialLibrary.GetSolid("KeyGoldPBR", new Color(1.0f, 0.84f, 0.20f), 0.88f, 0.94f, new Color(0.75f, 0.52f, 0.06f));
            Material coreGem = ProceduralMaterialLibrary.GetSolid("KeyCyanCore", new Color(0.35f, 0.96f, 1.0f), 0.95f, 0.1f, new Color(0.6f, 2.2f, 2.6f));

            float s = isShard ? 0.82f : 1.15f;
            CreateTorus("KeyBow", 0.12f * s, 0.026f * s, new Vector3(0f, 0.16f * s, 0f), Vector3.one, gold, keyRoot.transform, Quaternion.Euler(90f, 0f, 0f));
            CreateSphere("KeyGem", new Vector3(0f, 0.16f * s, 0f), Vector3.one * (0.075f * s), coreGem, keyRoot.transform);
            CreateCylinder("KeyShaft", new Vector3(0f, -0.06f * s, 0f), new Vector3(0.042f * s, 0.34f * s, 0.042f * s), gold, keyRoot.transform);
            CreateBeveledBox("KeyTooth1", new Vector3(0.055f * s, -0.15f * s, 0f), new Vector3(0.095f * s, 0.038f * s, 0.032f * s), gold, keyRoot.transform);
            CreateBeveledBox("KeyTooth2", new Vector3(0.045f * s, -0.21f * s, 0f), new Vector3(0.075f * s, 0.038f * s, 0.032f * s), gold, keyRoot.transform);
            return keyRoot;
        }
    }
}
