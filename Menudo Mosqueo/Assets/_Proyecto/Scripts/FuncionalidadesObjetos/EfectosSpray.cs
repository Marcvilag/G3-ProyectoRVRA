using UnityEngine;

/// <summary>
/// Spray: destello al coger y nube mientras se pulsa el gatillo.
/// Va en la RAÍZ del prefab, junto a SonidoObjeto.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SonidoObjeto))]
public class EfectosSpray : MonoBehaviour
{
    [Header("Al coger (prefab)")]
    [SerializeField] ParticleSystem prefabAgarrar;

    [Header("Hijo del spray")]
    [SerializeField] ParticleSystem efectoUso;

    SonidoObjeto sonido;

    void Awake() => sonido = GetComponent<SonidoObjeto>();

    void OnEnable()
    {
        sonido.Agarrado += AlAgarrar;
        sonido.UsoIniciado += AlUsar;
        sonido.UsoTerminado += AlDejarDeUsar;
    }

    void OnDisable()
    {
        sonido.Agarrado -= AlAgarrar;
        sonido.UsoIniciado -= AlUsar;
        sonido.UsoTerminado -= AlDejarDeUsar;
        Parar(efectoUso);
    }

    void AlAgarrar(Vector3 posicion)
    {
        if (prefabAgarrar == null) return;
        var fx = Instantiate(prefabAgarrar, posicion, Quaternion.identity);
        fx.Play(true);
        Destroy(fx.gameObject, 2f);
    }

    void AlUsar()
    {
        if (efectoUso != null) efectoUso.Play(true);
    }

    void AlDejarDeUsar() => Parar(efectoUso);

    static void Parar(ParticleSystem p)
    {
        if (p != null) p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}