using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GrauGame
{
    /// <summary>
    /// Arcade 3D motorcycle & "Grau" (wheelie) controller designed to work cleanly
    /// with any extracted 3D motorcycle prefab on both iOS touch and Desktop keyboard.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class GrauBikeController : MonoBehaviour
    {
        [Header("Engine & Speed")]
        public float maxSpeedKmh = 145f;
        public float reverseSpeedKmh = 18f;
        public float acceleration = 26f;
        public float brakeDeceleration = 42f;
        public float coastDrag = 6f;

        [Header("Steering & Lean")]
        public float turnSpeed = 95f;
        public float minTurnSpeedFactor = 0.25f;
        public float maxLeanAngle = 32f;
        public float leanSmoothSpeed = 7f;

        [Header("Grau (Wheelie)")]
        public float maxGrauAngle = 62f;
        public float grauRiseSpeed = 85f;
        public float grauFallSpeed = 110f;
        public float grauSweetSpotMin = 24f;
        public float grauSweetSpotMax = 58f;
        public float grauMinSpeedKmh = 10f;

        [Header("Visual Rig")]
        public Transform visualRoot;
        public Transform frontWheel;
        public Transform rearWheel;
        public Transform handlebar;
        public float wheelRadius = 0.32f;

        // Touch / UI input overrides (combined with keyboard)
        public float TouchThrottle { get; set; }
        public float TouchBrake { get; set; }
        public float TouchSteer { get; set; }
        public bool TouchGrau { get; set; }
        public bool TouchCorte { get; set; }

        // Live telemetry for HUD & Camera
        public float SpeedKmh { get; private set; }
        public float CurrentGrauAngle { get; private set; }
        public float CurrentLeanAngle { get; private set; }
        public bool IsDoingGrau { get; private set; }
        public bool IsCorteActive { get; private set; }
        public float NormalizedRpm { get; private set; }
        public int CurrentGear { get; private set; } = 1;
        public float CurrentGrauScore { get; private set; }
        public float TotalScore { get; private set; }
        public float BestGrauCombo { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsDoubleGrauActive => _doubleGrauEndTime > Time.time;
        public float DoubleGrauRemainingSeconds => Mathf.Max(0f, _doubleGrauEndTime - Time.time);

        private Rigidbody _rb;
        private float _wheelSpinAngle;
        private float _corteTimer;
        private float _doubleGrauEndTime;
        private AudioSource _engineAudio;
        private float _baseAudioPitch = 0.7f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 185f;
            _rb.linearDamping = 0.25f;
            _rb.angularDamping = 3.0f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            AutoDetectRigParts();
            SetupProceduralEngineAudio();
        }

        private void AutoDetectRigParts()
        {
            if (visualRoot == null)
            {
                // Find first child mesh root so we can pitch/lean visuals cleanly without destabilizing Rigidbody
                if (transform.childCount > 0)
                    visualRoot = transform.GetChild(0);
            }

            if (frontWheel != null && rearWheel != null && handlebar != null)
                return;

            var allTransforms = GetComponentsInChildren<Transform>(true);
            foreach (var t in allTransforms)
            {
                if (t == transform) continue;
                string lower = t.name.ToLowerInvariant();

                if (frontWheel == null && (lower.Contains("rodafrente") || lower.Contains("frontwheel") || lower.Contains("wheel_f") || lower.Contains("roda_f")))
                    frontWheel = t;
                else if (rearWheel == null && (lower.Contains("rodatras") || lower.Contains("rearwheel") || lower.Contains("wheel_r") || lower.Contains("roda_t")))
                    rearWheel = t;
                else if (handlebar == null && (lower.Contains("guidao") || lower.Contains("handlebar") || lower.Contains("steer") || lower.Contains("mesa")))
                    handlebar = t;
            }
        }

        private void SetupProceduralEngineAudio()
        {
            _engineAudio = GetComponent<AudioSource>();
            if (_engineAudio == null)
                _engineAudio = gameObject.AddComponent<AudioSource>();

            // Generate a subtle looped motorcycle engine waveform so audio works even without external clips
            const int sampleRate = 22050;
            const int lengthSamples = sampleRate;
            var clip = AudioClip.Create("ProceduralMotoEngine", lengthSamples, 1, sampleRate, false);
            var data = new float[lengthSamples];
            for (int i = 0; i < lengthSamples; i++)
            {
                float t = (float)i / sampleRate;
                float fundamental = Mathf.Sin(2f * Mathf.PI * 68f * t);
                float harmonic2 = 0.55f * Mathf.Sin(2f * Mathf.PI * 136f * t);
                float harmonic3 = 0.25f * Mathf.Sin(2f * Mathf.PI * 204f * t);
                data[i] = (fundamental + harmonic2 + harmonic3) * 0.18f;
            }
            clip.SetData(data, 0);

            _engineAudio.clip = clip;
            _engineAudio.loop = true;
            _engineAudio.volume = 0.28f;
            _engineAudio.spatialBlend = 0.3f;
            _engineAudio.Play();
        }

        private void ReadInputs(out float throttle, out float brake, out float steer, out bool grau, out bool corte)
        {
            throttle = TouchThrottle;
            brake = TouchBrake;
            steer = TouchSteer;
            grau = TouchGrau;
            corte = TouchCorte;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle = 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) brake = 1f;

                float kbSteer = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbSteer -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbSteer += 1f;
                if (Mathf.Abs(kbSteer) > 0.01f) steer = kbSteer;

                if (kb.spaceKey.isPressed || kb.leftShiftKey.isPressed) grau = true;
                if (kb.rKey.isPressed) corte = true;
            }

            throttle = Mathf.Clamp01(throttle);
            brake = Mathf.Clamp01(brake);
            steer = Mathf.Clamp(steer, -1f, 1f);
        }

        private void FixedUpdate()
        {
            ReadInputs(out float throttle, out float brake, out float steer, out bool grau, out bool corte);

            // Ground check
            IsGrounded = Physics.Raycast(transform.position + Vector3.up * 0.6f, Vector3.down, 1.35f);

            // Compute forward speed
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;

            Vector3 vel = _rb.linearVelocity;
            float forwardSpeed = Vector3.Dot(vel, flatForward); // m/s
            float maxSpeedMs = maxSpeedKmh / 3.6f;
            float reverseMaxMs = reverseSpeedKmh / 3.6f;

            if (IsGrounded)
            {
                if (throttle > 0.01f && !corte)
                {
                    float accelFactor = grau ? 1.12f : 1.0f;
                    forwardSpeed += throttle * acceleration * accelFactor * Time.fixedDeltaTime;
                }
                else if (brake > 0.01f)
                {
                    if (forwardSpeed > 0.5f)
                        forwardSpeed = Mathf.Max(0f, forwardSpeed - brake * brakeDeceleration * Time.fixedDeltaTime);
                    else
                        forwardSpeed -= brake * (acceleration * 0.45f) * Time.fixedDeltaTime;
                }
                else
                {
                    forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, coastDrag * Time.fixedDeltaTime);
                }

                forwardSpeed = Mathf.Clamp(forwardSpeed, -reverseMaxMs, maxSpeedMs);

                // Kill sideways slip for crisp arcade motorcycle grip
                Vector3 targetVel = flatForward * forwardSpeed;
                targetVel.y = vel.y;
                _rb.linearVelocity = targetVel;

                // Steering (scales with speed, slightly tighter during grau)
                float speedRatio = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 14f);
                if (Mathf.Abs(forwardSpeed) > 0.25f)
                {
                    float dirSign = forwardSpeed >= 0f ? 1f : -1f;
                    float grauTurnPenalty = IsDoingGrau ? 0.65f : 1f;
                    float yawDelta = steer * turnSpeed * Mathf.Lerp(minTurnSpeedFactor, 1f, speedRatio) * grauTurnPenalty * dirSign * Time.fixedDeltaTime;
                    Quaternion deltaRot = Quaternion.Euler(0f, yawDelta, 0f);
                    _rb.MoveRotation(_rb.rotation * deltaRot);
                }
            }

            SpeedKmh = Mathf.Abs(forwardSpeed) * 3.6f;

            // Update Gear & RPM
            UpdateEngineTelemetry(throttle, corte);

            // Update Grau (Wheelie) pitch & scoring
            UpdateGrauPhysics(grau, brake, steer, Time.fixedDeltaTime);

            // Apply visual lean, grau pitch, and wheel spin
            ApplyVisuals(forwardSpeed, steer, Time.fixedDeltaTime);
        }

        private void UpdateEngineTelemetry(float throttle, bool corte)
        {
            IsCorteActive = corte;
            float speedNorm = Mathf.Clamp01(SpeedKmh / maxSpeedKmh);
            CurrentGear = Mathf.Clamp(Mathf.FloorToInt(speedNorm * 5.99f) + 1, 1, 6);

            float gearMin = (CurrentGear - 1) / 6f;
            float gearMax = CurrentGear / 6f;
            float gearRpm = Mathf.InverseLerp(gearMin, gearMax, speedNorm);

            if (corte)
            {
                _corteTimer += Time.fixedDeltaTime * 28f;
                NormalizedRpm = 0.85f + Mathf.Sin(_corteTimer) * 0.15f;
            }
            else
            {
                NormalizedRpm = Mathf.Lerp(0.15f, 0.96f, Mathf.Max(gearRpm, throttle * 0.45f));
            }

            if (_engineAudio != null)
            {
                float targetPitch = _baseAudioPitch + NormalizedRpm * 1.45f;
                _engineAudio.pitch = Mathf.Lerp(_engineAudio.pitch, targetPitch, Time.fixedDeltaTime * 14f);
                _engineAudio.volume = corte ? 0.42f : Mathf.Lerp(0.18f, 0.34f, NormalizedRpm);
            }
        }

        private void UpdateGrauPhysics(bool grauHeld, float brake, float steer, float dt)
        {
            bool canGrau = IsGrounded && SpeedKmh >= grauMinSpeedKmh && brake < 0.1f;

            if (grauHeld && canGrau)
            {
                float wobble = Mathf.Sin(Time.time * 5.5f) * 2.2f;
                float targetAngle = Mathf.Clamp(maxGrauAngle + wobble, 0f, maxGrauAngle + 4f);
                CurrentGrauAngle = Mathf.MoveTowards(CurrentGrauAngle, targetAngle, grauRiseSpeed * dt);
            }
            else
            {
                float dropSpeed = brake > 0.1f ? grauFallSpeed * 1.6f : grauFallSpeed;
                CurrentGrauAngle = Mathf.MoveTowards(CurrentGrauAngle, 0f, dropSpeed * dt);
            }

            bool inSweetSpot = CurrentGrauAngle >= grauSweetSpotMin && CurrentGrauAngle <= grauSweetSpotMax && SpeedKmh >= grauMinSpeedKmh;
            if (inSweetSpot)
            {
                IsDoingGrau = true;
                float speedMultiplier = Mathf.Lerp(1f, 3.5f, SpeedKmh / maxSpeedKmh);
                float rewardMultiplier = IsDoubleGrauActive ? 2f : 1f;
                CurrentGrauScore += 120f * speedMultiplier * rewardMultiplier * dt;
                if (CurrentGrauScore > BestGrauCombo)
                    BestGrauCombo = CurrentGrauScore;
            }
            else
            {
                if (IsDoingGrau && CurrentGrauScore > 10f)
                {
                    float landedScore = Mathf.Round(CurrentGrauScore);
                    TotalScore += landedScore;
                    AppRateManager.Instance?.NotifyGrauComboCompleted(landedScore);
                }
                IsDoingGrau = false;
                CurrentGrauScore = 0f;
            }
        }

        private void ApplyVisuals(float forwardSpeed, float steer, float dt)
        {
            float speedFactor = Mathf.Clamp01(SpeedKmh / 45f);
            float targetLean = -steer * maxLeanAngle * speedFactor * (IsDoingGrau ? 0.45f : 1f);
            CurrentLeanAngle = Mathf.Lerp(CurrentLeanAngle, targetLean, leanSmoothSpeed * dt);

            if (visualRoot != null)
            {
                // Pitch backward (-X) for Grau wheelie and roll (Z) for cornering lean
                visualRoot.localRotation = Quaternion.Euler(-CurrentGrauAngle, 0f, CurrentLeanAngle);
            }

            // Spin wheels
            float circumference = 2f * Mathf.PI * Mathf.Max(0.15f, wheelRadius);
            float deltaDeg = (forwardSpeed * dt / circumference) * 360f;
            _wheelSpinAngle += deltaDeg;

            if (rearWheel != null)
                rearWheel.Rotate(Vector3.right, deltaDeg, Space.Self);
            if (frontWheel != null)
                frontWheel.Rotate(Vector3.right, deltaDeg * (IsDoingGrau ? 0.25f : 1f), Space.Self);
            if (handlebar != null)
                handlebar.localRotation = Quaternion.Euler(0f, steer * 22f, 0f);
        }

        public void AddBonusScore(float points)
        {
            TotalScore += Mathf.Max(0f, points);
        }

        public void ActivateDoubleGrauBoost(float durationSeconds = 60f)
        {
            _doubleGrauEndTime = Mathf.Max(_doubleGrauEndTime, Time.time) + durationSeconds;
        }

        public void ResetBikeUpright()
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            Vector3 pos = transform.position + Vector3.up * 1.2f;
            transform.position = pos;
            Vector3 euler = transform.eulerAngles;
            transform.rotation = Quaternion.Euler(0f, euler.y, 0f);
            CurrentGrauAngle = 0f;
            CurrentLeanAngle = 0f;
        }
    }
}
