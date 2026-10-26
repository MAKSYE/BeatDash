using UnityEngine;

// Турель: стріляє снарядами з інтервалом, коли гравець у зоні досяжності.
public class Turret : MonoBehaviour
{
    public Projectile projectilePrefab;
    public Transform firePoint;            // звідки вилітає снаряд (якщо порожньо, сама турель)
    public float fireInterval = 2f;
    public float range = 10f;
    public float projectileSpeed = 6f;

    [Header("Приціл")]
    public bool aimAtPlayer = true;                       // true = цілиться в гравця
    public Vector2 fixedDirection = Vector2.left;         // якщо aimAtPlayer вимкнено

    private PlayerHealth player;
    private float nextFireTime;

    void Start()
    {
        player = FindAnyObjectByType<PlayerHealth>();
        nextFireTime = Time.time + fireInterval;
    }

    void Update()
    {
        if (player == null || player.IsDead || projectilePrefab == null) return;
        if (Time.time < nextFireTime) return;

        Vector3 origin = firePoint != null ? firePoint.position : transform.position;
        Vector2 toPlayer = (Vector2)player.transform.position - (Vector2)origin;
        if (toPlayer.magnitude > range) return;

        Vector2 dir = aimAtPlayer ? toPlayer.normalized : fixedDirection.normalized;

        Projectile p = Instantiate(projectilePrefab, origin, Quaternion.identity);
        p.Launch(dir, projectileSpeed);

        nextFireTime = Time.time + fireInterval;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, range);
    }
}