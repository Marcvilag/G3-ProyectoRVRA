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

    [Header("UI Hover")]
    public GameObject cartelHover;

    private XRGrabInteractable grab;
    private bool yaActivado = false;

    void Start()
    {
        grab = GetComponent<XRGrabInteractable>();

        if (cartelHover != null)
            cartelHover.SetActive(false);

        grab.hoverEntered.AddListener(AlEntrarHover);
        grab.hoverExited.AddListener(AlSalirHover);
        grab.selectEntered.AddListener(AlCogerLlaves);
    }

    void Update()
    {
        if (cartelHover != null && cartelHover.activeSelf && Camera.main != null)
        {
            cartelHover.transform.LookAt(cartelHover.transform.position + Camera.main.transform.forward);
        }
    }

    void AlEntrarHover(HoverEnterEventArgs args)
    {
        if (!yaActivado && cartelHover != null)
            cartelHover.SetActive(true);
    }

    void AlSalirHover(HoverExitEventArgs args)
    {
        if (cartelHover != null)
            cartelHover.SetActive(false);
    }

    void AlCogerLlaves(SelectEnterEventArgs args)
    {
        if (yaActivado) return;

        if (cartelHover != null)
            cartelHover.SetActive(false);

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