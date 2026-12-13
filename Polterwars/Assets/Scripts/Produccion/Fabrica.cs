
using System;
using UnityEngine;

public class Fabrica : MonoBehaviour
{
    [System.Serializable]
    public struct ListElement
    {
        public TipoFabrica tipo;
        public FabricaData data;
    }

    [SerializeField] private TipoFabrica tipo;
    [SerializeField] private ListElement[] database_array;

    public TurnType owner = TurnType.None;
    public int vida_actual;
    public event Action<int, int> VidaCambiada;
    public Vector2Int posicion;

    private FabricaData datos;
    private SpriteRenderer sprite;
    private ControladorProduccion controladorProduccion;
    private HealthBar healthBar;

    public TipoFabrica Tipo => tipo;
    public TurnType Owner => owner;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        healthBar = GetComponentInChildren<HealthBar>(true);
    }

    private void Start()
    {
        controladorProduccion = FindObjectOfType<ControladorProduccion>();
    }

    public void Configurar(
        TipoFabrica nuevoTipo,
        TurnType nuevoOwner,
        Vector2Int nuevaPosicion)
    {
        tipo = nuevoTipo;
        owner = nuevoOwner;
        posicion = nuevaPosicion;

        datos = null;
        if(database_array != null) {
            foreach (ListElement fabrica in database_array)
            {
                if (fabrica.tipo == tipo)
                {
                    datos = fabrica.data;
                    break;
                }
            }
        }

        if (datos == null)
        {
            Debug.LogError("No hay datos para la fabrica: " + tipo);
            return;
        }

        if (nuevoOwner == TurnType.Player)
            sprite.sprite = datos.imagen;
        else
        {
            sprite.sprite = datos.imagenIA;
        }
        vida_actual = datos.vida_max;
        VidaCambiada?.Invoke(vida_actual, ObtenerVidaMax());

        transform.position = new Vector3(
            nuevaPosicion.x,
            nuevaPosicion.y,
            0
        );
    }

    public FabricaData ObtenerDatos()//para una fabrica que instancias
    {
        return datos;
    }

    public FabricaData ObtenerDatos(TipoFabrica nuevoTipo)//para un tipo de fabrica concreto sin necesidad de instanciarlo
    {
        foreach (ListElement fabrica in database_array)
        {
            if (fabrica.tipo == nuevoTipo)
                return fabrica.data;
        }

        return null;
    }

    public void PerderVida(int cantidad)
    {
        vida_actual -= cantidad;

        VidaCambiada?.Invoke(vida_actual, ObtenerVidaMax());

        if (vida_actual <= 0)
        {
            if (tipo == TipoFabrica.Brasero)
            {
                Debug.Log("¡Han destruido el brasero de " + owner + "!");
                GameManager.gameManager.FinishGame(owner);
                return;
            }

            GridManager gridManager = FindObjectOfType<GridManager>();
            if (gridManager != null)
            {
                gridManager.fabricas.Remove(this);
            }

            InfluenceMapManager influenceMap = FindObjectOfType<InfluenceMapManager>();

            Destroy(gameObject);

            if (influenceMap != null)
            {
                influenceMap.ActualizarMapaTrasEliminarUnidad();//actualizar mapa tras eliminar fabrica
            }
        }
        else
        {
            if (healthBar != null)
            {
                healthBar.MostrarPorAtaque();
            }
        }
    }

    private void OnMouseDown()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            return;

        FindObjectOfType<ControladorProduccion>().CerrarPanel();

        ControladorMovimiento controlador =
            FindObjectOfType<ControladorMovimiento>();

        if (owner != TurnType.Player)
        {
            if (controlador != null)
                controlador.SeleccionarFabrica(this);

            return;
        }

        if (controladorProduccion != null)
        {
            controladorProduccion.SeleccionarFabrica(this);
        }
    }

    private void OnMouseEnter()
    {
        if (healthBar != null)
        {
            healthBar.MostrarPorHover(true);
        }
    }

    private void OnMouseExit()
    {
        if (healthBar != null)
        {
            healthBar.MostrarPorHover(false);
        }
    }

    public int ObtenerVidaMax()
    {
        return datos != null ? datos.vida_max : 0;
    }
}
