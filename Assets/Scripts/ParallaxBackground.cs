using UnityEngine;

// Фон платформера з паралаксом: повільно їде за камерою, тому створює відчуття глибини.
// Сам підганяє розмір під висоту камери й нескінченно повторює картинку вбік
// (кожна друга копія віддзеркалена, тому шва між копіями не видно).
//
// Як підключити: порожній об'єкт зі SpriteRenderer (спрайт фону) і цим скриптом. Положення X/Y не важливе.
// Z став 10 (позаду всього), Sorting Layer = Background (або Order in Layer = -100). Pivot спрайта = Center.
[DefaultExecutionOrder(100)]   // після камери, щоб фон не здригався
[RequireComponent(typeof(SpriteRenderer))]
public class ParallaxBackground : MonoBehaviour
{
    public Camera cam;                                    // порожньо = Main Camera
    [Range(0f, 1f)] public float parallaxX = 0.3f;        // 0 = стоїть у світі, 1 = приклеєний до екрана
    [Range(0f, 1f)] public float parallaxY = 0.8f;        // по вертикалі зазвичай ближче до 1
    public float heightMultiplier = 1.3f;                 // висота фону відносно екрана (запас, щоб краї не з'являлись)
    public bool mirrorTiles = true;                       // віддзеркалювати кожну другу копію
    public Vector2 offset;                                // зсув фону відносно камери

    private SpriteRenderer[] tiles = new SpriteRenderer[3];
    private float tileWidth;
    private float zPos;
    private Vector2 camStart, originStart;

    void Start()
    {
        if (cam == null) cam = Camera.main;
        SpriteRenderer template = GetComponent<SpriteRenderer>();

        if (cam == null || template.sprite == null)
        {
            Debug.LogError("ParallaxBackground: потрібні камера й спрайт на цьому об'єкті.");
            enabled = false;
            return;
        }

        // підганяємо розмір: висота фону = висота камери × запас
        float spriteH = template.sprite.bounds.size.y;
        float scale = cam.orthographicSize * 2f * heightMultiplier / spriteH;
        transform.localScale = new Vector3(scale, scale, 1f);
        tileWidth = template.sprite.bounds.size.x * scale;

        zPos = transform.position.z;
        camStart = cam.transform.position;
        originStart = camStart + offset;

        // три копії: центральна й дві сусідні
        tiles[0] = template;
        for (int i = 1; i < tiles.Length; i++)
        {
            GameObject go = new GameObject("BG_Tile_" + i);
            go.transform.SetParent(transform.parent, false);
            go.transform.localScale = transform.localScale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = template.sprite;
            sr.color = template.color;
            sr.sharedMaterial = template.sharedMaterial;
            sr.sortingLayerID = template.sortingLayerID;
            sr.sortingOrder = template.sortingOrder;
            tiles[i] = sr;
        }
    }

    void LateUpdate()
    {
        Vector2 c = cam.transform.position;

        // де зараз "центр" фону (рухається повільніше за камеру)
        float ox = originStart.x + (c.x - camStart.x) * parallaxX;
        float oy = originStart.y + (c.y - camStart.y) * parallaxY;

        // яка копія зараз точно навпроти камери
        int k = Mathf.RoundToInt((c.x - ox) / tileWidth);

        for (int i = 0; i < tiles.Length; i++)
        {
            int idx = k - 1 + i;
            tiles[i].transform.position = new Vector3(ox + idx * tileWidth, oy, zPos);
            tiles[i].flipX = mirrorTiles && (idx & 1) != 0;
        }
    }
}
