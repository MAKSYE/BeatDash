using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Маркер "старт тут" (як Start Pos у GD). У Play Mode гравець з'являється на місці маркера
// у вибраному режимі, а музика починається з відповідної секунди.
// Працює ТІЛЬКИ в редакторі: у збірці об'єкт сам видаляється, тож випадково забутий маркер нічого не ламає.
// Тестовий старт НЕ зараховується в статистику (спроби, відсоток, монети, проходження).
// Щоб вимкнути, зніми галочку компонента або деактивуй об'єкт.
public class StartPosition : MonoBehaviour
{
    public PlayerMode mode = PlayerMode.Cube;   // режим гравця на старті
    public bool reversedGravity = false;        // гравітація вгору

    [Tooltip("Скільки орбів розвороту гравець уже пройшов до цієї точки (0 = жодного, біжить вправо; 1 = біжить вліво; 2 = знову вправо...)")]
    public int reverseOrbsPassed = 0;

    public static StartPosition Current { get; private set; }
    public static bool Active { get { return Current != null && Current.isActiveAndEnabled; } }

    void Awake()
    {
        if (!Application.isEditor)
        {
            Destroy(gameObject);
            return;
        }

        Current = this;
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Vector3 p = transform.position;

        Gizmos.color = isActiveAndEnabled ? Color.green : Color.gray;
        Gizmos.DrawLine(p, p + Vector3.up * 4f);
        Gizmos.DrawWireCube(p, new Vector3(1f, 1f, 0f));   // розмір гравця

        string label = "START (" + mode + (reversedGravity ? ", гравітація вгору" : "")
                     + (reverseOrbsPassed > 0 ? ", орбів пройдено: " + reverseOrbsPassed : "") + ")";

        LevelMusicGuide guide = FindAnyObjectByType<LevelMusicGuide>();
        if (guide != null) label += "\nмузика: " + guide.TimeAtX(p.x, reverseOrbsPassed).ToString("F2") + " с";

        Handles.Label(p + Vector3.up * 4.3f, label);
    }
#endif
}