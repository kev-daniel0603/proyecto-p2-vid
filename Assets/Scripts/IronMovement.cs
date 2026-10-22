using UnityEngine;
using UnityEngine.InputSystem;

public class IronmanMovement : MonoBehaviour
{
    [SerializeField]
    float speed = 5f;

    [SerializeField]
    InputActionReference move;

    private Rigidbody2D rb;

    //(X, Y, Z) =>(-1, -1, -1  )
    private Vector2 moveDirection;
    private Animator animator;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

    }

    // Update is called once per frame
    void Update()
    {
        //W (x,y) = (0, 1)
        //S (x,y) = (0, -1)
        //A (x,y) = (-1, 0)
        //D (x,y) = (1, 0)

        //W-D (x,y) = (1, 1)


        moveDirection = move.action.ReadValue<Vector2>();
    }

    void FixedUpdate()
    {
        rb.linearVelocity = moveDirection * speed;

        //ANIMAR CUANDO EL PERSONAJESE MUEVE 
        animator.SetBool("IsMoving", moveDirection.magnitude > 0);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Verifica si el objeto que tocamos tiene la etiqueta "Coin" (o "Moneda", según lo que hayas puesto en el Paso 2.6)
        if (other.CompareTag("moneda"))
        {
            Destroy(other.gameObject); // Desaparece la moneda
        }
        else if (other.CompareTag("Obstaculo"))
        {
            Destroy(gameObject); // Destruye a Iron Man (Game Over)
            Debug.Log("¡Game Over! Iron Man ha sido destruido.");
        }
        // 3. Nuevo reto: Llegar a un punto específico (Meta)
        else if (other.CompareTag("Meta"))
        {
            Debug.Log("¡Nivel Completado! Has llegado a la meta.");
        }
    }

}