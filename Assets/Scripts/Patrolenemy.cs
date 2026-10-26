using System.Collections;
using UnityEngine;

// Ворог-патрульний: ходить туди-сюди від стартової точки по осі X.
// Шкоду наносить DamageDealer (додай на цей же об'єкт).
public class PatrolEnemy : MonoBehaviour
{
    public float speed = 2f;
    public float leftDistance = 3f;     // як далеко йде вліво від старту
    public float rightDistance = 3f;    // як далеко йде вправо від старту
    public float waitAtEnds = 0.4f;     // пауза на краях
    public SpriteRenderer sprite;       // якщо порожньо, знайдеться сам (малюємо, що спрайт дивиться вправо)

    private float minX, maxX;
    private int dir = 1;
    private bool waiting;

    void Start()
    {
        minX = transform.position.x - leftDistance;
        maxX = transform.position.x + rightDistance;

        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
    }

    void Update()
    {
        if (waiting) return;

        Vector3 p = transform.position;
        p.x += dir * speed * Time.deltaTime;

        if (p.x >= maxX) { p.x = maxX; StartCoroutine(Turn(-1)); }
        else if (p.x <= minX) { p.x = minX; StartCoroutine(Turn(1)); }

        transform.position = p;
    }

    private IEnumerator Turn(int newDir)
    {
        waiting = true;
        yield return new WaitForSeconds(waitAtEnds);
        dir = newDir;
        if (sprite != null) sprite.flipX = dir < 0;
        waiting = false;
    }

    // Межі патрулювання видно в Scene
    void OnDrawGizmosSelected()
    {
        float cx = Application.isPlaying ? (minX + maxX) * 0.5f : transform.position.x;
        float y = transform.position.y;
        float l = Application.isPlaying ? minX : transform.position.x - leftDistance;
        float r = Application.isPlaying ? maxX : transform.position.x + rightDistance;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(l, y, 0f), new Vector3(r, y, 0f));
        Gizmos.DrawWireSphere(new Vector3(l, y, 0f), 0.15f);
        Gizmos.DrawWireSphere(new Vector3(r, y, 0f), 0.15f);
    }
}