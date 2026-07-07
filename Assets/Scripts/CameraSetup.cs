using UnityEngine;
using Unity.Netcode;

public class CameraSetup : NetworkBehaviour
{
    [SerializeField] private Camera miCamara;

    public override void OnNetworkSpawn()
    {
        // solo encendemos la camara si es nuestro jugador
        miCamara.enabled = IsOwner;
        
        // quitamos el audiolistener de los demas para no escuchar doble
        if (!IsOwner)
        {
            Destroy(miCamara.GetComponent<AudioListener>());
        }
    }
}