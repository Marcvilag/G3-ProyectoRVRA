using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class customAgarre : MonoBehaviour
{
    public GameObject customRight;
    public GameObject customLeft;

    private XRGrabInteractable grab;
    private GameObject manoMandoOculta;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
    }

    private void OnEnable()
    {
        if (grab != null)
        {
            grab.selectEntered.AddListener(AlCoger);
            grab.selectExited.AddListener(AlSoltar);
        }
    }

    private void OnDisable()
    {
        if (grab != null)
        {
            grab.selectEntered.RemoveListener(AlCoger);
            grab.selectExited.RemoveListener(AlSoltar);
        }
    }

    private void AlCoger(SelectEnterEventArgs args)
    {
        GameObject manoElegida = null;

        if (args.interactorObject.handedness == InteractorHandedness.Right)
            manoElegida = customRight;
        else if (args.interactorObject.handedness == InteractorHandedness.Left)
            manoElegida = customLeft;

        // Si no has asignado pose para esa mano todavía, no hace nada
        if (manoElegida == null) return;

        // Busca y oculta la mano normal del mando (la que tiene ManoAnimada)
        Transform controller = args.interactorObject.transform.parent;
        if (controller != null)
        {
            ManoAnimada mano = controller.GetComponentInChildren<ManoAnimada>(true);
            if (mano != null)
            {
                manoMandoOculta = mano.gameObject;
                manoMandoOculta.SetActive(false);
            }
        }

        // Muestra tu mano posada
        manoElegida.SetActive(true);
    }

    private void AlSoltar(SelectExitEventArgs args)
    {
        if (manoMandoOculta != null)
        {
            manoMandoOculta.SetActive(true);
            manoMandoOculta = null;
        }

        if (customRight != null) customRight.SetActive(false);
        if (customLeft != null) customLeft.SetActive(false);
    }
}