using System.Collections.Generic;
using UnityEngine;

// Pasillo infinito en línea recta.
// El primer tramo es siempre el mismo; los demás salen al azar, sin repetir dos iguales seguidos.
// Los tramos que quedan atrás se desactivan y se reutilizan al final del pasillo.
public class GeneradorPasillos : MonoBehaviour
{
    [Header("Tramos")]
    public GameObject primerTramo;          // el que siempre sale pegado al dormitorio
    public GameObject[] variantes;          // las 4 variantes de pasillo
    public int copiasPorVariante = 2;

    [Header("Jugador")]
    public Transform jugador;               // la Main Camera del XR Origin

    [Header("Ajustes")]
    public int tramosActivos = 5;           // cuántos tramos hay a la vez
    public int tramosDetras = 1;            // cuántos se dejan detrás del jugador
    public float largoTramo = 10f;
    public int tramosSinArma = 1;           // los primeros tramos, sin arma

    [Header("Tapas (opcionales)")]
    public Transform fondoDelante;          // tapa oscura al final del pasillo
    public Transform fondoDetras;           // tapa oscura detrás, cuando el dormitorio ya no está

    class Tramo { public GameObject obj; public int tipo; public Transform salida; }

    readonly List<Tramo> activos = new();
    readonly List<Tramo> reserva = new();
    Vector3 siguientePos;
    Quaternion siguienteRot;
    int ultimoTipo = -1;
    int colocados;

    void Start()
    {
        if (jugador == null) jugador = Camera.main.transform;
        if (fondoDetras) fondoDetras.gameObject.SetActive(false);

        // 1. Todas las copias al principio, desactivadas: así no hay tirones durante la partida
        for (int t = 0; t < variantes.Length; t++)
            for (int c = 0; c < copiasPorVariante; c++)
                reserva.Add(Crear(variantes[t], t));

        // 2. El primer tramo, siempre el mismo, en la puerta del dormitorio
        siguientePos = transform.position;
        siguienteRot = transform.rotation;
        Colocar(Crear(primerTramo, System.Array.IndexOf(variantes, primerTramo)));

        // 3. El resto, al azar
        while (activos.Count < tramosActivos) Colocar(ElegirDeReserva());
    }

    void Update()
    {
        // ¿Cuánto ha avanzado el jugador desde el inicio del tramo más antiguo?
        Transform primero = activos[0].obj.transform;
        float avance = Vector3.Dot(jugador.position - primero.position, primero.forward);

        // Si ya lo ha dejado bastante atrás, se recicla y se coloca uno nuevo al final
        if (avance > largoTramo * (tramosDetras + 1))
        {
            Tramo viejo = activos[0];
            viejo.obj.SetActive(false);
            activos.RemoveAt(0);
            reserva.Add(viejo);
            Colocar(ElegirDeReserva());

            // Tapa de atrás: al principio del tramo que ahora es el más antiguo
            if (fondoDetras)
            {
                fondoDetras.gameObject.SetActive(true);
                fondoDetras.SetPositionAndRotation(activos[0].obj.transform.position, activos[0].obj.transform.rotation);
            }
        }
    }

    // Crea una copia desactivada y guarda dónde está su Salida
    Tramo Crear(GameObject prefab, int tipo)
    {
        var obj = Instantiate(prefab, transform);
        obj.SetActive(false);
        Transform salida = null;
        foreach (var t in obj.GetComponentsInChildren<Transform>(true))
            if (t.name == "Salida") { salida = t; break; }
        return new Tramo { obj = obj, tipo = tipo, salida = salida };
    }

    // Elige un tramo al azar que no sea de la misma variante que el último colocado
    Tramo ElegirDeReserva()
    {
        var opciones = reserva.FindAll(t => t.tipo != ultimoTipo);
        if (opciones.Count == 0) opciones = reserva;
        var elegido = opciones[Random.Range(0, opciones.Count)];
        reserva.Remove(elegido);
        return elegido;
    }

    // Pone el tramo al final del pasillo y apunta dónde irá el siguiente
    void Colocar(Tramo tramo)
    {
        tramo.obj.transform.SetPositionAndRotation(siguientePos, siguienteRot);
        tramo.obj.SetActive(true);
        activos.Add(tramo);
        ultimoTipo = tramo.tipo;
        var armas = tramo.obj.GetComponent<PasilloArmas>();
        if (armas) armas.Preparar(colocados >= tramosSinArma);
        colocados++;

        if (tramo.salida) { siguientePos = tramo.salida.position; siguienteRot = tramo.salida.rotation; }
        else siguientePos += siguienteRot * Vector3.forward * largoTramo;

        if (fondoDelante) fondoDelante.SetPositionAndRotation(siguientePos, siguienteRot);
    }
}