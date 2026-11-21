using UnityEngine;

public class GravityPortal : MonoBehaviour
{
    public enum Mode { Normal, Reversed }
    public Mode mode = Mode.Reversed;

    [Tooltip("Поштовх при проходженні порталу (0 = без поштовху, як було раніше). Іде в бік старої землі, далі гравітація несе до нової (як у зеленого орба). Для порівняння: жовтий орб ≈ 20")]
    public float launchForce = 0f;

    [Tooltip("Писати в Console, коли портал спрацьовує (для налагодження)")]
    public bool debugLog = false;

    void Reset()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c != null) c.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // GetComponentInParent, щоб працювало з будь-яким колайдером гравця (тригер чи solid) і не спрацьовувало двічі
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        int target = mode == Mode.Reversed ? -1 : 1;
        if (player.GravityDir == target)
        {
            if (debugLog) Debug.Log("[GravityPortal] " + name + ": гравітація вже " + target + ", нічого не міняю", this);
            return;   // уже такий напрямок (другий колайдер гравця)
        }

        if (debugLog) Debug.Log("[GravityPortal] " + name + ": міняю гравітацію " + player.GravityDir + " -> " + target, this);

        player.SetGravity(target);

        if (launchForce > 0.01f)
        {
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, player.GravityDir * launchForce);
        }
    }
}
