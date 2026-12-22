using System.IO;
using UnityEngine;

// HUD de depuración para comparar las dos versiones del salto.
// Muestra si el personaje está en el suelo, la altura actual, la altura máxima
// alcanzada desde que dejó el suelo y el estado actual del Animator.
// En el editor también guarda un registro en Capturas/PlayTest_log.txt.
[RequireComponent(typeof(PlayerMovement))]
public class JumpDebugHUD : MonoBehaviour
{
    [SerializeField] private bool showHUD = true;
    [SerializeField] private bool writeLog = true;

    private PlayerMovement movement;
    private Animator animator;
    private float groundY;
    private float maxHeight;
    private bool wasGrounded = true;
    private int jumpsThisAir;
    private string lastState = "";
    private string logPath;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        animator = GetComponentInChildren<Animator>();
        groundY = transform.position.y;
        if (writeLog && Application.isEditor)
        {
            Directory.CreateDirectory("Capturas");
            logPath = "Capturas/PlayTest_log.txt";
            string version = movement.CheckGroundBeforeJump ? "CON comprobación de suelo" : "SIN comprobación de suelo";
            File.AppendAllText(logPath, $"\n=== Prueba {System.DateTime.Now:HH:mm:ss} - {version} ===\n");
        }
    }

    void Log(string msg)
    {
        Debug.Log("[HUD] " + msg);
        if (logPath != null) File.AppendAllText(logPath, $"{Time.time:0.00}s  {msg}\n");
    }

    void LateUpdate()
    {
        bool grounded = movement.IsGrounded;
        if (grounded)
        {
            if (!wasGrounded)
                Log($"Aterriza. Altura máxima del salto: {maxHeight:0.00} m (saltos pulsados en el aire: {jumpsThisAir})");
            groundY = transform.position.y;
            jumpsThisAir = 0;
        }
        else
        {
            if (wasGrounded)
            {
                maxHeight = 0f;
                Log("Despega del suelo");
            }
            else if (movement.VerticalVelocity > prevVertical + 1f) // la velocidad vertical sube de golpe = nuevo salto
            {
                jumpsThisAir++;
                Log("¡Nuevo impulso en el aire! (salto sin estar en el suelo)");
            }
            maxHeight = Mathf.Max(maxHeight, transform.position.y - groundY);
        }
        prevVertical = movement.VerticalVelocity;
        wasGrounded = grounded;

        if (animator != null)
        {
            var info = animator.GetCurrentAnimatorStateInfo(0);
            string state = info.IsName("Idle") ? "Idle" : info.IsName("Walk") ? "Walk"
                         : info.IsName("Run") ? "Run" : info.IsName("Jump") ? "Jump" : "?";
            if (state != lastState)
            {
                Log($"Animator -> {state}  (velocidad {movement.CurrentSpeed:0.0} m/s)");
                lastState = state;
            }
        }
    }

    private float prevVertical;

    void OnGUI()
    {
        if (!showHUD) return;
        var style = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.UpperLeft };
        string version = movement.CheckGroundBeforeJump
            ? "CON comprobación de suelo (final)"
            : "SIN comprobación de suelo";
        string text =
            $"Salto: {version}\n" +
            $"En el suelo: {(movement.IsGrounded ? "Sí" : "No")}\n" +
            $"Altura actual: {Mathf.Max(0f, transform.position.y - groundY):0.00} m\n" +
            $"Altura máx. del salto: {maxHeight:0.00} m\n" +
            $"Velocidad: {movement.CurrentSpeed:0.0} m/s\n" +
            $"Estado Animator: {lastState}";
        GUI.Box(new Rect(10, 10, 430, 160), text, style);
    }
}
