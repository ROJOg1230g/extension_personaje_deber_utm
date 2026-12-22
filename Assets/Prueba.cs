using UnityEngine;
using UnityEngine.InputSystem;

public class Prueba : MonoBehaviour
{
    [Header("Puntos de Referencia")]
    public Transform puntoA;
    public Transform puntoB;

    [Header("Parámetros Modificables")]
    [Range(10f, 180f)]
    public float anguloConoVision = 60f;
    public float velocidadLerp = 3f;

    private bool moverse = false;

    void Start()
    {
        // Ubicamos el objeto en el Punto A al iniciar
        if (puntoA != null)
        {
            transform.position = puntoA.position;
        }
    }

    void Update()
    {
        if (Keyboard.current == null || puntoB == null) return;

        // TECLA 1: Calcular distancia hacia el Punto B
        if (Keyboard.current.digit1Key.wasPressedThisFrame)
        {
            float distancia = Vector3.Distance(transform.position, puntoB.position);
            Debug.Log($"Distancia hasta Punto B: {distancia:F2} metros");
        }

        // TECLA 2: Verificar si el Punto B está dentro del cono de visión
        if (Keyboard.current.digit2Key.wasPressedThisFrame)
        {
            Vector3 direccionHaciaB = (puntoB.position - transform.position).normalized;
            float productoPunto = Vector3.Dot(transform.forward, direccionHaciaB);
            float umbralCoseno = Mathf.Cos((anguloConoVision * 0.5f) * Mathf.Deg2Rad);

            bool dentroDelCono = productoPunto >= umbralCoseno;
            Debug.Log($" Dot: {productoPunto:F2} (Umbral: {umbralCoseno:F2}) -> {(dentroDelCono ? "✅ DENTRO del cono" : "❌ FUERA del cono")}");
        }

        // TECLA 3: Activar / Detener desplazamiento
        if (Keyboard.current.digit3Key.wasPressedThisFrame)
        {
            moverse = !moverse;
            Debug.Log(moverse ? "▶ Movimiento ACTIVADO hacia Punto B" : "⏸ Movimiento PAUSADO");
        }

        // TECLA R: Reiniciar posición en Punto A
        if (Keyboard.current.rKey.wasPressedThisFrame && puntoA != null)
        {
            moverse = false;
            transform.position = puntoA.position;
            Debug.Log(" Posición reiniciada en Punto A");
        }
    }

    void LateUpdate()
    {
        // Movimiento interpolado de Punto A hacia Punto B
        if (moverse && puntoB != null)
        {
            transform.position = Vector3.Lerp(
                transform.position, 
                puntoB.position, 
                velocidadLerp * Time.deltaTime
            );
        }
    }

    void OnDrawGizmos()
    {
        // Eje frontal (azul) y límites del cono de visión (amarillo)
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, transform.forward * 4f);

        Quaternion rotIzq = Quaternion.Euler(0, -anguloConoVision * 0.5f, 0);
        Quaternion rotDer = Quaternion.Euler(0, anguloConoVision * 0.5f, 0);

        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, rotIzq * transform.forward * 4f);
        Gizmos.DrawRay(transform.position, rotDer * transform.forward * 4f);
    }
}
