using UnityEngine;
using System.Collections.Generic;


public class Explorador_Behaviour_Tree : Task // raiz
{
     private Explorador_ElegirAtacar nodoAtacar; //nuevo
    private Explorador_ElegirPrioridad nodoPrioridad; //nuevo

      public override void add_hijos()
    {
        nodoAtacar = new Explorador_ElegirAtacar();
        nodoPrioridad = new Explorador_ElegirPrioridad();

        hijos.Add(nodoAtacar);
        hijos.Add(nodoPrioridad);
    }

    public override bool EjecutarAtaque()
    {
        if (unidad == null || unidad.haAtacado)
            return false;

        return nodoAtacar.run();
    }

    public override bool EjecutarPrioridad()
    {
        if (unidad == null || unidad.haMovido)
            return false;

        return nodoPrioridad.run();
    }
}

public class Explorador_ElegirPrioridad : Task
{
    public override void add_hijos()
    {
        // El orden IMPORTA: de mayor a menor prioridad.
        hijos.Add(new Explorador_ElegirHuir());
        hijos.Add(new Explorador_EjecutarOrdenIA());
        hijos.Add(new Explorador_AvanzarNiebla());
    }

    public override bool run() // SELECTOR
    {
        foreach (Task c in hijos)
        {
            if (c.run())
                return true;
        }

        return false;
    }
}

//----------------------------------------------------------------------------------

//------------------------------
// HUIDA
//------------------------------

public class Explorador_ElegirHuir : Task //Secuencia de huida.
{
    public override void add_hijos()
    {
        hijos.Add(new Explorador_ComprobarVidaBaja());
        hijos.Add(new Explorador_Huir());
    }

    public override bool run()
    {
        foreach (Task c in hijos)
        {
            if (!c.run())
                return false;
        }

        return true;
    }
}

public class Explorador_ComprobarVidaBaja : Task //Comprueba si su vida es igual o menor al 20% de su vida máxima.
{
    public override bool run()
    {
        if (unidad == null)
            return false;

        int vidaMaxima = unidad.ObtenerVidaMax();

        if (vidaMaxima <= 0)
            return false;

        return unidad.vida_actual <= vidaMaxima * 0.2f;
    }
}

public class Explorador_Huir : Task
{
    // Posición del brasero al que quiere huir
    private readonly Vector2Int posicionBraseroEnemigo = Blackboard.brasero_IA;

    public override bool run()
    {

        if (unidad == null)
            return false;

        if (unidad.Posicion == posicionBraseroEnemigo)
            return true;

        ControladorMovimiento controlador = unidad.controlador;
        GridDatos gridDatos = controlador.ObtenerDatosGrid();

        List<Vector2Int> camino = AStar.CalcularCamino(
            gridDatos,
            unidad.Posicion,
            posicionBraseroEnemigo,
            unidad,
             unidad.ObtenerDatos().perfilHuida,
            controlador.influenceMapManager
        );

        if (camino == null || camino.Count < 2)
            return false;

        List<Vector2Int> caminoMovimiento = new List<Vector2Int>();
        caminoMovimiento.Add(unidad.Posicion);

        int pmRestantes = unidad.PuntosMovimiento;
        UnitData datos = unidad.ObtenerDatos();

        foreach (Vector2Int casilla in camino)
        {
            if (casilla == unidad.Posicion)
                continue;

            NodoGrid nodo = gridDatos.ObtenerNodo(casilla);
            if (nodo == null || nodo.Ocupado)
                break;

            int costePaso = CostesPM.ObtenerCoste(datos, nodo.Terreno);
            if (costePaso < 0 || costePaso > pmRestantes)
                break;

            pmRestantes -= costePaso;
            caminoMovimiento.Add(casilla);
        }

        if (caminoMovimiento.Count <= 1)
            return false;

        unidad.MoverA(caminoMovimiento);

        return true;
    }
}

//------------------------------
// CUMPLIR ÓRDENES DE LA IA GENERAL
//------------------------------

