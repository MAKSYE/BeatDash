using System.Collections;
using UnityEngine;

// Платформа, що руйнується: гравець стає зверху, вона трясеться, зникає, а потім з'являється знову.
// Потрібен звичайний колайдер (шар Ground). Rigidbody2D не обов'язковий.
//
// Спрацьовує двома незалежними способами:
//  1) події зіткнення (Enter/Stay);
//  2) опитування: щокадру перевіряє, чи гравець стоїть прямо на верхній поверхні
//     (так само, як сам гравець визначає "я на землі"). Це не залежить від подій зіткнення.
public class CrumblingPlatform : MonoBehaviour
{
    [Header("Час")]
    public float crumbleDelay = 0.6f;      // скільки тримається після того, як гравець став
    public float respawnTime = 3f;         // через скільки з'являється знову (0 = не з'являється)

    [Header("Візуал")]
    public Transform visual;               // що трясеться (дочірній спрайт). Порожньо = тільки блимає
    public SpriteRenderer sprite;          // порожньо = знайдеться само
    public float shakeAmount = 0.06f;

    [Header("Debug")]
    public bool debugLog = false;          // пише в Console, що саме спрацювало

    private Collider2D myCollider;
    private Vector3 visualStart;
    private bool triggered;

    void Awake()
    {
        myCollider = GetComponent<Collider2D>();
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        if (visual != null && visual != transform) visualStart = visual.localPosition;
        else visual = null;   // трясти сам об'єкт із колайдером не варто
    }

    // ---------- спосіб 1: події зіткнення ----------
    void OnCollisionEnter2D(Collision2D c) { OnContact(c, "Enter"); }
    void OnCollisionStay2D(Collision2D c) { OnContact(c, "Stay"); }

    private void OnContact(Collision2D c, string source)
    {
        if (debugLog && !triggered)
            Debug.Log("[Crumble] " + name + " " + source + " з " + c.collider.name, this);

        if (triggered) return;
        if (c.collider.GetComponentInParent<PlayerHealth>() == null) return;

        Bounds player = c.collider.bounds;
        Bounds me = myCollider.bounds;
        if (player.center.y <= me.center.y) return;   // гравець має бути над платформою

        bool verticalContact = false;
        for (int i = 0; i < c.contactCount; i++)
        {
            if (Mathf.Abs(c.GetContact(i).normal.y) > 0.5f) { verticalContact = true; break; }
        }

        if (verticalContact || player.min.y >= me.center.y)
            Begin("зіткнення " + source);
    }

    // ---------- спосіб 2: опитування ----------
    void FixedUpdate()
    {
        if (triggered || myCollider == null || !myCollider.enabled) return;

        Bounds me = myCollider.bounds;

        // тонкий прямокутник просто над верхньою поверхнею (трохи заходить усередину)
        Vector2 center = new Vector2(me.center.x, me.max.y + 0.055f);
        Vector2 size = new Vector2(me.size.x * 0.98f, 0.15f);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f);
        foreach (Collider2D h in hits)
        {
            if (h.isTrigger) continue;
            if (h.GetComponentInParent<PlayerHealth>() == null) continue;

            // ноги гравця мають бути вище середини платформи
            if (h.bounds.min.y >= me.center.y)
            {
                Begin("гравець стоїть зверху (опитування)");
                return;
            }
        }
    }

    private void Begin(string reason)
    {
        if (triggered) return;
        if (debugLog) Debug.Log("[Crumble] " + name + " СПРАЦЮВАЛА: " + reason, this);
        StartCoroutine(CrumbleRoutine());
    }

    private IEnumerator CrumbleRoutine()
    {
        triggered = true;

        float t = 0f;
        while (t < crumbleDelay)
        {
            t += Time.deltaTime;

            if (visual != null)
                visual.localPosition = visualStart + (Vector3)(Random.insideUnitCircle * shakeAmount);
            if (sprite != null)
                sprite.color = new Color(sprite.color.r, sprite.color.g, sprite.color.b, Mathf.PingPong(t * 12f, 1f) > 0.5f ? 1f : 0.6f);

            yield return null;
        }

        if (visual != null) visual.localPosition = visualStart;
        SetActive(false);

        if (respawnTime <= 0f) yield break;

        yield return new WaitForSeconds(respawnTime);
        SetActive(true);
        triggered = false;
    }

    private void SetActive(bool on)
    {
        if (myCollider != null) myCollider.enabled = on;
        if (sprite != null)
        {
            Color c = sprite.color;
            c.a = 1f;
            sprite.color = c;
            sprite.enabled = on;
        }
    }

    // Зона перевірки видна в Scene, коли платформу виділено
    void OnDrawGizmosSelected()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return;

        Bounds b = col.bounds;
        Gizmos.color = new Color(1f, 0.6f, 0f, 0.8f);
        Gizmos.DrawWireCube(new Vector3(b.center.x, b.max.y + 0.055f, 0f), new Vector3(b.size.x * 0.98f, 0.15f, 0f));
    }
}
