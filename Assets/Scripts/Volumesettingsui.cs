using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Повзунки гучності музики й ефектів. Повісь на об'єкт у панелі паузи (або налаштувань)
// і перетягни туди два Slider. Значення зберігаються між запусками.
public class VolumeSettingsUI : MonoBehaviour
{
    [Header("Повзунки (Min 0, Max 1)")]
    public Slider musicSlider;
    public Slider sfxSlider;

    [Header("Тексти зі відсотками (необов'язково)")]
    public TMP_Text musicValueText;
    public TMP_Text sfxValueText;

    [Header("Звук для перевірки ефектів (необов'язково)")]
    public AudioClip sfxPreviewClip;       // короткий звук, що грає, поки рухаєш повзунок ефектів
    public float previewInterval = 0.15f;

    private AudioSource preview;
    private float lastPreviewTime;

    void Awake()
    {
        // окреме джерело, яке грає навіть на паузі (AudioListener.pause = true)
        preview = gameObject.AddComponent<AudioSource>();
        preview.playOnAwake = false;
        preview.spatialBlend = 0f;
        preview.ignoreListenerPause = true;

        if (musicSlider != null)
        {
            musicSlider.minValue = 0f;
            musicSlider.maxValue = 1f;
            musicSlider.onValueChanged.AddListener(OnMusicChanged);
        }

        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }
    }

    void OnEnable()
    {
        // ставимо збережені значення без запуску подій (щоб не грав звук-перевірка)
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameAudio.MusicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameAudio.SfxVolume);
        UpdateTexts();
    }

    void OnDisable()
    {
        GameAudio.Save();   // записуємо на диск, коли панель закривається
    }

    private void OnMusicChanged(float value)
    {
        GameAudio.MusicVolume = value;
        UpdateTexts();
    }

    private void OnSfxChanged(float value)
    {
        GameAudio.SfxVolume = value;
        UpdateTexts();

        // короткий звук-перевірка, поки тягнеш повзунок (не частіше за previewInterval)
        if (sfxPreviewClip != null && Time.unscaledTime - lastPreviewTime >= previewInterval)
        {
            lastPreviewTime = Time.unscaledTime;
            preview.PlayOneShot(sfxPreviewClip, GameAudio.SfxGain);
        }
    }

    private void UpdateTexts()
    {
        if (musicValueText != null) musicValueText.text = Mathf.RoundToInt(GameAudio.MusicVolume * 100f) + "%";
        if (sfxValueText != null) sfxValueText.text = Mathf.RoundToInt(GameAudio.SfxVolume * 100f) + "%";
    }
}