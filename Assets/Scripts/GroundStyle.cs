using UnityEngine;

// Оформлення підлоги як у GD: градієнт, що темніє донизу, яскрава лінія на краю та м'яке світіння над нею.
// Повісь на порожній об'єкт (наприклад "GroundStyle"). Усі спрайти створюються самі й їдуть за камерою.
public class GroundStyle : MonoBehaviour
{
    [Header("Де верх землі")]
    public Collider2D groundReference;     // перетягни сюди LevelGround; верх береться з його bounds
    public float groundTopY = -2.78f;      // запасний варіант, якщо groundReference не задано
    public float depth = 12f;              // на яку глибину малювати градієнт

    [Header("Градієнт (темніє донизу)")]
    public Color gradientColor = Color.black;
    [Range(0f, 1f)] public float gradientTopAlpha = 0.05f;
    [Range(0f, 1f)] public float gradientBottomAlpha = 0.85f;

    [Header("Лінія та світіння")]
    public bool showLine = true;
    public Color lineColor = Color.white;
    public float lineThickness = 0.06f;
    public float glowHeight = 0.6f;
    [Range(0f, 1f)] public float glowAlpha = 0.35f;

    [Header("Порядок малювання")]
    // Tilemap землі став на Order in Layer нижче цього (наприклад -2), а гравець має 1
    public int gradientOrder = 0;
    public int lineOrder = 0;

    private Camera cam;
    private SpriteRenderer gradient, glow, line;
    private float topY;

    void Start()
    {
        cam = Camera.main;

        topY = groundReference != null ? groundReference.bounds.max.y : groundTopY;

        gradient = CreateLayer("GroundGradient",
            MakeVerticalSprite(Alpha(gradientColor, gradientTopAlpha), Alpha(gradientColor, gradientBottomAlpha), new Vector2(0.5f, 1f)),
            gradientOrder, 0.2f);

        if (showLine)
        {
            glow = CreateLayer("GroundGlow",
                MakeVerticalSprite(Alpha(lineColor, 0f), Alpha(lineColor, glowAlpha), new Vector2(0.5f, 0f)),
                lineOrder, 0.1f);

            line = CreateLayer("GroundLine", MakeSolidSprite(), lineOrder, 0.1f);
            line.color = lineColor;
        }
    }

    void LateUpdate()
    {
        if (cam == null) return;

        float w = cam.orthographicSize * 2f * cam.aspect + 6f;
        float x = cam.transform.position.x;

        Place(gradient, x, topY, w, depth);
        if (glow != null) Place(glow, x, topY, w, glowHeight);
        if (line != null) Place(line, x, topY, w, lineThickness);
    }

    // ---------- допоміжні методи ----------

    private SpriteRenderer CreateLayer(string name, Sprite sprite, int order, float z)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        go.transform.position = new Vector3(0f, 0f, z);
        return sr;
    }

    private void Place(SpriteRenderer sr, float x, float y, float width, float height)
    {
        Vector2 size = sr.sprite.bounds.size;
        sr.transform.position = new Vector3(x, y, sr.transform.position.z);
        sr.transform.localScale = new Vector3(width / size.x, height / size.y, 1f);
    }

    private static Color Alpha(Color c, float a)
    {
        c.a = a;
        return c;
    }

    // Вертикальний градієнт: top — колір угорі, bottom — колір унизу
    private static Sprite MakeVerticalSprite(Color top, Color bottom, Vector2 pivot)
    {
        const int h = 64;
        Texture2D tex = new Texture2D(1, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < h; y++)
        {
            float t = y / (float)(h - 1);          // y = 0 — низ текстури
            tex.SetPixel(0, y, Color.Lerp(bottom, top, t));
        }
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, 1, h), pivot, h);
    }

    private static Sprite MakeSolidSprite()
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }
}