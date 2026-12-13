using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ControladorMovimiento : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private GameObject panelConstruccion;
    [SerializeField] private GestorFabricas gestorFabricas;
    [SerializeField] private Button botonRelojAveriado;
    [SerializeField] private Button botonCarpaFeria;
    [SerializeField] private Button botonMaquinaCoser;
    [SerializeField] private GameObject panelAccionesUnidad;
    [SerializeField] private Button botonMover;
    [SerializeField] private Button botonAtacar;
    [SerializeField] private Button botonAcabar;

    private GridDatos gridDatos;
    private RadioAccion radioActual;

    private Unidad unidadSeleccionada;
    private Unidad unidadDeLaOrden;
    private bool ordenEnCurso = false;
    private bool movimientoEnCurso = false;

    private List<Vector2Int> caminoActual = new List<Vector2Int>();

    public TurnManager turnManager;
    public InfluenceMapManager influenceMapManager;
//Botones
    private enum ModoAccion
    {
        Ninguno,
        Mover,
        Atacar
    }

    private ModoAccion modoActual = ModoAccion.Ninguno;

//Botones

    private void Start()
    {
        gridDatos = new GridDatos(gridManager);
        SuscribirseACasillas();

        panelAccionesUnidad.SetActive(false);

        botonAcabar.gameObject.SetActive(false);

        botonMover.onClick.AddListener(ActivarModoMover);
        botonAtacar.onClick.AddListener(ActivarModoAtacar);
        botonAcabar.onClick.AddListener(AcabarOrden);
    }

    private void AlEntrarEnCasilla(Tile tile)
    {
        BorrarCamino();

        if (unidadSeleccionada == null)
            return;

        // Solo mostrar el camino cuando estamos en modo Mover.
        if (modoActual != ModoAccion.Mover)
            return;

        Vector2Int destino = new Vector2Int(
            Mathf.RoundToInt(tile.transform.position.x),
            Mathf.RoundToInt(tile.transform.position.y)
        );

        if (radioActual.EsAlcanzable(destino))
        {
            caminoActual = radioActual.ObtenerCamino(unidadSeleccionada.Posicion, destino); //Usa Dijsktra

            foreach (Vector2Int posicion in caminoActual)
            {
                Tile casillaCamino = gridManager.GetTile(posicion);

                if (casillaCamino != null)
                {
                    casillaCamino.SetHighlightColor(Color.blue);
                    casillaCamino.SetHighlight(true);
                }
            }
        }
    }

    private void AlSalirDeCasilla(Tile tile)
    {
        //Debug.Log("Raton fuera de la casilla: " + tile.name);
    }

    private void AlHacerClickEnCasilla(Tile tile)
    {
        //print("Seleccionando casilla");

        if (turnManager.IsAITurn() || movimientoEnCurso)
            return;

        FindObjectOfType<ControladorProduccion>().CerrarPanel();

        if (unidadSeleccionada == null)
        {
            SeleccionarCasillaConstruccion(tile);
            return;
        }

        // Si estamos atacando y pulsamos una casilla vacía,
        // cancelamos el modo de ataque y recuperamos el panel.
        if (modoActual == ModoAccion.Atacar)
        {
            modoActual = ModoAccion.Ninguno;
            panelAccionesUnidad.SetActive(true);
            ActualizarBotonesAccion();
            return;
        }

        if (modoActual != ModoAccion.Mover)
            return;

        if (unidadSeleccionada.haMovido)
            return;

        if (ordenEnCurso && unidadSeleccionada != unidadDeLaOrden)
            return;

        Vector2Int destino = new Vector2Int(
            Mathf.RoundToInt(tile.transform.position.x),
            Mathf.RoundToInt(tile.transform.position.y)
        );

        print("Destino: " + destino);

        if (!radioActual.EsAlcanzable(destino))
            return;

        List<Vector2Int> camino = radioActual.ObtenerCamino(
            unidadSeleccionada.Posicion,
            destino
        );

        if (camino == null || camino.Count - 1 <= 0)
            return;

        // Conservamos la comprobación de captura de refinerías.
        bool puedeTomar = gridDatos.Puede_Tomar_Refineria(
            destino,
            unidadSeleccionada.owner
        );

        Unidad unidad = unidadSeleccionada;

        movimientoEnCurso = true;

        unidad.MoverA(camino);

        StartCoroutine(EsperarFinMovimiento(unidad, puedeTomar));
    }

    private IEnumerator EsperarFinMovimiento(Unidad unidad, bool puedeTomar)
    {
        while (unidad.EstaMoviendo)
        {
            yield return null;
        }

        // El movimiento ha terminado.
        unidad.haMovido = true;

        modoActual = ModoAccion.Ninguno;

        panelAccionesUnidad.SetActive(true);

        ActualizarBotonesAccion();

        LimpiarResaltados();

        radioActual = Dijkstra.CalcularRadio(
            gridDatos,
            unidad.Posicion,
            unidad,
            unidad.PuntosMovimiento
        );

        MostrarRadio();

        movimientoEnCurso = false;
    }

    private void SuscribirseACasillas()
    {
        List<Tile> casillas = gridManager.GetAllTiles();

        foreach (Tile tile in casillas)
        {
            tile.AlEntrarRaton += AlEntrarEnCasilla;
            tile.AlSalirRaton += AlSalirDeCasilla;
            tile.AlHacerClick += AlHacerClickEnCasilla;
        }
    }

    public void SeleccionarUnidad(Unidad unidad)
    {
        // Si la orden está vinculada a otra unidad, no podemos cambiar.
        if (ordenEnCurso && unidad != unidadDeLaOrden)
        {
            // Permitimos hacer clic sobre enemigos para atacarlos.
            if (unidad.owner == TurnType.Player)
                return;
        }

        // Si seleccionamos una unidad enemiga, intentamos atacarla.
        if (unidad.owner != TurnType.Player)
        {
            if (ordenEnCurso &&
                unidadSeleccionada == unidadDeLaOrden &&
                modoActual == ModoAccion.Atacar &&
                !unidadDeLaOrden.haAtacado)
            {
                bool ataqueRealizado = AtacarUnidad(unidadDeLaOrden, unidad);

                if (ataqueRealizado)
                {
                    unidadDeLaOrden.haAtacado = true;

                    panelAccionesUnidad.SetActive(true);

                    modoActual = ModoAccion.Ninguno;

                    ActualizarBotonesAccion();
                }
            }

            return;
        }

        // No permitimos deseleccionar la unidad durante una orden.
        if (ordenEnCurso)
            return;

        if (unidad.seleccionada)
        {
            DeseleccionarUnidad(unidad);
            return;
        }

        LimpiarResaltados();
        panelConstruccion.SetActive(false);

        unidadSeleccionada = unidad;
        unidadSeleccionada.AlMoverse += ActualizarPosicionPanel;
        unidad.seleccionada = true;

        modoActual = ModoAccion.Ninguno;

        panelAccionesUnidad.SetActive(true);
        Vector3 posicionPantalla = Camera.main.WorldToScreenPoint(unidadSeleccionada.transform.position);

        posicionPantalla.x += 80;
        posicionPantalla.y += 50;

        panelAccionesUnidad.transform.position = posicionPantalla;
        ActualizarBotonesAccion();

        radioActual = Dijkstra.CalcularRadio(
            gridDatos,
            unidadSeleccionada.Posicion,
            unidadSeleccionada,
            unidadSeleccionada.PuntosMovimiento
        );

        MostrarRadio();

        Debug.Log("Unidad seleccionada: " + unidadSeleccionada.Tipo);
        Debug.Log("Radio de accion calculado.");
    }

    private void IniciarOrden()
    {
        if (ordenEnCurso || unidadSeleccionada == null)
            return;

        unidadDeLaOrden = unidadSeleccionada;
        ordenEnCurso = true;

        unidadDeLaOrden.haMovido = false;
        unidadDeLaOrden.haAtacado = false;

        botonAcabar.gameObject.SetActive(true);

        ActualizarBotonesAccion();
    }

    private void AcabarOrden()
    {
        if (!ordenEnCurso)
            return;

        turnManager.PerformPlayerAction();

        // Liberar la unidad de la orden.
        if (unidadDeLaOrden != null)
        {
            unidadDeLaOrden.haMovido = false;
            unidadDeLaOrden.haAtacado = false;
            unidadDeLaOrden.seleccionada = false;
        }
        
       

        if (unidadSeleccionada != null)
            unidadSeleccionada.AlMoverse -= ActualizarPosicionPanel;

        unidadSeleccionada = null;
        unidadDeLaOrden = null;

        ordenEnCurso = false;
        modoActual = ModoAccion.Ninguno;

        panelAccionesUnidad.SetActive(false);
        botonAcabar.gameObject.SetActive(false);

        LimpiarResaltados();
    }

    public bool AtacarUnidad(Unidad unidad_atacante, Unidad unidad_atacada)
    {
        if (EstaEnAlcanceDeAtaque(unidad_atacante, unidad_atacada))
        {
            print("KICK HIS ASS");

            int ataque_unidad = unidad_atacante.ObtenerAtaque();
            unidad_atacada.PerderVida(ataque_unidad);
            if (unidad_atacada.ObtenerTipo() == UnitType.Vudu && unidad_atacada.owner != TurnType.Player)
            {
                Debug.Log("FUNCIONA LOL");
                unidad_atacante.PerderVida(ataque_unidad);
            }

            return true;
        }

        return false;
    }

    private bool EstaEnAlcanceDeAtaque(Unidad atacante, Unidad objetivo)
    {
        int distancia = Mathf.Abs(atacante.Posicion.x - objetivo.Posicion.x)
                    + Mathf.Abs(atacante.Posicion.y - objetivo.Posicion.y);

        return distancia <= atacante.ObtenerAlcance();
    }


    public void DeseleccionarUnidad(Unidad unidad) {
        LimpiarResaltados();
        if (unidadSeleccionada != null)
            unidadSeleccionada.AlMoverse -= ActualizarPosicionPanel;
        unidadSeleccionada = null;
        unidad.seleccionada = false;
        modoActual = ModoAccion.Ninguno;
        panelAccionesUnidad.SetActive(false);
    }

    private void MostrarRadio()
    {
        List<Tile> casillas = gridManager.GetAllTiles();

        foreach (Tile tile in casillas)
        {
            Vector2Int posicion = new Vector2Int(
                Mathf.RoundToInt(tile.transform.position.x),
                Mathf.RoundToInt(tile.transform.position.y)
            );

            
            if (radioActual.EsAlcanzable(posicion))
            {
                tile.SetHighlightColor(new Color(1f, 1f, 1f, 0.4f));
                tile.SetHighlight(true);
            }
            else
            {
                tile.SetHighlight(false);
            }
        }
    }

    private void BorrarCamino()
    {
        foreach (Vector2Int posicion in caminoActual)
        {
            Tile tile = gridManager.GetTile(posicion);

            if (tile != null)
            {
                tile.SetHighlightColor(new Color(1f, 1f, 1f, 0.4f));
                tile.SetHighlight(true);
            }
        }

        caminoActual.Clear();
    }

    private void LimpiarResaltados()
    {
        List<Tile> casillas = gridManager.GetAllTiles();

        foreach (Tile tile in casillas)
        {
            tile.SetHighlight(false);
        }

        caminoActual.Clear();
    }

    public GridDatos ObtenerDatosGrid() {
        return gridDatos;
    }

    private void SeleccionarCasillaConstruccion(Tile tile)//Esto igual lo muevo de script en algun momento
    {
        panelConstruccion.SetActive(false);

        //print("Probando construccion");
        if (tile == null || tile.taken)
            return;

        if (tile.terrainType == TerrainType.Gotera ||
            tile.terrainType == TerrainType.Caja)
            return;

        float influenciaJugadorTotal = influenceMapManager.GetPlayerInfluence(tile)
                                 + influenceMapManager.GetPlayerFactoryInfluence(tile);

        float influenciaIATotal = influenceMapManager.GetAIInfluence(tile)
                                + influenceMapManager.GetAIFactoryInfluence(tile);//Construye donde tiene m�s influencia que la ia

        if (influenciaJugadorTotal - influenciaIATotal <= 0)
        if (influenceMapManager.GetPlayerVisibility(tile) <= 0f)//Si no es visible no puede construir
            return;

        panelConstruccion.SetActive(true);

        Vector3 posicionPantalla = Camera.main.WorldToScreenPoint(
            tile.transform.position
        );

        posicionPantalla.x += 150;
        posicionPantalla.y += 50;

        panelConstruccion.transform.position = posicionPantalla;

        botonRelojAveriado.onClick.RemoveAllListeners();
        botonCarpaFeria.onClick.RemoveAllListeners();
        botonMaquinaCoser.onClick.RemoveAllListeners();

        botonRelojAveriado.onClick.AddListener(() =>
            ConstruirEnCasilla(TipoFabrica.RelojAveriado, tile));

        botonCarpaFeria.onClick.AddListener(() =>
            ConstruirEnCasilla(TipoFabrica.CarpaFeria, tile));

        botonMaquinaCoser.onClick.AddListener(() =>
            ConstruirEnCasilla(TipoFabrica.MaquinaCoser, tile));
    }

    public void ConstruirEnCasilla(TipoFabrica tipo, Tile tile)
    {
        Vector2Int posicion = new Vector2Int(
            Mathf.RoundToInt(tile.transform.position.x),
            Mathf.RoundToInt(tile.transform.position.y)
        );

        bool construida = gestorFabricas.ConstruirFabrica(
            tipo,
            posicion,
            TurnType.Player
        );

        if (construida)
        {
            panelConstruccion.SetActive(false);
        }
        else
        {
            Debug.Log("No se puede construir: comprueba los materiales y la casilla.");
        }
    }

    private void ActivarModoMover()
    {
        if (unidadSeleccionada == null)
            return;

        if (unidadSeleccionada.haMovido)
            return;

        if (!ordenEnCurso)
            IniciarOrden();

        modoActual = ModoAccion.Mover;

        // Ocultar el panel mientras elegimos dónde mover.
        panelAccionesUnidad.SetActive(false);


        Debug.Log("Modo MOVER activado");
    }

    private void ActivarModoAtacar()
    {
        if (unidadSeleccionada == null)
            return;

        if (unidadSeleccionada.haAtacado)
            return;

        if (!ordenEnCurso)
            IniciarOrden();

        modoActual = ModoAccion.Atacar;

        // Ocultar el panel mientras elegimos a quién atacar.
        panelAccionesUnidad.SetActive(false);


        Debug.Log("Modo ATACAR activado");
    }

   private void ActualizarBotonesAccion()
    {
        if (unidadSeleccionada == null)
            return;

        botonMover.interactable = !unidadSeleccionada.haMovido;
        botonAtacar.interactable = !unidadSeleccionada.haAtacado;

        CanvasGroup grupoMover = botonMover.GetComponent<CanvasGroup>();
        CanvasGroup grupoAtacar = botonAtacar.GetComponent<CanvasGroup>();

        if (grupoMover != null)
            grupoMover.alpha = unidadSeleccionada.haMovido ? 0.4f : 1f;

        if (grupoAtacar != null)
            grupoAtacar.alpha = unidadSeleccionada.haAtacado ? 0.4f : 1f;
    }

    private void ActualizarPosicionPanel(Unidad unidad)
    {
        if (unidad != unidadSeleccionada)
            return;

        Vector3 posicionPantalla = Camera.main.WorldToScreenPoint(
            unidad.transform.position
        );

        posicionPantalla.x += 80;
        posicionPantalla.y += 50;

        panelAccionesUnidad.transform.position = posicionPantalla;
    }

    public void SeleccionarFabrica(Fabrica fabrica)
    {
        if (!ordenEnCurso)
            return;

        if (unidadDeLaOrden == null ||
            unidadSeleccionada != unidadDeLaOrden)
            return;

        if (modoActual != ModoAccion.Atacar)
            return;

        if (unidadDeLaOrden.haAtacado)
            return;

        if (fabrica.Owner != TurnType.AI)
            return;

        bool ataqueRealizado = AtacarFabrica(unidadDeLaOrden, fabrica);

        if (ataqueRealizado)
        {
            unidadDeLaOrden.haAtacado = true;

            panelAccionesUnidad.SetActive(true);

            modoActual = ModoAccion.Ninguno;

            ActualizarBotonesAccion();
        }
    }

    public bool AtacarFabrica(Unidad unidad_atacante, Fabrica fabrica_atacada)
    {
        if (EstaEnAlcanceDeAtaque(unidad_atacante, fabrica_atacada))
        {
            Debug.Log("¡La unidad está atacando una fábrica!");

            int ataque_unidad = unidad_atacante.ObtenerAtaque();

            fabrica_atacada.PerderVida(ataque_unidad);

            return true;
        }

        Debug.Log("La fábrica está fuera del alcance de ataque.");

        return false;
    }

    private bool EstaEnAlcanceDeAtaque(Unidad atacante, Fabrica objetivo)
    {
        int distancia =
            Mathf.Abs(atacante.Posicion.x - objetivo.posicion.x) +
            Mathf.Abs(atacante.Posicion.y - objetivo.posicion.y);

        return distancia <= atacante.ObtenerAlcance();
    }

    public void ComprobarMuerteUnidad(Unidad unidad)
    {
        if (unidad == unidadSeleccionada)
        {
            DeseleccionarUnidad(unidad);
            unidadSeleccionada = null;
            unidadDeLaOrden = null;
            ordenEnCurso = false;
            modoActual = ModoAccion.Ninguno;
        }
    }
}