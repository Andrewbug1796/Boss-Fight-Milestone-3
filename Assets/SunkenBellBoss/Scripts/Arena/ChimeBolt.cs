using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>Slow homing sound orb fired by Chime Bolts. Pillars block it.</summary>
    public class ChimeBolt : MonoBehaviour
    {
        public float speed = 7f;
        public float turnDegreesPerSecond = 55f;
        public float lifetime = 6f;
        public int damage = 1;          // hearts
        public float hitRadius = 0.9f;

        WardenBoss owner;
        Vector3 direction;
        float age;

        public static ChimeBolt Spawn(Vector3 position, Vector3 direction, WardenBoss owner)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ChimeBolt";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.6f;
            go.GetComponent<Renderer>().sharedMaterial = ProtoArt.Lit(new Color(0.3f, 0.9f, 1f), 3f);

            var bolt = go.AddComponent<ChimeBolt>();
            bolt.owner = owner;
            bolt.direction = direction.normalized;
            return bolt;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age > lifetime || !owner) { Destroy(gameObject); return; }

            var player = owner.Player;
            if (player)
            {
                Vector3 toPlayer = owner.PlayerChest - transform.position;
                direction = Vector3.RotateTowards(direction, toPlayer.normalized,
                    turnDegreesPerSecond * Mathf.Deg2Rad * Time.deltaTime, 0f);
            }

            Vector3 step = direction * speed * Time.deltaTime;

            // Pillars and walls stop the bolt.
            if (Physics.Raycast(transform.position, direction, out var hit, step.magnitude + 0.3f, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.GetComponentInParent<WardenBoss>()
                && !(player && hit.collider.transform.IsChildOf(player)))
            {
                Destroy(gameObject);
                return;
            }

            transform.position += step;

            if (player && Vector3.Distance(transform.position, owner.PlayerChest) < hitRadius)
            {
                owner.DamagePlayer(damage, direction * 4f);
                Destroy(gameObject);
            }
        }
    }
}
