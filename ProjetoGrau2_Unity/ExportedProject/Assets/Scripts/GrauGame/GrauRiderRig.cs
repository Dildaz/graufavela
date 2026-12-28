using System.Collections.Generic;
using UnityEngine;

namespace GrauGame
{
    /// <summary>
    /// Poses any extracted humanoid character (MotocaLoko / Mandraka / Drake) into a natural
    /// motorcycle riding stance using bind-pose-relative world-axis rotations (safe across
    /// Mixamo, Blender, and Maya skeleton orientations).
    /// </summary>
    public class GrauRiderRig : MonoBehaviour
    {
        public GrauBikeController bike;

        private Animator _animator;
        private Transform _hips;
        private Transform _spine;
        private Transform _chest;
        private Transform _head;
        private Transform _lUpperLeg;
        private Transform _rUpperLeg;
        private Transform _lLowerLeg;
        private Transform _rLowerLeg;
        private Transform _lUpperArm;
        private Transform _rUpperArm;
        private Transform _lLowerArm;
        private Transform _rLowerArm;

        private readonly Dictionary<Transform, Quaternion> _bindLocalRots = new Dictionary<Transform, Quaternion>();
        private Vector3 _hipsBindLocalPos;
        private bool _hasHumanoidBones;

        private void Awake()
        {
            _animator = GetComponentInChildren<Animator>(true);
            if (_animator == null) return;

            _animator.applyRootMotion = false;
            if (_animator.isHuman)
            {
                _hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
                _spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
                _chest = _animator.GetBoneTransform(HumanBodyBones.Chest);
                _head = _animator.GetBoneTransform(HumanBodyBones.Head);
                _lUpperLeg = _animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                _rUpperLeg = _animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                _lLowerLeg = _animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                _rLowerLeg = _animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                _lUpperArm = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                _rUpperArm = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                _lLowerArm = _animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                _rLowerArm = _animator.GetBoneTransform(HumanBodyBones.RightLowerArm);

                CacheBind(_hips);
                CacheBind(_spine);
                CacheBind(_chest);
                CacheBind(_head);
                CacheBind(_lUpperLeg);
                CacheBind(_rUpperLeg);
                CacheBind(_lLowerLeg);
                CacheBind(_rLowerLeg);
                CacheBind(_lUpperArm);
                CacheBind(_rUpperArm);
                CacheBind(_lLowerArm);
                CacheBind(_rLowerArm);

                if (_hips != null)
                    _hipsBindLocalPos = _hips.localPosition;

                _hasHumanoidBones = _hips != null && _lUpperLeg != null && _lUpperArm != null;
            }

            // Disable any stripped/missing AnimatorController so bind pose stays clean
            _animator.enabled = false;
        }

        private void CacheBind(Transform t)
        {
            if (t != null && !_bindLocalRots.ContainsKey(t))
                _bindLocalRots[t] = t.localRotation;
        }

        private void ResetToBindPose()
        {
            foreach (var kv in _bindLocalRots)
            {
                if (kv.Key != null)
                    kv.Key.localRotation = kv.Value;
            }
        }

        private void LateUpdate()
        {
            if (!_hasHumanoidBones) return;

            // Always start from exact bind pose so rotations never drift or break axis conventions
            ResetToBindPose();

            float grauRatio = bike != null ? Mathf.Clamp01(bike.CurrentGrauAngle / 55f) : 0f;
            float leanRatio = bike != null ? Mathf.Clamp(bike.CurrentLeanAngle / 32f, -1f, 1f) : 0f;

            Vector3 rightAxis = transform.right;
            Vector3 forwardAxis = transform.forward;
            Vector3 upAxis = transform.up;

            // Lower hips slightly to sit comfortably on the saddle
            if (_hips != null)
                _hips.localPosition = _hipsBindLocalPos + new Vector3(0f, -0.18f, 0f);

            // Torso leans slightly forward toward handlebars, leans back smoothly during Grau
            float torsoPitch = Mathf.Lerp(24f, 6f, grauRatio);
            RotateRelative(_spine, rightAxis, torsoPitch * 0.55f);
            RotateRelative(_spine, forwardAxis, leanRatio * 8f);
            RotateRelative(_chest, rightAxis, torsoPitch * 0.45f);
            RotateRelative(_head, rightAxis, -torsoPitch * 0.65f);

            // Legs: pitch thighs forward (-rightAxis), spread slightly around tank, bend knees back (+rightAxis)
            RotateRelative(_lUpperLeg, rightAxis, -58f);
            RotateRelative(_lUpperLeg, forwardAxis, 16f);
            RotateRelative(_rUpperLeg, rightAxis, -58f);
            RotateRelative(_rUpperLeg, forwardAxis, -16f);

            RotateRelative(_lLowerLeg, rightAxis, 72f);
            RotateRelative(_rLowerLeg, rightAxis, 72f);

            // Arms: bring down from T-pose toward handlebars and forward
            float armForward = Mathf.Lerp(-55f, -68f, grauRatio);
            RotateRelative(_lUpperArm, forwardAxis, 52f);
            RotateRelative(_lUpperArm, rightAxis, armForward);
            RotateRelative(_lUpperArm, upAxis, 18f);

            RotateRelative(_rUpperArm, forwardAxis, -52f);
            RotateRelative(_rUpperArm, rightAxis, armForward);
            RotateRelative(_rUpperArm, upAxis, -18f);

            RotateRelative(_lLowerArm, rightAxis, -18f);
            RotateRelative(_rLowerArm, rightAxis, -18f);
        }

        private static void RotateRelative(Transform bone, Vector3 worldAxis, float degrees)
        {
            if (bone == null || Mathf.Abs(degrees) < 0.01f) return;
            bone.Rotate(worldAxis, degrees, Space.World);
        }
    }
}
