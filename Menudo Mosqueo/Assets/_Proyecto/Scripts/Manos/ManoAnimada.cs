using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Anima una mano (modelo de XR Hands) con los botones del mando:
///  - Agarre (grip): cierra corazón, anular, meñique y pulgar.
///  - Gatillo (trigger): cierra el índice.
/// Solo agarre = señalar. Agarre + gatillo = puño.
///
/// Lo coloca la herramienta "Herramientas > Manos VR". Para recolocar la mano
/// respecto al mando, mueve o gira el Transform de este mismo objeto.
/// </summary>
[DisallowMultipleComponent]
public class ManoAnimada : MonoBehaviour
{
    [Header("Entrada (0 = suelto, 1 = pulsado)")]
    [SerializeField] InputActionReference agarre;
    [SerializeField] InputActionReference gatillo;

    [Header("Modelo")]
    [Tooltip("Activado: huesos L_. Desactivado: huesos R_.")]
    [SerializeField] bool esIzquierda;

    [Header("Grados que se dobla cada articulación al cerrar")]
    [Tooltip("X = nudillo, Y = articulación media, Z = punta")]
    [SerializeField] Vector3 cierreDedos = new Vector3(58f, 65f, 40f);
    [Tooltip("X = base, Y = articulación media, Z = punta")]
    [SerializeField] Vector3 cierrePulgar = new Vector3(8f, 22f, 38f);

    [Header("Suavizado")]
    [Tooltip("Velocidad con la que los dedos siguen al botón.")]
    [SerializeField, Min(1f)] float velocidad = 18f;

    static readonly string[] nombresDedos = { "Index", "Middle", "Ring", "Little" };

    // [dedo, articulación]; la fila 4 es el pulgar
    readonly Transform[,] huesos = new Transform[5, 3];
    readonly Quaternion[,] reposo = new Quaternion[5, 3];

    float valorAgarre;
    float valorGatillo;

    /// <summary>La usa la herramienta de editor para enlazarlo todo.</summary>
    public void Configurar(bool izquierda, InputActionReference accionAgarre, InputActionReference accionGatillo)
    {
        esIzquierda = izquierda;
        agarre = accionAgarre;
        gatillo = accionGatillo;
    }

    void Awake()
    {
        string lado = esIzquierda ? "L_" : "R_";
        for (int d = 0; d < 4; d++)
        {
            Guardar(d, 0, lado + nombresDedos[d] + "Proximal");
            Guardar(d, 1, lado + nombresDedos[d] + "Intermediate");
            Guardar(d, 2, lado + nombresDedos[d] + "Distal");
        }
        Guardar(4, 0, lado + "ThumbMetacarpal");
        Guardar(4, 1, lado + "ThumbProximal");
        Guardar(4, 2, lado + "ThumbDistal");
    }

    void Guardar(int dedo, int articulacion, string nombre)
    {
        Transform hueso = Buscar(transform, nombre);
        if (hueso == null)
        {
            Debug.LogWarning($"{name}: no encuentro el hueso '{nombre}'.", this);
            return;
        }
        huesos[dedo, articulacion] = hueso;
        reposo[dedo, articulacion] = hueso.localRotation;
    }

    static Transform Buscar(Transform raiz, string nombre)
    {
        if (raiz.name == nombre) return raiz;
        foreach (Transform hijo in raiz)
        {
            Transform encontrado = Buscar(hijo, nombre);
            if (encontrado != null) return encontrado;
        }
        return null;
    }

    void Update()
    {
        float t = 1f - Mathf.Exp(-velocidad * Time.deltaTime);
        valorAgarre = Mathf.Lerp(valorAgarre, Leer(agarre), t);
        valorGatillo = Mathf.Lerp(valorGatillo, Leer(gatillo), t);

        Doblar(0, valorGatillo, cierreDedos);
        Doblar(1, valorAgarre, cierreDedos);
        Doblar(2, valorAgarre, cierreDedos);
        Doblar(3, valorAgarre, cierreDedos);
        Doblar(4, valorAgarre, cierrePulgar);
    }

    static float Leer(InputActionReference referencia)
    {
        if (referencia == null || referencia.action == null) return 0f;
        return Mathf.Clamp01(referencia.action.ReadValue<float>());
    }

    // En este modelo cada hueso apunta a la punta del dedo con +Z,
    // así que girar en +X lo dobla hacia la palma en las dos manos.
    void Doblar(int dedo, float cantidad, Vector3 grados)
    {
        for (int a = 0; a < 3; a++)
        {
            if (huesos[dedo, a] == null) continue;
            huesos[dedo, a].localRotation =
                reposo[dedo, a] * Quaternion.Euler(grados[a] * cantidad, 0f, 0f);
        }
    }
}
