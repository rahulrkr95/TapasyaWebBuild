using UnityEngine;
namespace Tapasya.Combat
{
    public sealed class JumpPlatform : MonoBehaviour
    {
        float age;
        static Material material;
        public static void Spawn(Vector3 feet)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Temporary jump platform";
            var collider = go.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
            MysticCastVfx.Burst(feet, Vector3.up, .85f, .5f);
            MysticCastVfx.Burst(feet + Vector3.up * .03f, Vector3.up, .5f, .35f);
            go.transform.position = feet - Vector3.up * .08f;
            go.transform.localScale = new Vector3(1.25f, .07f, 1.25f);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.color = new Color(.15f, .6f, 1);
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", new Color(.1f, .5f, 1) * 2);
            }
            go.GetComponent<Renderer>().sharedMaterial = material;
            go.AddComponent<JumpPlatform>();
        }
        void Update()
        {
            age += Time.deltaTime;
            if (age > .3f) { transform.localScale *= Mathf.Exp(-7 * Time.deltaTime); transform.position += Vector3.down * Time.deltaTime; }
            if (age > .85f) Destroy(gameObject);
        }
    }
}
