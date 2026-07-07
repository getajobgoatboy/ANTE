using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

public class GestorBaraja : NetworkBehaviour
{
    public static GestorBaraja Instancia;

    [Header("Referencias Visuales")]
    [Tooltip("Prefab para la carta visual que aparece en el centro de la mesa.")]
    public GameObject prefabCartaVisual;
    [Tooltip("Referencia al objeto visual del mazo de robar en la escena.")]
    public GameObject mazoVisualRobarReferencia; 
    [Tooltip("Lista de sillas interactuables alrededor de la mesa.")]
    public List<SillaInteractuable> sillasEnOrdenMesa = new List<SillaInteractuable>();

    [Header("Configuración Visual de Mesa")] 
    public Vector3 rotacionCartaPlanaEuler = new Vector3(-90f, 0f, 0f); 
    public Vector3 escalaCartaMesa = new Vector3(0.5f, 0.5f, 0.5f); 
    public Vector3 rotacionMazoPlanaEuler = new Vector3(0f, 0f, 0f); 
    public Vector3 escalaMazoRobar = new Vector3(1.2f, 0.4f, 1.2f); 

    [Header("Estilo de Lanzamiento y Apilado")]
    [Tooltip("Grosor físico de cada carta (en metros). Determina cuánto se eleva cada carta nueva y también cuánto se hunde el mazo al robar.")]
    public float grosorCarta = 0.0015f; 
    public float radioAleatoriedadPosicion = 0.12f; 
    public float anguloAleatoriedadRotacion = 25f;
    public float alturaBaseMesa = 1.05f;

    [Header("Reglas de Juego")]
    public bool reglaRobarHastaPoderJugar = false;

    [Header("Base de Datos")] 
    public List<DatosCarta> cartasEnBaraja = new List<DatosCarta>();

    private List<int> ordenCartas = new List<int>();
    private List<int> pilaDescartes = new List<int>(); 
    private GameObject cartaCentroActual;
    private List<GameObject> cartasFisicasEnMesa = new List<GameObject>();

    public NetworkVariable<bool> partidaIniciada = new NetworkVariable<bool>(false);
    public NetworkVariable<ulong> turnoActual = new NetworkVariable<ulong>(9999);
    public NetworkVariable<bool> juegoFinalizado = new NetworkVariable<bool>(false);
    
    // --- NUEVA VARIABLE DE RED PARA EL MAZO HUNDIBLE ---
    public NetworkVariable<int> cartasRestantesEnMazo = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private Vector3 posicionInicialMazoVisual; // Guarda la posición original del mazo arriba de la mesa
    // ----------------------------------------------------

    private List<ulong> ordenJugadores = new List<ulong>();
    private int indiceTurnoActual = 0;
    private bool haRobadoEsteTurno = false;

    private void Awake() => Instancia = this;

    public override void OnNetworkSpawn()
    {
        // Guardamos la posición original del mazo (con las 52 cartas visibles)
        if (mazoVisualRobarReferencia != null)
        {
            posicionInicialMazoVisual = mazoVisualRobarReferencia.transform.localPosition;
        }

        // Nos suscribimos al evento de red: cuando el número cambie, ejecutamos el hundimiento
        cartasRestantesEnMazo.OnValueChanged += OnCantidadCartasCambiada;

        if (IsServer)
        {
            PrepararBaraja();
        }
        
        // Forzamos la altura inicial según las cartas que haya
        ActualizarAlturaMazoVisual(cartasRestantesEnMazo.Value);
    }

    public override void OnNetworkDespawn()
    {
        // Buenas prácticas: nos desuscribimos al destruir el objeto para evitar fugas de memoria
        cartasRestantesEnMazo.OnValueChanged -= OnCantidadCartasCambiada;
    }

    // --- CÁLCULO MATEMÁTICO DEL HUNDIMIENTO (Se ejecuta en todos los clientes) ---
    private void OnCantidadCartasCambiada(int valorAnterior, int nuevoValor)
    {
        ActualizarAlturaMazoVisual(nuevoValor);
    }

