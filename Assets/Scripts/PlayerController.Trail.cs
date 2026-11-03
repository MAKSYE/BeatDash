using UnityEngine;

// Кольоровий слід гравця після активації орба, пада чи портала. Сам слід малює компонент ColorTrail.
public partial class PlayerController
{
    private ColorTrail colorTrail;

    public int GravityDir { get { return gravityDir; } }   // 1 = гравітація вниз, -1 = вгору

    private ColorTrail GetColorTrail()
    {
        if (colorTrail == null)
        {
            colorTrail = GetComponent<ColorTrail>();
            if (colorTrail == null) colorTrail = gameObject.AddComponent<ColorTrail>();
        }
        return colorTrail;
    }

    // Викликає TriggerPulse (пади, портали) і TryUseOrb (орби)
    public void ActivateTrail(Color color)
    {
        if (isDead) return;
        GetColorTrail().Activate(color);
    }

    private void StopColorTrail()
    {
        if (colorTrail != null) colorTrail.StopAll();
    }

    private void BreakColorTrail()
    {
        if (colorTrail != null) colorTrail.Break();
    }

    // Колір тригера: з TriggerPulse, інакше з його спрайта
    private static Color GetTriggerColor(GameObject go)
    {
        TriggerPulse tp = go.GetComponent<TriggerPulse>();
        if (tp != null) return tp.TrailColor;

        ReverseOrb ro = go.GetComponent<ReverseOrb>();
        if (ro != null) return ro.BaseColor;

        SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>();
        Color c = sr != null ? sr.color : Color.white;
        c.a = 1f;
        return c;
    }
}
