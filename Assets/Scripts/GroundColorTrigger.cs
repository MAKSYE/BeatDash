using UnityEngine;

// Тригер кольору ЗЕМЛІ (окремо від фону). Працює через BackgroundCycle.
// Постав на сцену порожній об'єкт зі смугою-колайдером (Is Trigger) поперек рівня:
// коли гравець її перетинає, земля плавно змінює колір.
[RequireComponent(typeof(BoxCollider2D))]
public class GroundColorTrigger : MonoBehaviour
{
    public Color targetColor = new Color(0.12f, 0.08f, 0.25f, 1f);
    public float fadeTime = 1f;

    [Tooltip("true = земля знову залежить від кольору фону (Target Color ігнорується)")]
    public bool followBackground = false;

    [Tooltip("Спрацьовує лише один раз")]
    public bool oneShot = true;

    private bool used;

    // при додаванні компонента робить колайдер тригером заввишки 40
    void Reset()
    {
        BoxCollider2D c = GetComponent<BoxCollider2D>();
        c.isTrigger = true;
        c.size = new Vector2(1f, 40f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (used && oneShot) return;
        if (!other.CompareTag("Player")) return;

        BackgroundCycle bg = FindAnyObjectByType<BackgroundCycle>();
        if (bg == null) return;

        if (followBackground) bg.SetGroundFollowBackground();
        else bg.TransitionGroundTo(targetColor, fadeTime);

        if (oneShot) used = true;
    }

    // у Scene view смуга зафарбована кольором, який вона задає
    void OnDrawGizmos()
    {
        BoxCollider2D c = GetComponent<BoxCollider2D>();
        if (c == null) return;

        Color col = followBackground ? Color.gray : targetColor;
        col.a = 0.35f;
        Gizmos.color = col;
        Gizmos.DrawCube(c.bounds.center, c.bounds.size);
    }
}