    private void ActualizarAlturaMazoVisual(int cartasRestantes)
    {
        if (mazoVisualRobarReferencia == null) return;

        // Si el juego no ha cargado la base de datos aún, usamos 52 por defecto
        int totalCartasBase = cartasEnBaraja.Count > 0 ? cartasEnBaraja.Count : 52;
        
        // Averiguamos cuántas cartas se han sacado del mazo
        int cartasRobadas = totalCartasBase - cartasRestantes;

        // Calculamos cuántos metros hacia abajo debe desplazarse el objeto
        float desplazamientoY = cartasRobadas * grosorCarta;

        // Aplicamos la nueva posición manteniendo intactas la X y la Z
        Vector3 nuevaPosicion = posicionInicialMazoVisual;
        nuevaPosicion.y -= desplazamientoY;

        mazoVisualRobarReferencia.transform.localPosition = nuevaPosicion;
    }
    // ----------------------------------------------------------------------------

    void PrepararBaraja()
    {
        ordenCartas.Clear();
        pilaDescartes.Clear();
        for (int i = 0; i < cartasEnBaraja.Count; i++) ordenCartas.Add(i);
        BarajarLista(ordenCartas);
        
        // Sincronizamos con la red
        cartasRestantesEnMazo.Value = ordenCartas.Count;
    }

    void BarajarLista(List<int> lista)
    {
        for (int i = 0; i < lista.Count; i++)
        {
            int temp = lista[i];
            int randomIndex = Random.Range(i, lista.Count);
            lista[i] = lista[randomIndex];
            lista[randomIndex] = temp;
        }
    }

    void ReciclarDescartes()
    {
        if (pilaDescartes.Count == 0) return;

        Debug.Log("<color=orange>¡Mazo vacío! Barajando los descartes para seguir jugando...</color>");
        ordenCartas.AddRange(pilaDescartes);
        pilaDescartes.Clear();
        BarajarLista(ordenCartas);
        
        // El mazo vuelve a llenarse -> Sincronizamos red (el mazo volverá a subir instantáneamente)
        cartasRestantesEnMazo.Value = ordenCartas.Count;
        
        LimpiarMesaVisualAlBarajar();
    }

    [ServerRpc(RequireOwnership = false)]
    public void IniciarPartidaServerRpc()
    {
        if (partidaIniciada.Value) return;

        ordenJugadores.Clear();
        foreach (SillaInteractuable silla in sillasEnOrdenMesa)
        {
            if (silla.EstaOcupada()) ordenJugadores.Add(silla.idJugadorSentado.Value);
        }

        if (ordenJugadores.Count == 0) return;

        // Limpieza de red
        foreach (GameObject cartaVieja in cartasFisicasEnMesa)
        {
            if (cartaVieja != null)
            {
                NetworkObject netObj = cartaVieja.GetComponent<NetworkObject>();
                if (netObj != null && netObj.IsSpawned) netObj.Despawn(true); 
            }
        }
        cartasFisicasEnMesa.Clear();

        partidaIniciada.Value = true;
        juegoFinalizado.Value = false; 
        haRobadoEsteTurno = false; 
        pilaDescartes.Clear(); 
        
        indiceTurnoActual = Random.Range(0, ordenJugadores.Count);
        turnoActual.Value = ordenJugadores[indiceTurnoActual];

        // Reparto inicial (7 cartas a cada uno)
        foreach (ulong idJugador in ordenJugadores)
        {
            int[] manoInicial = new int[7];
            for (int i = 0; i < 7; i++)
            {
                if (ordenCartas.Count == 0) ReciclarDescartes();
                if (ordenCartas.Count > 0)
                {
                    manoInicial[i] = ordenCartas[0];
                    ordenCartas.RemoveAt(0);
                }
            }
            RecibirManoClientRpc(manoInicial, new ClientRpcParams {
                Send = new ClientRpcSendParams { TargetClientIds = new ulong[] { idJugador } }
            });
        }

        // Primera carta de la mesa
        if (ordenCartas.Count > 0)
        {
            int cartaDescarte = ordenCartas[0];
            ordenCartas.RemoveAt(0);
            
            Quaternion rotacionLanzamiento = transform.rotation * Quaternion.Euler(rotacionCartaPlanaEuler);
            Vector3 offsetAleatorio = new Vector3(Random.Range(-radioAleatoriedadPosicion, radioAleatoriedadPosicion), alturaBaseMesa, Random.Range(-radioAleatoriedadPosicion, radioAleatoriedadPosicion));
            Vector3 posicionMesa = transform.position + offsetAleatorio;

            cartaCentroActual = Instantiate(prefabCartaVisual, posicionMesa, rotacionLanzamiento);
            cartaCentroActual.transform.localScale = escalaCartaMesa; 
            cartaCentroActual.GetComponent<NetworkObject>().Spawn(true);
            cartaCentroActual.GetComponent<CartaEnMesa>().idCarta.Value = cartaDescarte;
            cartaCentroActual.GetComponent<CartaVisual>().ConfigurarCarta(cartaDescarte);
            cartasFisicasEnMesa.Add(cartaCentroActual);
        }

        // Sincronizamos la red tras el reparto inicial
        cartasRestantesEnMazo.Value = ordenCartas.Count;
    }

