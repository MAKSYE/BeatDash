using UnityEngine;

// Нескінченна підлога: Tiled-спрайт їде за камерою, а візерунок лишається нерухомим у світі,
// бо позиція прив'язується до кроку плитки (так само безшовно, як фон). Ширина підганяється під камеру
// і працює при зміні зуму (CameraZoom).
// Повісь на об'єкт зі SpriteRenderer. Колайдер землі краще тримати на ОКРЕМОМУ об'єкті.
[RequireComponent(typeof(SpriteRenderer))]
public class InfiniteGround : MonoBehaviour
{
    [Tooltip("Запас ширини з кожного боку екрана, у плитках")]
    public int extraTiles = 2;

    [Tooltip("Зсув візерунка у світових одиницях, якщо плитки землі мають збігатися з іншою сіткою")]
    public float tilePhase = 0f;

    [Tooltip("true = плитка повторюється лише по горизонталі (один ряд), тому вертикальний градієнт не дублюється. " +
             "Висота землі тоді = висота плитки × Scale Y")]
    public bool singleRow = true;

    private SpriteRenderer sr;
    private Camera cam;
    private float groundY;
    private float groundZ;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        cam = Camera.main;

        groundY = transform.position.y;
        groundZ = transform.position.z;

        // Tiled потребує Mesh Type = Full Rect у налаштуваннях спрайта
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || sr.sprite == null) return;

        float spriteW = sr.sprite.bounds.size.x;                    // ширина плитки в локальних одиницях
        float tileW = spriteW * Mathf.Abs(transform.lossyScale.x);  // ширина плитки у світових
        if (tileW < 0.001f) return;

        float viewW = cam.orthographicSize * 2f * cam.aspect;

        // парна кількість плиток: центр лежить на ґратці плиток, тому візерунок не стрибає при зміні ширини
        int tiles = Mathf.CeilToInt(viewW / tileW) + 2 * Mathf.Max(0, extraTiles);
        if (tiles % 2 != 0) tiles++;

        float height = singleRow ? sr.sprite.bounds.size.y : sr.size.y;
        sr.size = new Vector2(tiles * spriteW, height);

        float x = Mathf.Round((cam.transform.position.x - tilePhase) / tileW) * tileW + tilePhase;
        transform.position = new Vector3(x, groundY, groundZ);
    }
}
