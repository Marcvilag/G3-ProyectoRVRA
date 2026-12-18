using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using System.Collections;

public class ObjetoInteractivoMesa : MonoBehaviour
{
    public enum TipoObjeto { Lanzable, Arma }

    [Header("Configuración")]
    public TipoObjeto tipo = TipoObjeto.Lanzable;
    public float retrasoLanzable = 1.5f;
    public float retrasoArma = 3.0f;

    private Vector3 posInicial;
    private Quaternion rotInicial;
    private Rigidbody rb;
    private XRGrabInteractable grab;
    private Coroutine corrutinaRespawn;

    void Start()
    {
        posInicial = transform.position;
        rotInicial = transform.rotation;
        rb = GetComponent<Rigidbody>();
        grab = GetComponent<XRGrabInteractable>();

        grab.selectEntered.AddListener(AlCoger);
    }

    void AlCoger(SelectEnterEventArgs args)
    {
        
        if (corrutinaRespawn != null)
        {
            StopCoroutine(corrutinaRespawn);
            corrutinaRespawn = null;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        Debug.Log("He chocado con: " + collision.gameObject.name + " | Tag: " + collision.gameObject.tag);
        if (grab.isSelected) return;

        
        if (collision.gameObject.CompareTag("Mesa"))
        {
            if (corrutinaRespawn != null)
            {
                StopCoroutine(corrutinaRespawn);
                corrutinaRespawn = null;
            }
            return;
        }

        
        if (collision.gameObject.GetComponent<ObjetoInteractivoMesa>() != null) return;

        
        if (corrutinaRespawn == null)
        {
            float tiempo = (tipo == TipoObjeto.Lanzable) ? retrasoLanzable : retrasoArma;
            corrutinaRespawn = StartCoroutine(VolverAlSitio(tiempo));
        }
    }

    IEnumerator VolverAlSitio(float espera)
    {
        yield return new WaitForSeconds(espera);

        
        if (grab.isSelected)
        {
            corrutinaRespawn = null;
            yield break;
        }

      
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        transform.position = posInicial;
        transform.rotation = rotInicial;
        corrutinaRespawn = null;
    }
}