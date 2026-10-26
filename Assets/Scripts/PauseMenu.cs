using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject pauseMenuUI;

    public static bool isPaused = false;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false; // Переконуємося, що звук увімкнений на старті
        isPaused = false;
        Cursor.visible = false;      // під час гри курсор схований

        if (pauseMenuUI != null)
        {
            pauseMenuUI.SetActive(false);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }
    }

    public void Resume()
    {
        pauseMenuUI.SetActive(false);
        Time.timeScale = 1f;
        AudioListener.pause = false; // Відновлюємо відтворення музики
        isPaused = false;
        Cursor.visible = false;      // знову ховаємо курсор
    }

    public void Pause()
    {
        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        AudioListener.pause = true; // Ставимо всі звуки і музику на паузу
        isPaused = true;
        Cursor.visible = true;      // у меню курсор потрібен
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false; // Обов'язково вмикаємо звук назад
        isPaused = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadLevelSelectMenu(string menuSceneName)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false; // Обов'язково вмикаємо звук перед переходом у меню
        isPaused = false;
        Cursor.visible = true;       // у головному меню курсор потрібен
        SceneManager.LoadScene(menuSceneName);
    }
}