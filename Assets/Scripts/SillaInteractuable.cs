using UnityEngine;
using Unity.Netcode;

public class SillaInteractuable : NetworkBehaviour 
{
    private Transform puntoAsiento;
    private Collider[] collidersDelModelo;
    
    public NetworkVariable<bool> estaOcupadaRed = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    
    // guardamos el id de quien se sienta (9999 es un numero falso para decir "nadie")
    public NetworkVariable<ulong> idJugadorSentado = new NetworkVariable<ulong>(9999, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private JugadorMovimiento jugadorSentadoLocal;

    public GameObject menuPrincipal;
    public GameObject menuLobby;

    void Start()
    {
        puntoAsiento = transform.Find("AsientoJuego");
        collidersDelModelo = GetComponentsInChildren<Collider>();
    }

    public bool EstaOcupada()
    {
        return estaOcupadaRed.Value;
    }

    public void SentarJugador(GameObject jugador)
    {
        if (EstaOcupada()) return;

        JugadorMovimiento mov = jugador.GetComponent<JugadorMovimiento>();
        if (mov == null) return;

        jugadorSentadoLocal = mov;
        mov.SetEstadoBloqueado(true);

        foreach (Collider col in collidersDelModelo) col.enabled = false;
        Collider colJugador = jugador.GetComponent<Collider>();
        if (colJugador != null) colJugador.enabled = false;

        if (puntoAsiento != null)
        {
            jugador.transform.position = puntoAsiento.position;
            jugador.transform.rotation = puntoAsiento.rotation;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        menuPrincipal.SetActive(false);
        menuLobby.SetActive(false);

        // le pasamos nuestro id al servidor al sentarnos
        ActualizarOcupacionServerRpc(true, NetworkManager.Singleton.LocalClientId);
    }

    public void LevantarJugador(GameObject jugador)
    {
        if (jugadorSentadoLocal == null) return;

        JugadorMovimiento mov = jugador.GetComponent<JugadorMovimiento>();
        if (mov == null || mov != jugadorSentadoLocal) return;

        jugador.transform.position -= jugador.transform.forward * 1.0f;

        foreach (Collider col in collidersDelModelo) col.enabled = true;
        Collider colJugador = jugador.GetComponent<Collider>();
        if (colJugador != null) colJugador.enabled = true;

        mov.SetEstadoBloqueado(false);
        jugadorSentadoLocal = null;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        menuPrincipal.SetActive(true);
        menuLobby.SetActive(true);

        // 9999 para indicar que la silla vuelve a estar vacia
        ActualizarOcupacionServerRpc(false, 9999);
    }

    [ServerRpc(RequireOwnership = false)]
    private void ActualizarOcupacionServerRpc(bool ocupada, ulong idJugador)
    {
        estaOcupadaRed.Value = ocupada;
        idJugadorSentado.Value = idJugador;
    }
}