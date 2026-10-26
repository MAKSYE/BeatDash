using UnityEngine;

// Вішається на будь-що, що б'є гравця при дотику: ворога, пилу, шипи.
// Потрібен Collider2D (Is Trigger або звичайний). Для надійності ворогу додай Rigidbody2D (Kinematic).
public class DamageDealer : MonoBehaviour
{
    public int damage = 1;
    public bool instantKill = false;   // вбиває одразу, ігноруючи здоров'я

    void OnTriggerEnter2D(Collider2D other) { TryDamage(other); }
    void OnTriggerStay2D(Collider2D other) { TryDamage(other); }
    void OnCollisionEnter2D(Collision2D c) { TryDamage(c.collider); }
    void OnCollisionStay2D(Collision2D c) { TryDamage(c.collider); }

    private void TryDamage(Collider2D other)
    {
        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        if (instantKill) health.Kill();
        else health.TakeDamage(damage, transform.position);
    }
}