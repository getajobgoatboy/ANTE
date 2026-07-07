using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;

public class JugadorMovimiento : NetworkBehaviour
{
    [Header("Movimiento")]
    public float speed = 5f;

    [Header("Cámara y Vista")]
    public Camera camaraJugador;
    public float sensibilidadRaton = 2f;
    private float rotacionX = 0f;

    [Header("Estado")]
    public bool estaBloqueado = false; 

    [Header("Elementos UI")]
    public Image centroPantalla; 
    public Canvas canvasPausa;

    [Header("Otros")]
    private Animator animator;
    
    private float suavidadEntradaSilla = 0f;

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            // spawn en el lobby
            Transform miPuntoSpawn = SpawnManager.Instancia.ObtenerPuntoParaJugador(OwnerClientId);
            transform.position = miPuntoSpawn.position;
            transform.rotation = miPuntoSpawn.rotation;

            if (camaraJugador != null)
            {
                camaraJugador.gameObject.SetActive(true);
                float anguloRaw = camaraJugador.transform.localEulerAngles.x;
                rotacionX = anguloRaw > 180f ? anguloRaw - 360f : anguloRaw;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Update()
    {
        if (!IsOwner) return;

        if (estaBloqueado)
        {
            // suavizamos la camara al sentarnos para no dar tirones
            suavidadEntradaSilla = Mathf.Lerp(suavidadEntradaSilla, 1f, Time.deltaTime * 2f);

            float porcentajeRatonX = Input.mousePosition.x / Screen.width;
            float porcentajeRatonY = Input.mousePosition.y / Screen.height;

            // limites de vision en la silla (mesa y lados)
            float anguloX = Mathf.Lerp(45f, -5f, porcentajeRatonY);
            float anguloY = Mathf.Lerp(-35f, 35f, porcentajeRatonX); 

            if (camaraJugador != null)
            {
                Quaternion rotacionDeseada = Quaternion.Euler(anguloX, anguloY, 0f);
                camaraJugador.transform.localRotation = Quaternion.Slerp(camaraJugador.transform.localRotation, rotacionDeseada, Time.deltaTime * (3f * suavidadEntradaSilla));
            }
            return;
        }
        else 
        {
            suavidadEntradaSilla = 0f; 
        }

        // andar por la sala
        float mouseX = Input.GetAxis("Mouse X") * sensibilidadRaton;
        float mouseY = Input.GetAxis("Mouse Y") * sensibilidadRaton;

        rotacionX -= mouseY;
        rotacionX = Mathf.Clamp(rotacionX, -90f, 90f);

        if (camaraJugador != null)
        {
            camaraJugador.transform.localRotation = Quaternion.Euler(rotacionX, 0f, 0f);
        }

        transform.Rotate(Vector3.up * mouseX);

        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Vector3 moveDirection = (transform.forward * vertical) + (transform.right * horizontal);
        transform.position += moveDirection * speed * Time.deltaTime;

        if (moveDirection.magnitude > 0)
        {
            animator.SetBool("Caminando", true);
        } else {
            animator.SetBool("Caminando", false);
        }

        centroPantalla.gameObject.SetActive(true);

        // menu de pausa
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (canvasPausa != null)
            {
                bool estaActivo = canvasPausa.gameObject.activeSelf;
                canvasPausa.gameObject.SetActive(!estaActivo);
                Cursor.lockState = estaActivo ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !estaActivo;
            }
        }
    }

    public void SetEstadoBloqueado(bool bloqueado)
    {
        estaBloqueado = bloqueado;
        centroPantalla.gameObject.SetActive(false);
    }
}