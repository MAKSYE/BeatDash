using UnityEngine;

[ExecuteAlways]
public class LevelFadeDriver : MonoBehaviour
{
    public float fadeWidth = 3f;   // за скільки одиниць від краю екрана об'єкт стає повністю видимим

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (!Application.isPlaying || cam == null)
        {
            // в редакторі без гри нічого не ховаємо
            Shader.SetGlobalFloat("_LvlLeft", -100000f);
            Shader.SetGlobalFloat("_LvlRight", 100000f);
            Shader.SetGlobalFloat("_LvlFade", 1f);
            return;
        }

        float halfW = cam.orthographicSize * cam.aspect;
        float x = cam.transform.position.x;
        Shader.SetGlobalFloat("_LvlLeft", x - halfW);
        Shader.SetGlobalFloat("_LvlRight", x + halfW);
        Shader.SetGlobalFloat("_LvlFade", Mathf.Max(0.01f, fadeWidth));
    }
}