using UnityEngine;
using UnityEngine.Tilemaps;

// Фон як у GD: колір плавно переливається, змінюється тригерами (ColorTrigger),
// а візерунок їде повільніше за камеру (паралакс).
//
// Візерунок готується АВТОМАТИЧНО:
//  - картинка робиться безшовною (дзеркальні копії), тож на стику плиток немає стрибка;
//  - режим Tiled, Scale і Size виставляються самі під розмір камери;
//  - ширина плитки для паралакса береться з самої картинки.
// Повісь на порожній об'єкт "Background". Масштабувати спрайти руками не треба.
public class BackgroundCycle : MonoBehaviour
{
    [Header("Колір")]
    public bool cycleOnStart = true;               // true = фон переливається з початку; false = стоїть на Start Hue, поки не спрацює тригер
    public float hueSpeed = 0.02f;                 // оборотів кольорового кола за секунду
    [Range(0f, 1f)] public float startHue = 0.6f;  // з якого відтінку починаємо (0.6 = синій)
    [Range(0f, 1f)] public float saturation = 0.6f;
    [Range(0f, 1f)] public float brightness = 0.55f;

    [Header("Що фарбуємо")]
    public SpriteRenderer backgroundSprite;        // однотонний білий спрайт (Square) позаду всього
    public SpriteRenderer patternOverlay;          // картинка-візерунок поверх фону
    [Range(0f, 1f)] public float patternAlpha = 0.35f;      // прозорість візерунка
    [Range(0f, 0.6f)] public float patternBrighter = 0.25f; // наскільки візерунок світліший за фон
    public bool alsoTintCamera = true;             // фарбувати ще й колір камери
    public SpriteRenderer[] groundSprites;         // земля (спрайти), фарбується темнішим відтінком
    public Tilemap[] groundTilemaps;               // земля (Tilemap)
    [Range(0f, 1f)] public float groundBrightness = 0.35f;

    public enum GroundColorMode { FollowBackground, Custom }

    [Header("Колір землі")]
    [Tooltip("FollowBackground: земля = темніша копія кольору фону. Custom: власний колір землі, незалежний від фону")]
    public GroundColorMode groundColorMode = GroundColorMode.FollowBackground;
    public Color groundColor = new Color(0.12f, 0.08f, 0.25f, 1f);   // колір землі в режимі Custom

    [Header("Візерунок (готується автоматично)")]
    public float patternHeightUnits = 12f;         // висота ОДНІЄЇ картинки у світових одиницях: більше = більші блоки
    public bool mirrorHorizontal = true;           // дзеркальна копія по X: безшовна плитка. Вимкни, якщо картинка вже безшовна
    public bool mirrorVertical = false;            // те саме по Y (вмикається саме, якщо картинка нижча за екран)
    public bool convertPatternToGrayscale = true;  // зробити візерунок сірим, щоб він був видно на будь-якому відтінку
    [Range(0f, 0.9f)] public float patternDarkest = 0.35f;  // яскравість найтемніших ділянок (менше = контрастніше)

    [Header("Паралакс")]
    public bool parallax = true;
    [Range(0f, 1f)] public float parallaxFactor = 0.2f;     // 0 = фон стоїть на екрані, 1 = стоїть у світі
    public float zPosition = 10f;

    [Header("Положення візерунка")]
    [Tooltip("Зсув візерунка по висоті відносно центру камери: + угору, - вниз. Горизонт картинки лежить у її центрі")]
    public float patternOffsetY = 0f;

    private Camera cam;
    private float tileWidth = 4f;                  // рахується з картинки, не задається руками
    private float lastAspect, lastOrtho;

    // поточний стан кольору
    private Color currentColor;
    private bool cycleEnabled;

    // колір землі (режим Custom і переходи від GroundColorTrigger)
    private Color groundCurrent;
    private Color lastGroundColor;
    private bool groundTransitioning;
    private bool groundTriggered;           // колір землі змінив тригер: Inspector більше не перебиває його
    private Color groundFrom, groundTo;
    private float groundTimer, groundDuration;

