using UnityEngine;

// Орби: спільна логіка для куба, корабля й UFO
public partial class PlayerController
{
    // Затискання спрацьовує на ОДИН орб; для наступного треба відпустити й натиснути знову.
    private bool TryUseOrb(out float newVy)
    {
        newVy = 0f;

        orbsInZone.RemoveAll(o => o == null);
        if (orbsInZone.Count == 0) return false;
        if (!((jumpHeld && !holdConsumed) || jumpBufferTimer > 0f)) return false;

        GameObject orbObj = orbsInZone[0];
        Orb orb = orbObj.GetComponent<Orb>();

        if (orb != null && orb.flipsGravity)
        {
            // Синій орб: перевертаємо гравітацію і даємо поштовх у бік нової "землі"
            SetGravity(-gravityDir);
            newVy = -gravityDir * Mathf.Abs(orb.orbForce);
        }
        else
        {
            newVy = (orb != null ? orb.orbForce : jumpForce) * gravityDir;
        }

        orbsInZone.RemoveAt(0);
        jumpBufferTimer = 0f;
        holdConsumed = true;
        return true;
    }
}