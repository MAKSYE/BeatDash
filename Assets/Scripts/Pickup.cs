using UnityEngine;

public enum PickupType { Coin, Heal, Gem }

// Предмет для збирання: монета, аптечка або кристал (потрібні для відкриття виходу).
// Потрібен Collider2D з Is Trigger.
public class Pickup : MonoBehaviour
{
    public PickupType type = PickupType.Coin;
    public int amount = 1;
    public AudioClip collectSound;
    public GameObject collectEffect;

    private bool collected;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null || health.IsDead) return;

        switch (type)
        {
            case PickupType.Heal:
                if (health.CurrentHealth >= health.maxHealth) return;   // повне здоров'я: аптечка лишається
                health.Heal(amount);
                break;

            case PickupType.Coin:
                for (int i = 0; i < amount; i++)
                {
                    if (CoinManager.instance != null) CoinManager.instance.AddCoin();
                    LevelStats.AddRunCoin();   // для збереженої статистики
                }
                break;

            case PickupType.Gem:
                if (GameManager.instance != null) GameManager.instance.AddGem(amount);
                break;
        }

        collected = true;

        if (collectSound != null) AudioSource.PlayClipAtPoint(collectSound, transform.position, GameAudio.SfxGain);
        if (collectEffect != null) Instantiate(collectEffect, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }
}