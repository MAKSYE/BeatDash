using System.Collections.Generic;
using UnityEngine;

// Хвиля (Wave), як у GD: гравець летить по діагоналі. Утримання кнопки = вгору під кутом, відпускання = вниз.
// Гравітації немає. Земля й стеля безпечні (хвиля ковзає по них), смертельні шипи та стіни попереду.
// Орби й пади на хвилю не діють (орб розвороту працює). Позаду лишається слід-зигзаг.
// Налаштування лежать у PlayerController.cs (секція Wave).
public partial class PlayerController
{
    private TrailRenderer waveTrail;
    private readonly List<SpriteRenderer> waveSprites = new List<SpriteRenderer>();

    private void FixedUpdateWave()
    {
        CheckShipStuck();   // лише діагностика в Console, як для корабля й UFO

        // звичайні орби ігноруються, але орб розвороту працює
        float orbVy;
        if (NextOrbIsReverse()) TryUseOrb(out orbVy);

        // утримання = "вгору" відносно гравітації (при перевернутій гравітації керування дзеркальне, як у GD)
        float vy = (jumpHeld ? 1f : -1f) * gravityDir * CurrentSpeed * waveSlope;

        vy = ApplySlideLock(vy);
        vy = ClampToCeiling(vy);

        rb.linearVelocity = new Vector2(CurrentSpeed * moveDir, vy);
    }

    // ---------- слід-зигзаг ----------

    // Викликається зі SetMode: у режимі Wave слід малюється, поза ним хвіст догасає
    private void SetWaveTrail(bool on)
    {
        if (on && waveTrail == null) waveTrail = CreateWaveTrail();

        if (waveTrail != null)
        {
            if (on) ApplyWaveTrailSorting();
            waveTrail.emitting = on;
        }
    }

    // Стирає намальований слід (респаун, смерть)
    private void ClearWaveTrail()
    {
        if (waveTrail != null) waveTrail.Clear();
    }

    private TrailRenderer CreateWaveTrail()
    {
        GameObject go = new GameObject("WaveTrail");
        go.transform.SetParent(transform, false);

        TrailRenderer tr = go.AddComponent<TrailRenderer>();
        tr.time = waveTrailTime;
        tr.minVertexDistance = 0.02f;
        tr.numCornerVertices = 2;
        tr.numCapVertices = 2;
        tr.widthCurve = new AnimationCurve(new Keyframe(0f, waveTrailWidth), new Keyframe(1f, waveTrailWidth * 0.3f));
        tr.material = new Material(Shader.Find("Sprites/Default"));

        Color c = waveTrailColor;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
            new[] { new GradientAlphaKey(c.a, 0f), new GradientAlphaKey(0f, 1f) });
        tr.colorGradient = g;

        tr.emitting = false;
        return tr;
    }

    // слід позаду всіх спрайтів гравця
    private void ApplyWaveTrailSorting()
    {
        GetComponentsInChildren(false, waveSprites);
        if (waveSprites.Count == 0) return;

        SpriteRenderer lowest = waveSprites[0];
        for (int i = 1; i < waveSprites.Count; i++)
            if (waveSprites[i].sortingOrder < lowest.sortingOrder) lowest = waveSprites[i];

        waveTrail.sortingLayerID = lowest.sortingLayerID;
        waveTrail.sortingOrder = lowest.sortingOrder - 1;
    }
}
