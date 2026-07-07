using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    public static SpawnManager Instancia;

    [Header("Puntos de aparición iniciales (De pie)")]
    public Transform[] puntosAparicionLobby;

    private void Awake()
    {
        Instancia = this;
    }

    public Transform ObtenerPuntoParaJugador(ulong idJugador)
    {
        int indice = (int)idJugador % puntosAparicionLobby.Length;
        return puntosAparicionLobby[indice];
    }
}