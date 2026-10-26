using UnityEngine;

// Прапорець чекпоінта: після дотику гравець відроджується тут після падіння в прірву.
// Потрібен Collider2D з Is Trigger.
public class CheckpointFlag : MonoBehaviour
{
    public Vector2 respawnOffset = new Vector2(0f, 0.5f);   // де саме з'явиться гравець відносно прапорця
    public SpriteRenderer sprite;
    public Color inactiveColor = Color.gray;
    public Color activeColor = Color.green;

    private bool activated;

    void Start()
    {
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null) sprite.color = inactiveColor;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (activated) return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        health.SetCheckpoint(transform.position + (Vector3)respawnOffset);
        activated = true;

        if (sprite != null) sprite.color = activeColor;
    }
}