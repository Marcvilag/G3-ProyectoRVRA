using UnityEngine;
using UnityEngine.XR.Management;

/// <summary>
/// Enciende el XR Interaction Simulator solo cuando no hay gafas funcionando.
/// Si estuviera siempre activo, interferiría con el casco y los mandos reales.
/// El simulador debe empezar DESACTIVADO en la escena.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class SimuladorSinGafas : MonoBehaviour
{
    public enum Modo
    {
        Automatico,
        SiempreSimulador,
        NuncaSimulador
    }

    [Tooltip("Automatico: usa las gafas si hay, y si no, el simulador.")]
    [SerializeField] Modo modo = Modo.Automatico;
    [SerializeField] GameObject simulador;

    public void Configurar(GameObject objetoSimulador) => simulador = objetoSimulador;

    void Awake()
    {
        if (simulador == null) return;

        bool usar = Application.isEditor &&
                    (modo == Modo.SiempreSimulador || (modo == Modo.Automatico && !HayGafas()));

        simulador.SetActive(usar);
        Debug.Log(usar
            ? "[Manos VR] Sin gafas: simulador activado."
            : "[Manos VR] Simulador desactivado: se usan las gafas.");
    }

    // OpenXR solo deja un "loader" activo si ha podido arrancar con un casco.
    static bool HayGafas()
    {
        XRGeneralSettings ajustes = XRGeneralSettings.Instance;
        return ajustes != null && ajustes.Manager != null && ajustes.Manager.activeLoader != null;
    }
}
