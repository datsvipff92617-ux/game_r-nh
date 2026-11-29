using System.Collections.Generic;
using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Thư viện vật liệu URP kết hợp texture độ phân giải cao (128x128) giúp thùng carton, băng dính, xốp nổ,
    /// gỗ đóng đinh, tôn hàn và sàn nhà kho trông sắc nét, chân thực như thật.
    /// </summary>
    public static class ProceduralMaterialLibrary
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static Shader _urpLitShader;

        private static Shader GetUrpLitShader()
        {
            if (_urpLitShader == null)
            {
                _urpLitShader = Shader.Find("Universal Render Pipeline/Lit");
                if (_urpLitShader == null) _urpLitShader = Shader.Find("Universal Render Pipeline/Simple Lit");
                if (_urpLitShader == null) _urpLitShader = Shader.Find("Sprites/Default");
            }
            return _urpLitShader;
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }

        public static Material GetSolid(string key, Color color, float smoothness = 0.25f, float metallic = 0f, Color? emission = null)
        {
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;

            Material mat = CreateBaseMaterial(color, smoothness, metallic);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            Cache[key] = mat;
            return mat;
        }

        public static Material GetConveyorBeltMaterial()
        {
            const string key = "ConveyorBeltAnimated";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;
            Material mat = CreateBaseMaterial(Color.white, 0.32f, 0.15f);
            mat.SetTexture("_BaseMap", CreateChevronBeltTexture());
            mat.SetTextureScale("_BaseMap", new Vector2(4f, 1f));
            Cache[key] = mat;
            return mat;
        }

        public static Material GetPieceMaterial(PieceKind kind, bool isWeakpoint)
        {
            string key = $"Piece_{kind}_{isWeakpoint}";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;

            Material mat;
            switch (kind)
            {
                case PieceKind.ClingFilm:
                    mat = CreateTransparentMaterial(new Color(0.92f, 0.96f, 1.0f, 0.24f), 0.92f);
                    mat.SetTexture("_BaseMap", CreateClingFilmTexture());
                    break;
                case PieceKind.BrownTape:
                    mat = CreateBaseMaterial(Color.white, 0.58f, 0f);
                    mat.SetTexture("_BaseMap", CreatePackingTapeTexture());
                    break;
                case PieceKind.Cardboard5Ply:
                    mat = CreateBaseMaterial(Color.white, 0.10f, 0f);
                    mat.SetTexture("_BaseMap", CreateRealisticCardboardTexture());
                    break;
                case PieceKind.BubbleWrapSheet:
                    mat = CreateBaseMaterial(Color.white, 0.72f, 0f);
                    mat.SetTexture("_BaseMap", CreateBubbleWrapTexture());
                    break;
                case PieceKind.FoamPeanutsPack:
                    mat = CreateBaseMaterial(Color.white, 0.14f, 0f);
                    mat.SetTexture("_BaseMap", CreateFoamPeanutsTexture());
                    break;
                case PieceKind.WoodPlank:
                    mat = CreateBaseMaterial(Color.white, 0.16f, 0f);
                    mat.SetTexture("_BaseMap", CreateWoodCratePlankTexture());
                    break;
                case PieceKind.SteelStrap:
                    mat = CreateBaseMaterial(new Color(0.22f, 0.25f, 0.29f), 0.68f, 0.88f);
                    break;
                case PieceKind.RigidFoamBlock:
                    mat = CreateBaseMaterial(Color.white, 0.12f, 0f);
                    mat.SetTexture("_BaseMap", CreateSpeckleTexture(new Color(0.93f, 0.74f, 0.77f), new Color(0.84f, 0.62f, 0.66f)));
                    break;
                case PieceKind.WeldedSheetMetal:
                    mat = CreateBaseMaterial(Color.white, 0.66f, 0.86f);
                    mat.SetTexture("_BaseMap", CreateGalvanizedSteelTexture());
                    break;
                case PieceKind.HeatShrinkSeal:
                    mat = CreateBaseMaterial(new Color(0.90f, 0.42f, 0.10f), 0.76f, 0.08f);
                    break;
                case PieceKind.ThinConcretePanel:
                    mat = CreateBaseMaterial(Color.white, 0.08f, 0f);
                    mat.SetTexture("_BaseMap", CreateSpeckleTexture(new Color(0.50f, 0.51f, 0.52f), new Color(0.36f, 0.37f, 0.39f)));
                    break;
                case PieceKind.BirthdayGiftWrap:
                    mat = CreateBaseMaterial(Color.white, 0.42f, 0f);
                    mat.SetTexture("_BaseMap", CreateGiftWrapTexture());
                    break;
                case PieceKind.Newspaper1987:
                    mat = CreateBaseMaterial(Color.white, 0.08f, 0f);
                    mat.SetTexture("_BaseMap", CreateNewspaperTexture());
                    break;
                case PieceKind.SafeVaultBolt:
                    mat = CreateBaseMaterial(new Color(0.86f, 0.68f, 0.24f), 0.80f, 0.92f);
                    break;
                default:
                    mat = CreateBaseMaterial(Color.gray, 0.2f, 0f);
                    break;
            }

            if (isWeakpoint)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.14f, 0.10f, 0.02f));
            }

            Cache[key] = mat;
            return mat;
        }

        public static Material GetWarehouseFloorMaterial()
        {
            const string key = "WarehouseFloor";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;
            Material mat = CreateBaseMaterial(Color.white, 0.24f, 0.05f);
            mat.SetTexture("_BaseMap", CreateConcreteFloorTexture());
            mat.SetTextureScale("_BaseMap", new Vector2(18f, 18f));
            Cache[key] = mat;
            return mat;
        }

        public static Material GetWarehouseWallMaterial()
        {
            const string key = "WarehouseWall";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;
            Material mat = CreateBaseMaterial(Color.white, 0.18f, 0.20f);
            mat.SetTexture("_BaseMap", CreateCorrugatedWallTexture());
            mat.SetTextureScale("_BaseMap", new Vector2(14f, 4f));
            Cache[key] = mat;
            return mat;
        }

        public static Material GetWarehouseCratePropMaterial()
        {
            const string key = "WarehousePropCrate";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;
            Material mat = CreateBaseMaterial(new Color(0.85f, 0.80f, 0.72f), 0.12f, 0f);
            mat.SetTexture("_BaseMap", CreateRealisticCardboardTexture());
            Cache[key] = mat;
            return mat;
        }

        public static Material GetBluePackingTapeMaterial()
        {
            const string key = "BluePackingTapeGloss";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;
            Material mat = CreateBaseMaterial(Color.white, 0.76f, 0.05f);
            mat.SetTexture("_BaseMap", CreateBluePackingTapeTexture());
            Cache[key] = mat;
            return mat;
        }

        public static Material GetHazardStripeMaterial()
        {
            const string key = "HazardCautionStripes";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;
            Material mat = CreateBaseMaterial(Color.white, 0.38f, 0.25f);
            mat.SetTexture("_BaseMap", CreateHazardStripeTexture());
            mat.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
            Cache[key] = mat;
            return mat;
        }

        public static Material GetIlluminatedKioskScreenMaterial()
        {
            const string key = "IlluminatedKioskScreen";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;
            Texture2D tex = CreateIlluminatedKioskTexture();
            Material mat = CreateBaseMaterial(Color.white, 0.90f, 0.05f);
            mat.SetTexture("_BaseMap", tex);
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap", tex);
            mat.SetColor("_EmissionColor", new Color(1.45f, 1.55f, 1.70f));
            Cache[key] = mat;
            return mat;
        }

        public static Material GetCrateMaterial(CrateType crateType)
        {
            string key = $"CrateMat_{crateType}";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;

            Material mat;
            switch (crateType)
            {
                case CrateType.CardboardSmall:
                    mat = CreateBaseMaterial(Color.white, 0.12f, 0f);
                    mat.SetTexture("_BaseMap", CreateRealisticCardboardTexture());
                    break;
                case CrateType.FragileLoot:
                    mat = CreateBaseMaterial(new Color(0.95f, 0.89f, 0.76f), 0.24f, 0f);
                    mat.SetTexture("_BaseMap", CreateFragileLootBoxTexture());
                    break;
                case CrateType.WoodLocked:
                    mat = CreateBaseMaterial(Color.white, 0.18f, 0f);
                    mat.SetTexture("_BaseMap", CreateWoodCratePlankTexture());
                    break;
                case CrateType.SteelSealed:
                    mat = CreateBaseMaterial(new Color(0.70f, 0.76f, 0.84f), 0.68f, 0.86f);
                    mat.SetTexture("_BaseMap", CreateGalvanizedSteelTexture());
                    break;
                case CrateType.AnomalousHazard:
                    mat = CreateBaseMaterial(new Color(0.45f, 0.42f, 0.44f), 0.35f, 0.55f);
                    mat.SetTexture("_BaseMap", CreateAnomalousCrateTexture());
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", new Color(0.35f, 0.06f, 0.04f));
                    break;
                default:
                    mat = GetWarehouseCratePropMaterial();
                    break;
            }
            Cache[key] = mat;
            return mat;
        }

        public static Material GetXRayOverlayMaterial(bool isHazard, bool isKeyOrRare)
        {
            string key = isHazard ? "XRayHazard" : (isKeyOrRare ? "XRayKeyRare" : "XRaySafe");
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;

            Color c = isHazard
                ? new Color(1.0f, 0.18f, 0.14f, 0.82f)
                : (isKeyOrRare ? new Color(1.0f, 0.86f, 0.18f, 0.85f) : new Color(0.18f, 0.88f, 0.96f, 0.68f));
            Color em = isHazard
                ? new Color(2.4f, 0.28f, 0.18f)
                : (isKeyOrRare ? new Color(2.5f, 1.85f, 0.20f) : new Color(0.25f, 1.45f, 1.85f));

            Material mat = CreateTransparentMaterial(c, 0.85f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", em);
            Cache[key] = mat;
            return mat;
        }

        public static Material GetXRayBeamMaterial()
        {
            const string key = "XRayScanBeamMat";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;
            Material mat = CreateTransparentMaterial(new Color(0.18f, 1.0f, 0.58f, 0.24f), 0.9f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.25f, 1.7f, 0.75f));
            Cache[key] = mat;
            return mat;
        }

        public static Material GetMagnetFieldMaterial()
        {
            const string key = "MagnetFieldBeamMat";
            if (Cache.TryGetValue(key, out Material cached) && cached != null) return cached;
            Material mat = CreateTransparentMaterial(new Color(0.24f, 0.86f, 1.0f, 0.26f), 0.9f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.35f, 1.55f, 2.25f));
            Cache[key] = mat;
            return mat;
        }

        private static Material CreateBaseMaterial(Color color, float smoothness, float metallic)
        {
            Material mat = new Material(GetUrpLitShader());
            mat.enableInstancing = true;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        private static Material CreateTransparentMaterial(Color color, float smoothness)
        {
            Material mat = CreateBaseMaterial(color, smoothness, 0f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            return mat;
        }

        /// <summary>
        /// Texture bìa carton 5 lớp thật: màu giấy kraft nâu ấm, sớ giấy gợn mịn, viền gấp nếp rõ, mũi tên hướng lên & khung tem giao hàng.
        /// </summary>
        private static Texture2D CreateRealisticCardboardTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            System.Random rng = new System.Random(198701);

            Color kraftBase = new Color(0.69f, 0.52f, 0.33f);
            Color kraftDark = new Color(0.57f, 0.41f, 0.24f);
            Color crease = new Color(0.42f, 0.29f, 0.16f);
            Color inkDark = new Color(0.24f, 0.17f, 0.11f);

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    // Sớ giấy carton ngang nhẹ + nhiễu sợi giấy kraft tự nhiên
                    float flutes = Mathf.Sin(y * 0.85f) * 0.03f;
                    float fiber = ((float)rng.NextDouble() - 0.5f) * 0.055f;
                    Color c = Color.Lerp(kraftDark, kraftBase, 0.65f + flutes + fiber);

                    // Viền cạnh gấp nếp thùng carton
                    bool border = x < 3 || x >= S - 3 || y < 3 || y >= S - 3;
                    bool innerFold = (x == 5 || x == S - 6 || y == 5 || y == S - 6);
                    if (border) c = crease;
                    else if (innerFold) c = Color.Lerp(c, crease, 0.45f);

                    // Ký hiệu mũi tên "HƯỚNG LÊN ↑" in góc dưới phải như thùng hàng thật
                    bool arrowStem = (x >= 96 && x <= 99 && y >= 14 && y <= 34) || (x >= 108 && x <= 111 && y >= 14 && y <= 34);
                    bool arrowBase = (x >= 92 && x <= 115 && y >= 10 && y <= 13);
                    bool arrowHead1 = y >= 28 && y <= 38 && Mathf.Abs(x - 97) <= (38 - y) / 2;
                    bool arrowHead2 = y >= 28 && y <= 38 && Mathf.Abs(x - 109) <= (38 - y) / 2;
                    if (arrowStem || arrowBase || arrowHead1 || arrowHead2)
                    {
                        c = Color.Lerp(c, inkDark, 0.72f);
                    }

                    // Khung tem nhỏ góc trên trái
                    bool stampBorder = (x >= 12 && x <= 44 && (y == 96 || y == 114)) || (y >= 96 && y <= 114 && (x == 12 || x == 44));
                    bool stampBars = (x >= 16 && x <= 40 && (y == 102 || y == 108));
                    if (stampBorder || stampBars)
                    {
                        c = Color.Lerp(c, inkDark, 0.55f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreatePackingTapeTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color baseTan = new Color(0.79f, 0.61f, 0.34f);
            Color sheen = new Color(0.89f, 0.74f, 0.46f);
            Color edge = new Color(0.56f, 0.40f, 0.19f);

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float stripe = Mathf.Sin(x * 0.25f) * 0.5f + 0.5f;
                    Color c = Color.Lerp(baseTan, sheen, stripe * 0.45f);
                    if (y < 6 || y > S - 7) c = edge;
                    else if (y == 64 || y == 63) c = Color.Lerp(c, edge, 0.55f); // Đường khe mép cắt ở giữa băng dính!
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateClingFilmTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float streak = Mathf.Pow(Mathf.Sin((x + y * 0.45f) * 0.14f) * 0.5f + 0.5f, 4f);
                    float alpha = 0.16f + streak * 0.26f;
                    tex.SetPixel(x, y, new Color(0.92f, 0.97f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateBubbleWrapTexture()
        {
            const int S = 128;
            const int cell = 16;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color bg = new Color(0.72f, 0.87f, 0.96f);
            Color rim = new Color(0.55f, 0.74f, 0.88f);
            Color hi = new Color(0.96f, 0.99f, 1f);

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    int row = y / cell;
                    int sx = (x + (row % 2 == 0 ? 0 : cell / 2)) % cell;
                    int sy = y % cell;
                    float dx = (sx - cell * 0.5f) / (cell * 0.46f);
                    float dy = (sy - cell * 0.5f) / (cell * 0.46f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = bg;
                    if (d < 0.88f)
                    {
                        float spec = Mathf.Clamp01(1f - Mathf.Sqrt((dx + 0.28f) * (dx + 0.28f) + (dy - 0.28f) * (dy - 0.28f)));
                        c = Color.Lerp(rim, hi, 0.45f + spec * 0.55f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateFoamPeanutsTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color baseC = new Color(0.95f, 0.93f, 0.84f);
            Color shadow = new Color(0.82f, 0.79f, 0.69f);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float p = Mathf.Sin(x * 0.35f) * Mathf.Cos(y * 0.35f);
                    tex.SetPixel(x, y, Color.Lerp(shadow, baseC, p * 0.5f + 0.5f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateWoodCratePlankTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color woodLight = new Color(0.64f, 0.46f, 0.25f);
            Color woodDark = new Color(0.45f, 0.30f, 0.15f);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float grain = Mathf.Sin((y + Mathf.Sin(x * 0.16f) * 3.5f) * 0.55f) * 0.5f + 0.5f;
                    Color c = Color.Lerp(woodDark, woodLight, grain);
                    if (y < 4 || y >= S - 4 || y == 63 || y == 64) c *= 0.62f;
                    if (x < 4 || x >= S - 4) c *= 0.72f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateGalvanizedSteelTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            System.Random rng = new System.Random(404);
            Color steel = new Color(0.54f, 0.58f, 0.63f);
            Color weld = new Color(0.32f, 0.34f, 0.38f);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float brush = ((float)rng.NextDouble() - 0.5f) * 0.06f + Mathf.Sin((x + y) * 0.22f) * 0.04f;
                    Color c = new Color(steel.r + brush, steel.g + brush, steel.b + brush);
                    if (x < 5 || x >= S - 5 || y < 5 || y >= S - 5) c = weld;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateChevronBeltTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color beltDark = new Color(0.14f, 0.16f, 0.19f);
            Color chevron = new Color(0.88f, 0.68f, 0.14f);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    int dy = Mathf.Abs(y - S / 2);
                    int phase = (x + dy) % 32;
                    bool isArrow = phase < 7 && y > 14 && y < S - 14;
                    bool rail = y < 8 || y >= S - 8;
                    tex.SetPixel(x, y, rail ? chevron * 0.7f : (isArrow ? chevron : beltDark));
                }
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Texture băng dính xanh dương đóng hàng liền mạch có độ bóng nilon, 2 viền mép rõ & vân keo nhẹ thực tế.
        /// </summary>
        private static Texture2D CreateBluePackingTapeTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color blueBase = new Color(0.10f, 0.48f, 0.88f);
            Color blueSheen = new Color(0.28f, 0.68f, 0.98f);
            Color blueEdge = new Color(0.06f, 0.30f, 0.64f);

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float sheen = Mathf.Pow(Mathf.Sin((x + y * 0.25f) * 0.14f) * 0.5f + 0.5f, 3f);
                    Color c = Color.Lerp(blueBase, blueSheen, sheen * 0.42f);
                    if (x < 6 || x >= S - 6) c = blueEdge;
                    else if (x == 63 || x == 64) c = Color.Lerp(c, blueSheen, 0.35f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSpeckleTexture(Color a, Color b)
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            System.Random rng = new System.Random(1987);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    tex.SetPixel(x, y, Color.Lerp(b, a, (float)rng.NextDouble()));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateGiftWrapTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color basePink = new Color(0.92f, 0.34f, 0.48f);
            Color ribbonGold = new Color(0.98f, 0.84f, 0.24f);
            Color dotCyan = new Color(0.32f, 0.84f, 0.92f);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    Color c = basePink;
                    if (Mathf.Abs(x - 64) < 7 || Mathf.Abs(y - 64) < 7) c = ribbonGold;
                    else if (((x + 12) % 24 < 6) && ((y + 12) % 24 < 6)) c = dotCyan;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateNewspaperTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color paper = new Color(0.85f, 0.80f, 0.66f);
            Color ink = new Color(0.24f, 0.22f, 0.18f);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    bool header = y > 104 && y < 118 && x > 10 && x < 118;
                    bool textLine = (y % 8 < 2) && (x > 8 && x < 120) && (x < 58 || x > 68) && y < 98;
                    tex.SetPixel(x, y, (header || textLine) ? Color.Lerp(paper, ink, header ? 0.82f : 0.48f) : paper);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateConcreteFloorTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color baseC = new Color(0.31f, 0.33f, 0.36f);
            Color joint = new Color(0.20f, 0.22f, 0.25f);
            System.Random rng = new System.Random(55);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    bool seam = x < 2 || y < 2;
                    float n = (float)(rng.NextDouble() * 0.055 - 0.0275);
                    tex.SetPixel(x, y, seam ? joint : new Color(baseC.r + n, baseC.g + n, baseC.b + n));
                }
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateCorrugatedWallTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color a = new Color(0.24f, 0.27f, 0.32f);
            Color b = new Color(0.17f, 0.20f, 0.24f);
            Color dado = new Color(0.30f, 0.33f, 0.36f);
            Color stripe = new Color(0.86f, 0.66f, 0.14f);

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float rib = Mathf.Sin(x * 0.5f) * 0.5f + 0.5f;
                    Color c = Color.Lerp(b, a, rib);
                    if (y < 24) c = Color.Lerp(dado, b, 0.25f);
                    else if (y >= 24 && y <= 28) c = stripe;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateHazardStripeTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color yellow = new Color(0.95f, 0.74f, 0.10f);
            Color charcoal = new Color(0.11f, 0.12f, 0.14f);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    bool isYellow = ((x + y) % 32) < 16;
                    tex.SetPixel(x, y, isYellow ? yellow : charcoal);
                }
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateIlluminatedKioskTexture()
        {
            const int S = 256;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color bgDark = new Color(0.07f, 0.14f, 0.24f);
            Color headerCyan = new Color(0.18f, 0.82f, 1.0f);
            Color cardBg = new Color(0.13f, 0.26f, 0.42f);
            Color cardHi = new Color(0.26f, 0.92f, 0.62f);
            Color goldTag = new Color(1.0f, 0.84f, 0.22f);
            Color border = new Color(0.35f, 0.90f, 1.0f);

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    Color c = bgDark;
                    // Viền sáng ngoài cùng
                    if (x < 6 || x >= S - 6 || y < 6 || y >= S - 6)
                    {
                        c = border;
                    }
                    // Thanh tiêu đề sáng trên cùng
                    else if (y >= S - 46 && y < S - 10 && x >= 12 && x < S - 12)
                    {
                        c = headerCyan;
                        if (y > S - 34 && y < S - 22 && x > 28 && x < S - 28 && ((x / 10) % 2 == 0))
                            c = bgDark;
                    }
                    // 3 ô danh sách món hàng bên trái
                    else if (x >= 16 && x <= 132)
                    {
                        int localY = y - 22;
                        if (localY >= 0 && localY < 176 && (localY % 58) < 46)
                        {
                            c = cardBg;
                            if ((localY % 58) > 30 && x > 24 && x < 118) c = goldTag;
                            else if ((localY % 58) > 12 && (localY % 58) < 22 && x > 24 && x < 104) c = Color.white;
                        }
                    }
                    // Khung Preview 3D sáng rực bên phải + nút mua xanh
                    else if (x >= 146 && x <= S - 16)
                    {
                        if (y >= 72 && y <= S - 58)
                        {
                            float dx = (x - 193f) / 42f;
                            float dy = (y - 135f) / 48f;
                            float rad = Mathf.Sqrt(dx * dx + dy * dy);
                            c = rad < 0.72f ? Color.Lerp(headerCyan, goldTag, 1f - rad) : new Color(0.09f, 0.22f, 0.34f);
                            if (x == 146 || x == S - 16 || y == 72 || y == S - 58) c = border;
                        }
                        else if (y >= 22 && y <= 58)
                        {
                            c = cardHi;
                        }
                    }

                    // Hiệu ứng sọc màn hình điện tử tinh tế
                    if (y % 4 == 0) c *= 0.93f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateFragileLootBoxTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color baseC = new Color(0.84f, 0.74f, 0.56f);
            Color trim = new Color(0.86f, 0.24f, 0.16f);
            Color foam = new Color(0.95f, 0.94f, 0.90f);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    Color c = baseC;
                    if (x < 6 || x >= S - 6 || y < 6 || y >= S - 6) c = foam;
                    else if (y >= 54 && y <= 74) c = trim;
                    else if (y >= 60 && y <= 68 && x > 22 && x < 106) c = foam;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateAnomalousCrateTexture()
        {
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color darkSteel = new Color(0.22f, 0.20f, 0.24f);
            Color warnRed = new Color(0.92f, 0.18f, 0.14f);
            Color warnYellow = new Color(0.95f, 0.72f, 0.12f);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    Color c = darkSteel;
                    if (x < 8 || x >= S - 8 || y < 8 || y >= S - 8)
                    {
                        c = ((x + y) % 16 < 8) ? warnYellow : darkSteel;
                    }
                    else if (Mathf.Abs(x - y) < 4 || Mathf.Abs((S - x) - y) < 4)
                    {
                        if (x > 34 && x < 94 && y > 34 && y < 94) c = warnRed;
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
