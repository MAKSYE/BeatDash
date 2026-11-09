using System.Collections;
using UnityEngine;

// Платформа, що руйнується: гравець стає зверху, вона трясеться, зникає, а потім з'являється знову.
// Потрібен звичайний колайдер (шар Ground). Rigidbody2D не обов'язковий.
public class CrumblingPlatform : MonoBehaviour
{
    [Header("Час")]
    public float crumbleDelay = 0.6f;      // скільки тримається після того, як гравець став
    public float respawnTime = 3f;         // через скільки з'являється знову (0 = не з'являється)

    [Header("Візуал")]
    public Transform visual;               // що трясеться (дочірній спрайт). Порожньо = тільки блимає
    public SpriteRenderer sprite;          // порожньо = знайдеться само
    public float shakeAmount = 0.06f;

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

    void OnCollisionEnter2D(Collision2D c)
    {
        if (triggered) return;
        if (c.collider.GetComponentInParent<PlayerHealth>() == null) return;

        // гравець має стояти зверху
        if (c.collider.bounds.min.y < myCollider.bounds.max.y - 0.15f) return;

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
}
