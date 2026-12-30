using UnityEngine;

/// <summary>
/// Dispara los sistemas de partículas (creados en el editor) a la vez que SonidoObjeto reproduce el audio.
/// Va en la RAÍZ del prefab, junto a SonidoObjeto. Deja vacío lo que el objeto no use.
/// </summary>
[RequireComponent(typeof(SonidoObjeto))]
public class EfectosObjeto : MonoBehaviour
{
    [Header("Prefabs (se instancian donde ocurre)")]
    [SerializeField] ParticleSystem prefabAgarrar;
    [SerializeField] ParticleSystem prefabImpacto;
    [Tooltip("El efecto de impacto solo aparece si llevas el objeto en la mano.")]
    [SerializeField] bool impactoSoloAgarrado = true;

    [Header("Hijos del objeto")]
    [Tooltip("En bucle mientras se lleva en la mano (arcos de la raqueta).")]
    [SerializeField] ParticleSystem efectoEquipado;
    [Tooltip("Se reproduce al golpear (descarga fuerte).")]
    [SerializeField] ParticleSystem efectoGolpe;
    [Tooltip("Mientras se pulsa el gatillo (nube del spray).")]
    [SerializeField] ParticleSystem efectoUso;

    [Header("Chispazos aleatorios mientras está equipado")]
    [SerializeField] ParticleSystem efectoChispazo;
    [SerializeField] AudioClip[] clipsChispazo;
    [SerializeField] Vector2 intervaloChispazo = new Vector2(0.4f, 1.5f);
    [SerializeField, Range(0f, 1f)] float volumenChispazo = 0.5f;

    SonidoObjeto sonido;
    bool agarrado;
    float siguienteChispazo;

    void Awake() => sonido = GetComponent<SonidoObjeto>();

    void OnEnable()
    {
        sonido.Agarrado += AlAgarrar;
        sonido.Soltado += AlSoltar;
        sonido.UsoIniciado += AlUsar;
        sonido.UsoTerminado += AlDejarDeUsar;
        sonido.Impacto += AlImpactar;
    }

    void OnDisable()
    {
        sonido.Agarrado -= AlAgarrar;
        sonido.Soltado -= AlSoltar;
        sonido.UsoIniciado -= AlUsar;
        sonido.UsoTerminado -= AlDejarDeUsar;
        sonido.Impacto -= AlImpactar;
        agarrado = false;
    }

    void Update()
    {
        if (!agarrado || sonido.Destruyendose || efectoChispazo == null) return;
        if (Time.time < siguienteChispazo) return;

        // Visual y audio salen en el mismo frame
        efectoChispazo.Play(true);
        sonido.ReproducirExtra(clipsChispazo, volumenChispazo);
        ProgramarChispazo();
    }

    void ProgramarChispazo() =>
        siguienteChispazo = Time.time + Random.Range(intervaloChispazo.x, intervaloChispazo.y);

    void AlAgarrar(Vector3 posicion)
    {
        agarrado = true;
        ProgramarChispazo();
        Lanzar(prefabAgarrar, posicion, Quaternion.identity, 1f);
        if (efectoEquipado != null) efectoEquipado.Play(true);
    }

    void AlSoltar()
    {
        agarrado = false;
        Parar(efectoEquipado);
    }

    void AlUsar()
    {
        if (efectoUso != null) efectoUso.Play(true);
    }

    void AlDejarDeUsar() => Parar(efectoUso);

    void AlImpactar(Vector3 punto, Vector3 normal, float intensidad)
    {
        if (impactoSoloAgarrado && !agarrado) return;

        // Un golpe fuerte se ve algo más grande; se separa un poco de la superficie
        Lanzar(prefabImpacto, punto + normal * 0.03f, Quaternion.LookRotation(normal),
               Mathf.Lerp(0.7f, 1.2f, intensidad));
        if (efectoGolpe != null) efectoGolpe.Play(true);
    }

    static void Lanzar(ParticleSystem prefab, Vector3 posicion, Quaternion rotacion, float escala)
    {
        if (prefab == null) return;
        var fx = Instantiate(prefab, posicion, rotacion);
        fx.transform.localScale *= escala;
        fx.Play(true);
        Destroy(fx.gameObject, 2f);
    }

    static void Parar(ParticleSystem p)
    {
        if (p != null) p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}