public class Explorador_EjecutarOrdenIA : Task //Lee de la Blackboard de la IA General y, si existe, la ejecuta.
{
    public override bool run()
    {
        Task tarea_IA_general;
        Vector2Int pos_IA_general;

        if (Blackboard.TryLeerBlackboard("objetivo_" + unidad.Id, out pos_IA_general)) {
            if (pos_IA_general != null)
            {
                if(pos_IA_general == unidad.Posicion) {
                    Debug.Log("He llegado al objetivo");
                    Blackboard.BorrarBlackboard("objetivo_" + unidad.Id);
                    return false;
                }
                

                GoTo(pos_IA_general);
                return true;
            }
        }

        if (Blackboard.TryLeerBlackboard("objetivo_individual", out pos_IA_general))
        {
            if (pos_IA_general != null)
            {
                Blackboard.BorrarBlackboard("objetivo_individual");
                Blackboard.EscribirBlackboard("objetivo_" + unidad.Id, pos_IA_general);
                GoTo(pos_IA_general);
                return true;
            }
        }

        if (Blackboard.TryLeerBlackboard("objetivo_general", out pos_IA_general)){
            if (pos_IA_general != null)
                {
                    GoTo(pos_IA_general);
                    return true;
                }
        }
        return false;
    }

    private bool GoTo(Vector2Int pos)
    {

        if (unidad == null)
            return false;

        if (unidad.Posicion == pos)
            return true;

        ControladorMovimiento controlador = unidad.controlador;
        GridDatos gridDatos = controlador.ObtenerDatosGrid();

        RadioAccion radioAccion = Dijkstra.CalcularRadio(
            gridDatos,
            unidad.Posicion,
            unidad,
            unidad.PuntosMovimiento
        );

        if (radioAccion == null)
            return false;

        List<Vector2Int> camino = AStar.CalcularCamino(
            gridDatos,
            unidad.Posicion,
            pos,
            unidad,
            CriterioTactico.EvitarEnemigos,
            controlador.influenceMapManager
        );

        if (camino == null || camino.Count < 2)
            return false;

        Vector2Int destino = unidad.Posicion;
        int pmRestantes = unidad.PuntosMovimiento;
        UnitData datos = unidad.ObtenerDatos();

        foreach (Vector2Int casilla in camino)
        {
            if (casilla == unidad.Posicion)
                continue;

            NodoGrid nodo = gridDatos.ObtenerNodo(casilla);
            if (nodo == null || nodo.Ocupado)
                break;

            int costePaso = CostesPM.ObtenerCoste(datos, nodo.Terreno);
            if (costePaso < 0 || costePaso > pmRestantes)
                break;

            pmRestantes -= costePaso;
            destino = casilla;
        }

        if (destino == unidad.Posicion)
            return false;

        Debug.Log(unidad.Id + ": Yendo a posición indicada por IA General: " + destino);

        unidad.MoverA(destino);

        return true;
    }
}

//------------------------------
// TAREAS A LAS QUE RESPONDE DESDE LA IA GENERAL (Lista de tareas que la Ia general puede pedirle)
//------------------------------


//------------------------------
// EXPLORAR NIEBLA DE GUERRA
//------------------------------

