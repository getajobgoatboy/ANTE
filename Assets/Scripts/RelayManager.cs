using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using System.Threading.Tasks;
using Unity.Networking.Transport.Relay;

public class RelayManager : MonoBehaviour
{
    public static RelayManager Instancia;

    private void Awake()
    {
        Instancia = this;
    }

    // Arranque limpio para multijugador real en distintos PCs
    private async void Start()
    {
        await UnityServices.InitializeAsync();

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log("Conectado a Unity Services. ID: " + AuthenticationService.Instance.PlayerId);
        }
    }

    // Crear Partida (Host)
    public async Task<string> CrearRelay()
    {
        try
        {
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(3);
            string codigoSala = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            
            RelayServerData relayServerData = allocation.ToRelayServerData("dtls");
            NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(relayServerData);
            NetworkManager.Singleton.StartHost();

            Debug.Log("¡Sala creada! El código es: " + codigoSala);
            return codigoSala;
        }
        catch (RelayServiceException e)
        {
            Debug.LogError("Error al crear la sala Relay: " + e.Message);
            return null;
        }
    }

    // Unirse a Partida (Cliente) - AHORA COMPRUEBA SI EL CÓDIGO EXISTE
    public async Task<bool> UnirseRelay(string codigoSala)
    {
        try
        {
            Debug.Log("Comprobando y uniéndonos a la sala: " + codigoSala);
            
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(codigoSala);
            RelayServerData relayServerData = joinAllocation.ToRelayServerData("dtls");
            NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(relayServerData);
            NetworkManager.Singleton.StartClient();

            return true; // La sala existía y nos hemos conectado
        }
        catch (RelayServiceException e)
        {
            // Si el código no existe o ha caducado, UnityService lanza una excepción
            Debug.LogWarning("El código de la sala es inválido o no existe: " + e.Message);
            return false; // Avisamos de que ha fallado
        }
    }
}