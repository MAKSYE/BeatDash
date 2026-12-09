using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

// Статистика рівнів, що зберігається між запусками гри (PlayerPrefs).
// Ключ рівня = назва сцени. Зберігає: кількість спроб, найкращий відсоток, кількість проходжень,
// найбільше число монет, зібраних за одне проходження.
public static class LevelStats
{
    // Спрацьовує, коли будь-яка статистика змінилась (UI підписується й оновлює текст)
    public static event Action Changed;

    // Монети, зібрані в ПОТОЧНІЙ спробі (скидається при старті кожної сцени).
    // У рекорд монети потрапляють лише після проходження рівня (як у GD).
    public static int RunCoins { get; private set; }

    // Час ПОТОЧНОЇ спроби в секундах (рахує LevelStatsTracker; у практиці не рахується, на паузі стоїть).
    // Скидається разом із монетами при старті сцени.
    public static float RunTime { get; set; }

    private static string Key(string level, string field)
    {
        return "LS_" + level + "_" + field;
    }

    // ---------- читання ----------
    public static int GetAttempts(string level) { return PlayerPrefs.GetInt(Key(level, "attempts"), 0); }
    public static float GetBestPercent(string level) { return PlayerPrefs.GetFloat(Key(level, "best"), 0f); }
    public static int GetCompletions(string level) { return PlayerPrefs.GetInt(Key(level, "done"), 0); }
    public static int GetCoins(string level) { return PlayerPrefs.GetInt(Key(level, "coins"), 0); }

    // Найкращий час проходження в секундах (0 = ще не проходили)
    public static float GetBestTime(string level) { return PlayerPrefs.GetFloat(Key(level, "time"), 0f); }

    // Найбільше зірок, отриманих на цьому рівні (0..3)
    public static int GetStars(string level) { return PlayerPrefs.GetInt(Key(level, "stars"), 0); }

    // Час у вигляді м:сс.хх (наприклад 1:23.45)
    public static string FormatTime(float seconds)
    {
        int minutes = (int)(seconds / 60f);
        float rest = seconds - minutes * 60f;
        return minutes + ":" + rest.ToString("00.00", CultureInfo.InvariantCulture);
    }

    // Сума зірок по всіх рівнях із Build Settings
    public static int GetTotalStars()
    {
        int total = 0;
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            string level = System.IO.Path.GetFileNameWithoutExtension(path);
            total += GetStars(level);
        }
        return total;
    }

    // Сума монет по всіх рівнях із Build Settings
    public static int GetTotalCoins()
    {
        int total = 0;
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            string level = System.IO.Path.GetFileNameWithoutExtension(path);
            total += GetCoins(level);
        }
        return total;
    }

    // ---------- запис ----------
    public static void RegisterAttempt(string level)
    {
        PlayerPrefs.SetInt(Key(level, "attempts"), GetAttempts(level) + 1);
        Save();
        Notify();
    }

    // Викликається під час гри: оновлює рекорд, лише якщо він побитий.
    // На диск не зберігає (це робить Save при виході зі сцени), тож не навантажує гру.
    public static void ReportProgress(string level, float percent)
    {
        float old = GetBestPercent(level);
        if (percent <= old) return;

        PlayerPrefs.SetFloat(Key(level, "best"), percent);

        // UI оновлюємо, лише коли змінилось ціле число відсотків
        if (Mathf.FloorToInt(percent) > Mathf.FloorToInt(old)) Notify();
    }

    // stars: скільки зірок отримано за це проходження (1..3). Зберігається найкращий результат.
    public static void RegisterCompletion(string level, int stars = 1)
    {
        PlayerPrefs.SetInt(Key(level, "done"), GetCompletions(level) + 1);
        PlayerPrefs.SetFloat(Key(level, "best"), 100f);

        // найкращий час (менше = краще)
        if (RunTime > 0.01f)
        {
            float oldTime = GetBestTime(level);
            if (oldTime <= 0f || RunTime < oldTime)
                PlayerPrefs.SetFloat(Key(level, "time"), RunTime);
        }

        // зірки: зберігаємо найбільшу кількість
        stars = Mathf.Clamp(stars, 1, 3);
        if (stars > GetStars(level))
            PlayerPrefs.SetInt(Key(level, "stars"), stars);

        // монети зараховуються, лише коли рівень пройдено; зберігається найкращий результат
        if (RunCoins > GetCoins(level))
            PlayerPrefs.SetInt(Key(level, "coins"), RunCoins);

        Save();
        Notify();
    }

    // ---------- монети поточної спроби ----------
    public static void ResetRunCoins()
    {
        RunCoins = 0;
        RunTime = 0f;   // час спроби теж починається з нуля
    }

    public static void AddRunCoin()
    {
        if (PlayerController.PracticeActive) return;   // у практиці монети не зараховуються
        RunCoins++;
    }

    // ---------- видалення ----------
    public static void ResetLevel(string level)
    {
        DeleteLevelKeys(level);
        Save();
        Notify();
    }

    // Видаляє статистику всіх рівнів, які є в Build Settings
    public static void ResetAll()
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            string level = System.IO.Path.GetFileNameWithoutExtension(path);
            DeleteLevelKeys(level);
        }
        Save();
        Notify();
    }

    private static void DeleteLevelKeys(string level)
    {
        PlayerPrefs.DeleteKey(Key(level, "attempts"));
        PlayerPrefs.DeleteKey(Key(level, "best"));
        PlayerPrefs.DeleteKey(Key(level, "done"));
        PlayerPrefs.DeleteKey(Key(level, "coins"));
        PlayerPrefs.DeleteKey(Key(level, "time"));
        PlayerPrefs.DeleteKey(Key(level, "stars"));
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }

    private static void Notify()
    {
        if (Changed != null) Changed();
    }
}
