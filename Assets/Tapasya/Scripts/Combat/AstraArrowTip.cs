using UnityEngine;
using UnityEngine.Rendering;

namespace Tapasya.Combat
{
    internal sealed class AstraArrowTip : MonoBehaviour
    {
        const string SerpentKey = "Nagapasha tip serpent";
        const string LightningKey = "Vajra tip electricity";

        internal static System.Collections.IEnumerable WarmArena(ArenaWarmup arena)
        {
            foreach (var step in arena.WarmPool(SerpentKey, 6, () => BuildTip(true))) yield return step;
            foreach (var step in arena.WarmPool(LightningKey, 6, () => BuildTip(false))) yield return step;
        }

        private static GameObject BuildTip(bool serpent)
        {
            var root = new GameObject(serpent ? SerpentKey : LightningKey);
            root.AddComponent<AstraArrowTip>().Build(serpent);
            return root;
        }

        internal static GameObject Create(Transform arrow, bool serpent)
        {
            var arena = ArenaWarmup.Current;
            var root = arena
                ? arena.Rent(serpent ? SerpentKey : LightningKey, Vector3.zero, Quaternion.identity)
                : BuildTip(serpent);
            if (!root) return null;
            root.transform.SetParent(GetAnchor(arrow), false);
            root.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            root.SetActive(true);
            return root;
        }

        internal static Transform GetAnchor(Transform arrow)
        {
            const string anchorName = "Astra Tip Anchor";
            var anchor = arrow.Find(anchorName);
            if (anchor) return anchor;

            anchor = new GameObject(anchorName).transform;
            anchor.SetParent(arrow, false);
            anchor.localPosition = Vector3.forward * ArrowProjectile.VisualHalfLength;
            return anchor;
        }

        private void Build(bool serpent)
        {
            Color color = serpent ? NagapashaCoils.Color : new Color(.55f, .65f, 1f);
            var illumination = gameObject.AddComponent<Light>();
            illumination.type = LightType.Point;
            illumination.shadows = LightShadows.None;
            illumination.color = color;
            illumination.range = serpent ? 1.25f : .85f;
            illumination.intensity = serpent ? 1.6f : .85f;
            var path = new Vector3[serpent ? 28 : 7];
            int strandCount = serpent ? 1 : 3;
            for (int strandIndex = 0; strandIndex < strandCount; strandIndex++)
            {
                var strand = new GameObject(serpent ? "Serpent body" : "Arc").AddComponent<LineRenderer>();
                strand.transform.SetParent(transform, false);
                strand.useWorldSpace = false;
                strand.sharedMaterial = serpent ? NagapashaCoils.Glow : MysticCastVfx.Material;
                strand.shadowCastingMode = ShadowCastingMode.Off;
                strand.receiveShadows = false;
                strand.numCapVertices = serpent ? 4 : 0;
                strand.positionCount = path.Length;
                strand.startColor = color;
                strand.endColor = serpent ? new Color(.85f, 1f, .6f) : Color.white;
                strand.widthCurve = serpent
                    ? new AnimationCurve(new Keyframe(0, .003f), new Keyframe(.25f, .022f),
                        new Keyframe(.78f, .027f), new Keyframe(.92f, .056f), new Keyframe(1, .024f))
                    : AnimationCurve.Linear(0, .015f, 1, .004f);
                for (int i = 0; i < path.Length; i++)
                {
                    float t = i / (path.Length - 1f);
                    float angle = serpent ? t * 9.5f : strandIndex * 2.094f + (i % 2 == 0 ? -.55f : .55f);
                    float radius = serpent ? Mathf.Lerp(.038f, .092f, t) : t * (.14f + .06f * Mathf.Sin(i * 2.7f));
                    float depth = serpent ? Mathf.Lerp(-.23f, .13f, t) : -.27f * t;
                    path[i] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, depth);
                }
                strand.SetPositions(path);
            }
        }
    }
}
