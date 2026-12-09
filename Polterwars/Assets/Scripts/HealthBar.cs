
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private Slider barraVida;

    private Unidad unidad;
    private CanvasGroup canvasGroup;

    private bool ratonEncima = false;
    private bool visiblePorAtaque = false;

    private Coroutine ocultarCoroutine;

    private void Start()
    {
        unidad = GetComponentInParent<Unidad>();
        canvasGroup = GetComponent<CanvasGroup>();

        // La barra empieza oculta.
        Ocultar();

        unidad.VidaCambiada += ActualizarBarra;

        ActualizarBarra(
            unidad.vida_actual,
            unidad.ObtenerVidaMax()
        );
    }

    private void ActualizarBarra(int vidaActual, int vidaMaxima)
    {
        barraVida.maxValue = vidaMaxima;
        barraVida.value = vidaActual;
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
        canvasGroup.alpha = 1;
    }

    private void Ocultar()
    {
        canvasGroup.alpha = 0;
    }

    private void OnDestroy()
    {
        if (unidad != null)
        {
            unidad.VidaCambiada -= ActualizarBarra;
        }
    }
}
