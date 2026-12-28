using UnityEngine;
using UnityEngine.InputSystem;

namespace GrauGame
{
    /// <summary>
    /// Smooth 3-mode motorcycle camera rig (Chase, Low Grau Angle, First-Person).
    /// </summary>
    public class GrauCameraRig : MonoBehaviour
    {
        public enum CameraMode
        {
            Chase = 0,
            LowGrau = 1,
            FirstPerson = 2
        }

        public Transform target;
        public GrauBikeController bike;
        public CameraMode mode = CameraMode.Chase;

        [Header("Chase Offsets")]
        public Vector3 chaseOffset = new Vector3(0f, 2.2f, -5.2f);
        public Vector3 lowGrauOffset = new Vector3(1.4f, 1.15f, -4.4f);
        public Vector3 firstPersonOffset = new Vector3(0f, 1.38f, 0.35f);

        [Header("Smoothing & Dynamic FOV")]
        public float positionSmooth = 8f;
        public float rotationSmooth = 10f;
        public float baseFov = 62f;
        public float maxSpeedFov = 78f;

        private Camera _cam;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
        }

        public void SetTarget(GrauBikeController newBike)
        {
            bike = newBike;
            target = newBike != null ? newBike.transform : null;
        }

        public void CycleMode()
        {
            mode = (CameraMode)(((int)mode + 1) % 3);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.cKey.wasPressedThisFrame)
                CycleMode();
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float speedRatio = bike != null ? Mathf.Clamp01(bike.SpeedKmh / 140f) : 0f;
            float grauRatio = bike != null ? Mathf.Clamp01(bike.CurrentGrauAngle / 55f) : 0f;

            Vector3 desiredOffset = mode switch
            {
                CameraMode.LowGrau => lowGrauOffset,
                CameraMode.FirstPerson => firstPersonOffset,
                _ => chaseOffset + new Vector3(0f, -0.35f * grauRatio, -0.8f * grauRatio)
            };

            Vector3 flatForward = Vector3.ProjectOnPlane(target.forward, Vector3.up).normalized;
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
            Quaternion yawRot = Quaternion.LookRotation(flatForward, Vector3.up);

            Vector3 desiredPos = target.position + yawRot * desiredOffset;
            float posLerp = mode == CameraMode.FirstPerson ? 25f : positionSmooth;
            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-posLerp * Time.deltaTime));

            Vector3 lookPoint = mode == CameraMode.FirstPerson
                ? target.position + yawRot * new Vector3(0f, 1.3f, 20f)
                : target.position + Vector3.up * (1.25f + 0.4f * grauRatio);

            Quaternion desiredRot = Quaternion.LookRotation((lookPoint - transform.position).normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, 1f - Mathf.Exp(-rotationSmooth * Time.deltaTime));

            if (_cam != null)
            {
                float targetFov = Mathf.Lerp(baseFov, maxSpeedFov, speedRatio);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 5f);
            }
        }
    }
}
