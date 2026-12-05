using UnityEngine;
using UnityEngine.Rendering;

namespace Tapasya.Combat
{
    // One reusable emitter per player; bursts only occur on confirmed weapon contact.
    public sealed class BlockImpactEffects : MonoBehaviour
    {
        public Material sparkMaterial;
        private ParticleSystem sparks;
        private Material material;
        public int BurstCount { get; private set; }
        public Vector3 LastContact { get; private set; }
        private void Awake()
        {
            var root = new GameObject("Block Weapon Sparks");
            root.transform.SetParent(transform, false);
            sparks = root.AddComponent<ParticleSystem>(); sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.playOnAwake = false; main.loop = false; main.duration = .3f;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 64;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.10f, .24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(.025f, .06f);
            main.gravityModifier = .6f;
            var emission = sparks.emission; emission.enabled = false;
            var shape = sparks.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 65; shape.radius = .025f;
            var color = sparks.colorOverLifetime; color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(new Color(1, .95f, .65f), 0), new GradientColorKey(new Color(1, .38f, .06f), 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            color.color = gradient;
            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch; renderer.lengthScale = 2; renderer.velocityScale = .04f;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            var source = sparkMaterial ? sparkMaterial : Resources.Load<Material>("BlockSparks");
            var shader = source ? source.shader : Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (!shader) shader = Shader.Find("Particles/Standard Unlit");
            if (shader)
            {
                material = source ? new Material(source) : new Material(shader);
                material.name = "Runtime Block Sparks";
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Surface", 1); material.SetFloat("_Blend", 1);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.One);
                material.SetFloat("_ZWrite", 0);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = 3000;
                renderer.sharedMaterial = material;
            }
        }
        public void Emit(Vector3 attackerOrigin, bool parried)
        {
            if (!sparks) return;
            var hitbox = GetComponent<WeaponHitbox>();
            LastContact = hitbox ? hitbox.WorldCenter : transform.position + transform.forward * .5f + Vector3.up;
            var outward = LastContact - attackerOrigin; outward.y += .3f;
            sparks.transform.SetPositionAndRotation(LastContact, Quaternion.LookRotation(outward.sqrMagnitude > .001f ? outward.normalized : transform.forward));
            var main = sparks.main; main.startColor = parried ? new Color(1, .95f, .65f) : new Color(1, .7f, .25f);
            sparks.Play(); sparks.Emit(parried ? 22 : 14); BurstCount++;
        }
        private void OnDisable() { if (sparks) sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
        private void OnDestroy() { if (material) Destroy(material); }
    }
}
