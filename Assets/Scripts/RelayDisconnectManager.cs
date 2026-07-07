using UnityEngine;
using Unity.Services.Authentication;
using Unity.Netcode;

public class RelayDisconnectManager : MonoBehaviour
{
    public static RelayDisconnectManager Instancia;

    private void Awake()
    {
        Instancia = this;
    }

    private void OnEnable()
    {
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClienteDesconectado;
        NetworkManager.Singleton.OnServerStopped += OnServidorDetenido;
    }

    private void OnDisable()
    {
        if (NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.OnClientDisconnectCallback -= OnClienteDesconectado;
        NetworkManager.Singleton.OnServerStopped -= OnServidorDetenido;
    }

    // Llamado cuando un cliente se desconecta (también al propio cliente si es él quien se va)
    private void OnClienteDesconectado(ulong clientId)
    {
        if (NetworkManager.Singleton.IsHost)
        {
            Debug.Log($"Cliente desconectado del host. ID: {clientId}");
        }
        else
        {
            Debug.Log("Desconectado del servidor. Limpiando sesión...");
            LimpiarSesion();
        }
    }

    private void OnServidorDetenido(bool porError)
    {
        Debug.Log(porError
            ? "El servidor se detuvo por un error."
            : "El servidor se detuvo correctamente.");
        LimpiarSesion();
    }

    public void Desconectar()
    {
        if (NetworkManager.Singleton == null) return;

        if (NetworkManager.Singleton.IsHost)
        {
            Debug.Log("El host está cerrando la sala...");
            NetworkManager.Singleton.Shutdown();
        }
        else if (NetworkManager.Singleton.IsClient)
        {
            Debug.Log("El cliente se está desconectando...");
            NetworkManager.Singleton.Shutdown();
        }

        // LimpiarSesion();
    }

    private void LimpiarSesion()
    {
        if (AuthenticationService.Instance != null && AuthenticationService.Instance.IsSignedIn)
        {
            AuthenticationService.Instance.SignOut();
            Debug.Log("Sesión de Unity Services cerrada.");
        }

        Debug.Log("Sesión de red limpiada. Listo para nueva partida.");
    }
}