using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputReader : MonoBehaviour
{
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference lookAction;
    [Header("Nuevas acciones")]
    [SerializeField] private InputActionReference jumpAction;   // Space / Button South
    [SerializeField] private InputActionReference sprintAction; // Left Shift / Left Stick Press
    [Header("Depuración")]
    [Tooltip("Escribe en la consola cada evento de entrada. Apagado por defecto: Look se dispara en cada movimiento del mouse.")]
    [SerializeField] private bool logInput = false;

    public Vector2 Move{get; private set;}
    public Vector2 Look{get; private set;}

    // Sprint: true mientras la tecla está mantenida, false al soltarla.
    public bool SprintHeld{get; private set;}

    // Jump: se marca UNA vez por pulsación (performed) y se consume en PlayerMovement.
    private bool jumpRequested;

    void OnEnable()
    {
        moveAction.action.started  += OnMove;
        moveAction.action.performed += OnMove;
        moveAction.action.canceled += OnMove;

        lookAction.action.started += OnLook;
        lookAction.action.performed += OnLook;
        lookAction.action.canceled += OnLook;

        jumpAction.action.performed += OnJump;

        sprintAction.action.performed += OnSprint;
        sprintAction.action.canceled += OnSprint;

        moveAction.action.Enable();
        lookAction.action.Enable();
        jumpAction.action.Enable();
        sprintAction.action.Enable();
    }

    void OnDisable()
    {
        moveAction.action.started -= OnMove;
        moveAction.action.performed -= OnMove;
        moveAction.action.canceled -= OnMove;

        lookAction.action.started -= OnLook;
        lookAction.action.performed -= OnLook;
        lookAction.action.canceled -= OnLook;

        jumpAction.action.performed -= OnJump;

        sprintAction.action.performed -= OnSprint;
        sprintAction.action.canceled -= OnSprint;

        moveAction.action.Disable();
        lookAction.action.Disable();
        jumpAction.action.Disable();
        sprintAction.action.Disable();

        Move = Vector2.zero;
        Look = Vector2.zero;
        SprintHeld = false;
        jumpRequested = false;
    }

    private void OnMove(InputAction.CallbackContext ctx)
    {
        Move = ctx.ReadValue<Vector2>();
        if (logInput) Debug.Log($"Move: {ctx.phase} - {Move}");

    }
    private void OnLook(InputAction.CallbackContext ctx)
    {
        Look = ctx.ReadValue<Vector2>();
        if (logInput) Debug.Log($"Look: {ctx.phase} - {Look}");
    }

    // Un botón solo dispara "performed" al presionarse, no mientras se mantiene:
    // así mantener Space no genera saltos repetidos.
    private void OnJump(InputAction.CallbackContext ctx)
    {
        jumpRequested = true;
        if (logInput) Debug.Log("Jump: pressed");
    }

    // performed = tecla presionada, canceled = tecla soltada.
    private void OnSprint(InputAction.CallbackContext ctx)
    {
        SprintHeld = ctx.ReadValueAsButton();
        if (logInput) Debug.Log($"Sprint: {ctx.phase} - {SprintHeld}");
    }

    // Devuelve true una sola vez por pulsación y limpia la petición.
    public bool ConsumeJump()
    {
        if (!jumpRequested) return false;
        jumpRequested = false;
        return true;
    }
}
