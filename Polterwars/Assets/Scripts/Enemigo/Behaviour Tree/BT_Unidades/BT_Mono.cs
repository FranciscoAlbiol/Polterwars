using UnityEngine;
using System.Collections.Generic;


public class MonoC_Behaviour_Tree : Task //raiz
{
    public override void add_hijos()
    { //El orden IMPORTA: Añadir de mas a menos prioritario / más condiciones a menos condiciones
        hijos.Add(new MonoC_ElegirAtacar());
        hijos.Add(new MonoC_ElegirMoverse());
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
// MOVIMIENTO DEL MONO
//-----------------------------

public class MonoC_Movimiento : Task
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

public class MonoC_ElegirMoverse : Task
{
    public override void add_hijos()
    {
        hijos.Add(new MonoC_Movimiento());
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
// ATAQUE DEL MONO
//-----------------------------

//* Si tengo a alguien al lado, le ataco

public class MonoC_Atacar : Task   //literalmente atacar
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


        foreach (Unidad u in GameManager.gameManager.lista_unidades_jugador) // Esto es encontrar enemigo en el radio de ataque
        {
            if (u != null && radio_ataque.EsAlcanzable(u.Posicion))
            {
                u.PerderVida(ataque_unidad);
            }
        }
        unidad_atacada = null;
        return true;
    }
}

public class MonoC_ComprobarEnemigosRango : Task
{
    private MonoC_Atacar nodoAtacar;

    public MonoC_ComprobarEnemigosRango(MonoC_Atacar nodoAtacar)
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

        /*RadioAccion radio_ataque = Dijkstra.CalcularRadio(
            gridDatos,
            unidad.Posicion,
            unidad,
            alcance_atacante
        );*/


        HashSet<Vector2Int> casillasEnRango = ObtenerRango(gridDatos, unidad.Posicion, alcance_atacante);

        if (casillasEnRango.Count == 0)
            return false;

       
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

    private HashSet<Vector2Int> ObtenerRango(GridDatos gridDatos, Vector2Int origen, int alcance)
    {
        HashSet<Vector2Int> casillasValidas = new HashSet<Vector2Int>();

        Vector2Int[] direcciones = {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
        };

        foreach (Vector2Int dir in direcciones)
        {
            Vector2Int perpendicular = new Vector2Int(dir.y, -dir.x);

            for (int distancia = 1; distancia <= alcance; distancia++)
            {
                int amplitud = distancia - 1;
                Vector2Int centroFila = origen + (dir * distancia);

                for (int lado = -amplitud; lado <= amplitud; lado++)
                {
                    Vector2Int pos = centroFila + (perpendicular * lado);

                    // IMPORTANTE: Cambia "EsPosicionValida" por el método real de tu clase GridDatos
                    // (por ejemplo: gridDatos.DentroDeLimites(pos) o gridDatos.ObtenerCelda(pos) != null)
                    if (gridDatos.EsPosicionValida(pos))
                    {
                        casillasValidas.Add(pos);
                    }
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

public class MonoC_ElegirAtacar : Task
{
    private MonoC_Atacar nodoAtacar;

    public override void add_hijos()
    {
        nodoAtacar = new MonoC_Atacar();
        var comprobarEnemigos = new MonoC_ComprobarEnemigosRango(nodoAtacar);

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