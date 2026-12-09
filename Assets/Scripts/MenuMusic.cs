using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Музика меню, яка не переривається при переході між сценами меню (головне меню <-> вибір рівня)
// і плавно затихає та зникає, щойно завантажується будь-яка інша сцена (рівень, платформер).
//
// Налаштування: порожній об'єкт у корені сцени (НЕ дитина іншого об'єкта) з AudioSource (Clip = музика меню,
// Play On Awake ВИМКНЕНО, Loop можна будь-який) і цим скриптом. Такий самий об'єкт стоїть у КОЖНІЙ сцені меню:
// той, що вже грає, лишається, а дублікат у наступній сцені сам видаляється, тож музика не починається спочатку.
// Гучність береться з налаштувань музики (GameAudio), як і в MusicVolume.
[RequireComponent(typeof(AudioSource))]
public class MenuMusic : MonoBehaviour
{
    [Tooltip("Назви сцен меню (як у Build Settings, з урахуванням регістру). У них музика грає далі, в інших вимикається")]
    public string[] menuScenes = { "MainMenu", "LevelSelect" };

    [Tooltip("За скільки секунд музика затихає при виході з меню")]
    public float fadeOutTime = 0.4f;

    private static MenuMusic instance;

    private AudioSource source;
    private float baseVolume;
    private float fade = 1f;
    private bool fadingOut;

    void Awake()
    {
        // така музика вже грає з попередньої сцени меню: цей дублікат не потрібен
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        baseVolume = source.volume;

        ApplyVolume();
        if (source.clip != null && !source.isPlaying) source.Play();

        SceneManager.sceneLoaded += OnSceneLoaded;
        GameAudio.Changed += ApplyVolume;
    }

    void OnDestroy()
    {
        if (instance != this) return;

        instance = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameAudio.Changed -= ApplyVolume;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (IsMenuScene(scene.name) || fadingOut) return;

        fadingOut = true;
        StartCoroutine(FadeOutAndDestroy());
    }

    private bool IsMenuScene(string sceneName)
    {
        for (int i = 0; i < menuScenes.Length; i++)
            if (menuScenes[i] == sceneName) return true;
        return false;
    }

    private IEnumerator FadeOutAndDestroy()
    {
        float t = 0f;
        while (t < fadeOutTime)
        {
            t += Time.unscaledDeltaTime;
            fade = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, fadeOutTime));
            ApplyVolume();
            yield return null;
        }

        Destroy(gameObject);
    }

    private void ApplyVolume()
    {
        if (source != null) source.volume = baseVolume * GameAudio.MusicGain * fade;
    }
}
