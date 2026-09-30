using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 8f;
    public float jumpForce = 13f;

    [Header("Visual & Rotation")]
    public Transform visualModel;
    public float rotationSpeed = 450f;

    [Header("Ground Check")]
    public float checkDistance = 0.55f;
    private bool isGrounded;

    private Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;

        if (visualModel == null && transform.childCount > 0)
        {
            visualModel = transform.GetChild(0);
        }
    }

    void Update()
    {
        rb.linearVelocity = new Vector2(moveSpeed, rb.linearVelocity.y);

        Vector2 leftRay = new Vector2(transform.position.x - 0.4f, transform.position.y);
        Vector2 rightRay = new Vector2(transform.position.x + 0.4f, transform.position.y);

        RaycastHit2D hitLeft = Physics2D.Raycast(leftRay, Vector2.down, checkDistance);
        RaycastHit2D hitRight = Physics2D.Raycast(rightRay, Vector2.down, checkDistance);

        isGrounded = (hitLeft.collider != null && !hitLeft.collider.CompareTag("Spike")) ||
                     (hitRight.collider != null && !hitRight.collider.CompareTag("Spike"));

        if ((Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }

        if (visualModel != null)
        {
            if (!isGrounded)
            {
                visualModel.Rotate(Vector3.forward, -rotationSpeed * Time.deltaTime);
            }
            else
            {
                Vector3 rot = visualModel.eulerAngles;
                rot.z = Mathf.Round(rot.z / 90f) * 90f;
                visualModel.eulerAngles = rot;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Spike"))
        {
            RestartGame();
        }
        else if (other.CompareTag("Coin"))
        {
            if (CoinManager.instance != null)
            {
                CoinManager.instance.AddCoin();
            }
            Destroy(other.gameObject);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Spike"))
        {
            RestartGame();
            return;
        }

        if (!collision.gameObject.CompareTag("Ground"))
        {
            foreach (ContactPoint2D contact in collision.contacts)
            {
                if (contact.normal.x < -0.7f)
                {
                    RestartGame();
                    return;
                }
            }
        }
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}