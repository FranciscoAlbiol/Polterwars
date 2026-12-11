using UnityEngine;
using System.Collections.Generic;


public class Explorador_Behaviour_Tree : Task // raiz
{
    public override void add_hijos()
    {
        // El orden IMPORTA: Se hará primero la de arriba, último la de abajo, etc.
        hijos.Add(new Explorador_ElegirPrioridad());
        hijos.Add(new Explorador_AvanzarNiebla());
    hijos.Add(new Explorador_ElegirAtacar());
    }

    public override bool run() // Lo he cambiado a una secuencia -> Decide a dónde desplazarse y luego comprueba si hay alguien a quien atacar (y le ataca)
    {                          // Ya veremos si es mejor invertir el orden, igual sí lo es. Una secuencia sigue hasta que uno da false, si se añaden más hijos pues sigue hasta que o se quede sin hijos o uno de false.
        foreach (Task c in hijos)
        {
            if (!c.run())
                return false;
        }

        return true;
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

public class Explorador_Huir : Task //...Huye.
{
    public override bool run()
    {
        // Esta parte me va a dar pesadillas. Pero aún no. Aún no.

        return false;
    }
}

//------------------------------
// CUMPLIR ÓRDENES DELA IA GENERAL
//------------------------------

public class Explorador_EjecutarOrdenIA : Task //Lee de la Blackboard de la IA General y, si existe, la ejecuta.
{
    public override bool run()
    {
        Task tarea_IA_general;
        Blackboard.TryLeerBlackboard("objetivo_explorador", out tarea_IA_general);
        if (tarea_IA_general != null) return tarea_IA_general.run();
        return false;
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
    private readonly Vector2Int posicionBrasero = new Vector2Int(0, 0);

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
            objetivoExploracion,
            unidad,
            CriterioTactico.EvitarEnemigos,
            controlador.influenceMapManager
        );

        if (camino == null || camino.Count < 2)
            return true;

        Vector2Int destino = unidad.Posicion;

        foreach (Vector2Int casilla in camino)
        {
            if (casilla == unidad.Posicion)
                continue;

            if (!radioAccion.EsAlcanzable(casilla))
                break;

            destino = casilla;
        }

        if (destino == unidad.Posicion)
            return true;

        Debug.Log("Explorador avanza hacia zona con niebla: " + destino + " (Objetivo: " + objetivoExploracion + ")");

        unidad.MoverA(destino);

        return true;

        //Está todo puesto a true porque si este bicho devuelve false entonces nunca hará la comprobación de ataque después. Solo da false si unidad es null.
    }

    private Vector2Int BuscarCasillaNieblaMasCercana(Vector2Int origen)
    {
        NieblaManager nieblaManager = Object.FindFirstObjectByType<NieblaManager>();
        GridManager gridManager = Object.FindFirstObjectByType<GridManager>();

        if (nieblaManager == null || gridManager == null)
            return posicionBrasero;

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
        return posicionBrasero;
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
        if (unidad_atacada.ObtenerTipo() == UnitType.Vudu && unidad.owner == TurnType.Player && unidad_atacada.owner != TurnType.Player)
        {
            unidad.PerderVida(ataque_unidad);
        }

        unidad_atacada = null;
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