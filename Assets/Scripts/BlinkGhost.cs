using UnityEngine;

// Згасаючий "слід" гравця після блінка. Створюється кодом (Spawn), вішати на сцену нічого не треба.
public class BlinkGhost : MonoBehaviour
{
    private SpriteRenderer sr;
    private Color startColor;
    private float duration;
    private float timer;

    public static void Spawn(SpriteRenderer source, Vector3 position, Color color, float duration)
    {
        if (source == null || source.sprite == null) return;

        GameObject go = new GameObject("BlinkGhost");
        go.transform.position = position;
        go.transform.rotation = source.transform.rotation;
        go.transform.localScale = source.transform.lossyScale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.flipX = source.flipX;
        sr.flipY = source.flipY;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder - 1;
        sr.color = color;

        BlinkGhost g = go.AddComponent<BlinkGhost>();
        g.sr = sr;
        g.startColor = color;
        g.duration = Mathf.Max(0.05f, duration);
    }

    void Update()
    {
        timer += Time.deltaTime;
        float k = Mathf.Clamp01(timer / duration);

        if (sr != null)
            sr.color = new Color(startColor.r, startColor.g, startColor.b, startColor.a * (1f - k));

        if (k >= 1f) Destroy(gameObject);
    }
}
