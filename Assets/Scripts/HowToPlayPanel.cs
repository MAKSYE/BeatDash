using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Панель "How to play" / лор у головному меню.
/// Повісь НЕ на саму панель, а на Canvas (або інший завжди активний об'єкт),
/// бо панель вимикається. Кнопку HOW TO PLAY підключи на метод Open().
///
/// Сторінка = заголовок + необов'язковий вступний текст (body) + рядки (entries):
/// у кожному рядку іконка (або кілька іконок) ЗЛІВА й опис СПРАВА.
/// </summary>
public class HowToPlayPanel : MonoBehaviour
{
    [Serializable]
    public class IconItem
    {
        public Sprite sprite;
        [Tooltip("Колір іконки (як Color у SpriteRenderer на об'єкті). Alpha 0 = білий, без зміни")]
        public Color tint = Color.white;
    }

    [Serializable]
    public class Entry
    {
        public Sprite icon;                 // порожньо = місце під іконку лишається, але картинки нема
        [Tooltip("Колір іконки (як Color у SpriteRenderer на об'єкті). Для сірих/білих спрайтів. Alpha 0 = білий, без зміни")]
        public Color tint = Color.white;
        [Tooltip("Додаткові іконки поруч з основною (наприклад, кілька порталів в одному рядку)")]
        public IconItem[] extraIcons;
        [TextArea(1, 4)] public string text;
    }

    [Serializable]
    public class Page
    {
        public string title;
        [TextArea(3, 12)] public string body;   // вступний текст над рядками (може бути порожнім)
        public Entry[] entries;                 // рядки "іконка + опис"
    }

    [Header("UI")]
    public GameObject panel;
    public TMP_Text titleText;
    [Tooltip("Вступний текст. Має лежати ВСЕРЕДИНІ Entries Root першим дочірнім об'єктом")]
    public TMP_Text bodyText;
    [Tooltip("Контейнер з Vertical Layout Group: сюди додаються рядки з іконками")]
    public RectTransform entriesRoot;
    public TMP_Text pageText;           // "1 / 9"
    public Button prevButton;
    public Button nextButton;
    public Button closeButton;

    [Header("Вигляд рядків")]
    public float iconSize = 72f;
    public float iconSpacing = 24f;
    public float entryFontSize = 30f;

    [Header("Behaviour")]
    public float fadeTime = 0.2f;
    public bool closeOnEscape = true;
    public bool loopPages = false;

    [Header("Pages (можна редагувати в Inspector)")]
    public Page[] pages = DefaultPages();

    int index;
    bool isOpen;
    CanvasGroup group;
    Coroutine fadeRoutine;
    readonly List<GameObject> rows = new List<GameObject>();

    public bool IsOpen => isOpen;

    void Awake()
    {
        if (panel != null)
        {
            group = panel.GetComponent<CanvasGroup>();
            if (group == null) group = panel.AddComponent<CanvasGroup>();
            panel.SetActive(false);
        }

        if (prevButton != null) prevButton.onClick.AddListener(Prev);
        if (nextButton != null) nextButton.onClick.AddListener(Next);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
    }

    void Update()
    {
        if (!isOpen) return;

        if (closeOnEscape && EscapePressed()) Close();
        else if (LeftPressed()) Prev();
        else if (RightPressed()) Next();
    }

    // ---------- публічні методи (для OnClick) ----------

    public void Open()
    {
        if (panel == null || pages == null || pages.Length == 0) return;
        index = 0;
        isOpen = true;
        panel.SetActive(true);
        Show();
        StartFade(0f, 1f, false);
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        StartFade(group != null ? group.alpha : 1f, 0f, true);
    }

    public void Next()
    {
        if (pages.Length == 0) return;
        if (index < pages.Length - 1) index++;
        else if (loopPages) index = 0;
        else return;
        Show();
    }

    public void Prev()
    {
        if (pages.Length == 0) return;
        if (index > 0) index--;
        else if (loopPages) index = pages.Length - 1;
        else return;
        Show();
    }

    // ---------- внутрішнє ----------

    void Show()
    {
        Page p = pages[index];

        if (titleText != null) titleText.text = p.title;
        if (pageText != null) pageText.text = (index + 1) + " / " + pages.Length;

        // вступний текст
        if (bodyText != null)
        {
            bool hasBody = !string.IsNullOrEmpty(p.body);
            bodyText.gameObject.SetActive(hasBody);
            bodyText.text = p.body;
        }

        // рядки з іконками
        ClearRows();
        if (entriesRoot != null && p.entries != null)
        {
            foreach (Entry e in p.entries)
                rows.Add(CreateRow(e));

            // двічі: перший раз виставляє ширину, другий рахує висоту переносів тексту
            LayoutRebuilder.ForceRebuildLayoutImmediate(entriesRoot);
            LayoutRebuilder.ForceRebuildLayoutImmediate(entriesRoot);
        }

        if (prevButton != null) prevButton.interactable = loopPages || index > 0;
        if (nextButton != null) nextButton.interactable = loopPages || index < pages.Length - 1;
    }

