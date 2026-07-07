using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

public class JugadorMano : NetworkBehaviour
{
    [Header("Referencias Locales (Tus Cartas)")]
    public GameObject prefabCartaMano;
    public Transform puntoMano;

    // --- VARIABLE DE RED PARA SINCRONIZAR LA CANTIDAD ---
    public NetworkVariable<int> cantidadCartasEnMano = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    [Header("Configuración Abanico")]
    public float radioAbanico = 1.5f;
    public float anguloMaximo = 20f;
    
    [Header("Animación e Interacción (Solo Dueño)")]
    public float alturaOculta = -0.4f;       
    public float alturaDesplegada = -0.05f;  
    public float velocidadInteraccion = 10f;

    [Header("Controles")]
    [Tooltip("Mantén pulsada esta tecla para sacar las cartas y verlas.")]
    public KeyCode teclaMostrarCartas = KeyCode.Space;

    private float alturaActual = -0.4f;
    private bool manoAbierta = false; 
    public List<GameObject> cartasEnMano = new List<GameObject>();

    [Header("Efectos de Sonido")]
    public AudioSource sonidoRobarCarta;
    public AudioSource sonidoJugarCarta;
    public AudioSource sonidoRepartirCartas;
    [Header("Referencias Rivales")]
    [Tooltip("La imagen directa del reverso de tus cartas")]
    public Sprite spriteReverso;

    public override void OnNetworkSpawn()
    {
        // Todos los clientes escuchan cuando cambie el número de cartas de CUALQUIER jugador
        cantidadCartasEnMano.OnValueChanged += OnCantidadCartasCambiada;

        // Si entramos a la partida tarde, sincronizamos las cartas visuales de los rivales
        if (!IsOwner)
        {
            SincronizarCartasRival(cantidadCartasEnMano.Value);
        }
    }

    public override void OnNetworkDespawn()
    {
        cantidadCartasEnMano.OnValueChanged -= OnCantidadCartasCambiada;
    }

    private void OnCantidadCartasCambiada(int antiguo, int nuevo)
    {
        // El dueño de la mano ya gestiona sus cartas interactivas localmente, no necesita este evento
        if (IsOwner) return;

        // Los rivales crean o destruyen cartas ocultas según el nuevo número
        SincronizarCartasRival(nuevo);
    }
    
    void Update()
    {
        if (IsOwner)
        {
            // El dueño puede subir y bajar su mano con el Espacio
            manoAbierta = Input.GetKey(teclaMostrarCartas);
            float alturaObjetivo = manoAbierta ? alturaDesplegada : alturaOculta;
            alturaActual = Mathf.Lerp(alturaActual, alturaObjetivo, Time.deltaTime * velocidadInteraccion);
        }
        else
        {
            // Para los rivales, dejamos la mano fija (desplegada) para que tú siempre veas sus cartas desde tu cámara
            alturaActual = alturaDesplegada;
        }
        
        OrganizarMano();
    }

    public void RecibirCartas(int[] idsCartas)
    {
        if (!IsOwner) return;
        
        Vector3 posicionMazo = GestorBaraja.Instancia.mazoVisualRobarReferencia != null 
            ? GestorBaraja.Instancia.mazoVisualRobarReferencia.transform.position 
            : GestorBaraja.Instancia.transform.position;

        for (int i = 0; i < idsCartas.Length; i++)
        {
            GameObject nuevaCarta = Instantiate(prefabCartaMano, puntoMano);
            int id = idsCartas[i];

            nuevaCarta.GetComponent<CartaDatoLocal>().idCarta = id;
            nuevaCarta.GetComponent<CartaVisual>().ConfigurarCarta(id);

            AnimacionRobo anim = nuevaCarta.AddComponent<AnimacionRobo>();
            cartasEnMano.Add(nuevaCarta);

            float tiempoVueloPersonalizado = 0.4f + (i * 0.05f);
            anim.IniciarVuelo(posicionMazo, tiempoVueloPersonalizado, () => {
                if (anim != null) Destroy(anim);
                OrganizarMano();
            });

            sonidoRepartirCartas.Play();
        }
        
        OrdenarCartasLocalmente();
        OrganizarMano();

        // Le reportamos al servidor cuántas cartas tenemos ahora
        ActualizarContadorServerRpc(cartasEnMano.Count);
    }

    public void RecibirUnaCarta(int idCarta)
    {
        if (!IsOwner) return;

        GameObject nuevaCarta = Instantiate(prefabCartaMano, puntoMano);
        nuevaCarta.GetComponent<CartaDatoLocal>().idCarta = idCarta;
        nuevaCarta.GetComponent<CartaVisual>().ConfigurarCarta(idCarta);

        Vector3 posicionMazo = GestorBaraja.Instancia.mazoVisualRobarReferencia != null 
            ? GestorBaraja.Instancia.mazoVisualRobarReferencia.transform.position 
            : GestorBaraja.Instancia.transform.position;

        AnimacionRobo anim = nuevaCarta.AddComponent<AnimacionRobo>();
        cartasEnMano.Add(nuevaCarta);
        
        OrdenarCartasLocalmente();
        OrganizarMano();

        anim.IniciarVuelo(posicionMazo, 0.4f, () => {
            if (anim != null) Destroy(anim);
            OrganizarMano();
        });

        sonidoRobarCarta.Play();

        // Le reportamos al servidor cuántas cartas tenemos ahora
        ActualizarContadorServerRpc(cartasEnMano.Count);
    }

