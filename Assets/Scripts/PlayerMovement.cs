using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float velocidad = 5f;
    private Rigidbody2D rb;
    private float movimientoX;
    private float movimientoY;

    void Start()
    {
        // Obtiene el componente de físicas de Iron Man
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        // Detecta las flechas del teclado (horizontal y vertical)
        movimientoX = Input.GetAxisRaw("Horizontal");
        movimientoY = Input.GetAxisRaw("Vertical");
    }

    void FixedUpdate()
    {
        // Aplica el movimiento en ambas direcciones sin depender de la gravedad
        rb.linearVelocity = new Vector2(movimientoX * velocidad, movimientoY * velocidad);
    }
}