public class Explorador_AvanzarNiebla : Task
{
    public override bool run()
    {
        if (unidad == null)
            return true;

        ControladorMovimiento controlador = unidad.controlador;
        GridDatos gridDatos = controlador.ObtenerDatosGrid();

        // Buscamos la casilla con niebla más cercana
        Vector2Int objetivoExploracion = BuscarCasillaNieblaMasCercana(unidad.Posicion);

        if (unidad.Posicion == objetivoExploracion)
            return true;

        List<Vector2Int> camino = AStar.CalcularCamino(
            gridDatos,
            unidad.Posicion,
            objetivoExploracion,
            unidad,
            unidad.ObtenerDatos().perfilAvance,
            controlador.influenceMapManager
        );

        if (camino == null || camino.Count < 2)
            return true;

        List<Vector2Int> caminoMovimiento = new List<Vector2Int>();
        caminoMovimiento.Add(unidad.Posicion);

        int pmRestantes = unidad.PuntosMovimiento;
        UnitData datos = unidad.ObtenerDatos();

        foreach (Vector2Int casilla in camino)
        {
            if (casilla == unidad.Posicion)
                continue;

            NodoGrid nodo = gridDatos.ObtenerNodo(casilla);
            if (nodo == null || nodo.Ocupado)
                break;

            int costePaso = CostesPM.ObtenerCoste(datos, nodo.Terreno);
            if (costePaso < 0 || costePaso > pmRestantes)
                break;

            pmRestantes -= costePaso;
            caminoMovimiento.Add(casilla);
        }

        if (caminoMovimiento.Count <= 1)
            return true;

        Debug.Log("Explorador avanza hacia zona con niebla: " + objetivoExploracion);
        unidad.MoverA(caminoMovimiento);
        return true;

        //Está todo puesto a true porque si este bicho devuelve false entonces nunca hará la comprobación de ataque después. Solo da false si unidad es null.
    }

    private Vector2Int BuscarCasillaNieblaMasCercana(Vector2Int origen)
    {
        Vector2Int destinoBrasero = Blackboard.brasero_jugador + Vector2Int.right;
        NieblaManager nieblaManager = Object.FindFirstObjectByType<NieblaManager>();
        GridManager gridManager = Object.FindFirstObjectByType<GridManager>();

        if (nieblaManager == null || gridManager == null)
            return destinoBrasero;

        Vector2Int mejorInexplorado = origen;
        float distMinInexplorado = float.MaxValue;
        bool hayInexplorado = false;

        Vector2Int mejorMemoria = origen;
        float distMinMemoria = float.MaxValue;
        bool hayMemoria = false;

        foreach (Tile tile in gridManager.GetAllTiles())
        {
            if (tile == null) continue;

            EstadoNiebla estado = nieblaManager.ObtenerEstadoNiebla(tile);

            // Si ya es visible ahora mismo, no hace falta ir a explorarla
            if (estado == EstadoNiebla.Visible) continue;

            Vector2Int posTile = new Vector2Int(
                Mathf.RoundToInt(tile.transform.position.x),
                Mathf.RoundToInt(tile.transform.position.y)
            );

            if (posTile == origen) continue;

            // Distancia Manhattan 
            float distancia = Mathf.Abs(origen.x - posTile.x) + Mathf.Abs(origen.y - posTile.y);

            if (estado == EstadoNiebla.Inexplorado && distancia < distMinInexplorado)
            {
                distMinInexplorado = distancia;
                mejorInexplorado = posTile;
                hayInexplorado = true;
            }
            else if (estado == EstadoNiebla.Memoria && distancia < distMinMemoria)
            {
                distMinMemoria = distancia;
                mejorMemoria = posTile;
                hayMemoria = true;
            }
        }

        if (hayInexplorado) return mejorInexplorado;
        if (hayMemoria) return mejorMemoria;

        // Si todo el mapa está 100% visible, vuelve al brasero por defecto
        return destinoBrasero;
    }
}

//----------------------------------------------------------------------------------

//------------------------------
// ATAQUE
//------------------------------

//* Si tengo a alguien al lado, le ataco

public class Explorador_Atacar : Task
{
    public Unidad unidad_atacada = null;
    public Fabrica fabrica_atacada = null;

