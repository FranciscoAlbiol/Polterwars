using System.Collections.Generic;
using UnityEngine;

public static class AStar
{

    private const float PESO_TERRENO = 1f;//Luego se podran personalizar para cada unidad
    private const float PESO_TACTICO = 4f;//Luego se podran personalizar para cada unidad
    public static List<Vector2Int> CalcularCamino(
        GridDatos grid,
        Vector2Int origen,
        Vector2Int destino,
        Unidad unidad,
        CriterioTactico criterio,//nuevo
        InfluenceMapManager influenceMap)//nuevo
    {
        List<Vector2Int> pendientes = new List<Vector2Int>();
        List<Vector2Int> visitados = new List<Vector2Int>();

        Dictionary<Vector2Int, float> costes = new Dictionary<Vector2Int, float>();
        Dictionary<Vector2Int, Vector2Int> padres = new Dictionary<Vector2Int, Vector2Int>();

        NodoGrid nodoDestino = grid.ObtenerNodo(destino);

        if (nodoDestino == null ||
            CostesPM.ObtenerCoste(unidad.ObtenerDatos(), nodoDestino.Terreno) < 0 ||
            nodoDestino.Ocupado)
        {
            return new List<Vector2Int>();
        }

        costes[origen] = 0;
        pendientes.Add(origen);

        while (pendientes.Count > 0)
        {
            Vector2Int actual = pendientes[0];

            foreach (Vector2Int posicion in pendientes)
            {
                float valorActual = costes[actual] + CalcularHeuristica(actual, destino);
                float valorNuevo = costes[posicion] + CalcularHeuristica(posicion, destino);

                if (valorNuevo < valorActual)
                {
                    actual = posicion;
                }
            }

            pendientes.Remove(actual);

            if (actual == destino)
            {
                return ReconstruirCamino(padres, origen, destino);
            }

            visitados.Add(actual);

            List<NodoGrid> vecinos = grid.ObtenerVecinos(actual);

            foreach (NodoGrid vecino in vecinos)
            {
                Vector2Int posicionVecina = vecino.Posicion;

                int costeMovimiento = CostesPM.ObtenerCoste(
                    unidad.ObtenerDatos(),
                    vecino.Terreno
                );

                if (vecino.Ocupado)
                    costeMovimiento = -1;

                if (costeMovimiento >= 0 &&
                    !visitados.Contains(posicionVecina))
                {
                    
                    //coste tactico
                    float costeTactico = 0f;

                    if (criterio != CriterioTactico.Ninguno)
                    {
                        Tile tile = grid.ObtenerTile(posicionVecina);

                        costeTactico = TacticalPathfinding.CalcularCosteTactico(
                            tile,
                            unidad,
                            criterio,
                            influenceMap
                        );
                    }

                    float costeTerreno = costeMovimiento / 3f; //normalizar terreno

                    float costeCasilla =
                        PESO_TERRENO * costeTerreno +
                        PESO_TACTICO * costeTactico; //multiplicar por pesos

                    float nuevoCoste = costes[actual] + costeCasilla;
                    //coste tactico

                    if (!costes.ContainsKey(posicionVecina) ||
                        nuevoCoste < costes[posicionVecina])
                    {
                        costes[posicionVecina] = nuevoCoste;
                        padres[posicionVecina] = actual;

                        if (!pendientes.Contains(posicionVecina))
                        {
                            pendientes.Add(posicionVecina);
                        }
                    }
                }
            }
        }

        return new List<Vector2Int>();
    }

    private static float CalcularHeuristica(
    Vector2Int actual,
    Vector2Int destino)
    {
        return (
            Mathf.Abs(actual.x - destino.x) +
            Mathf.Abs(actual.y - destino.y)
        ) / 3f; //para que no sobrestime el coste total porque lo hemos normalizado
    }

    private static List<Vector2Int> ReconstruirCamino(
        Dictionary<Vector2Int, Vector2Int> padres,
        Vector2Int origen,
        Vector2Int destino)
    {
        List<Vector2Int> camino = new List<Vector2Int>();

        Vector2Int actual = destino;

        camino.Add(actual);

        while (actual != origen)
        {
            actual = padres[actual];
            camino.Add(actual);
        }

        camino.Reverse();

        return camino;
    }
}