using UnityEngine;

// Межі рівня: стеля й підлога смерті
public partial class PlayerController
{
    // Куб вмирає, якщо вилетів над стелею або випав під підлогу. Корабель і UFO вмирають лише внизу:
    // угору їх тримає стеля (ClampToCeiling).
    private void CheckLevelBounds()
    {
        if (!useLevelBounds) return;

        float y = rb.position.y;
        bool tooHigh = (mode == PlayerMode.Cube || mode == PlayerMode.Ball) && y > ceilingY;
        bool tooLow = y < killFloorY;

        if (tooHigh) Die("вище Ceiling Y (y=" + y.ToString("F2") + ")");
        else if (tooLow) Die("нижче Kill Floor Y (y=" + y.ToString("F2") + ")");
    }

    // Невидима стеля рівня для корабля й UFO: не вилітають угору за межі
    private float ClampToCeiling(float vy)
    {
        if (useLevelBounds)
        {
            float top = solidHitbox.bounds.max.y;
            if (top >= ceilingY)
            {
                vy = Mathf.Min(vy, 0f);
                rb.position -= Vector2.up * (top - ceilingY);
            }
        }
        return vy;
    }

    void OnDrawGizmosSelected()
    {
        if (!useLevelBounds) return;

        float x = transform.position.x;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(new Vector3(x - 15f, ceilingY, 0f), new Vector3(x + 15f, ceilingY, 0f));
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawLine(new Vector3(x - 15f, killFloorY, 0f), new Vector3(x + 15f, killFloorY, 0f));
    }
}
