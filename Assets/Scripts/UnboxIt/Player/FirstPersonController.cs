using UnityEngine;
using UnityEngine.InputSystem;

namespace UnboxIt
{
    /// <summary>
    /// Bộ điều khiển góc nhìn thứ nhất mượt mà (Rigidbody + CapsuleCollider + Unity 6 Input System).
    /// Hỗ trợ đi bộ/chạy lên cầu thang nghiêng & sàn nâng êm ái không bị trượt lùi, rung trauma và xuất tốc độ cho hoạt ảnh tay cầm.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
    public class FirstPersonController : MonoBehaviour
    {
        public Camera PlayerCamera { get; private set; }
        public Transform CameraPivot { get; private set; }
        public bool InputEnabled { get; set; }
        public float CurrentPlanarSpeedRatio { get; private set; }
        public bool IsGrounded => _isGrounded;

        private const float GroundCastOriginY = 0.42f;
        private const float GroundCastRadius = 0.28f;
        private const float GroundCastDistance = 0.26f;
        private const float PostJumpGroundIgnoreSeconds = 0.12f;

        private Rigidbody _rb;
        private CapsuleCollider _capsule;
        private readonly RaycastHit[] _groundHits = new RaycastHit[4];
        private Vector2 _moveInput;
        private bool _sprintHeld;
        private bool _crouchHeld;
        private bool _jumpRequested;
        private float _jumpCooldownTimer;
        private bool _isGrounded;
        private Vector3 _groundNormal = Vector3.up;

        private float _yaw;
        private float _pitch;
        private float _trauma;
        private float _bobTimer;
        private float _currentEyeY;
        private int _agilityLevel;

        public void Initialize(Camera mainCam)
        {
            _rb = GetComponent<Rigidbody>();
            _capsule = GetComponent<CapsuleCollider>();

            _capsule.height = 2.22f;
            _capsule.radius = 0.36f;
            _capsule.center = new Vector3(0f, 1.11f, 0f);

            _rb.mass = 70f;
            _rb.linearDamping = 0f;
            _rb.angularDamping = 0f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rb.constraints = RigidbodyConstraints.FreezeRotation;

            PhysicsMaterial zeroFriction = new PhysicsMaterial("PlayerZeroFriction")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            _capsule.sharedMaterial = zeroFriction;

            GameObject pivotObj = new GameObject("CameraPivot");
            pivotObj.transform.SetParent(transform, false);
            _currentEyeY = GameBalanceConfig.PlayerEyeHeightStanding;
            pivotObj.transform.localPosition = new Vector3(0f, _currentEyeY, 0f);
            CameraPivot = pivotObj.transform;

            PlayerCamera = mainCam;
            if (PlayerCamera != null)
            {
                PlayerCamera.transform.SetParent(CameraPivot, false);
                PlayerCamera.transform.localPosition = Vector3.zero;
                PlayerCamera.transform.localRotation = Quaternion.identity;
                PlayerCamera.nearClipPlane = 0.08f;
                PlayerCamera.fieldOfView = 70f;
            }

            _yaw = transform.eulerAngles.y;
            _pitch = -4f;
            _rb.position = transform.position;
            _rb.rotation = transform.rotation;
        }

        public void SetAgilityLevel(int level)
        {
            _agilityLevel = Mathf.Max(0, level);
        }

