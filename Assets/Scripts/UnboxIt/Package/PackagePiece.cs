using System.Collections.Generic;
using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Mảng vật liệu vật lý có thể bóc/rọc/bóp/nạy/cắt/khò trên kiện hàng 5 tầng.
    /// Áp dụng khóa thứ tự lớp (không cho khoét xuyên xuống lõi) và khóa dụng cụ bắt buộc (tay không không thể phá gỗ/thép/tôn/két sắt!).
    /// </summary>
    public class PackagePiece : MonoBehaviour
    {
        public int LayerSlotIndex { get; private set; }
        public int SubStageOrder { get; private set; } // 0 = ngoài cùng (vd Màng bọc / Băng dính / Đai thép), 1 = thân hộp bên dưới
        public LayerType LayerType { get; private set; }
        public PieceKind Kind { get; private set; }
        public bool IsWeakpoint { get; private set; }
        public bool IsDetached { get; private set; }
        public Vector3 OutwardNormal { get; private set; }

        private float _maxHp;
        private float _currentHp;
        private float _weightKg;
        private float _baseValue;
        private int _bubblesRemaining;
        private float _efficiencyBonusSum;
        private int _hitCount;

        private GiantPackageController _owner;
        private SafeVaultDoor _vaultOwner;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _mpb;
        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale;
        private float _shakeTimer;
        private float _squashTimer;
        private bool _lampHighlightActive;
        private float _heatProgress;
        private readonly List<Transform> _embeddedNails = new List<Transform>();

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public void Setup(
            GiantPackageController owner,
            int layerSlotIndex,
            LayerType layerType,
            PieceKind kind,
            bool isWeakpoint,
            Vector3 outwardNormal,
            float hp,
            float weightKg,
            float baseValue,
            SafeVaultDoor vaultOwner = null,
            int subStageOrder = 0)
        {
            _owner = owner;
            _vaultOwner = vaultOwner;
            LayerSlotIndex = layerSlotIndex;
            SubStageOrder = subStageOrder;
            LayerType = layerType;
            Kind = kind;
            IsWeakpoint = isWeakpoint;
            OutwardNormal = outwardNormal.normalized;

            _maxHp = Mathf.Max(5f, hp);
            _currentHp = _maxHp;
            _weightKg = weightKg;
            _baseValue = baseValue;
            _bubblesRemaining = kind == PieceKind.BubbleWrapSheet ? Random.Range(32, 44) : 0;

            _renderer = GetComponent<MeshRenderer>();
            _mpb = new MaterialPropertyBlock();
            _baseLocalPos = transform.localPosition;
            _baseLocalScale = transform.localScale;
        }

        public void RegisterNailVisual(Transform nailTransform)
        {
            if (nailTransform != null) _embeddedNails.Add(nailTransform);
        }

        private void Update()
        {
            if (IsDetached) return;

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                if (_shakeTimer <= 0f)
                {
                    transform.localPosition = _baseLocalPos;
                }
                else
                {
                    Vector3 jitter = Random.insideUnitSphere * (0.016f * (_shakeTimer / 0.14f));
                    transform.localPosition = _baseLocalPos + jitter;
                }
            }

            // Hiệu ứng nhún nảy squash-stretch cho Xốp Nổ khi bóp
            if (_squashTimer > 0f)
            {
                _squashTimer -= Time.deltaTime;
                float p = Mathf.Clamp01(_squashTimer / 0.16f);
                float pulse = Mathf.Sin(p * Mathf.PI) * 0.12f;
                transform.localScale = new Vector3(
                    _baseLocalScale.x * (1f + pulse * 0.5f),
                    _baseLocalScale.y * (1f + pulse * 0.5f),
                    _baseLocalScale.z * (1f - pulse)
                );
                if (_squashTimer <= 0f) transform.localScale = _baseLocalScale;
            }
        }

        public void SetWeakpointLampHighlight(bool active, int lampLevel)
        {
            if (!IsWeakpoint || IsDetached || _renderer == null) return;
            _lampHighlightActive = active && lampLevel > 0;
            _renderer.GetPropertyBlock(_mpb);
            if (_lampHighlightActive)
            {
                Color glow = lampLevel >= 2
                    ? new Color(0.25f, 1.45f, 1.0f)
                    : new Color(1.35f, 1.0f, 0.15f);
                _mpb.SetColor(EmissionColorId, glow);
            }
            else
            {
                _mpb.SetColor(EmissionColorId, new Color(0.14f, 0.10f, 0.02f));
            }
            _renderer.SetPropertyBlock(_mpb);
        }

        public string GetPromptLabel(ToolId currentTool, int toolLevel)
        {
            if (_owner != null && !_owner.CanInteractWithLayerSlot(LayerSlotIndex, out string blockedByLayerName))
            {
                return $"[ĐANG BỊ CHE] Hãy bóc sạch {blockedByLayerName} bên ngoài trước!";
            }

            if (_owner != null && !_owner.CanInteractWithSubStage(LayerSlotIndex, SubStageOrder, out string outerWrapName))
            {
                return $"[ĐANG NIÊM PHONG] Hãy bóc/rọc {outerWrapName} bên ngoài trước!";
            }

            string kindName = GetVietnamesePieceName(Kind);
            string wpTag = IsWeakpoint ? " [ĐIỂM YẾU]" : string.Empty;
            int hpPct = Mathf.CeilToInt((_currentHp / _maxHp) * 100f);
            float mult = ComputeToolEffectiveness(currentTool, toolLevel, out string requiredToolHint, out bool isBlockedByTool, out bool _);

            if (isBlockedByTool)
            {
                return $"[KHÔNG PHÁ ĐƯỢC] {kindName} — Bắt buộc dùng: {requiredToolHint} (Mua ở Quầy Nâng Cấp bên phải)";
            }

            if (mult < 0.7f && !string.IsNullOrEmpty(requiredToolHint))
            {
                return $"[Chuột Trái] {GetActionVerb(Kind)} {kindName}{wpTag} ({hpPct}%) — Khuyên dùng: {requiredToolHint}";
            }

            return $"[Chuột Trái] {GetActionVerb(Kind)} {kindName}{wpTag} ({hpPct}%)";
        }

        public bool ApplyToolHit(
            ToolId tool,
            int toolLevel,
            Vector3 hitPoint,
            int lampLevel,
            bool lampOn,
            out bool brokePiece,
            out bool wasBlockedByToolOrLayer,
            out string feedbackMessage)
        {
            brokePiece = false;
            wasBlockedByToolOrLayer = false;
            feedbackMessage = string.Empty;
            if (IsDetached) return false;

            // 1. Chặn khoét xuyên xuống lớp bên trong khi chưa bóc xong lớp ngoài
            if (_owner != null && !_owner.CanInteractWithLayerSlot(LayerSlotIndex, out string blockedLayer))
            {
                wasBlockedByToolOrLayer = true;
                feedbackMessage = $"Không thể khoét xuyên! Hãy bóc hết {blockedLayer} trước.";
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ScrapDrop, hitPoint, 0.5f, 0.7f, 0.85f);
                return false;
            }

            // 2. Chặn bóc tấm bìa carton / thùng gỗ nếu lớp màng bọc / băng dính / dây đai ngoài cùng trên tầng đó chưa gỡ
            if (_owner != null && !_owner.CanInteractWithSubStage(LayerSlotIndex, SubStageOrder, out string outerName))
            {
                wasBlockedByToolOrLayer = true;
                feedbackMessage = $"Thùng đang bị giữ bởi {outerName}! Hãy bóc/rọc lớp ngoài trước.";
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.ScrapDrop, hitPoint, 0.55f, 0.8f, 0.95f);
                return false;
            }

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null) gm.NotifyFirstPlayerAction();

            // 3. Khóa dụng cụ bắt buộc (KHÔNG cho tay không phá Gỗ/Thép/Tôn/Két sắt!)
            float effectiveness = ComputeToolEffectiveness(tool, toolLevel, out string requiredToolHint, out bool isBlockedByTool, out bool isIdealTool);
            if (isBlockedByTool)
            {
                wasBlockedByToolOrLayer = true;
                _shakeTimer = 0.08f;
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.SteelCut, hitPoint, 0.65f, 0.45f, 0.60f);
                UnboxItEvents.RaiseCameraTrauma(0.08f);
                feedbackMessage = $"Dụng cụ hiện tại KHÔNG phá được {GetVietnamesePieceName(Kind)}! Cần: {requiredToolHint}";
                return false;
            }

            float baseDamage = GetBaseToolDamage(tool, toolLevel);
            float finalDamage = baseDamage * effectiveness;

            if (IsWeakpoint)
            {
                finalDamage *= GameBalanceConfig.WeakpointDamageMultiplier;
                float wpEff = GameBalanceConfig.BaseWeakpointEfficiencyBonus;
                if (lampOn && lampLevel == 1) wpEff = GameBalanceConfig.LampLv1WeakpointEfficiencyBonus;
                else if (lampOn && lampLevel == 2) wpEff = GameBalanceConfig.LampLv2WeakpointEfficiencyBonus;
                else if (lampOn && lampLevel >= 3) wpEff = GameBalanceConfig.LampLv3WeakpointEfficiencyBonus;
                _efficiencyBonusSum += wpEff;
            }
            else if (isIdealTool)
            {
                _efficiencyBonusSum += GameBalanceConfig.CleanToolBonus;
            }

            _hitCount++;
            _currentHp -= finalDamage;
            _shakeTimer = 0.14f;

            float progress01 = Mathf.Clamp01(1f - (_currentHp / _maxHp));

            // Hiệu ứng trực quan khi tác động lên từng loại vật liệu
            UpdateDamageVisuals(progress01, tool);
            PlayHitAudioAndVfx(hitPoint, tool);

            // Xốp nổ Tầng 2: nhún nảy + nổ tách tách + bắn đồng xu vàng thưởng lẻ!
            if (Kind == PieceKind.BubbleWrapSheet && _bubblesRemaining > 0)
            {
                _squashTimer = 0.16f;
                int popCount = tool == ToolId.BubbleRoller ? Mathf.Min(_bubblesRemaining, 4 + toolLevel * 2) : Mathf.Min(_bubblesRemaining, 2);
                _bubblesRemaining -= popCount;
                if (gm != null)
                {
                    gm.Stats.BubblesPopped += popCount;
                    int coinBonus = popCount * (tool == ToolId.BubbleRoller ? 2 : 1);
                    gm.AddMoney(coinBonus, false);
                    SpawnBonusCoins(hitPoint, OutwardNormal, Mathf.Min(popCount, 3));
                    feedbackMessage = $"*TÁCH TÁCH!* Bóp {popCount} hạt xốp (+${coinBonus})";
                }
            }

            // Phản ứng đáp trả từ lõi khi gõ/nạy
            if ((LayerType == LayerType.Hard || LayerType == LayerType.Industrial) && Random.value < 0.10f)
            {
                _owner?.TriggerCoreKnockReaction(true);
            }

            if (_currentHp <= 0f)
            {
                brokePiece = true;
                float avgBonus = _hitCount > 0 ? (_efficiencyBonusSum / _hitCount) : 0f;
                float efficiencyMult = 1f + avgBonus;
                if (IsWeakpoint)
                {
                    feedbackMessage = $"BÓC GỌN ĐIỂM YẾU! Hệ số tiền x{efficiencyMult:0.00}";
                }
                DetachWithPeelAnimation(efficiencyMult);
            }

            return true;
        }

        public void ForcePopCleanly()
        {
            if (IsDetached) return;
            DetachWithPeelAnimation(1.25f);
        }

        private void UpdateDamageVisuals(float progress01, ToolId tool)
        {
            // Rút đinh 3D từ từ khỏi ván gỗ khi dùng Xà Beng!
            if (_embeddedNails.Count > 0)
            {
                for (int i = 0; i < _embeddedNails.Count; i++)
                {
                    if (_embeddedNails[i] != null)
                    {
                        Vector3 lp = _embeddedNails[i].localPosition;
                        // Đẩy đầu đinh nhô ra theo trục OutwardNormal cục bộ
                        _embeddedNails[i].localPosition = lp + transform.InverseTransformDirection(OutwardNormal) * 0.045f;
                    }
                }
            }

            // Băng dính & màng bọc hơi lật tách mép dần khi đang rọc
            if (Kind == PieceKind.BrownTape || Kind == PieceKind.ClingFilm)
            {
                transform.localPosition = _baseLocalPos + OutwardNormal * (0.045f * progress01);
            }

            // Màng chịu nhiệt chảy mềm phát sáng cam đỏ dưới súng khò
            if (Kind == PieceKind.HeatShrinkSeal && tool == ToolId.AngleGrinderAndTorch && _renderer != null)
            {
                _heatProgress = progress01;
                _renderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, Color.Lerp(new Color(0.90f, 0.42f, 0.10f), new Color(1f, 0.20f, 0.04f), _heatProgress));
                _mpb.SetColor(EmissionColorId, new Color(1.1f, 0.30f, 0.03f) * _heatProgress);
                _renderer.SetPropertyBlock(_mpb);
            }
        }

        private void DetachWithPeelAnimation(float efficiencyMultiplier)
        {
            if (IsDetached) return;
            IsDetached = true;

            if (Kind == PieceKind.SafeVaultBolt)
            {
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.SafeDialClick, transform.position, 0.92f, 0.9f, 1.15f);
                UnboxItEvents.RaiseCameraTrauma(0.28f);
                _vaultOwner?.NotifyBoltCracked(this);
                _owner?.NotifyPieceDetached(this);
                Destroy(gameObject);
                return;
            }

            // Cộng nốt xốp nổ còn lại trên tấm
            if (Kind == PieceKind.BubbleWrapSheet && _bubblesRemaining > 0 && UnboxItGameManager.Instance != null)
            {
                UnboxItGameManager.Instance.Stats.BubblesPopped += _bubblesRemaining;
                UnboxItGameManager.Instance.AddMoney(_bubblesRemaining, false);
                _bubblesRemaining = 0;
            }

            UnboxItEvents.RaiseCameraTrauma(IsWeakpoint ? 0.22f : 0.11f);
            _owner?.NotifyPieceDetached(this);

            // Chọn kiểu hoạt ảnh bóc mở chân thực theo chất liệu
            PeelAnimStyle style;
            switch (Kind)
            {
                case PieceKind.Cardboard5Ply:
                case PieceKind.BirthdayGiftWrap:
                case PieceKind.Newspaper1987:
                    style = PeelAnimStyle.FlapSwingOpen;
                    break;
                case PieceKind.ClingFilm:
                case PieceKind.BrownTape:
                case PieceKind.HeatShrinkSeal:
                    style = PeelAnimStyle.TapeCurlPeel;
                    break;
                case PieceKind.WoodPlank:
                case PieceKind.SteelStrap:
                    style = PeelAnimStyle.PlankPrySnap;
                    break;
                default:
                    style = PeelAnimStyle.PopBurst;
                    break;
            }

            PeelOffAnimator anim = gameObject.AddComponent<PeelOffAnimator>();
            anim.BeginPeel(
                style,
                OutwardNormal,
                Kind,
                LayerType,
                _weightKg,
                _baseValue,
                efficiencyMultiplier,
                ProceduralMaterialLibrary.GetPieceMaterial(Kind, false)
            );
        }

        private void PlayHitAudioAndVfx(Vector3 hitPoint, ToolId tool)
        {
            ProceduralAsmrAudio audio = ProceduralAsmrAudio.Instance;
            if (audio == null) return;

            switch (Kind)
            {
                case PieceKind.ClingFilm:
                case PieceKind.BrownTape:
                    audio.PlayAtPoint(AsmrSoundId.TapeRip, hitPoint, 0.80f);
                    break;
                case PieceKind.Cardboard5Ply:
                    audio.PlayAtPoint(AsmrSoundId.CardboardTear, hitPoint, 0.84f);
                    break;
                case PieceKind.BubbleWrapSheet:
                case PieceKind.FoamPeanutsPack:
                    audio.PlayAtPoint(AsmrSoundId.BubblePop, hitPoint, 0.90f, 0.85f, 1.25f);
                    break;
                case PieceKind.WoodPlank:
                    audio.PlayAtPoint(AsmrSoundId.NailPry, hitPoint, 0.88f);
                    SpawnWoodChips(hitPoint, OutwardNormal);
                    break;
                case PieceKind.SteelStrap:
                    audio.PlayAtPoint(AsmrSoundId.SteelCut, hitPoint, 0.85f);
                    SpawnSparks(hitPoint, OutwardNormal);
                    break;
                case PieceKind.RigidFoamBlock:
                    audio.PlayAtPoint(AsmrSoundId.CardboardTear, hitPoint, 0.72f, 1.15f, 1.35f);
                    break;
                case PieceKind.WeldedSheetMetal:
                    audio.PlayAtPoint(AsmrSoundId.MetalGrindSpark, hitPoint, 0.88f);
                    if (tool == ToolId.AngleGrinderAndTorch) SpawnSparks(hitPoint, OutwardNormal);
                    break;
                case PieceKind.HeatShrinkSeal:
                    audio.PlayAtPoint(AsmrSoundId.HeatTorchHiss, hitPoint, 0.78f);
                    break;
                case PieceKind.ThinConcretePanel:
                    audio.PlayAtPoint(AsmrSoundId.ConcreteChip, hitPoint, 0.85f, 0.8f, 1.0f);
                    break;
                case PieceKind.BirthdayGiftWrap:
                case PieceKind.Newspaper1987:
                    audio.PlayAtPoint(AsmrSoundId.PaperRustle, hitPoint, 0.82f);
                    break;
                case PieceKind.SafeVaultBolt:
                    audio.PlayAtPoint(AsmrSoundId.SafeDialClick, hitPoint, 0.92f, 0.9f, 1.15f);
                    _vaultOwner?.SpinDialBrief();
                    break;
            }
        }

        private static void SpawnSparks(Vector3 pos, Vector3 normal)
        {
            Material sparkMat = ProceduralMaterialLibrary.GetSolid("MetalSpark", new Color(1f, 0.82f, 0.25f), 0.2f, 0f, new Color(2.8f, 1.5f, 0.2f));
            for (int i = 0; i < 6; i++)
            {
                GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(spark.GetComponent<Collider>());
                spark.transform.position = pos + normal * 0.06f;
                spark.transform.localScale = new Vector3(0.03f, 0.03f, 0.09f);
                spark.GetComponent<MeshRenderer>().sharedMaterial = sparkMat;
                Rigidbody rb = spark.AddComponent<Rigidbody>();
                rb.mass = 0.04f;
                rb.AddForce((normal + Random.insideUnitSphere * 0.8f).normalized * Random.Range(4.0f, 8.2f), ForceMode.Impulse);
                Destroy(spark, 0.30f);
            }
        }

        private static void SpawnWoodChips(Vector3 pos, Vector3 normal)
        {
            Material chipMat = ProceduralMaterialLibrary.GetSolid("WoodChip", new Color(0.62f, 0.44f, 0.22f), 0.1f);
            for (int i = 0; i < 4; i++)
            {
                GameObject chip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(chip.GetComponent<Collider>());
                chip.transform.position = pos + normal * 0.06f;
                chip.transform.localScale = new Vector3(0.06f, 0.025f, 0.09f);
                chip.GetComponent<MeshRenderer>().sharedMaterial = chipMat;
                Rigidbody rb = chip.AddComponent<Rigidbody>();
                rb.mass = 0.05f;
                rb.AddForce((normal + Random.insideUnitSphere * 0.65f).normalized * Random.Range(2.5f, 5.2f), ForceMode.Impulse);
                Destroy(chip, 0.42f);
            }
        }

        private static void SpawnBonusCoins(Vector3 pos, Vector3 normal, int count)
        {
            Material coinMat = ProceduralMaterialLibrary.GetSolid("BubbleBonusCoin", new Color(1f, 0.84f, 0.18f), 0.85f, 0.9f, new Color(0.65f, 0.48f, 0.05f));
            for (int i = 0; i < count; i++)
            {
                GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(coin.GetComponent<Collider>());
                coin.transform.position = pos + normal * 0.08f;
                coin.transform.localScale = new Vector3(0.11f, 0.018f, 0.11f);
                coin.GetComponent<MeshRenderer>().sharedMaterial = coinMat;
                Rigidbody rb = coin.AddComponent<Rigidbody>();
                rb.mass = 0.05f;
                rb.AddForce((normal * 2.4f + Vector3.up * 3.2f + Random.insideUnitSphere * 1.1f), ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 14f, ForceMode.Impulse);
                Destroy(coin, 0.55f);
            }
        }

        private float GetBaseToolDamage(ToolId tool, int level)
        {
            int lvl = Mathf.Max(1, level);
            switch (tool)
            {
                case ToolId.BareHands: return 6.5f;
                case ToolId.UtilityKnife:
                    // Cân bằng chuẩn ~2.5-3 giờ: Lv1 ~45 DPS -> Lv5 ~250 DPS
                    return 6.5f * Mathf.Pow(1.48f, lvl - 1);
                case ToolId.BubbleRoller:
                    // Lv1 ~95 DPS -> Lv4 ~330 DPS
                    return 11.0f * Mathf.Pow(1.46f, lvl - 1);
                case ToolId.CrowbarAndCutters:
                    // Lv1 ~185 DPS -> Lv4 ~560 DPS
                    return 28.0f * Mathf.Pow(1.42f, lvl - 1);
                case ToolId.AngleGrinderAndTorch:
                    // Lv1 ~300 DPS -> Lv4 ~860 DPS
                    return 27.0f * Mathf.Pow(1.40f, lvl - 1);
                case ToolId.SafeCrackerKit:
                    // Lv1 ~240 DPS -> Lv3 ~580 DPS (phá 8 chốt két sắt khổng lồ!)
                    return 22.0f * Mathf.Pow(1.52f, lvl - 1);
                case ToolId.ScrapVacuum:
                    return 12.0f * Mathf.Pow(1.42f, lvl - 1);
                default:
                    return 6f;
            }
        }

        /// <summary>
        /// Khóa dụng cụ chặt chẽ: Tay không chỉ phá được Tầng 1, Xốp nổ Tầng 2 & giấy Tầng 5;
        /// Tầng 3 BẮT BUỘC Xà Beng [4], Tầng 4 BẮT BUỘC Máy Cắt/Súng Khò [5], Két Sắt Tầng 5 BẮT BUỘC Bộ Phá Khóa [6]!
        /// </summary>
        private float ComputeToolEffectiveness(ToolId tool, int level, out string requiredToolHint, out bool isBlocked, out bool isIdeal)
        {
            requiredToolHint = string.Empty;
            isBlocked = false;
            isIdeal = false;

            switch (LayerType)
            {
                case LayerType.Soft:
                    requiredToolHint = "Dao Rọc Giấy [Phím 2]";
                    if (tool == ToolId.UtilityKnife) { isIdeal = true; return 1.85f; }
                    if (tool == ToolId.BareHands) return 0.72f;
                    if (tool == ToolId.AngleGrinderAndTorch) return 1.3f;
                    return 0.85f;

                case LayerType.Cushion:
                    requiredToolHint = "Con Lăn Xốp Nổ [Phím 3] hoặc Máy Hút [Phím 7]";
                    if (tool == ToolId.BubbleRoller) { isIdeal = true; return 2.0f; }
                    if (tool == ToolId.ScrapVacuum && Kind == PieceKind.FoamPeanutsPack) { isIdeal = true; return 1.9f; }
                    if (tool == ToolId.BareHands || tool == ToolId.UtilityKnife) return 0.85f;
                    return 0.75f;

                case LayerType.Hard:
                    requiredToolHint = "Xà Beng & Kìm Cộng Lực [Phím 4]";
                    if (tool == ToolId.CrowbarAndCutters) { isIdeal = true; return 1.85f; }
                    if (tool == ToolId.AngleGrinderAndTorch) return 1.45f;
                    if (Kind == PieceKind.RigidFoamBlock && tool == ToolId.UtilityKnife) return 0.55f;
                    // Tay không & Dao KHÔNG phá được gỗ đóng đinh và dây đai thép!
                    isBlocked = true;
                    return 0f;

                case LayerType.Industrial:
                    requiredToolHint = "Máy Cắt Góc & Súng Khò [Phím 5]";
                    if (tool == ToolId.AngleGrinderAndTorch) { isIdeal = true; return 1.90f; }
                    if (tool == ToolId.SafeCrackerKit) return 1.25f;
                    // Tay không, Dao, Xà beng KHÔNG phá được Tôn Hàn / Bê Tông / Màng Chịu Nhiệt!
                    isBlocked = true;
                    return 0f;

                case LayerType.CoreMystery:
                    if (Kind == PieceKind.SafeVaultBolt)
                    {
                        requiredToolHint = "Bộ Phá Khóa & Kích Thủy Lực [Phím 6]";
                        if (tool == ToolId.SafeCrackerKit) { isIdeal = true; return 2.0f; }
                        // BẮT BUỘC Bộ Phá Khóa mới mở được chốt két sắt!
                        isBlocked = true;
                        return 0f;
                    }
                    requiredToolHint = "Dao Rọc Giấy [Phím 2] hoặc Tay Không [Phím 1]";
                    if (tool == ToolId.UtilityKnife || tool == ToolId.BareHands) { isIdeal = true; return 1.55f; }
                    return 1.0f;

                default:
                    return 1f;
            }
        }

        private static string GetVietnamesePieceName(PieceKind kind)
        {
            switch (kind)
            {
                case PieceKind.ClingFilm: return "Màng Bọc Thực Phẩm";
                case PieceKind.BrownTape: return "Băng Dính Niêm Phong";
                case PieceKind.Cardboard5Ply: return "Tấm Bìa Carton 5 Lớp";
                case PieceKind.BubbleWrapSheet: return "Tấm Xốp Nổ";
                case PieceKind.FoamPeanutsPack: return "Bọc Hạt Xốp Chống Sốc";
                case PieceKind.WoodPlank: return "Ván Thùng Gỗ Đóng Đinh";
                case PieceKind.SteelStrap: return "Dây Đai Thép Siết Thùng";
                case PieceKind.RigidFoamBlock: return "Tấm Xốp Cứng Cách Nhiệt";
                case PieceKind.WeldedSheetMetal: return "Tấm Tôn Hàn Công Nghiệp";
                case PieceKind.HeatShrinkSeal: return "Màng Niêm Phong Chịu Nhiệt";
                case PieceKind.ThinConcretePanel: return "Tấm Bê Tông Mỏng";
                case PieceKind.BirthdayGiftWrap: return "Giấy Gói Quà Sinh Nhật Cũ";
                case PieceKind.Newspaper1987: return "Báo Năm 1987";
                case PieceKind.SafeVaultBolt: return "Chốt Khóa Cơ Két Sắt";
                default: return kind.ToString();
            }
        }

        private static string GetActionVerb(PieceKind kind)
        {
            switch (kind)
            {
                case PieceKind.ClingFilm: return "Lột";
                case PieceKind.BirthdayGiftWrap:
                case PieceKind.Newspaper1987: return "Xé";
                case PieceKind.BrownTape: return "Rọc";
                case PieceKind.Cardboard5Ply: return "Mở Bóc";
                case PieceKind.BubbleWrapSheet: return "Bóp Nổ";
                case PieceKind.FoamPeanutsPack: return "Gỡ";
                case PieceKind.WoodPlank: return "Nạy Đinh";
                case PieceKind.SteelStrap: return "Cắt Thép";
                case PieceKind.WeldedSheetMetal: return "Cắt Tôn";
                case PieceKind.HeatShrinkSeal: return "Khò Nhiệt";
                case PieceKind.ThinConcretePanel: return "Đục";
                case PieceKind.SafeVaultBolt: return "Phá Khóa";
                default: return "Bóc";
            }
        }
    }
}
