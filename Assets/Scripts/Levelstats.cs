using System;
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

    private static string Key(string level, string field)
    {
        return "LS_" + level + "_" + field;
    }

    // ---------- читання ----------
    public static int GetAttempts(string level) { return PlayerPrefs.GetInt(Key(level, "attempts"), 0); }
    public static float GetBestPercent(string level) { return PlayerPrefs.GetFloat(Key(level, "best"), 0f); }
    public static int GetCompletions(string level) { return PlayerPrefs.GetInt(Key(level, "done"), 0); }
    public static int GetCoins(string level) { return PlayerPrefs.GetInt(Key(level, "coins"), 0); }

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

    public static void RegisterCompletion(string level)
    {
        PlayerPrefs.SetInt(Key(level, "done"), GetCompletions(level) + 1);
        PlayerPrefs.SetFloat(Key(level, "best"), 100f);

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