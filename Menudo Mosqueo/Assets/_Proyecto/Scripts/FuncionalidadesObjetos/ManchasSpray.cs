using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Deja manchas en el escenario mientras se pulsa el gatillo del spray.
/// Va en la RAÍZ del spray, junto a SonidoObjeto.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SonidoObjeto))]
public class ManchasSpray : MonoBehaviour
{
    [SerializeField] ParticleSystem prefabMancha;
    [Tooltip("Su eje Z (azul) debe apuntar hacia donde dispara. Sirve el hijo de la nube.")]
    [SerializeField] Transform boquilla;
    [Tooltip("Solo se manchan estas capas (el escenario fijo).")]
    [SerializeField] LayerMask superficies;
    [SerializeField] float alcance = 1.2f;
    [SerializeField, Range(0f, 30f)] float dispersion = 10f;
    [SerializeField] float intervalo = 0.2f;
    [SerializeField] int maximoManchas = 20;

    SonidoObjeto sonido;
    readonly Queue<ParticleSystem> manchas = new Queue<ParticleSystem>();
    bool pulsado;
    float siguiente;

    void Awake() => sonido = GetComponent<SonidoObjeto>();

    void OnEnable()
    {
        sonido.UsoIniciado += Empezar;
        sonido.UsoTerminado += Terminar;
    }

    void OnDisable()
    {
        sonido.UsoIniciado -= Empezar;
        sonido.UsoTerminado -= Terminar;
        pulsado = false;
    }

    void Empezar() => pulsado = true;
    void Terminar() => pulsado = false;

    void Update()
    {
        if (!pulsado || Time.time < siguiente) return;
        if (prefabMancha == null || boquilla == null) return;
        siguiente = Time.time + intervalo;

        // Dirección con un poco de dispersión para que no caigan todas en el mismo punto
        Vector2 desvio = Random.insideUnitCircle * dispersion;
        Vector3 direccion = boquilla.rotation * Quaternion.Euler(desvio.x, desvio.y, 0f) * Vector3.forward;

        Debug.DrawRay(boquilla.position, direccion * alcance, Color.red, 2f);
        Debug.Log($"Spray | toca escenario: {Physics.Raycast(boquilla.position, direccion, alcance, superficies, QueryTriggerInteraction.Ignore)}");

        if (Physics.Raycast(boquilla.position, direccion, out RaycastHit golpe, alcance,
                            superficies, QueryTriggerInteraction.Ignore))
            Colocar(golpe.point + golpe.normal * 0.005f, Quaternion.LookRotation(golpe.normal));
    }

    void Colocar(Vector3 posicion, Quaternion rotacion)
    {
        // Al llegar al máximo se reutiliza la mancha más antigua
        ParticleSystem mancha = manchas.Count >= maximoManchas
            ? manchas.Dequeue()
            : Instantiate(prefabMancha);

        mancha.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        mancha.transform.SetPositionAndRotation(posicion, rotacion);
        mancha.Play(true);
        manchas.Enqueue(mancha);
    }

    void OnDestroy()
    {
        foreach (var m in manchas)
            if (m != null) Destroy(m.gameObject);
    }
}