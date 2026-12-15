using UnityEngine;

// Міняє вигляд гравця залежно від режиму (куб / корабель / UFO).
// У кораблі й UFO малює корпус і всередині нього маленький куб, як у GD.
// Повісь на Player. PlayerController міняти не треба: куб-усередині є дочірнім об'єктом
// спрайта Visual, тому разом із ним повертається/нахиляється й перевертається при зміні гравітації.
[RequireComponent(typeof(PlayerController))]
public class PlayerSkin : MonoBehaviour
{
    [Header("Куб")]
    public Sprite cubeSprite;               // порожньо = лишається поточний спрайт куба

    [Header("Корабель")]
    public Sprite shipSprite;               // корпус корабля (БЕЗ куба всередині)
    public Color shipColor = Color.white;   // колір корпусу (білий = без зміни)

    [Header("Куб усередині корабля")]
    public bool showCubeInShip = true;      // вимкни, якщо shipSprite вже намальований разом із кубом
    public Vector2 cubeInShipOffset = new Vector2(0f, 0.12f);  // зсув відносно центру корабля
    public float cubeInShipScale = 0.55f;   // розмір куба відносно звичайного
    public int cubeOrderOffset = 1;         // 1 = куб перед корпусом, -1 = за корпусом (якщо в корпуса є скляний купол)

    [Header("UFO")]
    public Sprite ufoSprite;                // корпус UFO (БЕЗ куба всередині)
    public Color ufoColor = Color.white;    // колір корпусу (білий = без зміни)

    [Header("Куб усередині UFO")]
    public bool showCubeInUfo = true;       // вимкни, якщо ufoSprite вже намальований разом із кубом
    public Vector2 cubeInUfoOffset = new Vector2(0f, 0.1f);    // зсув відносно центру UFO
    public float cubeInUfoScale = 0.5f;     // розмір куба відносно звичайного
    public int ufoCubeOrderOffset = -1;     // -1 = куб за корпусом (видно крізь "купол"), 1 = перед корпусом

    [Header("Куля (Ball)")]
    public Sprite ballSprite;               // порожньо = лишається спрайт куба
    public Color ballColor = Color.white;   // колір кулі (діє, лише коли призначено спрайт)

    [Header("Хвиля (Wave)")]
    public Sprite waveSprite;               // порожньо = лишається спрайт куба
    public Color waveColor = Color.white;   // колір хвилі (діє, лише коли призначено спрайт)

    [Header("Blink")]
    public Sprite blinkSprite;              // порожньо = лишається спрайт куба
    public Color blinkColor = Color.white;  // колір Blink (діє, лише коли призначено спрайт)

    [Header("Куди ставити")]
    public SpriteRenderer target;           // SpriteRenderer на дочірньому Visual; якщо порожньо, знайдеться сам

    private PlayerController player;
    private PlayerMode lastMode = (PlayerMode)(-1);
    private SpriteRenderer innerCube;
    private Color cubeColor = Color.white;

    void Start()
    {
        player = GetComponent<PlayerController>();

        if (target == null)
        {
            Transform v = transform.Find("Visual");
            if (v != null) target = v.GetComponent<SpriteRenderer>();
            if (target == null) target = GetComponentInChildren<SpriteRenderer>();
        }

        if (target == null)
        {
            Debug.LogError("PlayerSkin: не знайдено SpriteRenderer у дочірньому Visual.");
            enabled = false;
            return;
        }

        if (cubeSprite == null) cubeSprite = target.sprite;
        cubeColor = target.color;

        // куб усередині корабля/UFO: дочірній об'єкт, успадковує поворот і переворот
        GameObject go = new GameObject("ShipCube");
        go.transform.SetParent(target.transform, false);
        innerCube = go.AddComponent<SpriteRenderer>();
        innerCube.sortingLayerID = target.sortingLayerID;
        innerCube.sharedMaterial = target.sharedMaterial;
        innerCube.sprite = cubeSprite;
        innerCube.color = cubeColor;
        go.SetActive(false);
    }

    void LateUpdate()
    {
        if (player.Mode == lastMode) return;
        lastMode = player.Mode;

        switch (lastMode)
        {
            case PlayerMode.Ship:
                ApplyVehicle(shipSprite, shipColor, showCubeInShip,
                             cubeInShipOffset, cubeInShipScale, cubeOrderOffset);
                break;

            case PlayerMode.UFO:
                ApplyVehicle(ufoSprite, ufoColor, showCubeInUfo,
                             cubeInUfoOffset, cubeInUfoScale, ufoCubeOrderOffset);
                break;

            case PlayerMode.Wave:
                target.sprite = waveSprite != null ? waveSprite : cubeSprite;
                target.color = waveSprite != null ? waveColor : cubeColor;
                innerCube.gameObject.SetActive(false);
                break;

            case PlayerMode.Ball:
                target.sprite = ballSprite != null ? ballSprite : cubeSprite;
                target.color = ballSprite != null ? ballColor : cubeColor;
                innerCube.gameObject.SetActive(false);
                break;

            case PlayerMode.Blink:
                target.sprite = blinkSprite != null ? blinkSprite : cubeSprite;
                target.color = blinkSprite != null ? blinkColor : cubeColor;
                innerCube.gameObject.SetActive(false);
                break;

            default:
                target.sprite = cubeSprite;
                target.color = cubeColor;
                innerCube.gameObject.SetActive(false);
                break;
        }
    }

    // Спільна логіка для корабля й UFO: корпус + маленький куб усередині
    private void ApplyVehicle(Sprite body, Color color, bool showCube,
                              Vector2 offset, float scale, int orderOffset)
    {
        if (body != null) target.sprite = body;
        target.color = color;

        bool showInner = showCube && body != null;
        innerCube.gameObject.SetActive(showInner);
        if (showInner)
        {
            innerCube.sprite = cubeSprite;
            innerCube.color = cubeColor;
            innerCube.sortingOrder = target.sortingOrder + orderOffset;
            innerCube.transform.localPosition = new Vector3(offset.x, offset.y, 0f);
            innerCube.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
