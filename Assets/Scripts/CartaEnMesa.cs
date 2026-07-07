using UnityEngine;
using Unity.Netcode;

public class CartaEnMesa : NetworkBehaviour
{
    public NetworkVariable<int> idCarta = new NetworkVariable<int>(-1);

    public override void OnNetworkSpawn()
    {
        // actualizamos la imagen si el servidor cambia el id
        idCarta.OnValueChanged += (oldValue, newValue) =>
        {
            ActualizarImagen(newValue);
        };

        // por si alguien se conecta a la partida tarde
        if (idCarta.Value != -1) ActualizarImagen(idCarta.Value);
    }

    void ActualizarImagen(int id)
    {
        CartaVisual visual = GetComponent<CartaVisual>();
        if (visual != null) visual.ConfigurarCarta(id);
    }
}