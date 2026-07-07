using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;

public class CanvasManager : MonoBehaviour
{
    [Header("Menús")]
    public Canvas mainMenu;
    public Canvas joinMenu;
    public Canvas pauseMenu;

    public void MostrarMenuPrincipal()
    {
        mainMenu.gameObject.SetActive(true);
    }
    public void MostrarMenuUnirse()
    {
        joinMenu.gameObject.SetActive(true);
    }
    public void OcultarMenuPrincipal()
    {
        mainMenu.gameObject.SetActive(false);
    }
    public void OcultarMenuUnirse()
    {
        joinMenu.gameObject.SetActive(false);
    }
    public void MostrarMenuPausa()
    {
        pauseMenu.gameObject.SetActive(true);
    }
    public void OcultarMenuPausa()
    {
        pauseMenu.gameObject.SetActive(false);
    }
}
