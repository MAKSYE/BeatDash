using UnityEngine;

// Рухома платформа: їздить між стартовою точкою й точкою "старт + Move Offset".
// Потрібен Rigidbody2D (Body Type: Kinematic, Interpolate) і звичайний колайдер на шарі Ground.
// Гравець (PlatformerController) читає Velocity й їде разом із платформою.
[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour
{
    [Header("Рух")]
    public Vector2 moveOffset = new Vector2(4f, 0f);   // куди їде від стартової точки (X вбік, Y вгору)
    public float speed = 2f;                           // орієнтовна швидкість, одиниць за секунду
    public float waitAtEnds = 0.5f;                    // пауза на краях
    public float startDelay = 0f;                      // затримка на старті (щоб кілька платформ їхали не синхронно)
    public bool smooth = true;                         // плавний розгін і гальмування на краях

    // Швидкість платформи за останній фізичний крок
    public Vector2 Velocity { get; private set; }

    private Rigidbody2D rb;
    private Vector2 startPos;
    private float t;            // 0 = старт, 1 = кінець
    private int dirSign = 1;
    private float waitTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        startPos = rb.position;
        waitTimer = startDelay;
    }

    void FixedUpdate()
    {
        float length = moveOffset.magnitude;
        if (length < 0.01f)
        {
            Velocity = Vector2.zero;
            return;
        }

        if (waitTimer > 0f)
        {
            waitTimer -= Time.fixedDeltaTime;
            Velocity = Vector2.zero;
            return;
        }

        t += dirSign * (speed / length) * Time.fixedDeltaTime;

        if (t >= 1f) { t = 1f; dirSign = -1; waitTimer = waitAtEnds; }
        else if (t <= 0f) { t = 0f; dirSign = 1; waitTimer = waitAtEnds; }

        float k = smooth ? Mathf.SmoothStep(0f, 1f, t) : t;
        Vector2 target = startPos + moveOffset * k;

        Velocity = (target - rb.position) / Time.fixedDeltaTime;
        rb.MovePosition(target);
    }

    // Маршрут видно в Scene
    void OnDrawGizmos()
    {
        Vector2 a = Application.isPlaying ? startPos : (Vector2)transform.position;
        Vector2 b = a + moveOffset;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(a, b);
        Gizmos.DrawWireSphere(a, 0.15f);
        Gizmos.DrawWireSphere(b, 0.15f);
    }
}