    public override bool run()
    {
        if (unidad == null || unidad.haAtacado)
            return false;

        int ataque_unidad = unidad.ObtenerAtaque();

        if (unidad_atacada != null)
        {
            Debug.Log("Explorador ataca a: " + unidad_atacada.ObtenerDatos().tipo);

            // Conservamos la represalia contra los Vudús.
            bool esVudu = unidad_atacada.ObtenerTipo() == UnitType.Vudu;

            unidad_atacada.PerderVida(ataque_unidad);

            if (esVudu && unidad != null)
                unidad.PerderVida(ataque_unidad);
        }
        else if (fabrica_atacada != null)
        {
            Debug.Log("Explorador ataca a una fábrica.");
            fabrica_atacada.PerderVida(ataque_unidad);
        }
        else
        {
            Debug.LogError("No hay ningún objetivo para atacar.");
            return false;
        }

        unidad_atacada = null;
        fabrica_atacada = null;

        if (unidad != null)
            unidad.haAtacado = true;

        return true;
    }
}

public class Explorador_ComprobarEnemigosRango : Task
{
    private Explorador_Atacar nodoAtacar;

    public Explorador_ComprobarEnemigosRango(Explorador_Atacar nodoAtacar)
    {
        this.nodoAtacar = nodoAtacar;
    }

    public override bool run()
    {
        if (unidad == null || nodoAtacar == null)
            return false;

        int alcance = unidad.ObtenerAlcance();

        // Limpiamos los objetivos anteriores.
        nodoAtacar.unidad_atacada = null;
        nodoAtacar.fabrica_atacada = null;

        // --------------------------------------------------
        // 1. COMPROBAR UNIDADES ENEMIGAS
        // --------------------------------------------------

        if (GameManager.gameManager != null &&
            GameManager.gameManager.lista_unidades_jugador != null)
        {
            foreach (Unidad u in GameManager.gameManager.lista_unidades_jugador)
            {
                if (u == null || u.owner == unidad.owner)
                    continue;

                int distancia =
                    Mathf.Abs(unidad.Posicion.x - u.Posicion.x) +
                    Mathf.Abs(unidad.Posicion.y - u.Posicion.y);

                if (distancia <= alcance)
                {
                    nodoAtacar.unidad_atacada = u;
                    return true;
                }
            }
        }

        GridManager gridManager = Object.FindFirstObjectByType<GridManager>();

        if (gridManager == null)
            return false;

        // --------------------------------------------------
        // 2. COMPROBAR FÁBRICAS ENEMIGAS
        // --------------------------------------------------

        if (gridManager.fabricas != null)
        {
            foreach (Fabrica f in gridManager.fabricas)
            {
                if (f == null || f.owner == unidad.owner)
                    continue;

                int distancia =
                    Mathf.Abs(unidad.Posicion.x - f.posicion.x) +
                    Mathf.Abs(unidad.Posicion.y - f.posicion.y);

                if (distancia <= alcance)
                {
                    nodoAtacar.fabrica_atacada = f;
                    return true;
                }
            }
        }

        // --------------------------------------------------
        // 3. COMPROBAR BRASERO ENEMIGO
        // --------------------------------------------------

        Brasero braseroEnemigo = unidad.owner == TurnType.AI
            ? gridManager.brasero_jugador
            : gridManager.brasero_IA;

        if (braseroEnemigo != null &&
            braseroEnemigo.FabricaBrasero != null)
        {
            int distancia =
                Mathf.Abs(unidad.Posicion.x - braseroEnemigo.posicion.x) +
                Mathf.Abs(unidad.Posicion.y - braseroEnemigo.posicion.y);

            if (distancia <= alcance)
            {
                nodoAtacar.fabrica_atacada = braseroEnemigo.FabricaBrasero;
                return true;
            }
        }

        return false;
    }
}

public class Explorador_ElegirAtacar : Task
{
    private Explorador_Atacar nodoAtacar;

    public override void add_hijos()
    {
        nodoAtacar = new Explorador_Atacar();
        var comprobarEnemigos = new Explorador_ComprobarEnemigosRango(nodoAtacar);

        // El orden importa: primero comprobar, luego atacar
        hijos.Add(comprobarEnemigos);
        hijos.Add(nodoAtacar);
    }

    public override bool run() // SECUENCIA
    {
        foreach (Task c in hijos)
        {
            if (!c.run())
                return false; // Si alguna condicion o accion falla, corta la secuencia
        }

        return true;
    }
}