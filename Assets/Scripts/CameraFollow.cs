using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float xOffset = 4f;

    void LateUpdate()
    {
        if (target != null)
        {
            // Камера рухається за гравцем лише по осі X, фіксуючи висоту Y та глибину Z
            transform.position = new Vector3(target.position.x + xOffset, transform.position.y, transform.position.z);
        }
    }
}