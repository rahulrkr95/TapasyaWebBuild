using UnityEngine;

namespace Tapasya.Combat
{
    [RequireComponent(typeof(Animator))]
    [DefaultExecutionOrder(1050)]
    public sealed class HandWeaponMount : MonoBehaviour
    {
        public GameObject weaponPrefab;
        public Transform grip;
        public Vector3 localPosition, localEulerAngles;
        [Min(.01f)] public float gripReturnDuration = .18f;
        [Header("Blocking Parashu grip (local to the right hand)")]
        public bool useCustomBlockGripPose;
        public Vector3 blockGripLocalPosition;
        public Vector3 blockGripLocalEulerAngles;
        [Min(.01f)] public float blockGripBlendDuration = .12f;
        [Tooltip("Support-hand contact on the axe shaft, in weapon-local space.")]
        public Vector3 blockSupportPoint = new Vector3(0, .32f, 0);
        private bool applyingBlockGrip;
        private float blockGripElapsed;
        private CombatMove gripMove;
        private Vector3 gripStartPosition;
        private Quaternion gripStartRotation;
        private float gripReturnElapsed;
        private bool returningGrip;
        private Transform[] fingers;
        private Quaternion[] fingerRotations;
        private Transform[] supportFingers;
        private Quaternion[] supportRotations;
        private ShastraCombatController combat;
        private Animator animator;
        private AxeAttackTrail attackTrail;
        private GameObject conjuredAxe;
        private Renderer[] contactRenderers;
        private AxeAttackTrail secondTrail;
        private Light counterGlow;
        [SerializeField] private GameObject stowedWeapon;
        public GameObject StowedWeapon => stowedWeapon;
        public void ConfigureStowedWeapon(GameObject value) { stowedWeapon = value; }
        public bool HasConjuredAxe => conjuredAxe && conjuredAxe.activeSelf;
        private bool weaponDrawn = true;
        private bool astraHidden;
        public bool WeaponDrawn => weaponDrawn && !astraHidden;
        public void SetAstraHidden(bool hidden)
        {
            astraHidden = hidden;
            bool available = !combat || combat.AxeCombatAvailable;
            if (grip) grip.gameObject.SetActive(available && weaponDrawn && !hidden);
            if (stowedWeapon) stowedWeapon.SetActive(available && !weaponDrawn && !hidden);
            if (hidden) SetAttackTrail(false);
        }
        public void SetWeaponDrawn(bool drawn)
        {
            EndAttack();
            bool available = !combat || combat.AxeCombatAvailable;
            drawn &= available;
            weaponDrawn = drawn;
            if (grip) grip.gameObject.SetActive(drawn);
            if (stowedWeapon) stowedWeapon.SetActive(available && !drawn);
        }
        public void SetAttackTrail(bool emitting)
        {
            if (attackTrail) attackTrail.SetEmitting(emitting);
            if (secondTrail && HasConjuredAxe) secondTrail.SetEmitting(emitting);
        }
        public void BeginAttack(CombatMove move)
        {
            EndAttack();
            if (WeaponDrawn && grip && move && combat && (move.useCustomGripPose ||
                (!move.useBodyHitbox && move != combat.dodge && move != combat.sheathe && move != combat.unsheathe)))
            {
                gripMove = move;
                gripStartPosition = grip.localPosition;
                gripStartRotation = grip.localRotation;
                returningGrip = false;
            }
            if (!WeaponDrawn || !move || !move.dualAxes || !animator || !weaponPrefab) return;
            if (!conjuredAxe)
            {
                var hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                if (!hand) return;
                var leftGrip = new GameObject("ConjuredAxeGrip").transform;
                leftGrip.SetParent(hand, false);
                leftGrip.localPosition = new Vector3(-localPosition.x, localPosition.y, localPosition.z);
                leftGrip.localRotation = Quaternion.Euler(localEulerAngles.x, -localEulerAngles.y, -localEulerAngles.z);
                conjuredAxe = Instantiate(weaponPrefab, leftGrip, false);
                conjuredAxe.name = "Conjured Left Axe";
                secondTrail = conjuredAxe.GetComponent<AxeAttackTrail>();
                if (!secondTrail) secondTrail = conjuredAxe.AddComponent<AxeAttackTrail>();
            }
            conjuredAxe.SetActive(true);
            if (combat && combat.hitbox) combat.hitbox.secondaryVolumeRoot = conjuredAxe.transform;
            var conjureColor = new Color(.5f, .85f, 1, .8f);
            ConjureBurst(conjuredAxe.transform, conjureColor);
            if (grip && grip.childCount > 0) ConjureBurst(grip.GetChild(0), conjureColor);
        }
        internal void ShowCounterGlow()
        {
            if (!WeaponDrawn || !grip || grip.childCount == 0) return;
            var weapon = grip.GetChild(0);
            if (!counterGlow)
            {
                var glow = new GameObject("Parashu Counter Glow", typeof(Light));
                glow.transform.SetParent(weapon, false);
                glow.transform.localPosition = new Vector3(0, .62f, 0);
                counterGlow = glow.GetComponent<Light>();
                counterGlow.type = LightType.Point;
                counterGlow.color = new Color(1f, .7f, .18f);
                counterGlow.intensity = 3f;
                counterGlow.range = 1.75f;
            }
            counterGlow.enabled = true;
            ConjureBurst(weapon, new Color(1f, .78f, .24f, 1f));
        }
        public void EndAttack()
        {
            if (counterGlow) counterGlow.enabled = false;
            if (astraHidden) SetAstraHidden(false);
            if (gripMove && grip)
            {
                gripStartPosition = grip.localPosition;
                gripStartRotation = grip.localRotation;
                gripReturnElapsed = 0;
                returningGrip = true;
            }
            gripMove = null;
            SetAttackTrail(false);
            if (conjuredAxe) conjuredAxe.SetActive(false);
            if (combat && combat.hitbox) combat.hitbox.secondaryVolumeRoot = null;
        }
        private void ConjureBurst(Transform weapon, Color color)
        {
            var burst = new GameObject("Axe conjuration sparks", typeof(ParticleSystem));
            burst.transform.position = weapon.TransformPoint(new Vector3(0, .62f, 0));
            var particles = burst.GetComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false; main.duration = .3f; main.startLifetime = .24f;
            main.startSpeed = .8f; main.startSize = .035f;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var emission = particles.emission; emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, 22) });
            var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .12f;
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("BlockSparks");
            particles.Play();
        }
        private void Awake()
        {
            Equip();
            if (!combat) return;
            foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if ((skin.name == "RudrakshaLeftShoulder" || skin.name == "RudrakshaRightShoulder") && !skin.GetComponent<ShoulderRudrakshaFit>())
                    skin.gameObject.AddComponent<ShoulderRudrakshaFit>();
        }
        private void OnAnimatorIK(int layer)
        {
            if (!combat || !animator || !animator.isHuman) return;
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0);
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0);
            animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, 0);
            animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, 0);
            if (WeaponDrawn && grip && grip.childCount > 0 && combat.IsBlocking)
            {
                // Predict the grip applied in LateUpdate so the support hand follows
                // the shaft even while entering the custom guard pose.
                var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                var weapon = grip.GetChild(0);
                Vector3 local = weapon.localPosition + weapon.localRotation * Vector3.Scale(blockSupportPoint, weapon.localScale);
                Vector3 position = useCustomBlockGripPose ? blockGripLocalPosition : localPosition;
                Quaternion rotation = Quaternion.Euler(useCustomBlockGripPose ? blockGripLocalEulerAngles : localEulerAngles);
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1);
                animator.SetIKPosition(AvatarIKGoal.LeftHand, hand.TransformPoint(position + rotation * Vector3.Scale(local, grip.localScale)));
            }
            if (!combat.IsCountering) return;
            var targeting = GetComponent<CombatTargeting>();
            var target = targeting && targeting.Target ? targeting.Target.GetComponent<CharacterController>() : null;
            if (!target || !target.enabled) return;
            ClampCounterLimb(target, HumanBodyBones.RightHand, AvatarIKGoal.RightHand);
            ClampCounterLimb(target, HumanBodyBones.LeftHand, AvatarIKGoal.LeftHand);
            ClampCounterLimb(target, HumanBodyBones.RightFoot, AvatarIKGoal.RightFoot);
            ClampCounterLimb(target, HumanBodyBones.LeftFoot, AvatarIKGoal.LeftFoot);
        }
        private void ClampCounterLimb(CharacterController target, HumanBodyBones bone, AvatarIKGoal goal)
        {
            var limb = animator.GetBoneTransform(bone);
            if (!limb) return;
            Vector3 outward = transform.position - target.transform.position; outward.y = 0;
            if (outward.sqrMagnitude < .001f) outward = -transform.forward;
            outward.Normalize();
            Vector3 center = target.transform.TransformPoint(target.center);
            float radius = target.radius * Mathf.Max(Mathf.Abs(target.transform.lossyScale.x), Mathf.Abs(target.transform.lossyScale.z));
            Vector3 offset = limb.position - center;
            float along = Vector3.Dot(offset, outward);
            Vector3 lateral = offset - outward * along; lateral.y = 0;
            if (Mathf.Abs(offset.y) > target.height * Mathf.Abs(target.transform.lossyScale.y) * .5f + .08f || lateral.magnitude > radius + .12f || along >= radius + .08f) return;
            animator.SetIKPositionWeight(goal, 1);
            animator.SetIKPosition(goal, limb.position + outward * (radius + .08f - along));
        }

        private void ResolveCounterWeaponContact()
        {
            if (!combat || !combat.IsCountering) return;
            var targeting = GetComponent<CombatTargeting>();
            var target = targeting && targeting.Target ? targeting.Target.GetComponent<CharacterController>() : null;
            var motor = GetComponent<CharacterController>();
            if (!target || !target.enabled || !motor || !motor.enabled) return;
            if (contactRenderers == null && grip) contactRenderers = grip.GetComponentsInChildren<Renderer>();
            Vector3 outward = transform.position - target.transform.position; outward.y = 0;
            if (outward.sqrMagnitude < .001f) outward = -transform.forward;
            outward.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, outward);
            Vector3 center = target.transform.TransformPoint(target.center);
            float radius = target.radius * Mathf.Max(Mathf.Abs(target.transform.lossyScale.x), Mathf.Abs(target.transform.lossyScale.z));
            float correction = 0;
            // IK cannot always reach its target. Resolve the remaining limb
            // penetration with the character motor, including unarmed counters.
            foreach (var bone in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                var limb = animator.GetBoneTransform(bone);
                if (!limb) continue;
                Vector3 offset = limb.position - center;
                if (Mathf.Abs(offset.y) > target.height * Mathf.Abs(target.transform.lossyScale.y) * .5f + .08f || Mathf.Abs(Vector3.Dot(offset, side)) > radius + .12f) continue;
                correction = Mathf.Max(correction, radius + .08f - Vector3.Dot(offset, outward));
            }
            if (WeaponDrawn && contactRenderers != null) foreach (var renderer in contactRenderers)
            {
                if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer is TrailRenderer || renderer is ParticleSystemRenderer) continue;
                var bounds = renderer.bounds;
                Vector3 offset = bounds.center - center;
                float width = Vector3.Dot(new Vector3(Mathf.Abs(side.x), 0, Mathf.Abs(side.z)), bounds.extents);
                if (Mathf.Abs(offset.y) > target.height * Mathf.Abs(target.transform.lossyScale.y) * .5f + bounds.extents.y || Mathf.Abs(Vector3.Dot(offset, side)) > radius + width) continue;
                float depth = Vector3.Dot(new Vector3(Mathf.Abs(outward.x), 0, Mathf.Abs(outward.z)), bounds.extents);
                correction = Mathf.Max(correction, radius + .04f - Vector3.Dot(offset, outward) + depth);
            }
            if (correction > .001f) motor.Move(outward * correction);
        }
        public void Equip()
        {
            animator = GetComponent<Animator>();
            combat = GetComponent<ShastraCombatController>();
            if (!animator.isHuman || !weaponPrefab) return;
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (!hand) return;
            bool createdGrip = false;
            if (!grip)
            {
                grip = hand.Find("ParashuGrip");
                if (!grip)
                {
                    grip = new GameObject("ParashuGrip").transform;
                    grip.SetParent(hand, false);
                    createdGrip = true;
                }
            }
            if (grip.parent != hand) grip.SetParent(hand, false);
            if (createdGrip)
            { grip.localPosition = localPosition; grip.localRotation = Quaternion.Euler(localEulerAngles); }
            else
            { localPosition = grip.localPosition; localEulerAngles = grip.localEulerAngles; }
            if (grip.childCount == 0) Instantiate(weaponPrefab, grip, false);
            if (Application.isPlaying && combat)
            {
                attackTrail = grip.GetChild(0).GetComponent<AxeAttackTrail>();
                if (!attackTrail) attackTrail = grip.GetChild(0).gameObject.AddComponent<AxeAttackTrail>();
            }
            CacheFingerGrip(animator);
            if (Application.isPlaying && combat && !combat.AxeCombatAvailable) SetWeaponDrawn(false);
        }

        private void CacheFingerGrip(Animator animator)
        {
            if (fingers != null) return;
            // HumanPoseHandler can move the rig when its root is away from the origin.
            // This operation only measures finger rotations; preserve the complete pose.
            var poseTransforms = animator.GetComponentsInChildren<Transform>(true);
            var posePositions = new Vector3[poseTransforms.Length];
            var poseRotations = new Quaternion[poseTransforms.Length];
            var poseScales = new Vector3[poseTransforms.Length];
            for (int i = 0; i < poseTransforms.Length; i++)
            {
                posePositions[i] = poseTransforms[i].localPosition;
                poseRotations[i] = poseTransforms[i].localRotation;
                poseScales[i] = poseTransforms[i].localScale;
            }
            // Retarget the grip through the avatar once, then apply only finger bones.
            // The animator remains responsible for the wrist, arms and body in every state.
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            using (var handler = new HumanPoseHandler(animator.avatar, animator.transform))
            {
                var original = new HumanPose();
                handler.GetHumanPose(ref original);
                var held = original;
                held.muscles = (float[])original.muscles.Clone();
                for (int i = 0; i < held.muscles.Length; i++)
                {
                    string name = HumanTrait.MuscleName[i];
                    if ((name.StartsWith("Right ") || name.StartsWith("Left ")) && name.Contains("Stretched")) held.muscles[i] = -.65f;
                }
                var position = transform.position;
                var rotation = transform.rotation;
                handler.SetHumanPose(ref held);
                int count = (int)HumanBodyBones.RightLittleDistal - (int)HumanBodyBones.RightThumbProximal + 1;
                fingers = new Transform[count];
                fingerRotations = new Quaternion[count];
                supportFingers = new Transform[count];
                supportRotations = new Quaternion[count];
                for (int i = 0; i < count; i++)
                {
                    fingers[i] = animator.GetBoneTransform((HumanBodyBones)((int)HumanBodyBones.RightThumbProximal + i));
                    if (fingers[i]) fingerRotations[i] = fingers[i].localRotation;
                    supportFingers[i] = animator.GetBoneTransform((HumanBodyBones)((int)HumanBodyBones.LeftThumbProximal + i));
                    if (supportFingers[i]) supportRotations[i] = supportFingers[i].localRotation;
                }
                handler.SetHumanPose(ref original);
                // Discard HumanPoseHandler's cached body translation before animation starts.
                animator.Rebind();
                transform.SetPositionAndRotation(position, rotation);
                for (int i = 0; i < poseTransforms.Length; i++)
                {
                    poseTransforms[i].localPosition = posePositions[i];
                    poseTransforms[i].localRotation = poseRotations[i];
                    poseTransforms[i].localScale = poseScales[i];
                }
            }
        }

        private void LateUpdate()
        {
            bool blockGrip = WeaponDrawn && grip && combat && combat.IsBlocking && useCustomBlockGripPose;
            if (blockGrip != applyingBlockGrip)
            {
                applyingBlockGrip = blockGrip;
                if (grip)
                {
                    gripStartPosition = grip.localPosition;
                    gripStartRotation = grip.localRotation;
                    blockGripElapsed = 0;
                    gripReturnElapsed = 0;
                    returningGrip = !blockGrip;
                }
            }
            if (blockGrip)
            {
                blockGripElapsed += Time.deltaTime;
                float blend = Mathf.SmoothStep(0, 1, blockGripElapsed / Mathf.Max(.01f, blockGripBlendDuration));
                grip.localPosition = Vector3.Lerp(gripStartPosition, blockGripLocalPosition, blend);
                grip.localRotation = Quaternion.Slerp(gripStartRotation, Quaternion.Euler(blockGripLocalEulerAngles), blend);
            }
            else if (grip && gripMove && combat)
            {
                float ready = Mathf.Max(.001f, Mathf.Min(gripMove.gripReadyProgress, gripMove.hitStart));
                float blend = Mathf.SmoothStep(0, 1, combat.ActionProgress / ready);
                Vector3 targetPosition = gripMove.useCustomGripPose ? gripMove.customGripLocalPosition : localPosition + gripMove.gripPositionOffset;
                Quaternion targetRotation = gripMove.useCustomGripPose ? Quaternion.Euler(gripMove.customGripLocalEulerAngles) : Quaternion.Euler(localEulerAngles) * Quaternion.Euler(gripMove.gripEulerOffset);
                grip.localPosition = Vector3.Lerp(gripStartPosition, targetPosition, blend);
                grip.localRotation = Quaternion.Slerp(gripStartRotation, targetRotation, blend);
            }
            else if (grip && returningGrip)
            {
                gripReturnElapsed += Time.deltaTime;
                float blend = Mathf.SmoothStep(0, 1, gripReturnElapsed / Mathf.Max(.01f, gripReturnDuration));
                grip.localPosition = Vector3.Lerp(gripStartPosition, localPosition, blend);
                grip.localRotation = Quaternion.Slerp(gripStartRotation, Quaternion.Euler(localEulerAngles), blend);
                if (blend >= 1) returningGrip = false;
            }
            ApplyFingerGrip();
            // Counter limbs already stop at the victim through IK. Moving the whole
            // player away here pulls the blade out of its damage window.
        }

        public void ApplyBowGrip()
        {
            if (supportFingers == null) return;
            for (int i = 0; i < supportFingers.Length; i++)
                if (supportFingers[i]) supportFingers[i].localRotation = supportRotations[i];
        }

        public void ApplyFingerGrip(bool supportHand = false)
        {
            if (!WeaponDrawn || !grip || grip.childCount == 0 || fingers == null) return;
            for (int i = 0; i < fingers.Length; i++)
                if (fingers[i]) fingers[i].localRotation = fingerRotations[i];
            if (supportHand || HasConjuredAxe || (combat && combat.IsBlocking) || (animator && animator.GetCurrentAnimatorStateInfo(0).IsName("Block")))
                for (int i = 0; i < supportFingers.Length; i++)
                    if (supportFingers[i]) supportFingers[i].localRotation = supportRotations[i];
        }
        private void OnDisable() { EndAttack(); }
    }
}
