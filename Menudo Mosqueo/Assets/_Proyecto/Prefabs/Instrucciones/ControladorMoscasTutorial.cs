using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ControladorMoscasTutorial : MonoBehaviour
{
    [Header("Referencias de la Hierarchy")]
    public Transform enjambre1;
    public Transform enjambre2;
    public AudioSource zumbido1;
    public AudioSource zumbido2;

    [Header("Ajustes de reaparición")]
    public float tiempoReaparicion = 3f;
    public float radioColisionMosca = 0.08f; // Ajusta si cuesta darles

    private List<GameObject> moscas1 = new List<GameObject>();
    private List<GameObject> moscas2 = new List<GameObject>();

    private int objetivo1 = 1;
    private int objetivo2 = 0;

    IEnumerator Start()
    {
        
        yield return null;

        PrepararEnjambre(enjambre1, moscas1, 1);
        PrepararEnjambre(enjambre2, moscas2, 2);

        EstablecerCantidades(1, 0); 
    }

    void PrepararEnjambre(Transform padre, List<GameObject> lista, int numEnjambre)
    {
        for (int i = 0; i < padre.childCount; i++)
        {
            GameObject mosca = padre.GetChild(i).gameObject;
            lista.Add(mosca);

           
            if (mosca.GetComponent<Collider>() == null)
            {
                SphereCollider col = mosca.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = radioColisionMosca;
            }

           
            MoscaGolpeable golpeable = mosca.AddComponent<MoscaGolpeable>();
            golpeable.controlador = this;
            golpeable.numEnjambre = numEnjambre;
            golpeable.indice = i;
        }
    }

    public void EstablecerCantidades(int cant1, int cant2)
    {
        StopAllCoroutines();
        objetivo1 = cant1;
        objetivo2 = cant2;

        ActualizarVisibilidad(moscas1, objetivo1);
        ActualizarVisibilidad(moscas2, objetivo2);
        ActualizarAudios();
    }

    void ActualizarVisibilidad(List<GameObject> lista, int cantidad)
    {
        for (int i = 0; i < lista.Count; i++)
        {
            lista[i].SetActive(i < cantidad);
        }
    }

    public void MoscaMatada(GameObject mosca, int numEnjambre, int indice)
    {
        mosca.SetActive(false);
        ActualizarAudios();
        StartCoroutine(ReaparecerMosca(mosca, numEnjambre, indice));
    }

    IEnumerator ReaparecerMosca(GameObject mosca, int numEnjambre, int indice)
    {
        yield return new WaitForSeconds(tiempoReaparicion);

        
        int objetivoActual = (numEnjambre == 1) ? objetivo1 : objetivo2;
        if (indice < objetivoActual)
        {
            mosca.SetActive(true);
            ActualizarAudios();
        }
    }

    void ActualizarAudios()
    {
        if (zumbido1 != null) zumbido1.mute = !HayAlgunaActiva(moscas1);
        if (zumbido2 != null) zumbido2.mute = !HayAlgunaActiva(moscas2);
    }

    bool HayAlgunaActiva(List<GameObject> lista)
    {
        foreach (var m in lista)
            if (m.activeSelf) return true;
        return false;
    }
}