    void ClearRows()
    {
        foreach (GameObject r in rows)
        {
            if (r == null) continue;
            r.SetActive(false);     // одразу вилучаємо з розкладки
            Destroy(r);
        }
        rows.Clear();
    }

    GameObject CreateRow(Entry e)
    {
        // рядок: [контейнер іконок] [текст]
        GameObject row = new GameObject("Entry", typeof(RectTransform));
        row.transform.SetParent(entriesRoot, false);

        HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleLeft;
        h.spacing = iconSpacing;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

        // контейнер для однієї або кількох іконок зліва
        GameObject iconsBox = new GameObject("Icons", typeof(RectTransform));
        iconsBox.transform.SetParent(row.transform, false);

        HorizontalLayoutGroup iconsLayout = iconsBox.AddComponent<HorizontalLayoutGroup>();
        iconsLayout.childAlignment = TextAnchor.MiddleLeft;
        iconsLayout.spacing = 8f;
        iconsLayout.childControlWidth = true;
        iconsLayout.childControlHeight = true;
        iconsLayout.childForceExpandWidth = false;
        iconsLayout.childForceExpandHeight = false;

        // основна іконка (створюється завжди, щоб зберігати вирівнювання)
        AddIconToBox(iconsBox.transform, e.icon, e.tint);

        // додаткові іконки, якщо додані в Inspector
        if (e.extraIcons != null)
        {
            foreach (IconItem extra in e.extraIcons)
            {
                if (extra != null && extra.sprite != null)
                    AddIconToBox(iconsBox.transform, extra.sprite, extra.tint);
            }
        }

        // текст
        GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(LayoutElement));
        textGo.transform.SetParent(row.transform, false);

        TextMeshProUGUI t = textGo.AddComponent<TextMeshProUGUI>();
        if (bodyText != null)
        {
            t.font = bodyText.font;
            t.color = bodyText.color;
        }
        t.fontSize = entryFontSize;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.richText = true;
        t.raycastTarget = false;
        t.text = e.text;

        textGo.GetComponent<LayoutElement>().flexibleWidth = 1f;

        return row;
    }

    void AddIconToBox(Transform parent, Sprite sprite, Color tint)
    {
        GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        iconGo.transform.SetParent(parent, false);

        Image img = iconGo.GetComponent<Image>();
        img.sprite = sprite;
        img.color = tint.a > 0f ? tint : Color.white;   // alpha 0 (нове поле за замовчуванням) = без тонування
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.enabled = sprite != null;                   // без картинки місце лишається, текст вирівняний

        LayoutElement iconLayout = iconGo.GetComponent<LayoutElement>();
        iconLayout.minWidth = iconSize;
        iconLayout.minHeight = iconSize;
        iconLayout.preferredWidth = iconSize;
        iconLayout.preferredHeight = iconSize;
        iconLayout.flexibleWidth = 0f;
    }

    void StartFade(float from, float to, bool disableAfter)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(Fade(from, to, disableAfter));
    }

    IEnumerator Fade(float from, float to, bool disableAfter)
    {
        if (group != null)
        {
            group.interactable = !disableAfter;
            group.blocksRaycasts = !disableAfter;

            float t = 0f;
            while (t < fadeTime)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, fadeTime <= 0f ? 1f : t / fadeTime);
                yield return null;
            }
            group.alpha = to;
        }

        if (disableAfter && panel != null) panel.SetActive(false);
        fadeRoutine = null;
    }

    // ---------- ввід (працює з обома Input System) ----------

    static bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    static bool LeftPressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
#endif
    }

    static bool RightPressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
