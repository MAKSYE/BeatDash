using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Сцени (мають бути в Build Settings)")]
    public string levelSelectSceneName = "LevelSelect";

    [Header("Індекси сцен у Build Settings (старі кнопки)")]
    public int gameSceneIndex = 1;        // класичний режим
    public int platformerSceneIndex = 2;  // платформер

    void Start()
    {
        Cursor.visible = true;   // у меню курсор завжди видно
        Time.timeScale = 1f;
    }

    // Кнопка PLAY: відкриває вибір рівня
    public void OpenLevelSelect()
    {
        LoadScene(levelSelectSceneName);
    }

    // Універсально: кнопка з назвою сцени в OnClick (наприклад, "Назад" → MainMenu)
    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("MainMenu: сцени '" + sceneName + "' немає в Build Settings або назва неправильна.");
            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    public void PlayGame()
    {
        // Завантажуємо сцену гри (вона буде під індексом 1)
        SceneManager.LoadScene(gameSceneIndex);
    }

    // Кнопка "Платформер"
    public void PlayPlatformer()
    {
        SceneManager.LoadScene(platformerSceneIndex);
    }

    public void QuitGame()
    {
        Debug.Log("Вихід з гри!");
        Application.Quit(); // Закриває гру (працює тільки у скомпільованій версії, не в редакторі)
    }
}