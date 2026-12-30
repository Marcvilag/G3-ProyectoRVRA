using UnityEngine;

/// <summary>
/// Raqueta eléctrica: arcos y chispazos mientras se lleva, descarga fuerte al golpear.
/// Va en la RAÍZ del prefab, junto a SonidoObjeto.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SonidoObjeto))]
public class EfectosRaqueta : MonoBehaviour
{
    [Header("Al coger (prefab)")]
    [SerializeField] ParticleSystem prefabAgarrar;

    [Header("Impacto (prefab)")]
    [SerializeField] ParticleSystem prefabImpacto;
    [Tooltip("Segundo efecto en el mismo punto: la marca de quemadura.")]
    [SerializeField] ParticleSystem prefabQuemadura;
    [Tooltip("El efecto de impacto solo aparece si llevas el objeto en la mano.")]
    [SerializeField] bool impactoSoloAgarrado = true;

    [Header("Hijos de la raqueta")]
    [SerializeField] ParticleSystem efectoEquipado;
    [SerializeField] ParticleSystem efectoGolpe;

    [Header("Chispazos aleatorios")]
    [SerializeField] ParticleSystem efectoChispazo;
    [SerializeField] AudioClip[] clipsChispazo;
    [SerializeField] Vector2 intervaloChispazo = new Vector2(0.4f, 1.5f);
    [SerializeField, Range(0f, 1f)] float volumenChispazo = 0.5f;

    [Header("Gatillo")]
    [Tooltip("Cada cuánto salta un chispazo mientras mantienes el gatillo.")]
    [SerializeField] float intervaloGatillo = 0.2f;

    SonidoObjeto sonido;
    bool agarrado;
    bool gatillo;
    float siguienteChispazo;

    void Awake() => sonido = GetComponent<SonidoObjeto>();

    void OnEnable()
    {
        sonido.Agarrado += AlAgarrar;
        sonido.Soltado += AlSoltar;
        sonido.Impacto += AlImpactar;
        sonido.UsoIniciado += AlUsar;
        sonido.UsoTerminado += AlDejarDeUsar;
    }

    void OnDisable()
    {
        sonido.Agarrado -= AlAgarrar;
        sonido.Soltado -= AlSoltar;
        sonido.Impacto -= AlImpactar;
        sonido.UsoIniciado -= AlUsar;
        sonido.UsoTerminado -= AlDejarDeUsar;
        gatillo = false;
        agarrado = false;
    }

    void Update()
    {
        if (sonido.Destruyendose || (!agarrado && !gatillo)) return;
        if (Time.time < siguienteChispazo) return;

        Chispazo();
        ProgramarChispazo();
    }

    // Visual y audio salen en el mismo frame
    void Chispazo()
    {
        if (efectoChispazo == null) return;
        efectoChispazo.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        efectoChispazo.Play(true);
        sonido.ReproducirExtra(clipsChispazo, volumenChispazo);
    }

    void ProgramarChispazo() =>
        siguienteChispazo = Time.time + (gatillo
            ? intervaloGatillo
            : Random.Range(intervaloChispazo.x, intervaloChispazo.y));

    void AlUsar()
    {
        gatillo = true;
        Chispazo();           // el primero, al instante
        ProgramarChispazo();
    }

    void AlDejarDeUsar()
    {
        if (!gatillo) return;
        gatillo = false;
        ProgramarChispazo();  // vuelve a los chispazos aleatorios
    }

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
        gatillo = false;
        Parar(efectoEquipado);
    }

    void AlImpactar(Vector3 punto, Vector3 normal, float intensidad)
    {
        if (impactoSoloAgarrado && !agarrado) return;

        // Un golpe fuerte se ve algo más grande; se separa un poco de la superficie
        Lanzar(prefabImpacto, punto + normal * 0.005f, Quaternion.LookRotation(normal),
               Mathf.Lerp(0.7f, 1.2f, intensidad));
        Lanzar(prefabQuemadura, punto + normal * 0.005f, Quaternion.LookRotation(normal), 1f);
        Chispazo();   // chispazos (y su sonido) también al golpear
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