using UnityEngine;

// Постійно обертає об'єкт (пили, вентилятори). Разом із MovingPlatform і DamageDealer виходить пила на маршруті.
public class Spinner : MonoBehaviour
{
    public float degreesPerSecond = 360f;   // мінус = в інший бік

    void Update()
    {
        transform.Rotate(0f, 0f, degreesPerSecond * Time.deltaTime);
    }
}
