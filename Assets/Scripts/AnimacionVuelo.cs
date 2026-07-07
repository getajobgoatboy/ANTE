using UnityEngine;
using System;
using System.Collections;

public class AnimacionVuelo : MonoBehaviour
{
    [Header("Ajustes de Vuelo")]
    public float alturaCurva = 1.5f; 
    public float duracionVuelo = 0.4f;

    public void Volar(Vector3 origen, Vector3 destino, Action alTerminar)
    {
        StartCoroutine(RutinaVuelo(origen, destino, alTerminar));
    }

    private IEnumerator RutinaVuelo(Vector3 origen, Vector3 destino, Action alTerminar)
    {
        float tiempoPasado = 0f;
        
        // Guardamos las rotaciones para que pase de "vertical en mano" a "plana en mesa"
        Vector3 rotacionInicial = transform.eulerAngles;
        Vector3 rotacionFinal = GestorBaraja.Instancia.rotacionCartaPlanaEuler;

        while (tiempoPasado < duracionVuelo)
        {
            tiempoPasado += Time.deltaTime;
            float t = tiempoPasado / duracionVuelo;
            
            // Suavizado (Ease in-out) para que no parezca un robot
            float tSuave = t * t * (3f - 2f * t);

            // Movemos la carta en línea recta...
            Vector3 posicionActual = Vector3.Lerp(origen, destino, tSuave);
            
            // ...y le sumamos un arco parabólico en el eje Y para que salte
            posicionActual.y += Mathf.Sin(tSuave * Mathf.PI) * alturaCurva;

            transform.position = posicionActual;
            transform.rotation = Quaternion.Euler(Vector3.Lerp(rotacionInicial, rotacionFinal, tSuave));

            yield return null; // Esperamos al siguiente frame
        }

        // Aseguramos que termine en el punto exacto
        transform.position = destino;
        
        // Ejecutamos lo que sea que haya que hacer al terminar (en nuestro caso, destruirla)
        alTerminar?.Invoke();
    }
}