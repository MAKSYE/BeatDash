using UnityEngine;

// Тестовий старт із маркера StartPosition (лише в редакторі): гравець з'являється на місці маркера
// у потрібному режимі, гравітації й напрямку руху, а музика починається з відповідної секунди.
public partial class PlayerController
{
    private void ApplyStartPosition()
    {
        if (!StartPosition.Active) return;

        StartPosition marker = StartPosition.Current;
        Vector2 pos = marker.transform.position;

        // скільки орбів розвороту вже "пройдено" до маркера: від цього залежать напрямок і прогрес
        reverseCount = Mathf.Max(0, marker.reverseOrbsPassed);
        SetMoveDir(LevelPath.DirFor(reverseCount), true);
        ReverseOrb.RefreshAll(reverseCount);

        rb.position = pos;
        transform.position = new Vector3(pos.x, pos.y, transform.position.z);

        SetMode(marker.mode);
        SetGravity(marker.reversedGravity ? -1 : 1);
        rb.linearVelocity = new Vector2(moveSpeed * moveDir, 0f);

        // секунда пісні = пройдений шлях від старту рівня / швидкість + зсув із LevelMusicGuide
        LevelMusicGuide guide = FindAnyObjectByType<LevelMusicGuide>();
        float offset = guide != null ? guide.musicOffsetSeconds : 0f;

        LevelPath path = new LevelPath(levelStartX, float.NaN, FindObjectsByType<ReverseOrb>());
        float t = path.Distance(reverseCount, pos.x) / Mathf.Max(0.01f, moveSpeed) + offset;

        StartMusicAt(t);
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