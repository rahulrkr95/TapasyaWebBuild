using System;
using System.Collections.Generic;
using System.Linq;
using Tapasya.Combat;
using UnityEngine;

namespace Tapasya.NPC
{
    public sealed class ChapterOneBrotherLook : MonoBehaviour
    {
        readonly List<Material> materials = new();
        static readonly Color[] ClothColors =
        {
            new(.71f, .34f, .13f), new(.26f, .46f, .28f), new(.55f, .22f, .31f), new(.23f, .39f, .54f)
        };

        public static void DressBrothers(ShastraCombatController player)
        {
            var source = player && player.animationBridge ? player.animationBridge.animator : null;
            if (!source || !source.isHuman) return;
            var skins = source.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Where(skin => skin.sharedMesh && skin.enabled && skin.gameObject.activeInHierarchy &&
                    (skin.name.IndexOf("parsuram_Body", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     skin.name.IndexOf("Dhoti", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     skin.name.IndexOf("Sash", StringComparison.OrdinalIgnoreCase) >= 0))
                .ToArray();
            if (!skins.Any(skin => skin.name.IndexOf("Body", StringComparison.OrdinalIgnoreCase) >= 0)) return;
            foreach (var brother in FindObjectsByType<NpcDialogue>(FindObjectsSortMode.None))
            {
                if (brother.gameObject.scene != player.gameObject.scene ||
                    !brother.displayName.StartsWith("Elder Brother ", StringComparison.Ordinal)) continue;
                if (int.TryParse(brother.displayName.Substring("Elder Brother ".Length), out int number) &&
                    number >= 1 && number <= ClothColors.Length)
                    brother.gameObject.AddComponent<ChapterOneBrotherLook>().Apply(brother, source, skins, number - 1);
            }
        }

        void Apply(NpcDialogue brother, Animator source, SkinnedMeshRenderer[] skins, int style)
        {
            var original = brother.GetComponent<Animator>();
            var activity = brother.GetComponent<NpcActivity>();
            if (!original || !activity || !original.runtimeAnimatorController) return;
            var previousRenderers = brother.GetComponentsInChildren<Renderer>(true);
            var visual = new GameObject("Parashurama mesh (brother variant)");
            visual.transform.SetParent(brother.transform, false);
            visual.transform.localScale = source.transform.lossyScale;
            var bones = new Dictionary<Transform, Transform> { [source.transform] = visual.transform };
            for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
            {
                var bone = source.GetBoneTransform((HumanBodyBones)i);
                if (bone) CopyPath(bone, source.transform, bones);
            }
            foreach (var skin in skins)
            {
                var node = CopyPath(skin.transform, source.transform, bones);
                if (!node) continue;
                var copy = node.gameObject.AddComponent<SkinnedMeshRenderer>();
                copy.sharedMesh = skin.sharedMesh;
                copy.rootBone = CopyPath(skin.rootBone, source.transform, bones);
                copy.bones = skin.bones.Select(bone => CopyPath(bone, source.transform, bones)).ToArray();
                copy.localBounds = skin.localBounds;
                copy.quality = skin.quality;
                copy.sharedMaterials = skin.name.IndexOf("Sash", StringComparison.OrdinalIgnoreCase) >= 0
                    ? skin.sharedMaterials.Select(material => Tint(material, ClothColors[style])).ToArray()
                    : skin.sharedMaterials;
            }
            var actor = visual.AddComponent<Animator>();
            actor.avatar = source.avatar;
            actor.runtimeAnimatorController = original.runtimeAnimatorController;
            actor.applyRootMotion = false;

            var accessoryMaterial = Tint(skins.SelectMany(skin => skin.sharedMaterials).FirstOrDefault(material =>
                material && material.HasProperty("_BaseColor")), Color.Lerp(ClothColors[style], new Color(.8f, .63f, .34f), .45f), true);
            if (accessoryMaterial)
            {
                var left = CopyPath(source.GetBoneTransform(HumanBodyBones.LeftHand), source.transform, bones);
                var right = CopyPath(source.GetBoneTransform(HumanBodyBones.RightHand), source.transform, bones);
                if (style != 1) AddCuff(left, accessoryMaterial, style == 2 ? .065f : .034f);
                if (style != 0) AddCuff(right, accessoryMaterial, style == 3 ? .075f : .034f);
            }
            var appearance = brother.GetComponent<NpcAppearance>();
            if (appearance) appearance.preserveCharacterMaterials = true;
            foreach (var renderer in previousRenderers) renderer.forceRenderingOff = true;
            activity.UseVisualAnimator(actor);
        }

        static Transform CopyPath(Transform original, Transform root, Dictionary<Transform, Transform> copies)
        {
            if (!original || !original.IsChildOf(root)) return null;
            if (copies.TryGetValue(original, out var existing)) return existing;
            var parent = CopyPath(original.parent, root, copies);
            if (!parent) return null;
            var copy = new GameObject(original.name).transform;
            copy.SetParent(parent, false);
            copy.SetLocalPositionAndRotation(original.localPosition, original.localRotation);
            copy.localScale = original.localScale;
            copies.Add(original, copy);
            return copy;
        }

        Material Tint(Material source, Color color, bool untextured = false)
        {
            if (!source) return null;
            var copy = new Material(source);
            if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", color);
            if (untextured && copy.HasProperty("_BaseMap")) copy.SetTexture("_BaseMap", Texture2D.whiteTexture);
            materials.Add(copy);
            return copy;
        }

        static void AddCuff(Transform hand, Material material, float width)
        {
            if (!hand || !hand.parent) return;
            var cuff = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cuff.name = "Brother’s wrist cuff";
            cuff.GetComponent<Collider>().enabled = false;
            cuff.GetComponent<Renderer>().sharedMaterial = material;
            var axis = (hand.position - hand.parent.position).normalized;
            if (axis.sqrMagnitude < .01f) axis = hand.up;
            cuff.transform.SetPositionAndRotation(hand.position - axis * .035f, Quaternion.FromToRotation(Vector3.up, axis));
            cuff.transform.localScale = new Vector3(.105f, width * .5f, .105f);
            cuff.transform.SetParent(hand, true);
        }

        void OnDestroy()
        {
            foreach (var material in materials) Destroy(material);
        }
    }
}
