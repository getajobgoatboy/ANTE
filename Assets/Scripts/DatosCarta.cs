using UnityEngine;

[CreateAssetMenu(fileName = "NuevaCarta", menuName = "JuegoCartas/Carta")]
public class DatosCarta : ScriptableObject
{
    public string nombreCarta;
    public Sprite imagenFrontal;
    public int valor;
    
    public string colorCarta; 
}