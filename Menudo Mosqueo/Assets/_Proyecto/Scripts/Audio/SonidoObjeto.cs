using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;               // Eventos (SelectEnterEventArgs...) en XRI 3.x
using UnityEngine.XR.Interaction.Toolkit.Interactables; // XRBaseInteractable en XRI 3.x
using Random = UnityEngine.Random;

public enum ModoUso { Ninguno, UnaVez, Bucle }

/// <summary>
/// Un único componente para todos los objetos con sonido:
/// agarrar / soltar / usar (gatillo) / impactos / acierto en objetivo.
/// Ponlo en la RAÍZ del prefab (junto al Rigidbody y al XRGrabInteractable o XRSimpleInteractable),
/// porque OnCollisionEnter se recibe en el objeto que tiene el Rigidbody.
/// Además lanza eventos para que otros scripts (EfectosObjeto) vayan sincronizados con el audio.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class SonidoObjeto : MonoBehaviour
{
    [Header("Agarrar / soltar")]
    [SerializeField] AudioClip[] clipsAgarrar;
    [Tooltip("Si se rellena, cada agarre alterna entre 'Agarrar' y este (puertas/cajones: abrir y cerrar).")]
    [SerializeField] AudioClip[] clipsAgarrarAlterno;
    [SerializeField] AudioClip[] clipsSoltar;

    [Header("Usar (gatillo / Activate)")]
    [SerializeField] ModoUso modoUso = ModoUso.Ninguno;
    [Tooltip("Modo UnaVez: un sonido por cada pulsación (disparo, clic...).")]
    [SerializeField] AudioClip[] clipsUsar;
    [Tooltip("Modo Bucle: suena mientras el gatillo está pulsado (ventilador, taladro...).")]
    [SerializeField] AudioClip clipBucle;
    [SerializeField] float fundidoBucle = 0.08f;
    [Tooltip("El 'Clip Bucle' suena mientras el objeto está agarrado (raqueta eléctrica).")]
    [SerializeField] bool bucleAlAgarrar;

    [Header("Impactos (colisiones)")]
    [SerializeField] AudioClip[] clipsImpacto;
    [Tooltip("Por debajo de esta velocidad relativa (m/s) no suena nada (evita ruido al rodar o apoyarse).")]
    [SerializeField] float velocidadMinima = 0.6f;
    [Tooltip("A esta velocidad o más, el impacto suena al volumen máximo.")]
    [SerializeField] float velocidadMaxima = 6f;
    [SerializeField] Vector2 rangoVolumenImpacto = new Vector2(0.2f, 1f);
    [SerializeField] float cooldownImpacto = 0.08f;
    [SerializeField] float tiempoGraciaTrasAgarrar = 0.15f;

    [Header("Acierto en objetivo")]
    [SerializeField] AudioClip[] clipsAcierto;

    [Header("General")]
    [SerializeField, Range(0f, 0.3f)] float variacionPitch = 0.08f;
    [SerializeField, Range(0f, 1f)] float volumenGeneral = 1f;

    // ---------- Eventos para efectos visuales ----------
    public event Action<Vector3> Agarrado;               // posición de la mano
    public event Action Soltado;
    public event Action UsoIniciado;
    public event Action UsoTerminado;
    public event Action<Vector3, Vector3, float> Impacto; // punto, normal, intensidad 0-1

    public bool Destruyendose => destruyendose;

    AudioSource fuente;
    AudioSource fuenteBucle;
    XRBaseInteractable interactable;

    bool alternoSiguiente;
    bool bucleActivo;
    bool destruyendose;
    float tiempoInicio;
    float ultimoImpacto;
    float noImpactarHasta;

    // Límite global de impactos simultáneos (protege la CPU y el oído)
    static int impactosEnVentana;
    static float inicioVentana;
    const int MaxImpactosVentana = 6;
    const float DuracionVentana = 0.25f;

    // Se llama al añadir el componente: deja el AudioSource listo para 3D / VR
    void Reset()
    {
        var a = GetComponent<AudioSource>();
        a.playOnAwake = false;
        a.loop = false;
        a.spatialBlend = 1f;
        a.rolloffMode = AudioRolloffMode.Logarithmic;
        a.minDistance = 0.5f;
        a.maxDistance = 15f;
        a.dopplerLevel = 0f;
        a.spread = 0f;
    }

    void Awake()
    {
        fuente = GetComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.loop = false;
        interactable = GetComponent<XRBaseInteractable>();
        tiempoInicio = Time.time;

#if UNITY_EDITOR
        if (fuente.outputAudioMixerGroup == null)
            Debug.LogWarning($"[SonidoObjeto] '{name}': el AudioSource no tiene Output (grupo SFX). No obedecerá al volumen del Mixer.", this);
        if (interactable == null)
            Debug.LogWarning($"[SonidoObjeto] '{name}': no hay XRGrabInteractable/XRSimpleInteractable. Solo funcionarán los impactos.", this);
#endif

        if ((modoUso == ModoUso.Bucle || bucleAlAgarrar) && clipBucle != null)
        {
            fuenteBucle = gameObject.AddComponent<AudioSource>();
            fuenteBucle.clip = clipBucle;
            fuenteBucle.loop = true;
            fuenteBucle.playOnAwake = false;
            fuenteBucle.volume = 0f;
            fuenteBucle.outputAudioMixerGroup = fuente.outputAudioMixerGroup;
            fuenteBucle.spatialBlend = fuente.spatialBlend;
            fuenteBucle.rolloffMode = fuente.rolloffMode;
            fuenteBucle.minDistance = fuente.minDistance;
            fuenteBucle.maxDistance = fuente.maxDistance;
            fuenteBucle.dopplerLevel = fuente.dopplerLevel;
            fuenteBucle.spread = fuente.spread;
        }
    }

    void OnEnable()
    {
        if (interactable == null) return;
        interactable.selectEntered.AddListener(AlSeleccionar);
        interactable.selectExited.AddListener(AlDeseleccionar);
        interactable.activated.AddListener(AlActivar);
        interactable.deactivated.AddListener(AlDesactivar);
    }

    void OnDisable()
    {
        if (interactable != null)
        {
            interactable.selectEntered.RemoveListener(AlSeleccionar);
            interactable.selectExited.RemoveListener(AlDeseleccionar);
            interactable.activated.RemoveListener(AlActivar);
            interactable.deactivated.RemoveListener(AlDesactivar);
        }
        bucleActivo = false;
        if (fuenteBucle != null) fuenteBucle.Stop();
    }

    // ---------- Eventos XR ----------

    void AlSeleccionar(SelectEnterEventArgs args) =>
        Agarrar(args.interactorObject.GetAttachTransform(args.interactableObject).position);

    void AlDeseleccionar(SelectExitEventArgs _)
    {
        if (destruyendose) return;   // la deselección forzada al destruir no debe sonar
        DetenerBucle();   // por si se suelta con el gatillo aún pulsado
        ReproducirSoltar();
    }

    void AlActivar(ActivateEventArgs _) => ReproducirUsar();

    void AlDesactivar(DeactivateEventArgs _)
    {
        if (!bucleAlAgarrar) bucleActivo = false; // el zumbido de "agarrado" no se corta con el gatillo
        UsoTerminado?.Invoke();
    }

    // ---------- API pública (también útil para UnityEvents u otros scripts) ----------

    public void ReproducirAgarrar() => Agarrar(transform.position);

    void Agarrar(Vector3 posicion)
    {
        noImpactarHasta = Time.time + tiempoGraciaTrasAgarrar;

        if (clipsAgarrarAlterno != null && clipsAgarrarAlterno.Length > 0)
        {
            Reproducir(alternoSiguiente ? clipsAgarrarAlterno : clipsAgarrar, 1f);
            alternoSiguiente = !alternoSiguiente;
        }
        else
        {
            Reproducir(clipsAgarrar, 1f);
        }

        if (bucleAlAgarrar) IniciarBucle();
        Agarrado?.Invoke(posicion);
    }

    public void ReproducirSoltar()
    {
        Reproducir(clipsSoltar, 1f);
        Soltado?.Invoke();
    }

    public void ReproducirUsar()
    {
        if (modoUso == ModoUso.UnaVez) Reproducir(clipsUsar, 1f);
        else if (modoUso == ModoUso.Bucle) IniciarBucle();
        UsoIniciado?.Invoke();
    }

    public void ReproducirAcierto() => Reproducir(clipsAcierto, 1f);

    /// <summary>Para sonidos puntuales pedidos por otros scripts (chispazos).</summary>
    public void ReproducirExtra(AudioClip[] clips, float volumen) => Reproducir(clips, volumen);

    /// <summary>Reproduce el sonido de acierto y destruye el objeto cuando termina.</summary>
    public void DestruirTrasAcierto()
    {
        if (destruyendose) return;
        float duracion = Reproducir(clipsAcierto, 1f);
        OcultarYDestruir(gameObject, duracion);
    }

    public void IniciarBucle()
    {
        if (fuenteBucle == null) return;
        bucleActivo = true;
        if (!fuenteBucle.isPlaying)
        {
            fuenteBucle.volume = 0f;
            fuenteBucle.Play();
        }
    }

    public void DetenerBucle()
    {
        bucleActivo = false;
        UsoTerminado?.Invoke();
    }

    // ---------- Bucle con fundido (evita clics al empezar/parar) ----------

    void Update()
    {
        if (fuenteBucle == null) return;

        float objetivo = bucleActivo ? volumenGeneral : 0f;
        if (!Mathf.Approximately(fuenteBucle.volume, objetivo))
        {
            float paso = fundidoBucle > 0f
                ? Time.unscaledDeltaTime / fundidoBucle * Mathf.Max(volumenGeneral, 0.01f)
                : 1f;
            fuenteBucle.volume = Mathf.MoveTowards(fuenteBucle.volume, objetivo, paso);
        }
        else if (!bucleActivo && fuenteBucle.isPlaying)
        {
            fuenteBucle.Stop();
        }
    }

    // ---------- Impactos ----------

    void OnCollisionEnter(Collision c)
    {
        if (c.contactCount == 0) return;
        var contacto = c.GetContact(0);
        ImpactoManual(contacto.point, contacto.normal, c.relativeVelocity.magnitude);
    }

    /// <summary>Público para poder llamarlo también desde un trigger (p. ej. al golpear una mosca).</summary>
    public void ImpactoManual(Vector3 punto, Vector3 normal, float v)
    {
        if (destruyendose) return;
        bool hayClips = clipsImpacto != null && clipsImpacto.Length > 0;
        if (!hayClips && Impacto == null) return;

        float ahora = Time.time;
        if (ahora - tiempoInicio < 0.5f) return;        // ignora el "asentamiento" al cargar la escena
        if (ahora < noImpactarHasta) return;            // ignora el contacto con la mano al agarrar
        if (ahora - ultimoImpacto < cooldownImpacto) return;
        if (v < velocidadMinima) return;

        if (ahora < inicioVentana || ahora - inicioVentana > DuracionVentana)
        {
            inicioVentana = ahora;
            impactosEnVentana = 0;
        }
        if (impactosEnVentana >= MaxImpactosVentana) return;
        impactosEnVentana++;
        ultimoImpacto = ahora;

        float t = Mathf.InverseLerp(velocidadMinima, velocidadMaxima, v);
        Reproducir(clipsImpacto, Mathf.Lerp(rangoVolumenImpacto.x, rangoVolumenImpacto.y, t));
        Impacto?.Invoke(punto, normal, t);
    }

    // ---------- Núcleo ----------

    // Devuelve lo que tarda en sonar el clip (0 si no hay nada que reproducir)
    float Reproducir(AudioClip[] clips, float volumen)
    {
        if (clips == null || clips.Length == 0) return 0f;
        var clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return 0f;

        fuente.pitch = 1f + Random.Range(-variacionPitch, variacionPitch);
        fuente.PlayOneShot(clip, volumen * volumenGeneral);
        return clip.length / Mathf.Max(0.1f, Mathf.Abs(fuente.pitch));
    }

    /// <summary>
    /// Hace "desaparecer" un objeto al instante (sin renderers, sin colliders, soltado y congelado)
    /// y lo destruye pasado 'retraso' segundos, para que su sonido no se corte.
    /// </summary>
    public static void OcultarYDestruir(GameObject go, float retraso)
    {
        if (go == null) return;

        var so = go.GetComponent<SonidoObjeto>();
        if (so != null)
        {
            so.destruyendose = true;
            so.DetenerBucle();
        }

        foreach (var i in go.GetComponentsInChildren<XRBaseInteractable>()) i.enabled = false; // suelta el objeto de la mano
        foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var p in go.GetComponentsInChildren<ParticleSystem>()) p.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            if (!(r is ParticleSystemRenderer)) r.enabled = false; // las partículas vivas terminan solas

        var rb = go.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        Destroy(go, Mathf.Max(0f, retraso));
    }

    // ---------- Pruebas desde el Inspector (en Play Mode: clic derecho en el componente) ----------

    [ContextMenu("Probar: agarrar")] void TestAgarrar() => ReproducirAgarrar();
    [ContextMenu("Probar: soltar")] void TestSoltar() { DetenerBucle(); ReproducirSoltar(); }
    [ContextMenu("Probar: usar (pulsar)")] void TestUsar() => ReproducirUsar();
    [ContextMenu("Probar: usar (soltar gatillo)")] void TestUsarFin() => DetenerBucle();
    [ContextMenu("Probar: impacto")] void TestImpacto() => ImpactoManual(transform.position, Vector3.up, velocidadMaxima);
    [ContextMenu("Probar: acierto")] void TestAcierto() => ReproducirAcierto();
}