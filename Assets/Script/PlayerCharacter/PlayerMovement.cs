using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInputReader))]

public class PlayerMovement : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Animator animator;

    [Header("Movimiento")]
    [FormerlySerializedAs("speed")]
    [SerializeField] private float walkSpeed = 4f;     // velocidad normal
    [SerializeField] private float sprintSpeed = 7f;   // velocidad de carrera (Shift)
    [SerializeField] private float rotationSpeed = 10f;

    [Header("Salto y gravedad")]
    [SerializeField] private float jumpHeight = 1.2f;  // altura del salto en metros
    [SerializeField] private float gravity = -9.81f;
    [Tooltip("Pequeña fuerza hacia abajo para mantener al CharacterController pegado al suelo.")]
    [SerializeField] private float groundedStickForce = -2f;
    [Tooltip("Versión final = activado. Desactívalo para probar la versión SIN comprobación de suelo.")]
    [SerializeField] private bool checkGroundBeforeJump = true;

    // Parámetros del Animator (hash = más eficiente que usar el string en cada frame)
    private static readonly int IsWalkingHash  = Animator.StringToHash("isWalking");
    private static readonly int IsRunningHash  = Animator.StringToHash("isRunning");
    private static readonly int IsGroundedHash = Animator.StringToHash("isGrounded");
    private static readonly int JumpHash       = Animator.StringToHash("Jump");

    private CharacterController controller;
    private PlayerInputReader input;
    private float verticalVelocity;
    private float currentSpeed;
    private bool isGrounded;
    private bool wasGrounded = true;

    public bool IsGrounded => isGrounded;
    public float VerticalVelocity => verticalVelocity;
    public float CurrentSpeed => currentSpeed;
    public bool CheckGroundBeforeJump => checkGroundBeforeJump;
    public float JumpHeight => jumpHeight;
    public float Gravity => gravity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        input = GetComponent<PlayerInputReader>();
        currentSpeed = walkSpeed;
        // Respaldo por si no se asignaron las referencias en el Inspector.
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        wasGrounded = isGrounded;
        isGrounded = controller.isGrounded;

        Vector3 direction = GetMoveDirection();
        Sprint();
        Jump();
        RotateCharacter(direction);
        MoveCharacter(direction);
        UpdateAnimator();
    }

    private Vector3 GetMoveDirection()
    {
        if (cameraTransform == null) return Vector3.zero;
        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;

        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 direction = forward * input.Move.y + right * input.Move.x;
        return Vector3.ClampMagnitude(direction, 1f); // diagonal limitada
    }

    // Cambia entre velocidad normal y de carrera. Al soltar Shift, SprintHeld
    // vuelve a false y se recupera la velocidad normal automáticamente.
    private void Sprint()
    {
        currentSpeed = input.SprintHeld ? sprintSpeed : walkSpeed;
    }

    // Salto con altura configurable: v = sqrt(h * -2 * g)
    private void Jump()
    {
        // Una petición por pulsación: mantener la tecla no repite el salto.
        if (!input.ConsumeJump()) return;

        // Versión corregida: solo se salta si el personaje está en el suelo.
        // Si checkGroundBeforeJump = false, se puede saltar en el aire (salto infinito).
        if (checkGroundBeforeJump && !isGrounded) return;

        verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        isGrounded = false;
        if (animator != null) animator.SetTrigger(JumpHash);
    }

    private void RotateCharacter(Vector3 direction)
    {
        if(direction.sqrMagnitude < 0.001f) return;
        Quaternion target = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            target,
            1 - Mathf.Exp(-rotationSpeed * Time.deltaTime)
        );
    }

    private void MoveCharacter(Vector3 direction)
    {
        // En el suelo y cayendo: se reinicia la velocidad vertical
        // para que la gravedad no se acumule.
        if (isGrounded && verticalVelocity < 0f)
            verticalVelocity = groundedStickForce;

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = direction * currentSpeed;
        velocity.y = verticalVelocity;
        CollisionFlags flags =
            controller.Move(velocity * Time.deltaTime);

        // Si choca con un techo mientras sube, empieza a caer.
        if((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            verticalVelocity = 0f;
    }

    // Envía los parámetros a la máquina de estados del Animator.
    private void UpdateAnimator()
    {
        if (animator == null) return;
        // Al aterrizar se borra un trigger Jump que haya quedado pendiente (saltos en el
        // aire de la versión sin comprobación de suelo): si no, el Animator volvería a
        // reproducir el salto justo después de tocar el suelo.
        if (isGrounded && !wasGrounded) animator.ResetTrigger(JumpHash);

        bool isMoving = input.Move.sqrMagnitude >= 0.001f;
        animator.SetBool(IsWalkingHash, isMoving);
        animator.SetBool(IsRunningHash, isMoving && input.SprintHeld);
        animator.SetBool(IsGroundedHash, isGrounded);
    }
}
