using UnityEngine;

public class GravityPortal : MonoBehaviour
{
    public enum Mode { Normal, Reversed }
    public Mode mode = Mode.Reversed;

    void Reset()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c != null) c.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null) player.SetGravity(mode == Mode.Reversed ? -1 : 1);
    }
}