    // плавний перехід (тригер кольору)
    private bool transitioning;
    private bool resumeCycleAfter;
    private Color fromColor, toColor;
    private float transitionTimer, transitionDuration;

    void Start()
    {
        cam = Camera.main;

        currentColor = Color.HSVToRGB(startHue, saturation, brightness);
        cycleEnabled = cycleOnStart;

        groundCurrent = groundColor;
        lastGroundColor = groundColor;

        PreparePattern();
        FitLayers();
    }

    // ---------- API для тригерів ----------

    // Плавно змінює колір фону на target за fade секунд.
    // resumeRainbow = true: після переходу фон знову починає переливатися від нового кольору.
    public void TransitionTo(Color target, float fade, bool resumeRainbow = false)
    {
        target.a = 1f;

        // повторний виклик з тим самим кольором (наприклад, два колайдери гравця) ігноруємо
        if (transitioning && toColor == target) return;

        fromColor = currentColor;
        toColor = target;
        transitionDuration = Mathf.Max(0f, fade);
        transitionTimer = 0f;
        resumeCycleAfter = resumeRainbow;

        cycleEnabled = false;
        transitioning = true;

        if (transitionDuration <= 0f) FinishTransition();
    }

    // Плавно змінює колір землі на target за fade секунд. Земля переходить у режим Custom
    // (перестає залежати від кольору фону), поки не викликано SetGroundFollowBackground.
    public void TransitionGroundTo(Color target, float fade)
    {
        target.a = 1f;

        // повторний виклик з тим самим кольором (два колайдери гравця) ігноруємо
        if (groundTransitioning && groundTo == target) return;

        groundFrom = lastGroundColor;   // стартуємо з кольору, який земля має зараз
        groundTo = target;
        groundDuration = Mathf.Max(0f, fade);
        groundTimer = 0f;
        groundColorMode = GroundColorMode.Custom;
        groundTriggered = true;
        groundCurrent = groundFrom;
        groundTransitioning = groundDuration > 0f;

        if (!groundTransitioning) groundCurrent = groundTo;
    }

    // Земля знову залежить від кольору фону
    public void SetGroundFollowBackground()
    {
        groundColorMode = GroundColorMode.FollowBackground;
        groundTransitioning = false;
        groundTriggered = false;
    }

    public void SetCycle(bool enabled)
    {
        cycleEnabled = enabled;
        if (enabled) transitioning = false;
    }

    private void FinishTransition()
    {
        currentColor = toColor;
        transitioning = false;
        if (resumeCycleAfter) cycleEnabled = true;
    }

    private void UpdateColor()
    {
        if (transitioning)
        {
            transitionTimer += Time.deltaTime;
            float k = transitionDuration > 0f ? Mathf.Clamp01(transitionTimer / transitionDuration) : 1f;
            currentColor = Color.Lerp(fromColor, toColor, k);
            if (k >= 1f) FinishTransition();
        }
        else if (cycleEnabled)
        {
            // крутимо відтінок від поточного кольору, насиченість і яскравість лишаються
            float h, s, v;
            Color.RGBToHSV(currentColor, out h, out s, out v);
            h = Mathf.Repeat(h + hueSpeed * Time.deltaTime, 1f);
            currentColor = Color.HSVToRGB(h, s, v);
        }
    }

    // ---------- підготовка візерунка ----------

    private void PreparePattern()
    {
        if (patternOverlay == null || patternOverlay.sprite == null) return;

        bool rebuild = convertPatternToGrayscale || mirrorHorizontal || mirrorVertical;
        if (rebuild)
        {
            Sprite built = BuildPatternSprite(patternOverlay.sprite);
            if (built != null) patternOverlay.sprite = built;
        }

        // плитка: розмір задаємо самі, тому Scale має бути 1
        patternOverlay.transform.localScale = Vector3.one;
        patternOverlay.drawMode = SpriteDrawMode.Tiled;
        patternOverlay.tileMode = SpriteTileMode.Continuous;
    }

