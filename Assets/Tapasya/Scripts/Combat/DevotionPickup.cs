using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Combat
{
    public sealed class DevotionPickup : MonoBehaviour
    {
        const int DevotionPerOrb = 1;
        const float GoldenAngle = 2.399963f;

        CombatDevotion recipient;
        float born;
        Vector3 rest;
        public static void Drop(CombatDevotion player, Vector3 position, int reward)
        {
            if (reward <= 0) return;

            var material = Resources.Load<Material>("DevotionOrb");
            for (int i = 0; i < reward; i++)
            {
                float angle = i * GoldenAngle;
                float radius = .24f * Mathf.Sqrt(i);
                var offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                SpawnOrb(player, position + offset, material);
            }
        }

        static void SpawnOrb(CombatDevotion player, Vector3 position, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Devotion offering";
            SceneManager.MoveGameObjectToScene(go, player.gameObject.scene);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = position + Vector3.up * .6f;
            go.transform.localScale = Vector3.one * .72f;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pickup = go.AddComponent<DevotionPickup>();
            pickup.recipient = player;
            pickup.born = Time.time;
            pickup.rest = go.transform.position;
            Destroy(go, 30);
        }
        void Update()
        {
            if (!recipient) { Destroy(gameObject); return; }
            var health = recipient.GetComponent<CombatHealth>();
            if (!health || health.IsDead) return;
            Vector3 target = recipient.transform.position + Vector3.up;
            float distance = Vector3.Distance(target, transform.position);
            if (Time.time - born > .35f && distance < 7)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, 12 * Time.deltaTime);
                if (Vector3.Distance(target, transform.position) < .5f) { recipient.Add(DevotionPerOrb); Destroy(gameObject); }
            }
            else transform.position = rest + Vector3.up * Mathf.Sin((Time.time - born) * 3) * .15f;
        }
    }
}
