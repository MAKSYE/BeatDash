using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Лінійка музики для редактора рівня: у Scene view малює лінії секунд і долей, тож видно,
// де на рівні яка секунда пісні. Швидкість гравця стала, тому відстань = швидкість × час.
// Якщо на рівні є орби розвороту (ReverseOrb), лінійка йде по шляху гравця: вправо, вліво, знову вправо...
// Портали швидкості (SpeedPortal) теж враховуються: після 2x лінії секунд стоять удвічі рідше.
// (лінії пізніших ділянок лягають поверх ліній попередніх, бо вони на тих самих X).
// Прослуховування з лінією, що їде по рівню, вмикається кнопками в Inspector (потрібен скрипт
// LevelMusicGuideEditor у папці Editor). Повісь на порожній об'єкт сцени (наприклад, "LevelGuide").
public class LevelMusicGuide : MonoBehaviour
{
    [Header("Музика")]
    public AudioClip clip;
    [Tooltip("Секунда пісні, яка відповідає стартовій позиції гравця. Зазвичай 0. " +
             "Якщо музика звучить із запізненням чи випередженням відносно рівня, підбери це значення.")]
    public float musicOffsetSeconds = 0f;

    [Header("Швидкість")]
    [Tooltip("0 = береться Move Speed гравця зі сцени")]
    public float speedOverride = 0f;

    [Header("Ритм (необов'язково)")]
    public float bpm = 0f;                  // 0 = лінії долей не малюються
    public float firstBeatSeconds = 0f;     // час першої долі в самій пісні
    public int beatsPerBar = 4;             // кожна така доля виділяється як початок такту

    [Header("Сітка в Scene view")]
    public bool showSeconds = true;
    public int labelEverySeconds = 5;       // підпис часу кожні N секунд
    public float lineBottom = -5f;          // нижній край ліній по Y
    public float lineTop = 15f;             // верхній край ліній по Y
    public float endSeconds = 0f;           // 0 = довжина пісні

    private float cachedStartX;
    private bool cached;

    void Awake()
    {
        // у Play Mode запам'ятовуємо стартову позицію, поки гравця не телепортував маркер StartPosition
        cachedStartX = FindStartX();
        cached = true;
    }

    private static float FindStartX()
    {
        PlayerController p = FindAnyObjectByType<PlayerController>();
        return p != null ? p.transform.position.x : 0f;
    }

    public float StartX
    {
        get { return (Application.isPlaying && cached) ? cachedStartX : FindStartX(); }
    }

    public float Speed
    {
        get
        {
            if (speedOverride > 0f) return speedOverride;
            PlayerController p = FindAnyObjectByType<PlayerController>();
            return p != null ? p.moveSpeed : 0f;
        }
    }

    // шлях гравця з урахуванням орбів розвороту (перебудовується не частіше за раз на 0.3 с)
    private LevelPath cachedPath;
    private float pathBuiltAt = -100f;

    private LevelPath Path
    {
        get
        {
            if (cachedPath == null || Time.realtimeSinceStartup - pathBuiltAt > 0.3f)
            {
                cachedPath = new LevelPath(StartX, float.NaN, FindObjectsByType<ReverseOrb>());
                cachedPath.SetSpeedPortals(FindObjectsByType<SpeedPortal>());
                pathBuiltAt = Time.realtimeSinceStartup;
            }
            return cachedPath;
        }
    }

    // світова X-позиція, де звучить секунда t пісні
    public float XAtTime(float t)
    {
        int leg;
        float d = Path.DistanceAtTime(t - musicOffsetSeconds, Speed);   // з урахуванням порталів швидкості
        return Path.XAtDistance(d, out leg);
    }

    // секунда пісні, яка звучить у позиції x; leg = скільки орбів розвороту вже пройдено
    // (потрібно, бо після розвороту той самий X зустрічається вдруге)
    public float TimeAtX(float x, int leg = 0)
    {
        float s = Speed;
        return s > 0.01f ? Path.TimeAtDistance(Path.Distance(leg, x), s) + musicOffsetSeconds : 0f;
    }

    public float EndTime
    {
        get { return endSeconds > 0f ? endSeconds : (clip != null ? clip.length : 60f); }
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        float speed = Speed;
        if (speed <= 0.01f) return;

        float end = EndTime;

        // секунди
        if (showSeconds)
        {
            for (int s = 0; s <= end && s < 1500; s++)
            {
                float x = XAtTime(s);
                bool big = labelEverySeconds > 0 && s % labelEverySeconds == 0;

                Gizmos.color = big ? new Color(1f, 1f, 1f, 0.5f) : new Color(1f, 1f, 1f, 0.15f);
                Gizmos.DrawLine(new Vector3(x, lineBottom, 0f), new Vector3(x, lineTop, 0f));

                if (big)
                    Handles.Label(new Vector3(x, lineTop, 0f), (s / 60) + ":" + (s % 60).ToString("00"));
            }
        }

        // долі й такти
        if (bpm > 1f)
        {
            float period = 60f / bpm;
            int bar = Mathf.Max(1, beatsPerBar);
            int k0 = Mathf.CeilToInt(-firstBeatSeconds / period);

            for (int k = k0; k < k0 + 3000; k++)
            {
                float t = firstBeatSeconds + k * period;
                if (t > end) break;
                if (t < 0f) continue;

                bool isBar = ((k % bar) + bar) % bar == 0;
                float x = XAtTime(t);

                Gizmos.color = isBar ? new Color(0f, 0.9f, 1f, 0.7f) : new Color(0f, 0.9f, 1f, 0.25f);
                float top = isBar ? lineTop : lineBottom + (lineTop - lineBottom) * 0.5f;
                Gizmos.DrawLine(new Vector3(x, lineBottom, 0f), new Vector3(x, top, 0f));
            }
        }
    }
#endif
}
