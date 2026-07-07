using UnityEngine;
using Unity.Netcode;

public class JugadorInteraccion : NetworkBehaviour
{
    public Camera camaraJugador;
    public float distanciaInteraccion = 10f; 

    private JugadorMovimiento movimiento;
    private SillaInteractuable sillaActual;

    void Start()
    {
        movimiento = GetComponent<JugadorMovimiento>();
    }

    void Update()
    {
        if (!IsOwner) return;

        // el host inicia la partida con espacio
        if (IsServer && movimiento.estaBloqueado && Input.GetKeyDown(KeyCode.Space))
        {
            if (GestorBaraja.Instancia != null && !GestorBaraja.Instancia.partidaIniciada.Value)
            {
                GestorBaraja.Instancia.IniciarPartidaServerRpc();
            }
        }

        // sentarse o levantarse
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (movimiento.estaBloqueado)
                IntentarLevantarse();
            else
                InteractuarConEntorno();
        }

        // clics si estamos jugando
        if (Input.GetMouseButtonDown(0) && movimiento.estaBloqueado)
            LanzarRayoClic();
    }

    private void InteractuarConEntorno()
    {
        Ray ray = new Ray(camaraJugador.transform.position, camaraJugador.transform.forward);
        RaycastHit hit;
        int mascaraIgnorar = ~LayerMask.GetMask("Ignore Raycast");

        if (Physics.Raycast(ray, out hit, distanciaInteraccion, mascaraIgnorar))
        {
            SillaInteractuable silla = hit.collider.GetComponentInParent<SillaInteractuable>();
            if (silla != null && !silla.EstaOcupada())
            {
                sillaActual = silla;
                silla.SentarJugador(gameObject);
            }
        }
    }

    private void IntentarLevantarse()
    {
        // no dejamos levantarse si ya estamos jugando
        if (GestorBaraja.Instancia != null && GestorBaraja.Instancia.partidaIniciada.Value)
        {
            Debug.Log("No puedes levantarte ahora mismo");
            return; 
        }

        if (sillaActual != null)
        {
            sillaActual.LevantarJugador(gameObject);
            sillaActual = null;
        }
    }

    private void LanzarRayoClic()
    {
        Ray rayRaton = camaraJugador.ScreenPointToRay(Input.mousePosition);
        RaycastHit hitRaton;

        if (Physics.Raycast(rayRaton, out hitRaton))
        {
            // robar carta
            if (hitRaton.collider.CompareTag("Mazo"))
            {
                if (GestorBaraja.Instancia != null)
                {
                    GestorBaraja.Instancia.RobarCartaServerRpc(NetworkManager.Singleton.LocalClientId);
                }
            }
            // jugar carta
            else if (hitRaton.collider.CompareTag("CartaMano"))
            {
                CartaDatoLocal datosCarta = hitRaton.collider.GetComponent<CartaDatoLocal>();
                if (datosCarta != null)
                {
                    // le pedimos al servidor que valide la jugada
                    GestorBaraja.Instancia.JugarCartaMesaServerRpc(datosCarta.idCarta);
                }
            }
        }
    }
}