        public void ResetToSpawn(Vector3 pos, float yawDeg)
        {
            _yaw = yawDeg;
            _pitch = -4f;
            _jumpRequested = false;
            _jumpCooldownTimer = 0f;
            Quaternion rot = Quaternion.Euler(0f, _yaw, 0f);
            transform.SetPositionAndRotation(pos, rot);
            if (_rb != null)
            {
                _rb.position = pos;
                _rb.rotation = rot;
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
            Physics.SyncTransforms();
        }

        private void OnEnable()
        {
            UnboxItEvents.OnCameraTrauma += AddTrauma;
        }

        private void OnDisable()
        {
            UnboxItEvents.OnCameraTrauma -= AddTrauma;
        }

        private void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (!InputEnabled)
            {
                _moveInput = Vector2.zero;
                _sprintHeld = false;
                _jumpRequested = false;
                CurrentPlanarSpeedRatio = 0f;
                return;
            }

            float x = 0f;
            float y = 0f;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;

                _sprintHeld = kb.leftShiftKey.isPressed;
                _crouchHeld = kb.cKey.isPressed || kb.leftCtrlKey.isPressed;

                if (kb.spaceKey.wasPressedThisFrame) _jumpRequested = true;

                if (kb.rKey.wasPressedThisFrame)
                {
                    UnboxItGameManager.Instance?.TryCycleElectricLift();
                }
            }
            _moveInput = new Vector2(x, y);
            if (_moveInput.sqrMagnitude > 1f) _moveInput.Normalize();

            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue();
                _yaw += delta.x * GameBalanceConfig.MouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * GameBalanceConfig.MouseSensitivity, -84f, 84f);
            }

            float targetEye = _crouchHeld ? GameBalanceConfig.PlayerEyeHeightCrouching : GameBalanceConfig.PlayerEyeHeightStanding;
            _currentEyeY = Mathf.Lerp(_currentEyeY, targetEye, Time.deltaTime * 12f);

            float bobOffset = 0f;
            if (_isGrounded && _moveInput.sqrMagnitude > 0.05f)
            {
                _bobTimer += Time.deltaTime * (_sprintHeld ? 13f : 9f);
                bobOffset = Mathf.Sin(_bobTimer) * 0.036f;
                CurrentPlanarSpeedRatio = _sprintHeld ? 1.35f : 0.9f;
            }
            else
            {
                CurrentPlanarSpeedRatio = Mathf.Lerp(CurrentPlanarSpeedRatio, 0f, Time.deltaTime * 10f);
            }

            Vector3 shakePos = Vector3.zero;
            float shakeRoll = 0f;
            if (_trauma > 0.001f)
            {
                float sq = _trauma * _trauma;
                shakePos = new Vector3(
                    (Mathf.PerlinNoise(Time.time * 28f, 1f) - 0.5f) * 0.14f * sq,
                    (Mathf.PerlinNoise(1f, Time.time * 28f) - 0.5f) * 0.14f * sq,
                    0f
                );
                shakeRoll = (Mathf.PerlinNoise(Time.time * 24f, 9f) - 0.5f) * 4.5f * sq;
                _trauma = Mathf.MoveTowards(_trauma, 0f, Time.deltaTime * 2.2f);
            }

            if (CameraPivot != null)
            {
                CameraPivot.localPosition = new Vector3(0f, _currentEyeY + bobOffset, 0f) + shakePos;
                CameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, shakeRoll);
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;

            _rb.MoveRotation(Quaternion.Euler(0f, _yaw, 0f));

            if (_jumpCooldownTimer > 0f)
            {
                _jumpCooldownTimer = Mathf.Max(0f, _jumpCooldownTimer - Time.fixedDeltaTime);
            }

            // Kiểm tra mặt đất & độ dốc cầu thang (NonAlloc Zero-GC, bỏ qua Trigger & collider của chính nhân vật)
            Vector3 footOrigin = _rb.position + Vector3.up * GroundCastOriginY;
            int hitCount = Physics.SphereCastNonAlloc(footOrigin, GroundCastRadius, Vector3.down, _groundHits, GroundCastDistance, ~0, QueryTriggerInteraction.Ignore);
            _isGrounded = false;
            _groundNormal = Vector3.up;
            float bestDist = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _groundHits[i];
                if (hit.collider == null || hit.collider == _capsule) continue;
                if (hit.distance < bestDist)
                {
                    bestDist = hit.distance;
                    _isGrounded = true;
                    _groundNormal = hit.normal;
                }
            }

            float speedMult = 1f + _agilityLevel * GameBalanceConfig.AgilitySpeedBonusPerLevel;
            if (UnboxItGameManager.Instance != null && UnboxItGameManager.Instance.TotalFloorWasteCount >= GameBalanceConfig.WasteClutterSlowdownThreshold)
            {
                speedMult *= 0.78f;
            }
            float moveSpeed = GameBalanceConfig.BaseWalkSpeed * speedMult * (_sprintHeld ? GameBalanceConfig.SprintSpeedMultiplier : 1f);
            if (_crouchHeld) moveSpeed *= 0.62f;

            Vector3 forward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
            Vector3 wishDir = (forward * _moveInput.y + right * _moveInput.x);

            if (_isGrounded && !_jumpRequested && _jumpCooldownTimer <= 0f)
            {
                // Chiếu vận tốc dọc theo mặt dốc cầu thang để bước lên cầu thang siêu êm, và tắt trọng lực khi đứng yên trên cầu thang khỏi trượt lùi!
                bool onSlope = _groundNormal.y < 0.99f && _groundNormal.y > 0.5f;
                if (wishDir.sqrMagnitude < 0.001f && onSlope)
                {
                    _rb.useGravity = false;
                    _rb.linearVelocity = Vector3.zero;
                }
                else
                {
                    _rb.useGravity = !onSlope;
                    Vector3 slopeDir = Vector3.ProjectOnPlane(wishDir, _groundNormal).normalized;
                    Vector3 targetVel = slopeDir * (moveSpeed * wishDir.magnitude);
                    if (!onSlope) targetVel.y = _rb.linearVelocity.y;
                    _rb.linearVelocity = targetVel;
                }
            }
            else
            {
                _rb.useGravity = true;
                Vector3 currentVel = _rb.linearVelocity;
                Vector3 horizVel = wishDir * moveSpeed;
                float velY = currentVel.y;

                if (_jumpRequested && _isGrounded)
                {
                    velY = GameBalanceConfig.JumpVelocity;
                    _jumpCooldownTimer = PostJumpGroundIgnoreSeconds;
                }
                _jumpRequested = false;

                _rb.linearVelocity = new Vector3(horizVel.x, velY, horizVel.z);
            }
        }
    }
}