    private Sprite BuildPatternSprite(Sprite src)
    {
        Color32[] px = ReadSpritePixels(src);
        if (px == null) return null;

        Rect r = src.textureRect;
        int w = Mathf.RoundToInt(r.width);
        int h = Mathf.RoundToInt(r.height);

        // 1) сірий з розтягнутим контрастом
        if (convertPatternToGrayscale)
        {
            float[] lum = new float[px.Length];
            float minL = 1f, maxL = 0f;
            for (int i = 0; i < px.Length; i++)
            {
                float l = (0.299f * px[i].r + 0.587f * px[i].g + 0.114f * px[i].b) / 255f;
                lum[i] = l;
                if (l < minL) minL = l;
                if (l > maxL) maxL = l;
            }
            float range = Mathf.Max(0.0001f, maxL - minL);

            for (int i = 0; i < px.Length; i++)
            {
                float t = (lum[i] - minL) / range;
                float v = Mathf.Lerp(patternDarkest, 1f, t);
                byte b = (byte)Mathf.RoundToInt(v * 255f);
                px[i] = new Color32(b, b, b, px[i].a);
            }
        }

        // 2) дзеркальні копії роблять плитку безшовною: правий край = лівий край, верх = низ
        float viewH = cam != null ? cam.orthographicSize * 2f : 10f;
        bool mirrorY = mirrorVertical || patternHeightUnits < viewH + 1f;

        int outW = mirrorHorizontal ? w * 2 : w;
        int outH = mirrorY ? h * 2 : h;
        Color32[] outPx = new Color32[outW * outH];

        for (int y = 0; y < outH; y++)
        {
            int sy = (mirrorY && y >= h) ? (2 * h - 1 - y) : y;
            for (int x = 0; x < outW; x++)
            {
                int sx = (mirrorHorizontal && x >= w) ? (2 * w - 1 - x) : x;
                outPx[y * outW + x] = px[sy * w + sx];
            }
        }

        Texture2D dst = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
        dst.wrapMode = TextureWrapMode.Clamp;
        dst.filterMode = FilterMode.Bilinear;
        dst.SetPixels32(outPx);
        dst.Apply(false, true);   // true = звільнити копію в оперативній пам'яті

        // розмір блоків задає висота однієї картинки у світових одиницях
        float ppu = Mathf.Max(1f, h / Mathf.Max(1f, patternHeightUnits));

        return Sprite.Create(dst, new Rect(0, 0, outW, outH), new Vector2(0.5f, 0.5f),
                             ppu, 0, SpriteMeshType.FullRect);
    }

    // Читає пікселі спрайта. Працює і без Read/Write: тоді копіює через GPU.
    private static Color32[] ReadSpritePixels(Sprite sprite)
    {
        Texture2D tex = sprite.texture;
        Rect r = sprite.textureRect;
        int rx = Mathf.RoundToInt(r.x), ry = Mathf.RoundToInt(r.y);
        int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);

        if (tex.isReadable)
        {
            Color[] c = tex.GetPixels(rx, ry, w, h);
            Color32[] res = new Color32[c.Length];
            for (int i = 0; i < c.Length; i++) res[i] = c[i];
            return res;
        }

        RenderTexture prev = RenderTexture.active;
        RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0,
                                                      RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
        Graphics.Blit(tex, rt);
        RenderTexture.active = rt;

