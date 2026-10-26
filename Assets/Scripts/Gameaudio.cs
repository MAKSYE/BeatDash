using System;
using UnityEngine;

// Налаштування гучності музики й звукових ефектів. Зберігаються між запусками (PlayerPrefs).
// MusicVolume / SfxVolume: значення повзунків 0..1.
// MusicGain / SfxGain: те, що треба множити на гучність звуку (квадрат повзунка: на слух рівномірніше).
public static class GameAudio
{
    public static event Action Changed;

    private const string MusicKey = "Audio_Music";
    private const string SfxKey = "Audio_Sfx";

    private static float music = -1f;
    private static float sfx = -1f;

    private static void Load()
    {
        if (music >= 0f) return;
        music = PlayerPrefs.GetFloat(MusicKey, 1f);
        sfx = PlayerPrefs.GetFloat(SfxKey, 1f);
    }

    public static float MusicVolume
    {
        get { Load(); return music; }
        set
        {
            Load();
            music = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicKey, music);
            if (Changed != null) Changed();
        }
    }

    public static float SfxVolume
    {
        get { Load(); return sfx; }
        set
        {
            Load();
            sfx = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxKey, sfx);
            if (Changed != null) Changed();
        }
    }

    public static float MusicGain { get { Load(); return music * music; } }
    public static float SfxGain { get { Load(); return sfx * sfx; } }

    public static void Save()
    {
        PlayerPrefs.Save();
    }
}