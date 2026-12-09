using UnityEngine;

// Турель: стріляє снарядами з інтервалом, коли гравець у зоні досяжності І турель його бачить
// (між ними немає стіни чи землі). Якщо гравець сховався за стіну, турель не стріляє.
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

    [Header("Зір")]
    public bool requireLineOfSight = true;                // true = не стріляє, якщо гравця закриває стіна
    public LayerMask obstacleMask;                        // що закриває зір (шар Ground). Порожньо = візьметься Ground
    public float reactionTime = 0.3f;                     // пауза перед пострілом, коли гравець знову з'явився на виду

    [Header("Звук")]
    public AudioClip shootSound;                          // звук пострілу
    [Range(0f, 1f)] public float shootVolume = 0.8f;

    [Header("Візуал")]
    public bool autoFlip = true;                         // розвертає спрайт у бік пострілу (спрайт малюємо повернутим вправо)
    public SpriteRenderer sprite;                         // порожньо = знайдеться сам

    private PlayerHealth player;
    private float nextFireTime;
    private float firePointX;

    void Start()
    {
        player = FindAnyObjectByType<PlayerHealth>();
        nextFireTime = Time.time + fireInterval;

        if (obstacleMask.value == 0) obstacleMask = LayerMask.GetMask("Ground");
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        if (firePoint != null) firePointX = Mathf.Abs(firePoint.localPosition.x);
    }

    void Update()
    {
        if (player == null || player.IsDead || projectilePrefab == null) return;

        Vector3 origin = firePoint != null ? firePoint.position : transform.position;
        Vector2 toPlayer = (Vector2)player.transform.position - (Vector2)origin;
        bool inRange = toPlayer.magnitude <= range;

        // розворот у бік пострілу
        if (autoFlip)
        {
            if (!aimAtPlayer) Face(fixedDirection.x);
            else if (inRange) Face(toPlayer.x);
        }

        // бачить гравця: у зоні досяжності й нічого не стоїть на лінії між ними
        bool canSee = inRange;
        if (canSee && requireLineOfSight && Physics2D.Linecast(origin, player.transform.position, obstacleMask))
            canSee = false;

        if (!canSee)
        {
            // коли гравець знову з'явиться на виду, постріл не прилетить миттєво
            nextFireTime = Mathf.Max(nextFireTime, Time.time + reactionTime);
            return;
        }

        if (Time.time < nextFireTime) return;

        Vector2 dir = aimAtPlayer ? toPlayer.normalized : fixedDirection.normalized;

        Projectile p = Instantiate(projectilePrefab, origin, Quaternion.identity);
        p.Launch(dir, projectileSpeed);

        if (shootSound != null)
            AudioSource.PlayClipAtPoint(shootSound, origin, shootVolume * GameAudio.SfxGain);

        nextFireTime = Time.time + fireInterval;
    }

    private void Face(float x)
    {
        if (Mathf.Abs(x) < 0.01f) return;

        bool left = x < 0f;
        if (sprite != null) sprite.flipX = left;

        // точка пострілу переходить на бік дула
        if (firePoint != null)
        {
            Vector3 lp = firePoint.localPosition;
            lp.x = left ? -firePointX : firePointX;
            firePoint.localPosition = lp;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
