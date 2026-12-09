using UnityEngine;
using UnityEngine.SceneManagement;

// Веде статистику рівня: +1 спроба при кожному запуску сцени, відсоток проходження.
// Повісь на будь-який об'єкт сцени (наприклад, на GameManager).
// Відсоток береться з LevelProgress (якщо він є на сцені), інакше рахується сам за тегами Player і Finish.
// У режимі практики спроби й відсоток НЕ рахуються (як у GD).
[DefaultExecutionOrder(-100)]   // щоб спроба зарахувалась до того, як UI прочитає значення
public class LevelStatsTracker : MonoBehaviour
{
    private string level;
    private LevelProgress levelProgress;

    // запасний варіант без LevelProgress
    private Transform player;
    private float startX;
    private float finishX;
    private bool canTrackFallback;

    private float sessionBest;

    void Awake()
    {
        level = SceneManager.GetActiveScene().name;

        LevelStats.ResetRunCoins();   // монети рахуються окремо для кожної спроби

        if (!PlayerController.PracticeActive)
            LevelStats.RegisterAttempt(level);

        levelProgress = FindAnyObjectByType<LevelProgress>();

        // запасний варіант: теги Player і Finish
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        GameObject f = GameObject.FindGameObjectWithTag("Finish");
        if (p != null && f != null)
        {
            player = p.transform;
            startX = player.position.x;
            finishX = f.transform.position.x;
            canTrackFallback = finishX > startX;
        }
    }

    void Update()
    {
        if (PlayerController.PracticeActive) return;   // у практиці прогрес не зараховується

        LevelStats.RunTime += Time.deltaTime;   // час спроби (на паузі timeScale = 0, тож час стоїть)

        float percent;

        if (levelProgress != null && levelProgress.IsValid)
        {
            percent = levelProgress.Percent;
        }
        else if (canTrackFallback && player != null)
        {
            percent = Mathf.Clamp01((player.position.x - startX) / (finishX - startX)) * 100f;
        }
        else
        {
            return;
        }

        if (percent > sessionBest)
        {
            sessionBest = percent;
            LevelStats.ReportProgress(level, percent);
        }
    }

    // Записуємо на диск при виході зі сцени (смерть/перезапуск), закритті гри й згортанні (мобільні)
    void OnDestroy() { LevelStats.Save(); }
    void OnApplicationQuit() { LevelStats.Save(); }
    void OnApplicationPause(bool paused) { if (paused) LevelStats.Save(); }
}