    private void SincronizarCartasRival(int totalCartasObjetivo)
    {
        // Si al rival le faltan cartas visuales, instanciamos tu molde base
        while (cartasEnMano.Count < totalCartasObjetivo)
        {
            GameObject nuevaCartaOculta = Instantiate(prefabCartaMano, puntoMano);

            // 1. Le quitamos los scripts de lógica para que no dé errores ni intente leer datos
            Destroy(nuevaCartaOculta.GetComponent<CartaDatoLocal>());
            Destroy(nuevaCartaOculta.GetComponent<CartaVisual>());

            // 2. Le asignamos directamente la imagen del reverso que pusimos en el inspector
            if (nuevaCartaOculta.TryGetComponent<SpriteRenderer>(out var sr))
            {
                sr.sprite = spriteReverso;
            }

            cartasEnMano.Add(nuevaCartaOculta);
        }

        // Si al rival le sobran cartas (porque ha jugado una), destruimos las sobrantes
        while (cartasEnMano.Count > totalCartasObjetivo)
        {
            GameObject cartaADestruir = cartasEnMano[cartasEnMano.Count - 1];
            cartasEnMano.RemoveAt(cartasEnMano.Count - 1);
            Destroy(cartaADestruir);
        }

        OrganizarMano();
    }

    [ServerRpc]
    private void ActualizarContadorServerRpc(int nuevaCantidad)
    {
        cantidadCartasEnMano.Value = nuevaCantidad;
    }

    private void OrdenarCartasLocalmente()
    {
        cartasEnMano.Sort((cartaA, cartaB) =>
        {
            int idA = cartaA.GetComponent<CartaDatoLocal>().idCarta;
            int idB = cartaB.GetComponent<CartaDatoLocal>().idCarta;

            DatosCarta datosA = GestorBaraja.Instancia.cartasEnBaraja[idA];
            DatosCarta datosB = GestorBaraja.Instancia.cartasEnBaraja[idB];

            int comparacionColor = datosA.colorCarta.CompareTo(datosB.colorCarta);
            if (comparacionColor != 0) return comparacionColor;

            return datosA.valor.CompareTo(datosB.valor);
        });

        for (int i = 0; i < cartasEnMano.Count; i++)
        {
            cartasEnMano[i].transform.SetSiblingIndex(i);
        }
    }

    public void OrganizarMano()
    {
        int cantidad = cartasEnMano.Count;
        if (cantidad == 0) return;

        for (int i = 0; i < cantidad; i++)
        {
            float progreso = (cantidad > 1) ? (float)i / (cantidad - 1) : 0.5f;
            float anguloCarta = Mathf.Lerp(-anguloMaximo, anguloMaximo, progreso);

            float x = Mathf.Sin(anguloCarta * Mathf.Deg2Rad) * radioAbanico;
            float y = Mathf.Cos(anguloCarta * Mathf.Deg2Rad) * radioAbanico;

            float profundidadZ = i * -0.001f; 
            
            Vector3 posLocalObjetivo = new Vector3(x, y - radioAbanico + alturaActual, profundidadZ);
            Quaternion rotLocalObjetiva = Quaternion.Euler(0, 0, -anguloCarta);
            
            if (cartasEnMano[i].TryGetComponent<AnimacionRobo>(out var animRobo))
            {
                animRobo.ActualizarDestino(posLocalObjetivo, rotLocalObjetiva);
                if (cartasEnMano[i].TryGetComponent<SpriteRenderer>(out var srAnim)) srAnim.sortingOrder = i;
                continue; 
            }

            cartasEnMano[i].transform.localPosition = posLocalObjetivo;
            cartasEnMano[i].transform.localRotation = rotLocalObjetiva;
            
            if(cartasEnMano[i].TryGetComponent<SpriteRenderer>(out var sr)) 
            {
                sr.sortingOrder = i; 
            }
        }
    }

    public void JugarCartaDeLaMano(GameObject cartaJugada)
    {
        if (!IsOwner) return;
        cartasEnMano.Remove(cartaJugada);
        OrganizarMano();
        Destroy(cartaJugada);

        // Actualizamos la red
        ActualizarContadorServerRpc(cartasEnMano.Count);
    }

    public void EliminarCartaPorID(int idBuscado)
    {
        GameObject cartaABorrar = null;

        foreach (GameObject carta in cartasEnMano)
        {
            if (carta.GetComponent<CartaDatoLocal>().idCarta == idBuscado)
            {
                cartaABorrar = carta;
                break;
            }
        }

        if (cartaABorrar != null)
        {
            sonidoJugarCarta.Play();
            cartasEnMano.Remove(cartaABorrar);
            OrganizarMano();

            // Notificamos INMEDIATAMENTE el cambio de cantidad para que los rivales vean desaparecer una carta de tu mano
            ActualizarContadorServerRpc(cartasEnMano.Count);

            cartaABorrar.transform.SetParent(null);
            AnimacionVuelo vuelo = cartaABorrar.AddComponent<AnimacionVuelo>();

            Vector3 posicionMesa = GestorBaraja.Instancia.transform.position;
            Vector3 destinoDestruccion = new Vector3(posicionMesa.x, GestorBaraja.Instancia.alturaBaseMesa + 0.2f, posicionMesa.z);

            vuelo.Volar(cartaABorrar.transform.position, destinoDestruccion, () => 
            {
                Destroy(cartaABorrar);

                if (cartasEnMano.Count == 0)
                {
                    Debug.Log("<color=gold>¡No me quedan cartas! Avisando al servidor...</color>");
                    GestorBaraja.Instancia.ReportarVictoriaServerRpc();
                }
            });
        }
    }
}