#endif
    }

    // ---------- тексти за замовчуванням ----------

    // У меню компонента (три крапки) → "Load default pages": підставляє ці тексти в Inspector.
    // УВАГА: затирає твої правки в Pages (в тому числі призначені іконки).
    [ContextMenu("Load default pages")]
    void LoadDefaultPages()
    {
        pages = DefaultPages();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    static Entry E(string text)
    {
        return new Entry { text = text };
    }

    static Page[] DefaultPages()
    {
        return new Page[]
        {
            new Page
            {
                title = "THE STORY",
                body =
"The city of <b>Beat Dash</b> runs on rhythm. Every wall, every spike and every platform moves to a pulse that never stops.\n\n" +
"One day the music started to fade. A small cube woke up in the silent zone with a single goal: reach the end of each track and bring the beat back.\n\n" +
"Time is short, the path is full of traps, and the only thing you can trust is the rhythm.",
                entries = new Entry[0]
            },
            new Page
            {
                title = "CLASSIC MODE: BASICS",
                body =
"Your cube runs forward on its own. You only control the jump.\n\n" +
"<b>Jump:</b> Space / Up Arrow / Left Mouse Button. Hold the button to keep jumping.\n" +
"<b>Goal:</b> reach the <b>Finish</b> without touching a spike or a wall.\n" +
"<b>Stars (1-3):</b> complete the level, collect enough coins, finish in time.\n\n" +
"<b>Practice mode:</b> P - on/off, Z - place checkpoint, X - remove checkpoint.",
                entries = new Entry[0]
            },
            new Page
            {
                title = "GAME MODES",
                body = "Mode portals change how your character moves:",
                entries = new Entry[]
                {
                    E("<b>Cube</b> - jumps from the ground."),
                    E("<b>Ship</b> - hold to fly up, release to fall."),
                    E("<b>UFO</b> - every click is a small hop in the air."),
                    E("<b>Ball</b> - a click flips gravity (ground becomes ceiling)."),
                    E("<b>Wave</b> - hold to go up diagonally, release to go down."),
                    E("<b>Blink</b> - a click teleports you forward and collects coins on the way.")
                }
            },
            new Page
            {
                title = "ORBS",
                body = "Press the button while touching an orb in the air:",
                entries = new Entry[]
                {
                    E("<color=#FFD400><b>Yellow orb</b></color> - extra jump."),
                    E("<color=#FF66CC><b>Pink orb</b></color> - small extra jump."),
                    E("<color=#33AAFF><b>Blue orb</b></color> - flips gravity."),
                    E("<color=#33DD55><b>Green orb</b></color> - flips gravity and pushes you."),
                    E("<b>Black orb</b> - pushes you down to the ground."),
                    E("<b>Reverse orb</b> - turns your running direction around.")
                }
            },
            new Page
            {
                title = "PADS AND PORTALS",
                body = "",
                entries = new Entry[]
                {
                    E("<b>Jump pad</b> - launches you on touch, no button needed."),
                    E("<b>Blue pad</b> - launches you and flips gravity."),
                    E("<b>Mode portal</b> - changes your mode."),
                    E("<b>Gravity portal</b> - normal or reversed gravity."),
                    E("<b>Speed portal</b> - slower or faster run."),
                    E("<b>Size portal</b> - makes you mini (smaller, lower jump).")
                }
            },
            new Page
            {
                title = "HAZARDS AND GOALS",
                body = "Learn the rhythm: obstacles are placed on the beat.",
                entries = new Entry[]
                {
                    E("<b>Spike</b> - touch it and you restart."),
                    E("<b>Wall / block</b> - hitting the side kills you, landing on top is safe."),
                    E("<b>Coin</b> - collect coins to earn stars."),
                    E("<b>Finish</b> - the end of the level.")
                }
            },
            new Page
            {
                title = "PLATFORMER: BASICS",
                body =
"You control the hero directly.\n" +
"<b>Move:</b> A / D or Arrows. <b>Jump:</b> Space / W / Up. <b>Doors:</b> E.\n" +
"You have <b>3 HP</b>. Any damage costs 1 HP and sends you back to the last checkpoint.",
                entries = new Entry[]
                {
                    E("<b>Gem</b> - collect the required gems to open the exit."),
                    E("<b>Checkpoint flag</b> - you return here after damage."),
                    E("<b>Door</b> - press E to teleport."),
                    E("<b>Exit</b> - closed until all required gems are collected.")
                }
            },
            new Page
            {
                title = "PLATFORMER: DANGERS",
                body = "",
                entries = new Entry[]
                {
                    E("<b>Spikes and lava</b> - instant damage."),
                    E("<b>Patrol enemy</b> - walks back and forth. Jump over it."),
                    E("<b>Chaser</b> - runs after you when it sees you."),
                    E("<b>Turret</b> - shoots when you are in line of sight."),
                    E("<b>Saw</b> - spins on its path. Time your jump.")
                }
            },
            new Page
            {
                title = "PLATFORMER: PLATFORMS",
                body = "",
                entries = new Entry[]
                {
                    E("<b>Moving platform</b> - carries you along."),
                    E("<b>Crumbling platform</b> - falls shortly after you step on it."),
                    E("<b>Bounce pad</b> - throws you high into the air."),
                    E("<b>Slow ground</b> - slows your movement and jump.")
                }
            }
        };
    }
}