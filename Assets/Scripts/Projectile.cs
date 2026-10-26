using UnityEngine;

// Снаряд турелі. Префаб: спрайт + Collider2D (Is Trigger) + цей скрипт (Rigidbody2D додасться сам).
[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    public int damage = 1;
    public float lifetime = 5f;
    public LayerMask obstacleMask;   // у що снаряд врізається і зникає (шар Ground)

    private Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
    }

    public void Launch(Vector2 direction, float speed)
    {
        rb.linearVelocity = direction.normalized * speed;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        Destroy(gameObject, lifetime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health != null)
        {
            health.TakeDamage(damage, transform.position);
            Destroy(gameObject);
            return;
        }

        if (((1 << other.gameObject.layer) & obstacleMask.value) != 0)
        {
            Destroy(gameObject);
        }
    }
}