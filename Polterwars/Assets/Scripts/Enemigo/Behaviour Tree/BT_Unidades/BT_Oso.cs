using UnityEngine;
using System.Collections.Generic;


public class Oso_Behaviour_Tree : Task // raiz
{
     private Oso_ElegirAtacar nodoAtacar; //nuevo
    private Oso_ElegirPrioridad nodoPrioridad; //nuevo

      public override void add_hijos()
    {
        nodoAtacar = new Oso_ElegirAtacar();
        nodoPrioridad = new Oso_ElegirPrioridad();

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

public class Oso_ElegirPrioridad : Task
{
    public override void add_hijos()
    {
        // El orden IMPORTA: de mayor a menor prioridad.
        hijos.Add(new Oso_EjecutarOrdenIA());
        hijos.Add(new Oso_AvanzarBrasero());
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
// EL OSO NO HUYE
//------------------------------

//------------------------------
// CUMPLIR ÓRDENES DE LA IA GENERAL
//------------------------------

public class Oso_EjecutarOrdenIA : Task //Lee de la Blackboard de la IA General y, si existe, la ejecuta.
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
// AVANZAR HACIA EL BRASERO
//------------------------------

public class Oso_AvanzarBrasero : Task
{
    public override bool run()
    {
        if (unidad == null)
            return true;

        Vector2Int destinoObjetivo = Blackboard.brasero_jugador + Vector2Int.right;

        //Si ya está en el brasero, no se mueve y devuelve true; así el secuenciador no explota. Estar en el brasero directamente será imposible cuando lo creemos, pero por ahora sirve.
        if (unidad.Posicion == destinoObjetivo)
            return true;

        ControladorMovimiento controlador = unidad.controlador;
        GridDatos gridDatos = controlador.ObtenerDatosGrid();

        List<Vector2Int> camino = AStar.CalcularCamino(
            gridDatos,
            unidad.Posicion,
            destinoObjetivo,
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

        Debug.Log("Oso avanzando hacia el brasero: " +
            caminoMovimiento[caminoMovimiento.Count - 1]);

        unidad.MoverA(caminoMovimiento);

        return true;

        //Está todo puesto a true porque si este bicho devuelve false entonces nunca hará la comprobación de ataque después. Solo da false si unidad es null.
    }
}

//----------------------------------------------------------------------------------

//------------------------------
// ATAQUE
//------------------------------

//* Si tengo a alguien al lado, le ataco

public class Oso_Atacar : Task
{
    public Unidad unidad_atacada = null;
    public Fabrica fabrica_atacada = null;

    public override bool run()
    {
        if (unidad == null || unidad.haAtacado)
            return false;

        int ataque_unidad = unidad.ObtenerAtaque();

        // Atacar unidad
        if (unidad_atacada != null)
        {
            // Guardamos el tipo antes de aplicar el daño.
            bool esVudu = unidad_atacada.ObtenerTipo() == UnitType.Vudu;

            unidad_atacada.PerderVida(ataque_unidad);

            // Represalia contra los Vudús.
            if (esVudu && unidad != null)
                unidad.PerderVida(ataque_unidad);
        }

        // Atacar fábrica o brasero
        else if (fabrica_atacada != null)
        {
            fabrica_atacada.PerderVida(ataque_unidad);
        }
        else
        {
            return false;
        }

        unidad_atacada = null;
        fabrica_atacada = null;

        if (unidad != null)
            unidad.haAtacado = true;

        return true;
    }
}

public class Oso_ComprobarEnemigosRango : Task
{
    private Oso_Atacar nodoAtacar;

    public Oso_ComprobarEnemigosRango(Oso_Atacar nodoAtacar)
    {
        this.nodoAtacar = nodoAtacar;
    }

    public override bool run()
    {
        if (unidad == null)
            return false;

        // Limpiar objetivos anteriores.
        nodoAtacar.unidad_atacada = null;
        nodoAtacar.fabrica_atacada = null;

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
                    return true;
                }
            }
        }

        GridManager gridManager =
            UnityEngine.Object.FindObjectOfType<GridManager>();

        if (gridManager == null)
            return false;

        // 2. Buscar fábricas enemigas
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
                    nodoAtacar.unidad_atacada = null;
                    nodoAtacar.fabrica_atacada = f;
                    return true;
                }
            }
        }

        // 3. Buscar el brasero enemigo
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
                return true;
            }
        }

        return false;
    }
}

public class Oso_ElegirAtacar : Task
{
    private Oso_Atacar nodoAtacar;

    public override void add_hijos()
    {
        nodoAtacar = new Oso_Atacar();
        var comprobarEnemigos = new Oso_ComprobarEnemigosRango(nodoAtacar);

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