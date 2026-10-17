using UnityEngine;

// Портал перемикання режиму: куб <-> корабель
public class ModePortal : MonoBehaviour
{
    public PlayerMode targetMode = PlayerMode.Ship;

    void Reset()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c != null) c.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null) player.SetMode(targetMode);
    }
}