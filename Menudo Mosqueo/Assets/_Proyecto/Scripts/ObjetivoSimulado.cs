using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Sustituto temporal del sistema de objetivos de tu compañero.
/// Ponlo en un objeto con Collider (con "Is Trigger" o sin él).
/// Cuando un objeto con SonidoObjeto lo toca, dispara su sonido de acierto,
/// lanza un UnityEvent para la lógica de juego y, opcionalmente, destruye
/// el objeto lanzado y/o el objetivo cuando termina el sonido.
///
/// Cuando el sistema real esté listo, basta con que su script llame a
/// SonidoObjeto.ReproducirAcierto() o SonidoObjeto.DestruirTrasAcierto()
/// (ambos se pueden enlazar desde un UnityEvent) y este script se borra.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ObjetivoSimulado : MonoBehaviour
{
    [Header("Sonido propio del objetivo (opcional)")]
    [SerializeField] AudioSource fuenteObjetivo;
    [SerializeField] AudioClip clipAcierto;

    [Header("Tras el acierto (se destruyen al terminar el sonido)")]
    [Tooltip("Destruye el objeto que ha golpeado el objetivo.")]
    [SerializeField] bool destruirObjetoLanzado = true;
    [Tooltip("Destruye este objetivo. Ojo: si el sistema de partículas es hijo suyo, desaparecerá con él.")]
    [SerializeField] bool destruirObjetivo = false;

    [Header("Evento para la lógica de juego")]
    [SerializeField] UnityEvent<GameObject> alAcertar;

    [SerializeField] float cooldown = 0.5f;

    float ultimoAcierto = -99f;

    void OnCollisionEnter(Collision c) => Procesar(c.collider);
    void OnTriggerEnter(Collider otro) => Procesar(otro);

    void Procesar(Collider otro)
    {
        if (Time.time - ultimoAcierto < cooldown) return;

        var sonido = otro.GetComponentInParent<SonidoObjeto>();
        if (sonido == null) return;   // paredes, suelo, mano... no cuentan

        ultimoAcierto = Time.time;

        // Sonido del objetivo
        float duracionObjetivo = 0f;
        if (fuenteObjetivo != null && clipAcierto != null)
        {
            fuenteObjetivo.PlayOneShot(clipAcierto);
            duracionObjetivo = clipAcierto.length / Mathf.Max(0.1f, Mathf.Abs(fuenteObjetivo.pitch));
        }

        // Sonido del objeto lanzado (y su destrucción, si procede)
        if (destruirObjetoLanzado) sonido.DestruirTrasAcierto();
        else sonido.ReproducirAcierto();

        alAcertar?.Invoke(sonido.gameObject);

        if (destruirObjetivo)
            SonidoObjeto.OcultarYDestruir(gameObject, duracionObjetivo);
    }
}