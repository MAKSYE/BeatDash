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
    }

    public void Pause()
    {
        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        AudioListener.pause = true; // Ставимо всі звуки і музику на паузу
        isPaused = true;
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
        SceneManager.LoadScene(menuSceneName);
    }
}