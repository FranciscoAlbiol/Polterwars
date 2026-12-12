using UnityEngine;
using System.Collections.Generic;


public class Vudu_Behaviour_Tree : Task // raiz
{
    public override void add_hijos()
    {
        // El orden IMPORTA: Se har� primero la de arriba, �ltimo la de abajo, etc.
        hijos.Add(new Vudu_ElegirAtacar());
        hijos.Add(new Vudu_ElegirPrioridad());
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

    // public override bool run() // Lo he cambiado a una secuencia -> Decide a d�nde desplazarse y luego comprueba si hay alguien a quien atacar (y le ataca)
    // {                          // Ya veremos si es mejor invertir el orden, igual s� lo es. Una secuencia sigue hasta que uno da false, si se a�aden m�s hijos pues sigue hasta que o se quede sin hijos o uno de false.
    //     foreach (Task c in hijos)
    //     {
    //         if (!c.run())
    //             return false;
    //     }

    //     return true;
    // }
}

public class Vudu_ElegirPrioridad : Task
{
    public override void add_hijos()
    {
        // El orden IMPORTA: de mayor a menor prioridad.
        hijos.Add(new Vudu_EjecutarOrdenIA());
        hijos.Add(new Vudu_AvanzarBrasero());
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
// EL MUÑECO DE VUDU NO HUYE
//------------------------------

//------------------------------
// CUMPLIR �RDENES DELA IA GENERAL
//------------------------------

public class Vudu_EjecutarOrdenIA : Task //Lee de la Blackboard de la IA General y, si existe, la ejecuta.
{
    public override bool run()
    {
        Task tarea_IA_general;
        Blackboard.TryLeerBlackboard("objetivo_Vudu", out tarea_IA_general);
        if (tarea_IA_general != null) return tarea_IA_general.run();
        return false;
    }
}

//------------------------------
// TAREAS A LAS QUE RESPONDE DESDE LA IA GENERAL (Lista de tareas que la Ia general puede pedirle)
//------------------------------



//------------------------------
// AVANZAR HACIA EL BRASERO
//------------------------------

public class Vudu_AvanzarBrasero : Task //Por ahora he puesto que el brasero sea 0,0 hasta que tengamos brasero.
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

        // RadioAccion radioAccion = Dijkstra.CalcularRadio(
        //     gridDatos,
        //     unidad.Posicion,
        //     unidad,
        //     unidad.PuntosMovimiento
        // );

        // if (radioAccion == null)
        //     return true;

        List<Vector2Int> camino = AStar.CalcularCamino(
            gridDatos,
            unidad.Posicion,
            posicionBrasero,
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

        Debug.Log("Tropa avanza hacia el brasero: " +
            caminoMovimiento[caminoMovimiento.Count - 1]);

        unidad.MoverA(caminoMovimiento);

        return true;

        //Est� todo puesto a true porque si este bicho devuelve false entonces nunca har� la comprobaci�n de ataque despu�s. Solo da false si unidad es null.
    }
}

//----------------------------------------------------------------------------------

//------------------------------
// ATAQUE
//------------------------------

//* Si tengo a alguien al lado, le ataco

public class Vudu_Atacar : Task
{
    public Unidad unidad_atacada = null;
    public Fabrica fabrica_atacada = null;

    public override bool run()
    {
        if (unidad == null)
            return false;

        int ataque_unidad = unidad.ObtenerAtaque();

        // Atacar unidad
        if (unidad_atacada != null)
        {
            unidad_atacada.PerderVida(ataque_unidad);

            // El Vudú recibe daño de vuelta si ataca a otro Vudú
            if (unidad_atacada.ObtenerTipo() == UnitType.Vudu)
                unidad.PerderVida(ataque_unidad);

            unidad_atacada = null;
            return true;
        }

        // Atacar fábrica o brasero
        if (fabrica_atacada != null)
        {
            fabrica_atacada.PerderVida(ataque_unidad);
            fabrica_atacada = null;
            return true;
        }

        return false;
    }
}

public class Vudu_ComprobarEnemigosRango : Task
{
    private Vudu_Atacar nodoAtacar;

    public Vudu_ComprobarEnemigosRango(Vudu_Atacar nodoAtacar)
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

public class Vudu_ElegirAtacar : Task
{
    private Vudu_Atacar nodoAtacar;

    public override void add_hijos()
    {
        nodoAtacar = new Vudu_Atacar();
        var comprobarEnemigos = new Vudu_ComprobarEnemigosRango(nodoAtacar);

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