using UnityEngine;
using TMPro; 

public class RelayUI : MonoBehaviour
{
    [Header("Elementos de la Interfaz")]
    public TMP_Text textoCodigo;
    public TMP_InputField inputCodigo;

    // Esta función la conectaremos al botón de Crear Partida
    public async void BotonCrearPartida()
    {
        textoCodigo.text = "Creando sala...";
        
        // Llamamos a nuestro RelayManager y esperamos a que nos devuelva el código
        string codigo = await RelayManager.Instancia.CrearRelay();
        
        if (codigo != null)
        {
            textoCodigo.text = "Código \n" + codigo;
            inputCodigo.interactable = false; // Desactivamos el input para que no se pueda escribir
        }
        else
        {
            textoCodigo.text = "Error al crear la sala.";
        }
    }

    // Esta función la conectaremos al botón de Unirse
    public void BotonUnirsePartida()
    {
        // Cogemos el texto que ha escrito el jugador
        string codigoAUnirse = inputCodigo.text;
        
        // Si no está vacío, intentamos conectarnos
        if (!string.IsNullOrEmpty(codigoAUnirse))
        {
            RelayManager.Instancia.UnirseRelay(codigoAUnirse);
        }
    }
}