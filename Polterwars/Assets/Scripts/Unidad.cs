using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Unidad : MonoBehaviour
{
    [Serializable]
    public struct ListElement {
        public UnitType tipo;
        public UnitData data;
    }

    [SerializeField] private UnitType tipo;
    [SerializeField] private string id;
    [SerializeField] private Vector2Int posicion;
    [SerializeField] private ListElement[] database_array;
    public bool seleccionada = false;

    public UnitType Tipo => tipo;
    public string Id => id;
    public Vector2Int Posicion => posicion;
    public TurnType owner = TurnType.Player; //se inicializara como dios manda al crearlas en las fabricas
    public int PuntosMovimiento => ObtenerPuntosMovimiento();
    public event Action<Unidad> AlMoverse; //Para el mapa de influencia

    private Dictionary<UnitType, UnitData> database;

    public int vida_actual = 10;
    public bool haMovido = false;
    public bool haAtacado = false;
    public event Action<int, int> VidaCambiada; //para barra vida
    private SpriteRenderer sprite;
    private HealthBar healthBar;
    private GridManager gridManager;


    [HideInInspector] // Hides var below
    public ControladorMovimiento controlador;

    public OrdenUnidad objetivo_actual = default;

    [Header("Movimiento")]
    [SerializeField] private float velocidadMovimiento = 4f;

    private bool moviendo = false;

    public bool EstaMoviendo => moviendo;

    private void Awake()
    {
        InicializarBaseDatos();

        sprite = GetComponent<SpriteRenderer>();
        sprite.sortingOrder = 1;
        sprite.sprite = getImage();

        healthBar = GetComponentInChildren<HealthBar>(true);
    }

    private void InicializarBaseDatos()
    {
        if (database != null) return;

        database = new Dictionary<UnitType, UnitData>();

        foreach (ListElement unit in database_array)
        {
            database.Add(unit.tipo, unit.data);
        }
    }

    private void Start() {
        controlador = FindObjectOfType<ControladorMovimiento>();
        gridManager = FindObjectOfType<GridManager>();

        id = tipo.ToString() + "_" + GameManager.gameManager.GetIDCount();
        GameManager.gameManager.RaiseIDCount();
        Debug.Log("Hello world, mi ID es: " + id);

    }

    private Sprite getImage() {
        return database[tipo].imagen;
    }
    
    public int ObtenerPuntosMovimiento()
    {
        return database[tipo].puntos_movimiento;
    }

    public void Configurar(UnitType nuevoTipo, Vector2Int nuevaPosicion, TurnType nuevo_owner)
    {
        tipo = nuevoTipo;
        posicion = nuevaPosicion;
        owner = nuevo_owner;
        vida_actual = ObtenerVidaMax();
        VidaCambiada?.Invoke(vida_actual, ObtenerVidaMax()); //para barra vida
        Debug.Log("Vida actual: " + vida_actual);
        Debug.Log("Suscriptores de la barra: " +
            (VidaCambiada == null ? 0 : VidaCambiada.GetInvocationList().Length));

        sprite.sprite = getImage();

        transform.position = new Vector3(
            posicion.x,
            posicion.y,
            0
        );
    }

    private void OnMouseDown()
    {
        ControladorMovimiento controlador =
            FindObjectOfType<ControladorMovimiento>();

        FindObjectOfType<ControladorProduccion>().CerrarPanel();

        if (controlador != null)
        {
            controlador.SeleccionarUnidad(this);
        }
    }

    public void MoverA(Vector2Int nuevaPosicion)
    {
        Debug.Log("De camino a: " + nuevaPosicion);
        Vector2Int posicionAnterior = posicion;

        gridManager.Liberar_Posicion(posicionAnterior);
        posicion = nuevaPosicion;
        gridManager.Ocupar_Posicion(nuevaPosicion);
        transform.position = new Vector3(
            posicion.x,
            posicion.y,
            0
        );

        ControladorMovimiento controlador = FindObjectOfType<ControladorMovimiento>();
        GridDatos gridDatos = controlador.ObtenerDatosGrid();

        bool puedeTomar = gridDatos.Puede_Tomar_Refineria(
            nuevaPosicion,
            owner
        );

        AlMoverse?.Invoke(this);
    }

    public void MoverA(List<Vector2Int> camino)
    {
        if (moviendo || camino == null || camino.Count <= 1)
            return;

        if (gridManager == null)
        {
            Debug.LogError("No se ha encontrado GridManager.");
            return;
        }

        StartCoroutine(RecorrerCamino(camino));
    }

    private IEnumerator RecorrerCamino(List<Vector2Int> camino)
    {
        moviendo = true;

        for (int i = 1; i < camino.Count; i++)
        {
            Vector2Int siguientePosicion = camino[i];

            Vector3 destino = new Vector3(
                siguientePosicion.x,
                siguientePosicion.y,
                0
            );

            while (Vector3.Distance(transform.position, destino) > 0.01f)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    destino,
                    velocidadMovimiento * Time.deltaTime
                );

                yield return null;
            }

            transform.position = destino;

            Vector2Int posicionAnterior = posicion;

            gridManager.Liberar_Posicion(posicionAnterior);

            posicion = siguientePosicion;

            gridManager.Ocupar_Posicion(posicion);

            AlMoverse?.Invoke(this);
        }

        moviendo = false;
    }

    public UnitData ObtenerDatos() {
        return database[tipo];
    }

    public UnitData ObtenerDatos(UnitType nuevoTipo)
    {
        InicializarBaseDatos();

        if (database.TryGetValue(nuevoTipo, out UnitData datos))
            return datos;

        Debug.LogError("No hay datos para la unidad: " + nuevoTipo);
        return null;
    }

    public UnitType ObtenerTipo() {
        return tipo;
    }

    public int ObtenerAlcance() {
        return database[tipo].alcance;
    }

    public int ObtenerVidaMax() {
        if (database[tipo])
            return database[tipo].vida_max;
        else
            Debug.LogError("huh");
            return 6;
    }

    public int ObtenerAtaque() {
        return database[tipo].ataque;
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

    public void PerderVida(int vida) {

        Debug.Log("me han hecho pupa" + this);
        vida_actual -= vida;
        VidaCambiada?.Invoke(vida_actual, ObtenerVidaMax());

        if (healthBar != null)
        {
            healthBar.MostrarPorAtaque();
        }

        
        if(vida_actual <= 0){
            // Avisar al controlador antes de destruir la unidad
            if (controlador != null)
            {
                controlador.ComprobarMuerteUnidad(this);
            }

            GameManager.gameManager.remove_from_player_list(this);

            // Obtener el gestor antes de destruir la unidad
            InfluenceMapManager influenceMap =
                FindObjectOfType<InfluenceMapManager>();

            // Destruir la unidad
            Destroy(gameObject);

            // Pedir al gestor que actualice el mapa
            if (influenceMap != null)
            {
                influenceMap.ActualizarMapaTrasEliminarUnidad();
            }
        }
    }
}
