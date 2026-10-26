using UnityEngine;

// Куб у меню "біжить" по землі й час від часу стрибає з обертанням, як у GD.
// Повісь на спрайт куба в сцені меню. Куб тримається на фіксованій відстані від камери,
// тож разом із MenuCameraDrift виглядає так, ніби він біжить.
public class MenuCubeRunner : MonoBehaviour
{
    public Transform cam;                                   // порожньо = Main Camera
    public float xOffsetFromCamera = -4f;                   // де куб на екрані відносно центра камери
    public float restY = 0.5f;                              // висота центра куба, коли він стоїть на землі
    public Collider2D ground;                               // необов'язково: колайдер землі, тоді restY рахується сам
    public float jumpHeight = 2.2f;
    public float jumpDuration = 0.55f;
    public Vector2 intervalRange = new Vector2(0.7f, 1.8f); // пауза між стрибками (випадкова)
    public float spinDegrees = 180f;                        // скільки обертається за стрибок

    private float timer;
    private float nextJump;
    private float jumpT = -1f;      // -1 = на землі, 0..1 = у стрибку
    private float baseRotation;

    void Start()
    {
        if (cam == null && Camera.main != null) cam = Camera.main.transform;

        // куб ставиться точно на верх землі: верх колайдера + половина висоти куба
        if (ground != null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            float half = sr != null ? sr.bounds.extents.y : 0.5f;
            restY = ground.bounds.max.y + half;
        }

        PickNextJump();
    }

    void LateUpdate()
    {
        if (cam == null) return;

        float dt = Time.unscaledDeltaTime;

        if (jumpT < 0f)
        {
            timer += dt;
            if (timer >= nextJump) { jumpT = 0f; timer = 0f; }
        }
        else
        {
            jumpT += dt / jumpDuration;
            if (jumpT >= 1f)
            {
                jumpT = -1f;
                baseRotation -= spinDegrees;   // приземлився: запам'ятовуємо новий кут
                PickNextJump();
            }
        }

        float y = restY;
        float rot = baseRotation;

        if (jumpT >= 0f)
        {
            y += 4f * jumpHeight * jumpT * (1f - jumpT);   // парабола
            rot = baseRotation - spinDegrees * jumpT;
        }

        transform.position = new Vector3(cam.position.x + xOffsetFromCamera, y, transform.position.z);
        transform.rotation = Quaternion.Euler(0f, 0f, rot);
    }

    private void PickNextJump()
    {
        nextJump = Random.Range(intervalRange.x, intervalRange.y);
    }
}