using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Va en la raíz de cada pasillo.
// Cada hueco tiene dentro un arma (ahora un cubo provisional, luego el prefab del arma).
// Cada vez que el pasillo se coloca, se activa un arma al azar o ninguna.
public class PasilloArmas : MonoBehaviour
{
    public Transform[] huecos;                              // Hueco_1 ... Hueco_4
    [Range(0f, 1f)] public float probabilidadArma = 0.7f;   // 0.7 = 70 % de los pasillos con arma

    class Arma
    {
        public Transform hueco;
        public GameObject obj;
        public Vector3 pos;
        public Quaternion rot;
        public Rigidbody rb;
        public XRGrabInteractable agarre;
    }

    Arma[] armas;

    void Awake()
    {
        // Guarda qué arma hay en cada hueco y cómo estaba colocada
        armas = new Arma[huecos.Length];
        for (int i = 0; i < huecos.Length; i++)
        {
            if (huecos[i] == null || huecos[i].childCount == 0) continue;
            var obj = huecos[i].GetChild(0).gameObject;
            armas[i] = new Arma
            {
                hueco = huecos[i],
                obj = obj,
                pos = obj.transform.localPosition,
                rot = obj.transform.localRotation,
                rb = obj.GetComponent<Rigidbody>(),
                agarre = obj.GetComponent<XRGrabInteractable>()
            };
            obj.SetActive(false);   // por defecto, ninguna visible
        }
    }

    // La llama el generador cada vez que coloca este pasillo
    public void Preparar(bool permitirArma)
    {
        var libres = new List<Arma>();
        foreach (var a in armas)
        {
            if (a == null) continue;
            if (a.agarre != null && a.agarre.isSelected) continue;   // si el jugador la lleva en la mano, no se toca

            // Vuelve a su hueco, como estaba al principio
            a.obj.transform.SetParent(a.hueco, false);
            a.obj.transform.SetLocalPositionAndRotation(a.pos, a.rot);
            if (a.rb && !a.rb.isKinematic)
            {
                a.rb.linearVelocity = Vector3.zero;
                a.rb.angularVelocity = Vector3.zero;
            }
            a.obj.SetActive(false);
            libres.Add(a);
        }

        if (!permitirArma || libres.Count == 0 || Random.value > probabilidadArma) return;
        libres[Random.Range(0, libres.Count)].obj.SetActive(true);
    }
}