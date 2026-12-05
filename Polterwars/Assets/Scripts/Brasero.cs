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
    public List<Vector2> radio_ataque;

    private Fabrica fabrica_brasero;
    private ControladorProduccion controladorProduccion;

    void Start()
    {
        controladorProduccion = FindObjectOfType<ControladorProduccion>();
        ConfigurarBrasero();
    }

    private void ConfigurarBrasero() {
        Fabrica nuevaFabrica = Instantiate(prefabFabrica);
        nuevaFabrica.Configurar(TipoFabrica.Brasero, equipo, posicion);
    }

    public void PerderVida(int vida_quitada) {
        vida -= vida_quitada;
        CheckHealth();
    }

    private void setRadioAtaque() {
        //Hacer un circulo alrededor de la posicion
        //Meterlo en la lista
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
            //Llamar aqui a gameManager con alguna funcion de ganar/perder
        }
    }
}
