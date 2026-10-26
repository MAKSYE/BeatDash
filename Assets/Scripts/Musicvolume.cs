using UnityEngine;

// Застосовує гучність музики з налаштувань до AudioSource. Повісь на Main Camera (де грає музика)
// у кожній сцені, де є музика: у рівні, у меню.
[RequireComponent(typeof(AudioSource))]
public class MusicVolume : MonoBehaviour
{
    private AudioSource source;
    private float baseVolume;   // гучність, задана в Inspector, множиться на налаштування

    void Awake()
    {
        source = GetComponent<AudioSource>();
        baseVolume = source.volume;
        Apply();
    }

    void OnEnable()
    {
        GameAudio.Changed += Apply;
        if (source != null) Apply();
    }

    void OnDisable()
    {
        GameAudio.Changed -= Apply;
    }

    private void Apply()
    {
        source.volume = baseVolume * GameAudio.MusicGain;
    }
}