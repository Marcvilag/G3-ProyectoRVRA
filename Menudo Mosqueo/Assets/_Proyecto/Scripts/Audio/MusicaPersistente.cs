using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MusicaPersistente : MonoBehaviour
{
    public static MusicaPersistente Instance { get; private set; }

    [Tooltip("Nombres exactos de las escenas donde la música debe seguir sonando")]
    [SerializeField] string[] escenasPermitidas = { "PruebasMenuVR", "PruebaEscenario" };
    [SerializeField] float duracionFundidoSalida = 1.5f;

    public MusicaDiaNoche Control { get; private set; }

    bool saliendo;
    Coroutine rutinaSalida;

    void Awake()
    {
        if (Instance != null)
        {
            // Copia de la escena: se desactiva antes de que corra su Start y se destruye.
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Control = GetComponent<MusicaDiaNoche>();
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            Instance = null;
        }
    }

    void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (EsPermitida(escena.name))
        {
            // Si volvemos a una escena válida a mitad de fundido, cancelamos la salida
            // (antes la música se destruía igualmente y la copia de la escena ya se había autodestruido).
            if (saliendo) CancelarSalida();
            return;
        }

        if (saliendo) return;
        rutinaSalida = StartCoroutine(FundirYDestruir());
    }

    bool EsPermitida(string nombre)
    {
        foreach (var n in escenasPermitidas)
            if (n == nombre) return true;
        return false;
    }

    void CancelarSalida()
    {
        if (rutinaSalida != null) StopCoroutine(rutinaSalida);
        rutinaSalida = null;
        saliendo = false;
        if (Control != null) Control.SetMultiplicador(1f);
    }

    IEnumerator FundirYDestruir()
    {
        saliendo = true;
        float duracion = Mathf.Max(0.01f, duracionFundidoSalida);
        float t = 0f;

        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            if (Control != null) Control.SetMultiplicador(1f - t / duracion);
            yield return null;
        }

        Destroy(gameObject);
    }
}