using UnityEngine;

public class Orb : MonoBehaviour
{
    [Header("Налаштування сили стрибка")]
    public float orbForce = 20f; // Сила підкидання саме цієї сфери

    [Tooltip("Перевертає гравітацію. Orb Force > 0 = зелений орб (переворот + поштовх), Orb Force = 0 = синій (лише переворот)")]
    public bool flipsGravity = false;

    [Tooltip("Чорний орб: різко штовхає гравця до землі (за поточною гравітацією). Сила = Orb Force")]
    public bool pushesDown = false;
}
