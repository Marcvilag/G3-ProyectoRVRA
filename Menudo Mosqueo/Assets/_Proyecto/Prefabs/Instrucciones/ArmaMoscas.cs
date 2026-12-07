using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ArmaMoscas : MonoBehaviour
{
    public ControladorMoscasTutorial controladorMoscas;
    public int moscasEnjambre1 = 1;
    public int moscasEnjambre2 = 0;

    public bool EstaEnLaMano { get; private set; }
    private XRGrabInteractable grab;

    void Start()
    {
        grab = GetComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(AlCoger);
        grab.selectExited.AddListener(AlSoltar);
    }

    void AlCoger(SelectEnterEventArgs args)
    {
        EstaEnLaMano = true;
        if (controladorMoscas != null)
            controladorMoscas.EstablecerCantidades(moscasEnjambre1, moscasEnjambre2);
    }

    void AlSoltar(SelectExitEventArgs args)
    {
        EstaEnLaMano = false;
        if (controladorMoscas != null)
            controladorMoscas.EstablecerCantidades(1, 0); 
    }
}