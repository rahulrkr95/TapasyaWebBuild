using Unity.Cinemachine;
using UnityEngine;

namespace Tapasya.Combat
{
    internal sealed class AstraCameraFraming
    {
        private const float PullBackTime = .42f;
        private const float ReturnTime = .48f;
        private CinemachineBrain brain;
        private CinemachineThirdPersonFollow follow;
        private Transform hips;
        private Vector3 shoulder;
        private float side, distance, initialHipHeight, weight, minimumDistance;
        private bool invoked;

        public void Begin(Transform player, Animator levitationAnimator = null, float minimumDistance = 0)
        {
            invoked = true;
            this.minimumDistance = minimumDistance;
            hips = levitationAnimator ? levitationAnimator.GetBoneTransform(HumanBodyBones.Hips) : null;
            initialHipHeight = hips ? hips.position.y - player.position.y : 0;
        }

        public void End() => invoked = false;

        public void Tick(Transform player, float delta)
        {
            if (!invoked && weight <= 0) return;
            if (!brain && Camera.main) brain = Camera.main.GetComponent<CinemachineBrain>();
            var camera = brain ? brain.ActiveVirtualCamera as CinemachineCamera : null;
            if (!follow || !camera || follow.gameObject != camera.gameObject)
            {
                Restore();
                if (!invoked || !camera || !camera.Follow || !camera.Follow.IsChildOf(player) ||
                    !camera.TryGetComponent(out follow)) return;
                side = follow.CameraSide;
                distance = follow.CameraDistance;
                shoulder = follow.ShoulderOffset;
            }

            weight = Mathf.MoveTowards(weight, invoked ? 1 : 0, delta / (invoked ? PullBackTime : ReturnTime));
            if (!invoked && weight <= 0)
            {
                Restore();
                return;
            }

            float eased = Mathf.SmoothStep(0, 1, weight);
            float lift = hips ? Mathf.Max(0, hips.position.y - player.position.y - initialHipHeight) : 0;
            follow.CameraSide = Mathf.Lerp(side, .5f, eased);
            float wideDistance = Mathf.Max(minimumDistance, Mathf.Max(distance + 2, distance * 1.55f));
            follow.CameraDistance = Mathf.Lerp(distance, wideDistance, eased);
            follow.ShoulderOffset = shoulder + Vector3.up * (lift * eased);
        }

        public void Restore()
        {
            if (follow)
            {
                follow.CameraSide = side;
                follow.CameraDistance = distance;
                follow.ShoulderOffset = shoulder;
            }
            follow = null;
            weight = 0;
        }
    }
}
