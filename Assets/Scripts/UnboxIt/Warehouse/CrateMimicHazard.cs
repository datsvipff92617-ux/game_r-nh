using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Thực Thể Ẩn (Crate Mimic) bật ra từ các thùng dị thường trong biển thùng hàng:
    /// Di chuyển nhanh bằng 4 chân cơ khí sắc nhọn, mắt đỏ phát sáng lao vào Robot người chơi.
    /// Khắc chế: Xà Beng [4] đập choáng, Găng Từ Tính [5] ném văng xa, Súng EMP [7] tiêu diệt tức thì lấy thưởng +$140!
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphereCollider))]
    public class CrateMimicHazard : MonoBehaviour
    {
        public bool IsDead { get; private set; }
        public float HealthRatio => Mathf.Clamp01(_hp / GameBalanceConfig.MimicBaseHealth);

        private Rigidbody _rb;
        private Transform _bodyPivot;
        private readonly Transform[] _legs = new Transform[4];
        private float _hp;
        private float _attackCooldown;
        private float _stunTimer;
        private float _scurryTime;

        public void Initialize()
        {
            _hp = GameBalanceConfig.MimicBaseHealth;

            _rb = GetComponent<Rigidbody>();
            _rb.mass = 18f;
            _rb.linearDamping = 2.2f;
            _rb.angularDamping = 4.0f;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            SphereCollider col = GetComponent<SphereCollider>();
            col.radius = 0.52f;
            col.center = new Vector3(0f, 0.52f, 0f);

            BuildMimicVisuals();
        }

        private void BuildMimicVisuals()
        {
            Material carapace = ProceduralMaterialLibrary.GetSolid("MimicShell", new Color(0.14f, 0.11f, 0.16f), 0.55f, 0.72f);
            Material eyeRed = ProceduralMaterialLibrary.GetSolid("MimicEyeRed", new Color(1f, 0.14f, 0.12f), 0.9f, 0f, new Color(3.2f, 0.25f, 0.18f));
            Material clawSteel = ProceduralMaterialLibrary.GetSolid("ToolChromeSteel", new Color(0.84f, 0.88f, 0.92f), 0.85f, 0.94f);

            GameObject pivot = new GameObject("MimicBodyPivot");
            pivot.transform.SetParent(transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            _bodyPivot = pivot.transform;

            ProceduralMeshFactory.CreateBeveledBox("MimicCore", Vector3.zero, new Vector3(0.62f, 0.44f, 0.68f), carapace, pivot.transform);
            ProceduralMeshFactory.CreateSphere("MimicEye", new Vector3(0f, 0.04f, 0.34f), new Vector3(0.26f, 0.22f, 0.18f), eyeRed, pivot.transform);

            GameObject lightGo = new GameObject("MimicRedLight");
            lightGo.transform.SetParent(pivot.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.1f, 0.45f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.18f, 0.15f);
            l.range = 5.5f;
            l.intensity = 6.5f;

            // 4 chân nhện cơ khí động
            Vector3[] legAnchors =
            {
                new Vector3(-0.34f, -0.05f,  0.22f),
                new Vector3( 0.34f, -0.05f,  0.22f),
                new Vector3(-0.34f, -0.05f, -0.22f),
                new Vector3( 0.34f, -0.05f, -0.22f)
            };

            for (int i = 0; i < 4; i++)
            {
                GameObject legPivot = new GameObject($"LegPivot_{i}");
                legPivot.transform.SetParent(pivot.transform, false);
                legPivot.transform.localPosition = legAnchors[i];
                float sideSign = (i % 2 == 0) ? -1f : 1f;
                ProceduralMeshFactory.CreateCylinder("UpperLeg", new Vector3(sideSign * 0.18f, -0.10f, 0f), new Vector3(0.08f, 0.42f, 0.08f), carapace, legPivot.transform, Quaternion.Euler(0f, 0f, sideSign * 42f));
                ProceduralMeshFactory.CreateFrustum("ClawTip", 0.45f, 0.08f, new Vector3(sideSign * 0.34f, -0.34f, 0f), new Vector3(0.08f, 0.38f, 0.08f), clawSteel, legPivot.transform, Quaternion.Euler(0f, 0f, sideSign * 12f));
                _legs[i] = legPivot.transform;
            }
        }

        private void Update()
        {
            if (IsDead) return;
            if (_attackCooldown > 0f) _attackCooldown -= Time.deltaTime;
            if (_stunTimer > 0f)
            {
                _stunTimer -= Time.deltaTime;
                if (_bodyPivot != null)
                {
                    _bodyPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 42f) * 16f);
                }
                return;
            }

            _scurryTime += Time.deltaTime * 14f;
            for (int i = 0; i < 4; i++)
            {
                if (_legs[i] != null)
                {
                    float phase = (i % 2 == 0 ? 1f : -1f) * ((i < 2) ? 1f : -1f);
                    _legs[i].localRotation = Quaternion.Euler(Mathf.Sin(_scurryTime) * 28f * phase, 0f, 0f);
                }
            }
        }

        private void FixedUpdate()
        {
            if (IsDead || _rb == null || _stunTimer > 0f) return;

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm == null || gm.Phase != GamePhase.Playing || gm.PlayerFps == null || gm.IsRobotRebooting) return;

            Vector3 toPlayer = gm.PlayerFps.transform.position - transform.position;
            Vector3 flatDir = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float dist = flatDir.magnitude;

            if (dist > 0.25f)
            {
                Vector3 dir = flatDir / dist;
                Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, targetRot, Time.fixedDeltaTime * 9f));

                Vector3 vel = _rb.linearVelocity;
                Vector3 desired = dir * GameBalanceConfig.MimicMoveSpeed;
                _rb.linearVelocity = new Vector3(Mathf.Lerp(vel.x, desired.x, Time.fixedDeltaTime * 5f), vel.y, Mathf.Lerp(vel.z, desired.z, Time.fixedDeltaTime * 5f));
            }

            if (dist <= 1.55f && _attackCooldown <= 0f)
            {
                _attackCooldown = GameBalanceConfig.MimicAttackCooldown;
                Vector3 knock = (flatDir.sqrMagnitude > 0.01f ? flatDir.normalized : Vector3.back) * 6.5f + Vector3.up * 2.2f;
                gm.DamageRobotArmor(GameBalanceConfig.MimicAttackDamage, knock, "Bị Thực Thể Ẩn trong thùng cắn!");
                ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.MimicScreech, transform.position, 0.9f, 1.15f, 1.35f);
            }
        }

        public void ApplyDamage(float dmg, Vector3 knockImpulse, float stunSeconds)
        {
            if (IsDead) return;
            _hp -= dmg;
            if (stunSeconds > 0f) _stunTimer = Mathf.Max(_stunTimer, stunSeconds);
            if (_rb != null && knockImpulse.sqrMagnitude > 0.01f)
            {
                _rb.AddForce(knockImpulse, ForceMode.Impulse);
            }
            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.MetalGrindSpark, transform.position, 0.85f);
            if (_hp <= 0f)
            {
                DieAndDropBounty();
            }
        }

        public void VaporizeByEmp()
        {
            if (IsDead) return;
            _hp = 0f;
            DieAndDropBounty();
        }

        private void DieAndDropBounty()
        {
            if (IsDead) return;
            IsDead = true;

            UnboxItGameManager gm = UnboxItGameManager.Instance;
            if (gm != null)
            {
                gm.Stats.MimicsNeutralized++;
                gm.AddMoney(GameBalanceConfig.MimicBountyCash, true);
            }

            ProceduralAsmrAudio.Instance?.PlayAtPoint(AsmrSoundId.EmpBlast, transform.position, 0.9f);
            UnboxItEvents.RaiseCameraTrauma(0.32f);
            UnboxItEvents.RaiseToast($"ĐÃ HẠ THỰC THỂ ẨN! Thu lõi năng lượng +${GameBalanceConfig.MimicBountyCash}!", new Color(0.45f, 0.95f, 1f));
            Destroy(gameObject);
        }
    }
}
