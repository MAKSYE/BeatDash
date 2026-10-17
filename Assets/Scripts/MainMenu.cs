using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void PlayGame()
    {
        // Завантажуємо сцену гри (вона буде під індексом 1)
        SceneManager.LoadScene(1);
    }

    public void QuitGame()
    {
        Debug.Log("Вихід з гри!");
        Application.Quit(); // Закриває гру (працює тільки у скомпільованій версії, не в редакторі)
    }
}