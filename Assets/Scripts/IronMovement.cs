using UnityEngine;
using UnityEngine.InputSystem;

public class IronmanMovement : MonoBehaviour
{
    [Header("Movimiento Horizontal")]
    [SerializeField] private float speed = 7f;
    [SerializeField] private InputActionReference move;

    [Header("Salto, Coyote Jump y Time Buffering")]
    [SerializeField] private InputActionReference jump;
    [SerializeField] private float jumpForce = 13f;
    [SerializeField] private float fallGravityMultiplier = 2.5f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.15f;

    [Header("Detección de Suelo")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody2D rb;
    private Animator animator;
    private Vector2 moveDirection;

    private float defaultGravityScale;
    private float coyoteTimeCounter;
    private float jumpBufferCounter;
    private bool isGrounded;
    private bool isFacingRight = true;

    private void OnEnable()
    {
        if (move != null && move.action != null) move.action.Enable();
        if (jump != null && jump.action != null) jump.action.Enable();
    }
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        // Si antes tenías Gravity Scale en 0 para moverte en 4 direcciones, lo activa automáticamente
        if (rb.gravityScale <= 0f)
        {
            rb.gravityScale = 2.5f;
        }
        defaultGravityScale = rb.gravityScale;
    }
    void Update()
    {
        
        if (move != null && move.action != null)
        {
            moveDirection = move.action.ReadValue<Vector2>();
        }

       
        bool jumpPressed = (jump != null && jump.action != null && jump.action.WasPressedThisFrame())
                           || (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame);

        bool jumpReleased = (jump != null && jump.action != null && jump.action.WasReleasedThisFrame())
                            || (Keyboard.current != null && Keyboard.current.spaceKey.wasReleasedThisFrame);

        
        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        }

        
        if (isGrounded)
            coyoteTimeCounter = coyoteTime;
        else
            coyoteTimeCounter -= Time.deltaTime;

        
        if (jumpPressed)
            jumpBufferCounter = jumpBufferTime;
        else
            jumpBufferCounter -= Time.deltaTime;

        
        if (coyoteTimeCounter > 0f && jumpBufferCounter > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            coyoteTimeCounter = 0f;
            jumpBufferCounter = 0f;
        }

        if (jumpReleased && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);
            coyoteTimeCounter = 0f;
        }
        
        rb.gravityScale = rb.linearVelocity.y < 0f
            ? defaultGravityScale * fallGravityMultiplier
            : defaultGravityScale;

   
        if (moveDirection.x > 0.01f && !isFacingRight)
        {
            Flip();
        }
        else if (moveDirection.x < -0.01f && isFacingRight)
        {
            Flip();
        }
    }

    void FixedUpdate()
    {
        
        rb.linearVelocity = new Vector2(moveDirection.x * speed, rb.linearVelocity.y);

        
        if (animator != null)
        {
            animator.SetBool("IsMoving", Mathf.Abs(moveDirection.x) > 0.01f);
        }
    }

    private void Flip()
    {
        isFacingRight = !isFacingRight;
        Vector3 scale = transform.localScale;
        scale.x *= -1f;
        transform.localScale = scale;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        
        if (other.CompareTag("moneda"))
        {
            Destroy(other.gameObject); 
        }
        else if (other.CompareTag("Obstaculo"))
        {
            Destroy(gameObject); 
            Debug.Log("¡Game Over! Iron Man ha sido destruido.");
        }
        
        else if (other.CompareTag("Meta"))
        {
            Debug.Log("¡Nivel Completado! Has llegado a la meta.");
        }
    }

    
    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}