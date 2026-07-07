using UnityEngine;
using System;
using System.Collections;

public class AnimacionRobo : MonoBehaviour
{
    [Header("Fuerza Bruta (Por si falla el automático)")]
    [Tooltip("Si la carta se sigue deformando al iniciar, activa esto y pon abajo la escala original de tu Prefab (ej: 1, 1, 1)")]
    public bool forzarEscalaEnMano = false;
    public Vector3 escalaDeseadaEnMano = Vector3.one;

    private Vector3 destinoLocal;
    private Quaternion rotacionDestinoLocal;
    private bool tieneDestino = false;
    
    private Vector3 escalaFinalLocal;
    private Vector3 escalaInicioLocal;

    public void ActualizarDestino(Vector3 nuevoDestinoLocal, Quaternion nuevaRotacionLocal)
    {
        destinoLocal = nuevoDestinoLocal;
        rotacionDestinoLocal = nuevaRotacionLocal;
        tieneDestino = true;
    }

    public void IniciarVuelo(Vector3 mazoMundo, float duracion, Action alTerminar)
    {
        // 1. ¡CRÍTICO! Capturamos la escala en el instante exacto del Instantiate,
        // antes de que Netcode o el primer frame alteren la jerarquía.
        if (forzarEscalaEnMano)
        {
            escalaFinalLocal = escalaDeseadaEnMano;
        }
        else
        {
            escalaFinalLocal = transform.localScale;
        }

        // 2. Calculamos la escala que necesita tener respecto al mazo AHORA MISMO
        Vector3 escalaMazoMundo = GestorBaraja.Instancia.mazoVisualRobarReferencia != null 
            ? GestorBaraja.Instancia.mazoVisualRobarReferencia.transform.lossyScale 
            : transform.lossyScale;
        
        escalaInicioLocal = new Vector3(
            escalaMazoMundo.x / transform.parent.lossyScale.x,
            escalaMazoMundo.y / transform.parent.lossyScale.y,
            escalaMazoMundo.z / transform.parent.lossyScale.z
        );

        StartCoroutine(RutinaRobo(mazoMundo, duracion, alTerminar));
    }

    private IEnumerator RutinaRobo(Vector3 mazoMundo, float duracion, Action alTerminar)
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        Vector3 inicioLocal = transform.parent.InverseTransformPoint(mazoMundo);
        
        Quaternion mazoRotacionMundo = GestorBaraja.Instancia.mazoVisualRobarReferencia != null 
            ? GestorBaraja.Instancia.mazoVisualRobarReferencia.transform.rotation 
            : GestorBaraja.Instancia.transform.rotation;
        Quaternion rotacionInicioLocal = Quaternion.Inverse(transform.parent.rotation) * mazoRotacionMundo;

        // Aplicamos la escala y posición del mazo de inmediato
        transform.localPosition = inicioLocal;
        transform.localRotation = rotacionInicioLocal;
        transform.localScale = escalaInicioLocal;

        // Ahora sí, esperamos un frame para que OrganizarMano() calcule el abanico correctamente
        yield return null;

        float tiempoPasado = 0f;

        while (tiempoPasado < duracion)
        {
            tiempoPasado += Time.deltaTime;
            float t = tiempoPasado / duracion;
            float tSuave = t * t * (3f - 2f * t); 

            if (tieneDestino)
            {
                Vector3 posActual = Vector3.Lerp(inicioLocal, destinoLocal, tSuave);
                posActual.y += Mathf.Sin(tSuave * Mathf.PI) * 0.4f;

                transform.localPosition = posActual;
                transform.localRotation = Quaternion.Lerp(rotacionInicioLocal, rotacionDestinoLocal, tSuave);
                
                // Escalado suave e inmune a los tirones del inicio del juego
                transform.localScale = Vector3.Lerp(escalaInicioLocal, escalaFinalLocal, tSuave);
            }

            yield return null;
        }

        if (tieneDestino)
        {
            transform.localPosition = destinoLocal;
            transform.localRotation = rotacionDestinoLocal;
            transform.localScale = escalaFinalLocal; 
        }

        if (col != null) col.enabled = true;
        alTerminar?.Invoke();
    }
}