    public void PasarTurno()
    {
        if (!IsServer) return;
        indiceTurnoActual = (indiceTurnoActual + 1) % ordenJugadores.Count;
        turnoActual.Value = ordenJugadores[indiceTurnoActual];
        haRobadoEsteTurno = false;
    }

    [ServerRpc(RequireOwnership = false)]
    public void RobarCartaServerRpc(ulong clientId)
    {
        if (juegoFinalizado.Value || clientId != turnoActual.Value) return;

        if (haRobadoEsteTurno)
        {
            PasarTurno();
            return;
        }

        int idMesa = cartaCentroActual.GetComponent<CartaEnMesa>().idCarta.Value;
        DatosCarta datosMesa = cartasEnBaraja[idMesa];

        if (reglaRobarHastaPoderJugar)
        {
            List<int> cartasExtraidas = new List<int>();
            bool cartaEncontrada = false;

            while (!cartaEncontrada)
            {
                if (ordenCartas.Count == 0) ReciclarDescartes();
                if (ordenCartas.Count == 0) break; 

                int cartaRobada = ordenCartas[0];
                ordenCartas.RemoveAt(0);
                cartasExtraidas.Add(cartaRobada);

                DatosCarta datosRobada = cartasEnBaraja[cartaRobada];
                if (datosRobada.colorCarta == datosMesa.colorCarta || datosRobada.valor == datosMesa.valor)
                {
                    cartaEncontrada = true;
                }
            }

            if (cartasExtraidas.Count > 0)
            {
                haRobadoEsteTurno = true;
                RecibirManoClientRpc(cartasExtraidas.ToArray(), new ClientRpcParams {
                    Send = new ClientRpcSendParams { TargetClientIds = new ulong[] { clientId } }
                });
            }
            if (!cartaEncontrada) PasarTurno();
        }
        else
        {
            if (ordenCartas.Count == 0) ReciclarDescartes();
            if (ordenCartas.Count == 0) { PasarTurno(); return; }

            int cartaRobada = ordenCartas[0];
            ordenCartas.RemoveAt(0);
            
            haRobadoEsteTurno = true;
            RecibirUnaCartaClientRpc(cartaRobada, new ClientRpcParams {
                Send = new ClientRpcSendParams { TargetClientIds = new ulong[] { clientId } }
            });

            DatosCarta datosRobada = cartasEnBaraja[cartaRobada];
            if (!(datosRobada.colorCarta == datosMesa.colorCarta || datosRobada.valor == datosMesa.valor)) PasarTurno();
        }

        // Actualizamos la red tras el robo
        cartasRestantesEnMazo.Value = ordenCartas.Count;
    }

