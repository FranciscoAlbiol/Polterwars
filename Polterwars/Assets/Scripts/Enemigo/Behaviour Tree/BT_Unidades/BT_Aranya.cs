using UnityEngine;
using System.Collections.Generic;


public class Aranya_Behaviour_Tree : Task
{
    public override void add_hijos()
    {
        hijos.Add(new Aranya_ElegirPrioridad());
    }

    public override bool run()
    {
        foreach (Task c in hijos)
        {
            Debug.Log("ARAÑA: Ejecutando " + c.GetType().Name);

            if (!c.run())
            {
                Debug.Log("ARAÑA: El nodo ha fallado: " + c.GetType().Name);
                return false;
            }
        }

        Debug.Log("ARAÑA: Ha terminado de ejecutar su árbol.");
        return true;
    }
}



public class Aranya_ElegirPrioridad : Task
{
    public override void add_hijos()
    {
        hijos.Add(new Generic_ElegirHuir());
        hijos.Add(new Generic_EjecutarOrdenIA());
        hijos.Add(new Aranya_ElegirAtacar());
        hijos.Add(new Aranya_AvanzarBrasero());
    }

    public override bool run()
    {
        foreach (Task c in hijos)
        {
            Debug.Log("ARAÑA: Probando " + c.GetType().Name);

            if (c.run())
            {
                Debug.Log("ARAÑA: Prioridad seleccionada: " + c.GetType().Name);
                return true;
            }

            Debug.Log("ARAÑA: No ha podido ejecutar " + c.GetType().Name);
        }

        Debug.Log("ARAÑA: No ha encontrado ninguna prioridad válida.");
        return false;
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
            CriterioTactico.PreferirAlfombra,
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

        Debug.Log("Araña avanza hacia el brasero priorizando alfombras: " + destino);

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