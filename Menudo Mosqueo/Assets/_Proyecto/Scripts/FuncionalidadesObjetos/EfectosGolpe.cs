using UnityEngine;

/// <summary>
/// Matamoscas y periódico: destello al coger y golpe cartoon al impactar.
/// Va en la RAÍZ del prefab, junto a SonidoObjeto.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SonidoObjeto))]
public class EfectosGolpe : MonoBehaviour
{
    [Header("Al coger (prefab)")]
    [SerializeField] ParticleSystem prefabAgarrar;

    [Header("Impacto (prefab)")]
    [SerializeField] ParticleSystem prefabImpacto;
    [Tooltip("El efecto de impacto solo aparece si llevas el objeto en la mano.")]
    [SerializeField] bool impactoSoloAgarrado = true;

    SonidoObjeto sonido;
    bool agarrado;

    void Awake() => sonido = GetComponent<SonidoObjeto>();

    void OnEnable()
    {
        sonido.Agarrado += AlAgarrar;
        sonido.Soltado += AlSoltar;
        sonido.Impacto += AlImpactar;
    }

    void OnDisable()
    {
        sonido.Agarrado -= AlAgarrar;
        sonido.Soltado -= AlSoltar;
        sonido.Impacto -= AlImpactar;
        agarrado = false;
    }

    void AlAgarrar(Vector3 posicion)
    {
        agarrado = true;
        Lanzar(prefabAgarrar, posicion, Quaternion.identity, 1f);
    }

    void AlSoltar() => agarrado = false;

    void AlImpactar(Vector3 punto, Vector3 normal, float intensidad)
    {
        if (impactoSoloAgarrado && !agarrado) return;

        // Un golpe fuerte se ve algo más grande; se separa un poco de la superficie
        Lanzar(prefabImpacto, punto + normal * 0.03f, Quaternion.LookRotation(normal),
               Mathf.Lerp(0.7f, 1.2f, intensidad));
    }

    static void Lanzar(ParticleSystem prefab, Vector3 posicion, Quaternion rotacion, float escala)
    {
        if (prefab == null) return;
        var fx = Instantiate(prefab, posicion, rotacion);
        fx.transform.localScale *= escala;
        fx.Play(true);
        Destroy(fx.gameObject, 2f);
    }
}