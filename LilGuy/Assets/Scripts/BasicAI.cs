using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Rigidbody2D))]
public class BasicAI : MonoBehaviour
{
    public enum VisualState
    {
        idle,
        walk
    }

    public UnityEvent<VisualState> onVisualStateChange = new UnityEvent<VisualState>();
    public float maxSpeed = 3f;
    public float accelerationTime = 0.5f;
    public float directionChangeInterval = 3f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private float direction = 1f;
    private float directionChangeTimer;
    private VisualState currentVisualState = VisualState.idle;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void FixedUpdate()
    {
        directionChangeTimer += Time.fixedDeltaTime;
        if (directionChangeTimer >= directionChangeInterval)
        {
            direction *= -1f;
            directionChangeTimer = 0f;
        }

        float acceleration = maxSpeed / accelerationTime;
        Vector2 velocity = rb.linearVelocity;
        velocity.x = Mathf.MoveTowards(velocity.x, direction * maxSpeed, acceleration * Time.fixedDeltaTime);
        rb.linearVelocity = velocity;
        UpdateVisuals(velocity.x);
    }

    private void UpdateVisuals(float horizontalVelocity)
    {
        if (spriteRenderer != null && Mathf.Abs(horizontalVelocity) > 0.01f)
        {
            spriteRenderer.flipX = horizontalVelocity > 0f;
        }

        VisualState nextState = Mathf.Abs(horizontalVelocity) > 0.01f ? VisualState.walk : VisualState.idle;
        if (nextState != currentVisualState)
        {
            currentVisualState = nextState;
            onVisualStateChange.Invoke(currentVisualState);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
        {
            return;
        }

        player.CollectAbility(gameObject);
        Destroy(gameObject);
    }
}
