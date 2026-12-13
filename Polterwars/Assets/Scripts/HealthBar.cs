
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private Slider barraVida;

    private Unidad unidad;
    private Fabrica fabrica;
    private CanvasGroup canvasGroup;

    private bool ratonEncima = false;
    private bool visiblePorAtaque = false;

    private Coroutine ocultarCoroutine;

    private void Start()
    {
        canvasGroup = GetComponent<CanvasGroup>();

        unidad = GetComponentInParent<Unidad>();
        fabrica = GetComponentInParent<Fabrica>();

        Ocultar();

        if (unidad != null)
        {
            unidad.VidaCambiada += ActualizarBarra;

            ActualizarBarra(
                unidad.vida_actual,
                unidad.ObtenerVidaMax()
            );
        }
        else if (fabrica != null)
        {
            fabrica.VidaCambiada += ActualizarBarra;

            ActualizarBarra(
                fabrica.vida_actual,
                fabrica.ObtenerVidaMax()
            );
        }
    }

    private void ActualizarBarra(int vidaActual, int vidaMaxima)
    {
        barraVida.maxValue = vidaMaxima;
        barraVida.value = Mathf.Clamp(vidaActual, 0, vidaMaxima);
        //Debug.Log("HEALTHBAR: Actualizando vida: " + vidaActual + "/" + vidaMaxima);
    }

    public void MostrarPorHover(bool mostrar)
    {
        ratonEncima = mostrar;

        if (mostrar)
        {
            Mostrar();
        }
        else if (!visiblePorAtaque)
        {
            Ocultar();
        }
    }

    public void MostrarPorAtaque()
    {
        visiblePorAtaque = true;
        Mostrar();

        if (ocultarCoroutine != null)
        {
            StopCoroutine(ocultarCoroutine);
        }

        ocultarCoroutine = StartCoroutine(OcultarTrasAtaque());
    }

    private IEnumerator OcultarTrasAtaque()
    {
        yield return new WaitForSeconds(3f);

        visiblePorAtaque = false;

        if (!ratonEncima)
        {
            Ocultar();
        }

        ocultarCoroutine = null;
    }

    private void Mostrar()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 1;
    }

    private void Ocultar()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 0;
    }

    private void OnDestroy()
    {
        if (unidad != null)
            unidad.VidaCambiada -= ActualizarBarra;

        if (fabrica != null)
            fabrica.VidaCambiada -= ActualizarBarra;
    }
}
