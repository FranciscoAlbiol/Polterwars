using UnityEngine;
using System.Collections.Generic;


public class Peon_Behaviour_Tree : Task // raiz
{
    public override void add_hijos()
    {
        // El orden IMPORTA: Se har� primero la de arriba, �ltimo la de abajo, etc.
        hijos.Add(new Peon_ElegirPrioridad());
        hijos.Add(new Peon_ElegirAtacar());
    }

    public override bool run() // Lo he cambiado a una secuencia -> Decide a d�nde desplazarse y luego comprueba si hay alguien a quien atacar (y le ataca)
    {                          // Ya veremos si es mejor invertir el orden, igual s� lo es. Una secuencia sigue hasta que uno da false, si se a�aden m�s hijos pues sigue hasta que o se quede sin hijos o uno de false.
        foreach (Task c in hijos)
        {
            if (!c.run())
                return false;
        }

        return true;
    }
}

public class Peon_ElegirPrioridad : Task
{
    public override void add_hijos()
    {
        // El orden IMPORTA: de mayor a menor prioridad.
        hijos.Add(new Peon_ElegirHuir());
        hijos.Add(new Peon_EjecutarOrdenIA());
        hijos.Add(new Peon_AvanzarBrasero());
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

public class Peon_ElegirHuir : Task //Secuencia de huida.
{
    public override void add_hijos()
    {
        hijos.Add(new Peon_ComprobarVidaBaja());
        hijos.Add(new Peon_Huir());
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

public class Peon_ComprobarVidaBaja : Task //Comprueba si su vida es igual o menor al 20% de su vida m�xima.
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

public class Peon_Huir : Task
{
    // Posición del brasero al que quiere huir el peón.
    private readonly Vector2Int posicionBraseroEnemigo = new Vector2Int(30, 20);

    public override bool run()
    {
        Debug.Log("PEÓN: ¡Ha decidido huir!");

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

        Debug.Log("PEÓN: Huyendo hacia el brasero: " + destino);

        unidad.MoverA(destino);

        return true;
    }
}

//------------------------------
// CUMPLIR �RDENES DELA IA GENERAL
//------------------------------

public class Peon_EjecutarOrdenIA : Task //Lee de la Blackboard de la IA General y, si existe, la ejecuta.
{
    public override bool run()
    {
        Task tarea_IA_general;
        Vector2Int pos_IA_general;

        Blackboard.TryLeerBlackboard("orden_individual", out pos_IA_general);
        if (pos_IA_general != null)
        {
            Blackboard.BorrarBlackboard("orden_individual");
            Blackboard.EscribirBlackboard("orden_" + unidad.Id, true);
            return GoTo(pos_IA_general);
        }

        Blackboard.TryLeerBlackboard("objetivo_peon", out tarea_IA_general); //IMPORTANTE: Sustituir "generic" en "objetivo_generic" por el nombre de la tropa que esteis programando. Commo en el nombre del fichero pero todo en minúsculas.
        if (tarea_IA_general != null) return tarea_IA_general.run();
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

public class Peon_AvanzarBrasero : Task //Por ahora he puesto que el brasero sea 0,0 hasta que tengamos brasero.
{
    private readonly Vector2Int posicionBrasero = new Vector2Int(0, 0);

    public override bool run()
    {
        if (unidad == null)
            return true;

        //Si ya est� en el brasero, no se mueve y devuelve true; as� el secuenciador no explota. Estar en el brasero directamente ser� imposible cuando lo creemos, pero por ahora sirve.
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

        Debug.Log("Tropa avanza hacia el brasero: " + destino);

        unidad.MoverA(destino);

        return true;

        //Est� todo puesto a true porque si este bicho devuelve false entonces nunca har� la comprobaci�n de ataque despu�s. Solo da false si unidad es null.
    }
}

//----------------------------------------------------------------------------------

//------------------------------
// ATAQUE
//------------------------------

//* Si tengo a alguien al lado, le ataco

public class Peon_Atacar : Task
{
    public Unidad unidad_atacada = null;

    public override bool run()
    {
        if (unidad == null || unidad_atacada == null)
        {
            Debug.LogError("No hay unidad para atacar");
            return false;
        }

        Debug.Log(unidad_atacada.ObtenerDatos().tipo);
        int ataque_unidad = unidad.ObtenerAtaque();
        unidad_atacada.PerderVida(ataque_unidad);
        if (unidad_atacada.ObtenerTipo() == UnitType.Vudu) unidad.PerderVida(ataque_unidad);

        unidad_atacada = null;
        return true;
    }
}

public class Peon_ComprobarEnemigosRango : Task
{
    private Peon_Atacar nodoAtacar;

    public Peon_ComprobarEnemigosRango(Peon_Atacar nodoAtacar)
    {
        this.nodoAtacar = nodoAtacar;
    }

    public override bool run()
    {
        if (unidad == null || GameManager.gameManager == null || GameManager.gameManager.lista_unidades_jugador == null)
            return false;

        int alcance_atacante = unidad.ObtenerAlcance();
        ControladorMovimiento controlador = unidad.controlador;
        GridDatos gridDatos = controlador.ObtenerDatosGrid();

        RadioAccion radio_ataque = Dijkstra.CalcularRadio(
            gridDatos,
            unidad.Posicion,
            unidad,
            alcance_atacante
        );

        if (radio_ataque == null)
            return false;

        foreach (Unidad u in GameManager.gameManager.lista_unidades_jugador)
        {
            if (u != null && radio_ataque.EsAlcanzable(u.Posicion))
            {
                SetUnidadAtacada(u);
                return true;
            }
        }

        return false; // no habia unidades en rango
    }

    private void SetUnidadAtacada(Unidad u)
    {
        if (nodoAtacar != null)
        {
            nodoAtacar.unidad_atacada = u;
        }
    }
}

public class Peon_ElegirAtacar : Task
{
    private Peon_Atacar nodoAtacar;

    public override void add_hijos()
    {
        nodoAtacar = new Peon_Atacar();
        var comprobarEnemigos = new Peon_ComprobarEnemigosRango(nodoAtacar);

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