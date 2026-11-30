using UnityEngine;
using System.Collections.Generic;


public class Bailarina_Behaviour_Tree : Task //raiz
{
    public override void add_hijos()
    { //El orden IMPORTA: Añadir de mas a menos prioritario / más condiciones a menos condiciones
        hijos.Add(new Bailarina_ElegirMoverse());
        hijos.Add(new Bailarina_ElegirAtacar());
        
    }

    public override bool run()
    { //esto es un SELECTOR -> si tuviera mas hijos, seguiria probando hasta encontrar uno que pueda hacer (o hasta que se quede sin)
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
// MOVIMIENTO DE LA BAILARINA
//-----------------------------

public class Bailarina_Movimiento : Task
{
    public override bool run()
    {
        /*Vector2Int random_ass_pos = new Vector2Int(7, 3);
        unidad.MoverA(random_ass_pos);*/

        RadioAccion radioAccion = CalcularDikstra();

        Vector2Int destino = ObtenerCasillaMasAbajo(radioAccion, unidad.Posicion);
        EjecutarMovimiento(destino, radioAccion);


        return true;
    }

    private RadioAccion CalcularDikstra()
    {
        ControladorMovimiento controlador = unidad.controlador;
        GridDatos gridDatos = controlador.ObtenerDatosGrid();

        RadioAccion radioActual = Dijkstra.CalcularRadio(
            gridDatos,
            unidad.Posicion,
            unidad,
            unidad.PuntosMovimiento
        );

        return radioActual;
    }

    private Vector2Int ObtenerCasillaMasAbajo(RadioAccion radio, Vector2Int posicionActual)
    {
        Vector2Int mejorCasilla = default;
        bool found = false;
        int menorY = int.MaxValue;
        int menorCosteEnEseY = int.MaxValue;

        foreach (var par in radio.Costes)
        {
            Vector2Int pos = par.Key;
            int coste = par.Value;

            if (pos == posicionActual || coste <= 0)
                continue;


            if (!found || pos.y < menorY || (pos.y == menorY && coste < menorCosteEnEseY))
            {
                found = true;
                menorY = pos.y;
                menorCosteEnEseY = coste;
                mejorCasilla = pos;
            }
        }

        return mejorCasilla;
    }

    private bool EjecutarMovimiento(Vector2Int destino, RadioAccion radioActual)
    {
        Debug.Log("Destino: " + destino);
        ControladorMovimiento controlador = unidad.controlador;
        GridDatos gridDatos = controlador.ObtenerDatosGrid();

        if (!radioActual.EsAlcanzable(destino))
            return false;

        List<Vector2Int> camino = AStar.CalcularCamino(
            gridDatos,
            unidad.Posicion,
            destino,
            unidad
        );

        if (camino == null || camino.Count - 1 <= 0)
            return false;

        unidad.MoverA(destino);
        bool puedeTomar = gridDatos.Puede_Tomar_Refineria(destino, TurnType.AI);

        return true;
    }

}

public class Bailarina_ElegirMoverse : Task
{
    public override void add_hijos()
    {
        hijos.Add(new Peon_Movimiento());
    }

    public override bool run()
    { //esto es un SELECTOR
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
// ATAQUE DE LA BAILARINA
//-----------------------------

//* Si tengo a alguien al lado, le ataco

public class Bailarina_Atacar : Task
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

public class Bailarina_ComprobarEnemigosRango : Task
{
    private Bailarina_Atacar nodoAtacar;

    public Bailarina_ComprobarEnemigosRango(Bailarina_Atacar nodoAtacar)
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

        HashSet<Vector2Int> casillasEnRango = ObtenerRango(gridDatos, unidad.Posicion);

        if (casillasEnRango.Count == 0)
            return false;

        // Buscamos si alguna unidad del jugador está en alguna de esas 8 casillas
        foreach (Unidad u in GameManager.gameManager.lista_unidades_jugador)
        {
            if (u != null && casillasEnRango.Contains(u.Posicion))
            {
                SetUnidadAtacada(u);
                return true;
            }
        }

        return false; // no habia unidades en rango
    }


    private HashSet<Vector2Int> ObtenerRango(GridDatos gridDatos, Vector2Int origen)
    {
        HashSet<Vector2Int> casillasValidas = new HashSet<Vector2Int>();

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            { // Saltamos la casilla (0, 0) porque es donde está el propio enemigo
               
                if (x == 0 && y == 0)
                    continue;

                Vector2Int pos = origen + new Vector2Int(x, y);

                // Ajusta "EsPosicionValida" al método que uses en tu GridDatos
                if (gridDatos.EsPosicionValida(pos))
                {
                    casillasValidas.Add(pos);
                }
            }
        }

        return casillasValidas;
    }

    private void SetUnidadAtacada(Unidad u)
    {
        if (nodoAtacar != null)
        {
            nodoAtacar.unidad_atacada = u;
        }
    }
}

public class Bailarina_ElegirAtacar : Task
{
    private Peon_Atacar nodoAtacar;

    public override void add_hijos()
    {
        nodoAtacar = new Bailarina_Atacar();
        var comprobarEnemigos = new Bailarina_ComprobarEnemigosRango(nodoAtacar);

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