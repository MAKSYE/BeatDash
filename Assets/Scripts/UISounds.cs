using UnityEngine;

// Звуки інтерфейсу (кліки, наведення). Грають із постійного об'єкта, який не знищується при зміні сцени,
// тож звук кнопки, що завантажує рівень, не обривається. Працюють і на паузі.
// Гучність множиться на налаштування ефектів (GameAudio.SfxGain).
public static class UISound
{
    private static AudioSource source;

    public static void Play(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;

        if (source == null)
        {
            GameObject go = new GameObject("UISound");
            Object.DontDestroyOnLoad(go);

            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;             // 2D-звук: не залежить від позиції камери
            source.ignoreListenerPause = true;    // грає навіть при AudioListener.pause = true
        }

        source.PlayOneShot(clip, volume * GameAudio.SfxGain);
    }
}