using UnityEngine;

public class JumpPad : MonoBehaviour
{
    // Для жовтого пада зазвичай підходить значення в районі 20 - 28
    [SerializeField] private float bounceVelocity = 24f; 

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            Rigidbody2D rb = collision.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                // Зберігаємо горизонтальну швидкість, а вертикальну миттєво ставимо на bounceVelocity
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, bounceVelocity);
            }
        }
    }
}