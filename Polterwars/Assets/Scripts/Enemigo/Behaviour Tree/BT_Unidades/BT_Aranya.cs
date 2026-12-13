using UnityEngine;
using System.Collections.Generic;


public class Aranya_Behaviour_Tree : Task
{
    public override void add_hijos()
    {
        hijos.Add(new Aranya_ElegirAtacar());
        hijos.Add(new Aranya_ElegirPrioridad());
    }

        public override bool run()
    {
        foreach (Task c in hijos)
        {
            if (c.run())
            {
                return true;
            }
        }

        return false;
    }
}



public class Aranya_ElegirPrioridad : Task
{
    public override void add_hijos()
    {
        hijos.Add(new Aranya_ElegirHuir());
        hijos.Add(new Aranya_EjecutarOrdenIA());
        hijos.Add(new Aranya_AvanzarBrasero());
    }

    public override bool run()
    {
        foreach (Task c in hijos)
        {
            Debug.Log("ARAÑA: Comprobando prioridad: " + c.GetType().Name);
            if (c.run())
            {
                Debug.Log("ARAÑA: Prioridad seleccionada: " + c.GetType().Name);
                return true;
            }
            Debug.Log("ARAÑA: No puede ejecutar: " + c.GetType().Name);
        }
        return false;
    }
}

public class Aranya_ElegirHuir : Task //Secuencia de huida.
{
    public override void add_hijos()
    {
        hijos.Add(new Aranya_ComprobarVidaBaja());
        hijos.Add(new Aranya_Huir());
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

public class Aranya_ComprobarVidaBaja : Task //Comprueba si su vida es igual o menor al 20% de su vida m�xima.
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

public class Aranya_Huir : Task
{
    // Posición del brasero al que quiere huir la araña.
    private readonly Vector2Int posicionBraseroEnemigo = new Vector2Int(30, 20);

    public override bool run()
    {
        Debug.Log("ARAÑA: ¡Ha decidido huir!");

        if (unidad == null)
            return false;

        if (unidad.Posicion == posicionBraseroEnemigo)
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
            posicionBraseroEnemigo,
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

        Debug.Log("ARAÑA: Huyendo hacia el brasero: " + destino);

        unidad.MoverA(destino);

        return true;
    }
}

public class Aranya_EjecutarOrdenIA : Task //Lee de la Blackboard de la IA General y, si existe, la ejecuta.
{
    public override bool run()
    {
        Task tarea_IA_general;
        Vector2Int pos_IA_general = new Vector2Int(-1,-1);

        if (Blackboard.TryLeerBlackboard("objetivo_individual", out pos_IA_general))
        {
            if (pos_IA_general != null)
            {
                Blackboard.BorrarBlackboard("objetivo_individual");
                Blackboard.EscribirBlackboard("objetivo_" + unidad.Id, true);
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


public class Aranya_AvanzarBrasero : Task
{
    private readonly Vector2Int posicionBrasero = new Vector2Int(0, 0);

    public override bool run()
    {
        Debug.Log("ARAÑA: Evaluando movimiento hacia el brasero.");

        if (unidad == null)
            return true;

        if (unidad.Posicion == posicionBrasero)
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
            return true;

        List<Vector2Int> camino = AStar.CalcularCamino(
            gridDatos,
            unidad.Posicion,
            posicionBrasero,
            unidad,
            CriterioTactico.EvitarEnemigos,
            controlador.influenceMapManager
        );

        if (camino == null || camino.Count < 2)
            return true;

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
            return true;

        unidad.MoverA(destino);

        return true;
    }

}

public class Aranya_Atacar : Task
{
    public Unidad unidad_atacada = null;
    public Fabrica fabrica_atacada = null;

    public override bool run()
    {
        if (unidad == null)
        {
            Debug.LogError("ARAÑA: No hay araña para atacar.");
            return false;
        }

        int ataque = unidad.ObtenerAtaque();

        // Si el objetivo es una unidad
        if (unidad_atacada != null)
        {
            Debug.Log("ARAÑA: Atacando unidad.");
            unidad_atacada.PerderVida(ataque);

            unidad_atacada = null;
            return true;
        }

        // Si el objetivo es una fábrica
        if (fabrica_atacada != null)
        {
            Debug.Log("ARAÑA: Atacando fábrica.");
            fabrica_atacada.PerderVida(ataque);

            fabrica_atacada = null;
            return true;
        }

        Debug.LogError("ARAÑA: No hay objetivo para atacar.");
        return false;
    }
}


public class Aranya_ComprobarEnemigosRango : Task
{
    private Aranya_Atacar nodoAtacar;

    public Aranya_ComprobarEnemigosRango(Aranya_Atacar nodoAtacar)
    {
        this.nodoAtacar = nodoAtacar;
    }

    public override bool run()
    {
        if (unidad == null)
            return false;

        int alcance = unidad.ObtenerAlcance();

        // 1. Buscar unidades enemigas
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
                    nodoAtacar.fabrica_atacada = null;

                    Debug.Log("ARAÑA: Unidad enemiga encontrada en rango.");
                    return true;
                }
            }
        }

        // 2. Buscar fábricas enemigas
        GridManager gridManager = UnityEngine.Object.FindObjectOfType<GridManager>();

        if (gridManager != null && gridManager.fabricas != null)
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
                    nodoAtacar.unidad_atacada = null;
                    nodoAtacar.fabrica_atacada = f;

                    Debug.Log("ARAÑA: Fábrica enemiga encontrada en rango.");
                    return true;
                }
            }
        }

        // 3. Buscar el brasero enemigo
        if (gridManager != null)
        {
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
                    nodoAtacar.unidad_atacada = null;
                    nodoAtacar.fabrica_atacada = braseroEnemigo.FabricaBrasero;

                    Debug.Log("ARAÑA: ¡Brasero enemigo encontrado en rango!");
                    return true;
                }
            }
        }

        return false;
    }
}


public class Aranya_ElegirAtacar : Task
{
    private Aranya_Atacar nodoAtacar;

    public override void add_hijos()
    {
        nodoAtacar = new Aranya_Atacar();
        var comprobarEnemigos = new Aranya_ComprobarEnemigosRango(nodoAtacar);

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