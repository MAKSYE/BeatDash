using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager instance; // Доступ до менеджера з будь-якого скрипта

    [Header("UI Panels")]
    public GameObject levelCompletePanel; // Сюди перетягнемо нашу панель

    void Awake()
    {
        // Налаштування синглтона
        if (instance == null) instance = this;
    }

    // Цю функцію ми викличемо, коли гравець торкнеться фінішу
    public void ShowLevelComplete()
    {
        if (levelCompletePanel != null)
        {
            levelCompletePanel.SetActive(true); // Вмикаємо панель
        }
    }

    // Цю функцію ми прив'яжемо до кнопки Restart
    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}