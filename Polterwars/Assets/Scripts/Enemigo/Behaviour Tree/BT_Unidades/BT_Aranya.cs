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

        foreach (Vector2Int casilla in camino)
        {
            if (casilla == unidad.Posicion)
                continue;

            if (!radioAccion.EsAlcanzable(casilla))
                break;

            destino = casilla;
        }

        if (destino == unidad.Posicion)
            return false;

        Debug.Log("ARAÑA: Huyendo hacia el brasero: " + destino);

        unidad.MoverA(destino);

        return true;
    }
}

public class Aranya_EjecutarOrdenIA : Task //Devuelve false hasta que tengamos ia general.
{
    public override bool run()
    {
        return false; //grillos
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

        unidad.MoverA(destino);

        return true;
    }

}

public class Aranya_Atacar : Task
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

public class Aranya_ComprobarEnemigosRango : Task
{
    private Aranya_Atacar nodoAtacar;

    public Aranya_ComprobarEnemigosRango(Aranya_Atacar nodoAtacar)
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