    [ServerRpc(RequireOwnership = false)]
    public void JugarCartaMesaServerRpc(int idCartaNueva, ServerRpcParams rpcParams = default)
    {
        if (juegoFinalizado.Value) return;

        ulong idCliente = rpcParams.Receive.SenderClientId;
        if (idCliente != turnoActual.Value) return;

        DatosCarta datosNueva = cartasEnBaraja[idCartaNueva];
        int idMesa = cartaCentroActual.GetComponent<CartaEnMesa>().idCarta.Value;
        DatosCarta datosMesa = cartasEnBaraja[idMesa];

        if (datosNueva.colorCarta == datosMesa.colorCarta || datosNueva.valor == datosMesa.valor)
        {
            pilaDescartes.Add(idMesa);

            Quaternion rotacionBasePlana = transform.rotation * Quaternion.Euler(rotacionCartaPlanaEuler);
            float anguloAleatorio = Random.Range(-anguloAleatoriedadRotacion, anguloAleatoriedadRotacion);
            Quaternion giroMesaModoPeonza = Quaternion.AngleAxis(anguloAleatorio, transform.up);
            Quaternion rotacionLanzamiento = giroMesaModoPeonza * rotacionBasePlana;

            float alturaAjustada = alturaBaseMesa + (pilaDescartes.Count * grosorCarta); 
            Vector3 offsetAleatorio = new Vector3(Random.Range(-radioAleatoriedadPosicion, radioAleatoriedadPosicion), alturaAjustada, Random.Range(-radioAleatoriedadPosicion, radioAleatoriedadPosicion));
            Vector3 posicionMesa = transform.position + offsetAleatorio;

            cartaCentroActual = Instantiate(prefabCartaVisual, posicionMesa, rotacionLanzamiento);
            cartaCentroActual.transform.localScale = escalaCartaMesa; 
            
            cartaCentroActual.GetComponent<NetworkObject>().Spawn(true);
            cartaCentroActual.GetComponent<CartaEnMesa>().idCarta.Value = idCartaNueva;
            cartaCentroActual.GetComponent<CartaVisual>().ConfigurarCarta(idCartaNueva);

            cartasFisicasEnMesa.Add(cartaCentroActual);

            ConfirmarJugadaClientRpc(idCartaNueva, new ClientRpcParams {
                Send = new ClientRpcSendParams { TargetClientIds = new ulong[] { idCliente } }
            });

            PasarTurno();
        }
    }

    [ServerRpc(RequireOwnership = false)]
    public void ReportarVictoriaServerRpc(ServerRpcParams rpcParams = default)
    {
        if (juegoFinalizado.Value) return; 
        ulong idGanador = rpcParams.Receive.SenderClientId;
        juegoFinalizado.Value = true;
        partidaIniciada.Value = false; 
        AnunciarGanadorClientRpc(idGanador);
    }

    [ClientRpc] private void AnunciarGanadorClientRpc(ulong idGanador) {}
    [ClientRpc] void RecibirManoClientRpc(int[] misCartas, ClientRpcParams rpcParams = default) {
        NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<JugadorMano>().RecibirCartas(misCartas);
    }
    [ClientRpc] void RecibirUnaCartaClientRpc(int idCarta, ClientRpcParams rpcParams = default) {
        NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<JugadorMano>().RecibirUnaCarta(idCarta);
    }
    [ClientRpc] private void ConfirmarJugadaClientRpc(int idCarta, ClientRpcParams clientRpcParams = default) {
        NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<JugadorMano>().EliminarCartaPorID(idCarta);
    }

    public void LimpiarMesaVisualAlBarajar()
    {
        if (cartasFisicasEnMesa.Count == 0) return;

        GameObject cartaCimaVieja = cartasFisicasEnMesa[cartasFisicasEnMesa.Count - 1];
        int idCartaMesaActual = cartaCimaVieja.GetComponent<CartaEnMesa>().idCarta.Value;

        foreach (GameObject carta in cartasFisicasEnMesa)
        {
            if (carta != null)
            {
                NetworkObject netObj = carta.GetComponent<NetworkObject>();
                if (netObj != null && netObj.IsSpawned) netObj.Despawn(true); 
            }
        }
        cartasFisicasEnMesa.Clear();

        Quaternion rotacionLanzamiento = transform.rotation * Quaternion.Euler(rotacionCartaPlanaEuler);
        Vector3 offsetAleatorio = new Vector3(Random.Range(-radioAleatoriedadPosicion, radioAleatoriedadPosicion), alturaBaseMesa, Random.Range(-radioAleatoriedadPosicion, radioAleatoriedadPosicion));
        Vector3 posicionMesa = transform.position + offsetAleatorio;

        cartaCentroActual = Instantiate(prefabCartaVisual, posicionMesa, rotacionLanzamiento);
        cartaCentroActual.transform.localScale = escalaCartaMesa; 
        
        cartaCentroActual.GetComponent<NetworkObject>().Spawn(true);
        cartaCentroActual.GetComponent<CartaEnMesa>().idCarta.Value = idCartaMesaActual;
        cartaCentroActual.GetComponent<CartaVisual>().ConfigurarCarta(idCartaMesaActual);

        cartasFisicasEnMesa.Add(cartaCentroActual);
    }
}