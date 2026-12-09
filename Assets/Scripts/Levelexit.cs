using System.Collections;
using TMPro;
using UnityEngine;

// Вихід із рівня: відкривається, коли зібрано потрібну кількість кристалів (GameManager.gemsRequired).
// Потрібен Collider2D з Is Trigger.
// Ворота самі змінюють вигляд: закриті (ґрати), поки кристалів не вистачає, і відкриті, коли їх зібрано.
public class LevelExit : MonoBehaviour
{
    [Header("Підказка")]
    public TMP_Text hintText;          // необов'язково: підказка, якщо кристалів не вистачає
    public float hintTime = 2f;

    [Header("Вигляд воріт")]
    public SpriteRenderer sprite;      // порожньо = знайдеться сам
    public Sprite lockedSprite;        // закриті ворота (exit_locked). Порожньо = вигляд не міняється
    public Sprite openSprite;          // відкриті ворота (exit_open)
    public GameObject openOnly;        // необов'язково: що вмикається лише у відкритих воротах (наприклад, Light 2D)
    public GameObject openEffect;      // необов'язково: ефект, що з'являється в момент відкриття
    public AudioClip openSound;        // необов'язково: звук відкриття
    public float popScale = 1.08f;     // невеликий "стрибок" розміру при відкритті (1 = без нього)

    private float hideHintAt;
    private bool finished;
    private int state = -1;            // -1 = ще не визначено, 0 = закриті, 1 = відкриті
    private Vector3 baseScale;

    void Start()
    {
        if (hintText != null) hintText.gameObject.SetActive(false);
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        baseScale = transform.localScale;

        RefreshState(false);
    }

    void Update()
    {
        if (hintText != null && hintText.gameObject.activeSelf && Time.time > hideHintAt)
            hintText.gameObject.SetActive(false);

        RefreshState(true);
    }

    // міняє вигляд воріт, коли кристалів стало достатньо (animate = звук, ефект і "стрибок")
    private void RefreshState(bool animate)
    {
        GameManager gm = GameManager.instance;
        if (gm == null) return;

        int newState = gm.HasEnoughGems ? 1 : 0;
        if (newState == state) return;

        bool justOpened = animate && state == 0 && newState == 1;
        state = newState;

        if (sprite != null)
        {
            Sprite s = state == 1 ? openSprite : lockedSprite;
            if (s != null) sprite.sprite = s;
        }
        if (openOnly != null) openOnly.SetActive(state == 1);

        if (justOpened)
        {
            if (openSound != null) AudioSource.PlayClipAtPoint(openSound, transform.position, GameAudio.SfxGain);
            if (openEffect != null) Instantiate(openEffect, transform.position, Quaternion.identity);
            if (popScale > 1f) StartCoroutine(Pop());
        }
    }

    private IEnumerator Pop()
    {
        float t = 0f;
        const float duration = 0.25f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);   // 0 → 1 → 0
            transform.localScale = baseScale * (1f + (popScale - 1f) * k);
            yield return null;
        }
        transform.localScale = baseScale;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (finished) return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null || health.IsDead) return;

        GameManager gm = GameManager.instance;
        if (gm == null) return;

        if (!gm.HasEnoughGems)
        {
            if (hintText != null)
            {
                hintText.text = "Need gems ";
                hintText.gameObject.SetActive(true);
                hideHintAt = Time.time + hintTime;
            }
            return;
        }

        finished = true;

        PlatformerController controller = health.GetComponent<PlatformerController>();
        if (controller != null) controller.Stop();

        gm.ShowLevelComplete();
    }
}
