using UnityEngine;

public class MoscaGolpeable : MonoBehaviour
{
    [HideInInspector] public ControladorMoscasTutorial controlador;
    [HideInInspector] public int numEnjambre;
    [HideInInspector] public int indice;

    void OnTriggerEnter(Collider other)
    {
        // Comprueba si lo que golpea tiene el script ArmaMoscas (o su objeto padre)
        ArmaMoscas arma = other.GetComponentInParent<ArmaMoscas>();
        if (arma != null && arma.EstaEnLaMano)
        {
            controlador.MoscaMatada(gameObject, numEnjambre, indice);
        }
    }
}