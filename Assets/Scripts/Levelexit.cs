using TMPro;
using UnityEngine;

// Вихід із рівня: відкривається, коли зібрано потрібну кількість кристалів (GameManager.gemsRequired).
// Потрібен Collider2D з Is Trigger.
public class LevelExit : MonoBehaviour
{
    public TMP_Text hintText;          // необов'язково: підказка, якщо кристалів не вистачає
    public float hintTime = 2f;

    private float hideHintAt;
    private bool finished;

    void Start()
    {
        if (hintText != null) hintText.gameObject.SetActive(false);
    }

    void Update()
    {
        if (hintText != null && hintText.gameObject.activeSelf && Time.time > hideHintAt)
            hintText.gameObject.SetActive(false);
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
                hintText.text = "Потрібно кристалів: " + gm.GemsCollected + "/" + gm.gemsRequired;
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