using UnityEngine;

// Особлива поверхня: гравець, що стоїть на цьому об'єкті, рухається повільніше (болото, слиз, липка підлога).
// Вішається на об'єкт із колайдером на шарі Ground: окремий блок або цілий Tilemap з "липкими" тайлами.
// PlatformerController сам читає ці значення, коли стоїть на такій поверхні.
public class SurfaceModifier : MonoBehaviour
{
    [Tooltip("Множник швидкості бігу: 1 = звичайна, 0.5 = удвічі повільніше")]
    [Range(0.1f, 1.5f)] public float speedMultiplier = 0.5f;

    [Tooltip("Множник сили стрибка: 1 = звичайний, 0.8 = трохи нижчий (липка підлога)")]
    [Range(0.1f, 1.5f)] public float jumpMultiplier = 1f;
}
