using UnityEngine;

// Камера в меню повільно їде вправо: фон, паралакс і земля (BackgroundCycle, GroundStyle) рухаються,
// як на початку рівня GD. Повісь на Main Camera сцени меню.
public class MenuCameraDrift : MonoBehaviour
{
    public float speed = 6f;   // юнітів за секунду (повільніше за гру, щоб меню не втомлювало)

    void LateUpdate()
    {
        transform.position += Vector3.right * speed * Time.unscaledDeltaTime;
    }
}