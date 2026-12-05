using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using System.Collections;

public class LlavesCambiarEscena : MonoBehaviour
{
    [Header("Escena a cargar")]
    public string nombreEscena; 
    public float retrasoCarga = 0.3f; 

    private XRGrabInteractable grab;
    private bool yaActivado = false;

    void Start()
    {
        grab = GetComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(AlCogerLlaves);
    }

    void AlCogerLlaves(SelectEnterEventArgs args)
    {
        if (yaActivado) return;

        if (string.IsNullOrEmpty(nombreEscena))
        {
            Debug.LogWarning("No has escrito el nombre de la escena en las llaves.");
            return;
        }

        yaActivado = true;
        StartCoroutine(CargarEscena());
    }

    IEnumerator CargarEscena()
    {
        yield return new WaitForSeconds(retrasoCarga);
        SceneManager.LoadScene(nombreEscena);
    }
}