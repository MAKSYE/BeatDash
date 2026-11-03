using System.Collections.Generic;
using UnityEngine;

// Кольоровий слід за гравцем після активації орба, пада чи портала (колір бере в тригера).
// Вішати вручну не обов'язково: PlayerController додасть компонент сам. Якщо хочеш змінити
// тривалість чи ширину, додай ColorTrail на Player і налаштуй у Inspector.
public class ColorTrail : MonoBehaviour
{
    [Tooltip("Скільки секунд гравець лишає слід після активації")]
    public float duration = 3f;
    [Tooltip("Довжина хвоста в секундах (скільки живе кожна точка сліду)")]
    public float tailTime = 0.6f;
    public float width = 0.2f;
    [Tooltip("Де малювати слід відносно центру гравця. Y = -0.4: біля низу (при перевернутій гравітації автоматично біля верху)")]
    public Vector2 localOffset = new Vector2(0f, -0.4f);
    [Range(0f, 1f)] public float startAlpha = 0.9f;
    [Tooltip("Порядок малювання відносно НИЖЧОГО спрайта гравця: -1 = слід одразу позаду гравця, -5 = ще глибше")]
    public int orderOffset = -1;

    private TrailRenderer current;
    private Color currentColor;
    private float timer;
    private Material material;
    private readonly List<TrailRenderer> old = new List<TrailRenderer>();
    private PlayerController player;
    private readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();

    void Awake()
    {
        player = GetComponent<PlayerController>();
    }

    // зсув сліду з урахуванням гравітації (низ = у бік "землі") і напрямку руху
    private Vector3 CurrentOffset()
    {
        float gy = player != null ? player.GravityDir : 1f;
        float dx = player != null ? player.MoveDir : 1f;
        return new Vector3(localOffset.x * dx, localOffset.y * gy, 0f);
    }

    // Новий слід нового кольору; попередній плавно догасає окремо
    public void Activate(Color color)
    {
        FinishCurrent();
        currentColor = color;
        current = CreateTrail(color);
        timer = duration;
    }

    // Після телепорту розриваємо слід, щоб між старим і новим місцем не було прямої лінії
    public void Break()
    {
        if (current == null) return;

        Color c = currentColor;
        float t = timer;

        FinishCurrent();
        currentColor = c;
        current = CreateTrail(c);
        timer = t;
    }

    // Миттєво прибирає все (смерть, респаун)
    public void StopAll()
    {
        if (current != null) Destroy(current.gameObject);
        current = null;
        timer = 0f;

        foreach (TrailRenderer tr in old)
            if (tr != null) Destroy(tr.gameObject);
        old.Clear();
    }

    void Update()
    {
        if (current == null) return;

        current.transform.localPosition = CurrentOffset();   // слід лишається внизу, навіть коли гравітацію перевернули
        ApplySorting(current);                                // спрайти гравця можуть змінитись разом із режимом

        timer -= Time.deltaTime;
        if (timer <= 0f) FinishCurrent();
    }

    // Зупиняє нові точки; уже намальований хвіст догасає й видаляється
    private void FinishCurrent()
    {
        if (current == null) return;

        current.emitting = false;
        current.transform.SetParent(null, true);
        Destroy(current.gameObject, tailTime + 0.2f);
        old.Add(current);
        old.RemoveAll(t => t == null);

        current = null;
    }

    private TrailRenderer CreateTrail(Color color)
    {
        GameObject go = new GameObject("ColorTrail");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = CurrentOffset();

        TrailRenderer tr = go.AddComponent<TrailRenderer>();
        tr.time = tailTime;
        tr.minVertexDistance = 0.05f;
        tr.numCapVertices = 4;
        tr.widthCurve = new AnimationCurve(new Keyframe(0f, width), new Keyframe(1f, 0f));

        if (material == null) material = new Material(Shader.Find("Sprites/Default"));
        tr.material = material;

        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(startAlpha, 0f), new GradientAlphaKey(0f, 1f) });
        tr.colorGradient = g;

        ApplySorting(tr);

        return tr;
    }

    // Слід завжди малюється ПОЗАДУ всіх спрайтів гравця (корпус, куб усередині корабля тощо)
    private void ApplySorting(TrailRenderer tr)
    {
        GetComponentsInChildren(false, sprites);
        if (sprites.Count == 0) return;

        SpriteRenderer lowest = sprites[0];
        for (int i = 1; i < sprites.Count; i++)
        {
            if (sprites[i].sortingOrder < lowest.sortingOrder) lowest = sprites[i];
        }

        tr.sortingLayerID = lowest.sortingLayerID;
        tr.sortingOrder = lowest.sortingOrder + orderOffset;
    }
}
