using UnityEngine;

// Тестовий старт із маркера StartPosition (лише в редакторі): гравець з'являється на місці маркера
// у потрібному режимі, гравітації, напрямку руху й зі швидкістю, яка діє в цьому місці рівня,
// а музика починається з відповідної секунди.
public partial class PlayerController
{
    private void ApplyStartPosition()
    {
        if (!StartPosition.Active) return;

        StartPosition marker = StartPosition.Current;
        Vector2 pos = marker.transform.position;

        // шлях рівня: орби розвороту й портали швидкості визначають і напрямок, і швидкість, і секунду пісні
        reverseCount = Mathf.Max(0, marker.reverseOrbsPassed);

        LevelPath path = new LevelPath(levelStartX, float.NaN, FindObjectsByType<ReverseOrb>());
        path.SetSpeedPortals(FindObjectsByType<SpeedPortal>());
        float dist = path.Distance(reverseCount, pos.x);

        SetSpeedMultiplier(path.MultiplierAt(dist));   // швидкість, яка була б у цьому місці
        SetMoveDir(LevelPath.DirFor(reverseCount), true);
        ReverseOrb.RefreshAll(reverseCount);

        rb.position = pos;
        transform.position = new Vector3(pos.x, pos.y, transform.position.z);

        SetMode(marker.mode);
        SetGravity(marker.reversedGravity ? -1 : 1);
        rb.linearVelocity = new Vector2(CurrentSpeed * moveDir, 0f);

        // секунда пісні = час шляху від старту рівня (з урахуванням швидкостей) + зсув із LevelMusicGuide
        LevelMusicGuide guide = FindAnyObjectByType<LevelMusicGuide>();
        float offset = guide != null ? guide.musicOffsetSeconds : 0f;

        StartMusicAt(path.TimeAtDistance(dist, moveSpeed) + offset);
    }

    private void StartMusicAt(float t)
    {
        if (Camera.main == null) return;

        AudioSource bg = Camera.main.GetComponent<AudioSource>();
        if (bg == null || bg.clip == null) return;

        if (t >= 0f)
        {
            bg.time = Mathf.Clamp(t, 0f, bg.clip.length - 0.05f);
            if (!bg.isPlaying) bg.Play();
        }
        else
        {
            // рівень починається раніше за пісню: музика вмикається із затримкою
            bg.Stop();
            bg.time = 0f;
            bg.PlayDelayed(-t);
        }
    }
}
