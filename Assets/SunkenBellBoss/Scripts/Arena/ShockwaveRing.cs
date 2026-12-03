using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// Low expanding ring from Toll Shockwave. Hits the player if they are on the ground where the ring
    /// passes. Jumping over it (or dodging through it with i-frames) avoids it.
    /// </summary>
    public class ShockwaveRing : MonoBehaviour
    {
        public float speed = 9f;
        public float maxRadius = 24f;
        public float thickness = 0.6f;
        public float clearHeight = 0.6f;
        public int damage = 1;          // hearts

        WardenBoss owner;
        LineRenderer line;
        Vector3 center;
        float radius = 0.5f;
        bool hasHit;

        public static ShockwaveRing Spawn(Vector3 center, WardenBoss owner)
        {
            var lr = Telegraph.Circle(center, 0.5f, new Color(1f, 0.55f, 0.15f), 0.6f);
            lr.gameObject.name = "ShockwaveRing";
            var ring = lr.gameObject.AddComponent<ShockwaveRing>();
            ring.owner = owner;
            ring.line = lr;
            ring.center = center;
            return ring;
        }

        void Update()
        {
            radius += speed * Time.deltaTime;
            Telegraph.SetCircle(line, center, radius);

            var player = owner ? owner.Player : null;
            if (!hasHit && player)
            {
                Vector3 flat = player.position - center;
                float height = owner.PlayerFeetY - center.y; // feet above the floor = jumped
                flat.y = 0f;
                if (Mathf.Abs(flat.magnitude - radius) < thickness && height < clearHeight)
                {
                    hasHit = true;
                    owner.DamagePlayer(damage, flat.normalized * 8f + Vector3.up * 4f);
                }
            }

            if (radius >= maxRadius) Destroy(gameObject);
        }
    }
}
