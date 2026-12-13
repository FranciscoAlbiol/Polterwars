using UnityEngine;
using System.Collections.Generic;

public class Brasero : MonoBehaviour
{
    public int vida = 25;
    public TurnType equipo;
    public Vector2Int posicion;
    [SerializeField] int puntos_ataque = 2;
    [SerializeField] private GridManager grid_manager;
    [SerializeField] private Fabrica prefabFabrica;

    [HideInInspector]
    public RadioAccion radio_ataque;

    private Fabrica fabrica_brasero;
    public Fabrica FabricaBrasero => fabrica_brasero;
    private ControladorProduccion controladorProduccion;
    private GridDatos gridDatos;
    [SerializeField] private Materials_Manager mat_manager;
    private GestorFabricas gestor_fabricas;

    void Awake() {
        grid_manager.Add_Brasero(equipo, this);
    }

    void Start()
    {
        controladorProduccion = FindObjectOfType<ControladorProduccion>();
        gestor_fabricas = FindObjectOfType<GestorFabricas>();
        ConfigurarBrasero();
    }

    private void ConfigurarBrasero() {
        //Fabrica nuevaFabrica = Instantiate(prefabFabrica);
        //nuevaFabrica.Configurar(TipoFabrica.Brasero, equipo, posicion);
        //fabrica_brasero = Instantiate(prefabFabrica);
        //fabrica_brasero.Configurar(TipoFabrica.Brasero, equipo, posicion);
        gestor_fabricas.CrearFabrica(TipoFabrica.Brasero, posicion, equipo);

        //setRadioAtaque();
    }

    public void PerderVida(int vida_quitada) {
        vida -= vida_quitada;
        CheckHealth();
    }

    public void dar_almas() {
        mat_manager.dar_materiales(100, Tipos_Material.Almas, equipo);
    }

    // private void setRadioAtaque() {
    //     Unidad unidad_auxiliar = new Unidad();
    //     unidad_auxiliar.Configurar(UnitType.Bailarina, new Vector2Int(-1, -1), equipo);

    //     ControladorMovimiento controlador = unidad_auxiliar.controlador;
    //     GridDatos gridDatos = controlador.ObtenerDatosGrid();

    //     radio_ataque = Dijkstra.CalcularRadio( //La bailarina esta aqui porque es la que menos restricciones tiene para el calculo de terreno
    //         gridDatos,
    //         posicion,
    //         unidad_auxiliar,
    //         5
    //     );
    // }

    private void setRadioAtaque()
    {
        radio_ataque = new RadioAccion();

        for (int x = -5; x <= 5; x++)
        {
            for (int y = -5; y <= 5; y++)
            {
                int distancia = Mathf.Abs(x) + Mathf.Abs(y);

                if (distancia <= 5)
                {
                    Vector2Int casilla = new Vector2Int(
                        posicion.x + x,
                        posicion.y + y
                    );

                    Tile tile = grid_manager.GetTile(casilla);

                    if (tile != null)
                    {
                        radio_ataque.AnadirCasilla(casilla, distancia);
                    }
                }
            }
        }

        Debug.Log("Radio de ataque del brasero calculado. Casillas: " +
            radio_ataque.Costes.Count);
    }

    private void AtacarCercania() {
        //Se llama al inicio del turno del equipo correspondiente (seguramente haya una funcion publica que lo haga todo)
        //A todas las unidades enemigas que haya en el radio de ataque, les ataca y les quita 2 de vida (o lo que haya en puntos de ataque)
    }

    private void OtorgarAlmas() {
        //Se llama al inicio del turno
        //La cantidad de almas escala con la cantidad de unidades (cada 5) -> 100 | 200 | 300
    }

    private void OnMouseDown() //Crea barquitos y peones
    {
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            return;

        FindObjectOfType<ControladorProduccion>().CerrarPanel();

        if (equipo != TurnType.Player)
            return;

        if (controladorProduccion != null)
        {
            controladorProduccion.SeleccionarFabrica(fabrica_brasero);
        }

    }

    private void CheckHealth() {
        if(vida <= 0) {
            print("Me han destruido !! Rip bozo get good");
            GameManager.gameManager.FinishGame(equipo);
        }
    }
}
