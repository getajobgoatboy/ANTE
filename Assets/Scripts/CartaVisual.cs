using UnityEngine;

public class CartaVisual : MonoBehaviour
{
    public SpriteRenderer renderizadorImagen; 

    public void ConfigurarCarta(int idCarta)
    {
        if (GestorBaraja.Instancia != null)
        {
            DatosCarta misDatos = GestorBaraja.Instancia.cartasEnBaraja[idCarta];

            if (renderizadorImagen != null && misDatos != null && misDatos.imagenFrontal != null)
            {
                renderizadorImagen.sprite = misDatos.imagenFrontal;
            }
        }
    }
}