        Texture2D tmp = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tmp.ReadPixels(new Rect(rx, ry, w, h), 0, 0);
        tmp.Apply();
        Color32[] pixels = tmp.GetPixels32();

        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        Object.Destroy(tmp);
        return pixels;
    }

    // Підганяє розмір шарів під камеру та рахує ширину плитки для паралакса
    private void FitLayers()
    {
        if (cam == null) return;

        float viewH = cam.orthographicSize * 2f;
        float viewW = viewH * cam.aspect;
        lastAspect = cam.aspect;
        lastOrtho = cam.orthographicSize;

        float needH = viewH + 2f;

        if (patternOverlay != null && patternOverlay.sprite != null)
        {
            Vector3 ls = patternOverlay.transform.lossyScale;
            float sx = Mathf.Max(0.0001f, Mathf.Abs(ls.x));
            float sy = Mathf.Max(0.0001f, Mathf.Abs(ls.y));

            Vector2 tile = patternOverlay.sprite.bounds.size;   // розмір однієї плитки (світові одиниці при Scale 1)
            tileWidth = tile.x * sx;
            float tileH = tile.y * sy;

            // ширина з запасом на зсув паралакса (до tileWidth) з обох боків
            float needW = viewW + 2f * (tileWidth + 1f);

            // якщо плитка вища за екран, показуємо рівно одну плитку по висоті: стику по Y немає
            float h = (tileH >= viewH + 1f) ? tileH : needH;

            patternOverlay.size = new Vector2(needW / sx, h / sy);
        }

        if (backgroundSprite != null && backgroundSprite.sprite != null
            && backgroundSprite.drawMode == SpriteDrawMode.Simple)
        {
            Vector2 sz = backgroundSprite.sprite.bounds.size;
            Transform parent = backgroundSprite.transform.parent;
            Vector3 ps = parent != null ? parent.lossyScale : Vector3.one;

            float w = viewW + 2f * (tileWidth + 1f);
            backgroundSprite.transform.localScale = new Vector3(
                w / Mathf.Max(0.0001f, sz.x * Mathf.Abs(ps.x)),
                needH / Mathf.Max(0.0001f, sz.y * Mathf.Abs(ps.y)),
                1f);
        }
    }

    // ---------- кадр ----------

    void LateUpdate()
    {
        UpdateColor();

        // камеру могли змінити (розмір вікна, зум): підганяємо шари
        if (cam != null && (Mathf.Abs(cam.aspect - lastAspect) > 0.001f
                         || Mathf.Abs(cam.orthographicSize - lastOrtho) > 0.001f))
        {
            FitLayers();
        }

        float hue, sat, val;
        Color.RGBToHSV(currentColor, out hue, out sat, out val);

        if (backgroundSprite != null) backgroundSprite.color = currentColor;
        if (alsoTintCamera && cam != null) cam.backgroundColor = currentColor;

        if (patternOverlay != null)
        {
            Color p = Color.HSVToRGB(hue, sat * 0.8f, Mathf.Clamp01(val + patternBrighter));
            p.a = patternAlpha;
            patternOverlay.color = p;
        }

        Color g;
        if (groundColorMode == GroundColorMode.FollowBackground)
        {
            g = Color.HSVToRGB(hue, sat, groundBrightness);
        }
        else
        {
            if (groundTransitioning)
            {
                groundTimer += Time.deltaTime;
                float gk = groundDuration > 0f ? Mathf.Clamp01(groundTimer / groundDuration) : 1f;
                groundCurrent = Color.Lerp(groundFrom, groundTo, gk);
                if (gk >= 1f) groundTransitioning = false;
            }
            else if (!groundTriggered)
            {
                groundCurrent = groundColor;   // без тригерів колір береться з Inspector (видно змінні одразу)
            }

            g = groundCurrent;
        }
        lastGroundColor = g;

        if (groundSprites != null)
            foreach (SpriteRenderer s in groundSprites)
                if (s != null) s.color = g;

        if (groundTilemaps != null)
            foreach (Tilemap t in groundTilemaps)
                if (t != null) t.color = g;

        if (cam != null)
        {
            // фон їде за камерою, але частину шляху "відкочується" назад: здається далеким.
            // Стрибка немає, бо плитка безшовна і її ширина збігається з tileWidth.
            Vector3 c = cam.transform.position;
            float x = parallax ? c.x - Mathf.Repeat(c.x * parallaxFactor, tileWidth) : c.x;

            if (backgroundSprite != null)
                backgroundSprite.transform.position = new Vector3(x, c.y, zPosition);
            if (patternOverlay != null)
                patternOverlay.transform.position = new Vector3(x, c.y + patternOffsetY, zPosition - 0.1f);
        }
    }
}