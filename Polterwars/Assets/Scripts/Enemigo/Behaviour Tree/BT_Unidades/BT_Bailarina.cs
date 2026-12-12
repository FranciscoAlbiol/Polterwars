using UnityEngine;
using System.Collections.Generic;


public class Bailarina_Behaviour_Tree : Task //raiz
{
    public override void add_hijos()
    {
        // El orden IMPORTA: Se har� primero la de arriba, �ltimo la de abajo, etc.
        hijos.Add(new Bailarina_ElegirAtacar());
        hijos.Add(new Bailarina_ElegirPrioridad());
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

public class Bailarina_ElegirPrioridad : Task
{
    public override void add_hijos()
    {
        // El orden IMPORTA: de mayor a menor prioridad.
        hijos.Add(new Bailarina_ElegirHuir());
        hijos.Add(new Bailarina_EjecutarOrdenIA());
        hijos.Add(new Bailarina_AvanzarBrasero());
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

public class Bailarina_ElegirHuir : Task //Secuencia de huida.
{
    public override void add_hijos()
    {
        hijos.Add(new Bailarina_ComprobarVidaBaja());
        hijos.Add(new Bailarina_Huir());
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

public class Bailarina_ComprobarVidaBaja : Task //Comprueba si su vida es igual o menor al 20% de su vida m�xima.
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

public class Bailarina_Huir : Task //...Huye.
{
    // Posición del brasero al que quiere huir.
    private readonly Vector2Int posicionBraseroEnemigo = new Vector2Int(30, 20); //coordenadas provisionales

    public override bool run()
    {

        if (unidad == null)
            return false;

        if (unidad.Posicion == posicionBraseroEnemigo)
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
        //     return false;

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

        Debug.Log("Bailarina: Huyendo hacia el brasero: " +
            caminoMovimiento[caminoMovimiento.Count - 1]);

        unidad.MoverA(caminoMovimiento);

        return true;
    }
}


//------------------------------
// CUMPLIR �RDENES DELA IA GENERAL
//------------------------------

public class Bailarina_EjecutarOrdenIA : Task //Lee de la Blackboard de la IA General y, si existe, la ejecuta.
{
    public override bool run()
    {
        Task tarea_IA_general;
        Blackboard.TryLeerBlackboard("objetivo_bailarina", out tarea_IA_general);
        if (tarea_IA_general != null) return tarea_IA_general.run();
        return false;
    }
}

//------------------------------
// AVANZAR HACIA EL BRASERO
//------------------------------

public class Bailarina_AvanzarBrasero : Task //Por ahora he puesto que el brasero sea 0,0 hasta que tengamos brasero.
{
    private readonly Vector2Int posicionBrasero = new Vector2Int(0, 0);

    public override bool run()
    {
        if (unidad == null)
            return true;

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

        Debug.Log("Bailarina avanzando hacia el brasero: " +
            caminoMovimiento[caminoMovimiento.Count - 1]);

        unidad.MoverA(caminoMovimiento);

        return true;

        //Est� todo puesto a true porque si este bicho devuelve false entonces nunca har� la comprobaci�n de ataque despu�s. Solo da false si unidad es null.
    }
}



public class Bailarina_Atacar : Task
{
    public Unidad unidad_atacada = null;
    public Fabrica fabrica_atacada = null;

    public override bool run()
    {
        Debug.Log("Bailarina: ¡Estoy atacando!");

        if (unidad == null)
            return false;

        int ataque_unidad = unidad.ObtenerAtaque();

        if (unidad_atacada != null)
        {
            Debug.Log(unidad_atacada.ObtenerDatos().tipo);

            bool esVudu = unidad_atacada.ObtenerTipo() == UnitType.Vudu;

            unidad_atacada.PerderVida(ataque_unidad);

            // Conservamos la represalia contra los Vudús.
            if (esVudu && unidad != null)
                unidad.PerderVida(ataque_unidad);
        }
        else if (fabrica_atacada != null)
        {
            Debug.Log("Bailarina: Atacando una fábrica.");
            fabrica_atacada.PerderVida(ataque_unidad);
        }
        else
        {
            Debug.LogError("No hay ningún objetivo para atacar.");
            return false;
        }

        unidad_atacada = null;
        fabrica_atacada = null;

        return true;
    }
}

public class Bailarina_ComprobarEnemigosRango : Task
{
    private Bailarina_Atacar nodoAtacar;

    public Bailarina_ComprobarEnemigosRango(Bailarina_Atacar nodoAtacar)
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

                if (EstaEnRango(u.Posicion, unidad.Posicion, alcance))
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

                if (EstaEnRango(f.posicion, unidad.Posicion, alcance))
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
            if (EstaEnRango(braseroEnemigo.posicion, unidad.Posicion, alcance))
            {
                nodoAtacar.fabrica_atacada = braseroEnemigo.FabricaBrasero;
                return true;
            }
        }

        return false;
    }

    // Conservamos el rango cuadrado original de la bailarina.
    private bool EstaEnRango(Vector2Int objetivo, Vector2Int origen, int alcance)
    {
        int distanciaX = Mathf.Abs(objetivo.x - origen.x);
        int distanciaY = Mathf.Abs(objetivo.y - origen.y);

        return (distanciaX <= alcance &&
                distanciaY <= alcance &&
                (distanciaX != 0 || distanciaY != 0));
    }
}

public class Bailarina_ElegirAtacar : Task
{
    private Bailarina_Atacar nodoAtacar;

    public override void add_hijos()
    {
        nodoAtacar = new Bailarina_Atacar();
        var comprobarEnemigos = new Bailarina_ComprobarEnemigosRango(nodoAtacar);

        hijos.Add(comprobarEnemigos);
        hijos.Add(nodoAtacar);
    }

    public override bool run() // SECUENCIA
    {
        foreach (Task c in hijos)
        {
            c.unidad = this.unidad;
            if (!c.run())
                return false;
        }

        return true;
    }
}