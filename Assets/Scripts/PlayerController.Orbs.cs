using UnityEngine;

// Орби: спільна логіка для куба, корабля, UFO й Blink
public partial class PlayerController
{
    // true, якщо в зоні гравця є орб розвороту, який можна використати зараз (його номер = наступний за порядком)
    private bool NextOrbIsReverse()
    {
        for (int i = 0; i < orbsInZone.Count; i++)
        {
            if (orbsInZone[i] == null) continue;

            ReverseOrb r = orbsInZone[i].GetComponent<ReverseOrb>();
            if (r != null && r.IsNext(reverseCount)) return true;
        }
        return false;
    }

    // Затискання спрацьовує на ОДИН орб; для наступного треба відпустити й натиснути знову.
    private bool TryUseOrb(out float newVy)
    {
        newVy = 0f;

        orbsInZone.RemoveAll(o => o == null);
        if (orbsInZone.Count == 0) return false;
        if (!((jumpHeld && !holdConsumed) || jumpBufferTimer > 0f)) return false;

        // беремо перший орб, який зараз можна використати (орби розвороту поза чергою пропускаємо)
        GameObject orbObj = null;
        ReverseOrb reverse = null;

        foreach (GameObject o in orbsInZone)
        {
            ReverseOrb r = o.GetComponent<ReverseOrb>();
            if (r != null && !r.IsNext(reverseCount)) continue;

            orbObj = o;
            reverse = r;
            break;
        }

        if (orbObj == null) return false;

        // пульсація орба й кольоровий слід гравця (колір беремо в орба)
        TriggerPulse pulse = orbObj.GetComponent<TriggerPulse>();
        if (pulse != null) pulse.Activate(this);
        else ActivateTrail(GetTriggerColor(orbObj));

        if (reverse != null)
        {
            // Орб розвороту: міняємо напрямок руху, вертикальну швидкість не чіпаємо
            reverseCount++;
            reverse.OnUsed();
            SetMoveDir(LevelPath.DirFor(reverseCount));
            // підкидання (якщо задано Launch Force), інакше вертикальну швидкість не чіпаємо
            newVy = Mathf.Abs(reverse.launchForce) > 0.01f ? reverse.launchForce * gravityDir : rb.linearVelocity.y;
        }
        else
        {
            Orb orb = orbObj.GetComponent<Orb>();

            if (orb != null && orb.flipsGravity)
            {
                // Синій орб (Orb Force = 0): лише перевертає гравітацію, швидкість не чіпає.
                // Зелений орб (Orb Force > 0): перевертає й штовхає до старої "землі" (проти нової гравітації), далі гравітація несе до протилежної сторони.
                SetGravity(-gravityDir);
                newVy = Mathf.Abs(orb.orbForce) > 0.01f ? gravityDir * Mathf.Abs(orb.orbForce) : rb.linearVelocity.y;
            }
            else if (orb != null && orb.pushesDown)
            {
                // Чорний орб: різкий поштовх до землі
                newVy = -gravityDir * Mathf.Abs(orb.orbForce);
            }
            else
            {
                newVy = (orb != null ? orb.orbForce : jumpForce) * gravityDir;
            }
        }

        orbsInZone.Remove(orbObj);
        jumpBufferTimer = 0f;
        holdConsumed = true;
        return true;
    }
}
