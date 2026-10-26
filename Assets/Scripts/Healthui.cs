using UnityEngine;
using UnityEngine.UI;

// Серця на екрані. Повісь на об'єкт у Canvas, у масив Hearts перетягни Image кожного серця.
public class HealthUI : MonoBehaviour
{
    public PlayerHealth player;          // якщо порожньо, знайдеться сам
    public Image[] hearts;
    public Sprite fullHeart;             // необов'язково: спрайти повного й порожнього серця
    public Sprite emptyHeart;
    public Color emptyColor = new Color(1f, 1f, 1f, 0.25f);   // використовується, якщо emptyHeart не задано

    void Start()
    {
        if (player == null) player = FindAnyObjectByType<PlayerHealth>();
        if (player == null) return;

        player.OnHealthChanged += Refresh;
        Refresh(player.CurrentHealth, player.maxHealth);
    }

    void OnDestroy()
    {
        if (player != null) player.OnHealthChanged -= Refresh;
    }

    private void Refresh(int current, int max)
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null) continue;

            // зайві серця (понад maxHealth) ховаємо
            hearts[i].gameObject.SetActive(i < max);

            bool full = i < current;
            if (emptyHeart != null && fullHeart != null)
            {
                hearts[i].sprite = full ? fullHeart : emptyHeart;
                hearts[i].color = Color.white;
            }
            else
            {
                hearts[i].color = full ? Color.white : emptyColor;
            }
        }
    }
}