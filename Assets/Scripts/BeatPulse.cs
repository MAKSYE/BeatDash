using UnityEngine;
using UnityEngine.Tilemaps;

// Миготіння об'єктів у ритм музики (як блоки й шипи в GD).
// Повісь на будь-який об'єкт зі SpriteRenderer або Tilemap (можна на батьківський: тоді впливає на всіх дітей).
// Для Tilemap міняється колір усього Tilemap (множиться на колір тайлів), тому режим Scale для Tilemap не використовуй.
// Темп і першу долю бере з LevelMusicGuide (BPM, First Beat Seconds), а час — з музики на Main Camera,
// тож у практиці й після респауну все лишається синхронним.
public class BeatPulse : MonoBehaviour
{
    public enum Mode { Brightness, Scale, Both }

    public Mode mode = Mode.Brightness;

    [Tooltip("Як часто спрацьовує: 1 = кожна доля, 4 = раз на такт, 0.5 = двічі на долю")]
    public float everyBeats = 1f;

    [Tooltip("Зсув у долях (щоб миготіння збігалося з потрібним ударом)")]
    public float beatOffset = 0f;

    [Header("Колір")]
    [Tooltip("Колір у спокої")]
    public Color baseColor = new Color(0.35f, 0.35f, 0.35f, 1f);
    [Tooltip("Колір у момент удару")]
    public Color flashColor = new Color(1f, 0.25f, 0.25f, 1f);

    [Header("Розмір")]
    public float scaleBoost = 0.15f;      // +15% у момент удару

    [Header("Форма спаду")]
    [Tooltip("Більше = різкіший спалах, що швидко гасне")]
    public float sharpness = 3f;

    [Tooltip("Фарбувати всі SpriteRenderer у дітях")]
    public bool includeChildren = true;

    private SpriteRenderer[] renderers;
    private Tilemap[] tilemaps;
    private Vector3 baseScale;
    private AudioSource music;
    private LevelMusicGuide guide;

    void Awake()
    {
        renderers = includeChildren ? GetComponentsInChildren<SpriteRenderer>() : GetComponents<SpriteRenderer>();
        tilemaps = includeChildren ? GetComponentsInChildren<Tilemap>() : GetComponents<Tilemap>();
        baseScale = transform.localScale;
        guide = FindAnyObjectByType<LevelMusicGuide>();
        if (Camera.main != null) music = Camera.main.GetComponent<AudioSource>();
    }

    void Update()
    {
        if (guide == null || guide.bpm <= 0f || music == null || !music.isPlaying) { Apply(0f); return; }

        float beatLen = 60f / guide.bpm;
        float beats = (music.time - guide.firstBeatSeconds) / beatLen - beatOffset;
        float step = Mathf.Max(0.01f, everyBeats);

        // k = 1 у момент удару, плавно спадає до 0 до наступного
        float phase = Mathf.Repeat(beats / step, 1f);
        float k = Mathf.Pow(1f - phase, sharpness);
        Apply(k);
    }

    private void Apply(float k)
    {
        if (mode != Mode.Scale)
        {
            Color c = Color.Lerp(baseColor, flashColor, k);
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].color = c;
            for (int i = 0; i < tilemaps.Length; i++)
                if (tilemaps[i] != null) tilemaps[i].color = c;
        }
        if (mode != Mode.Brightness)
            transform.localScale = baseScale * (1f + scaleBoost * k);
    }
}
