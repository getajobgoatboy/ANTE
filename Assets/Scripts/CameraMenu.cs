using UnityEngine;
using System.Collections;

public class CameraMenu : MonoBehaviour
{
    public Camera camaraMenu;
    public GameObject posicionInicialObj;
    public GameObject posicion2Obj;
    public float velocidad = 1f;
    public float smoothTime = 0.3f;
    
    private Vector3 currentVelocity = Vector3.zero;
    private Coroutine moverCoroutine;

    void Start()
    {
        if (camaraMenu != null && posicionInicialObj != null)
        {
            camaraMenu.transform.position = posicionInicialObj.transform.position;
        }
        
        currentVelocity = Vector3.zero;
    }

    public void moverCamaraMenu()
    {
        // Mantener compatibilidad: moverCamaraMenu mueve a la posición 2
        IrAPosicion2();
    }

    private IEnumerator MoverCoroutine(Vector3 target)
    {
        while (Vector3.Distance(camaraMenu.transform.position, target) > 0.01f)
        {
            camaraMenu.transform.position = Vector3.SmoothDamp(camaraMenu.transform.position, target, ref currentVelocity, smoothTime);
            yield return null;
        }

        camaraMenu.transform.position = target;
        moverCoroutine = null;
    }

    public void IrAPosicion2()
    {
        if (camaraMenu == null || posicion2Obj == null) return;
        if (moverCoroutine != null) StopCoroutine(moverCoroutine);
        moverCoroutine = StartCoroutine(MoverCoroutine(posicion2Obj.transform.position));
    }

    public void IrAPosicion1()
    {
        if (camaraMenu == null || posicionInicialObj == null) return;
        if (moverCoroutine != null) StopCoroutine(moverCoroutine);
        moverCoroutine = StartCoroutine(MoverCoroutine(posicionInicialObj.transform.position));
    }
}