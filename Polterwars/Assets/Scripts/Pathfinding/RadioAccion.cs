
using System.Collections.Generic;
using UnityEngine;

public class RadioAccion
{
    public Dictionary<Vector2Int, int> Costes { get; private set; }
    public Dictionary<Vector2Int, Vector2Int> Padres { get; private set; }
    public RadioAccion()
    {
        Costes = new Dictionary<Vector2Int, int>();
        Padres = new Dictionary<Vector2Int, Vector2Int>();
    }

    public void AnadirCasilla(Vector2Int posicion, int coste)
    {
        Costes[posicion] = coste;
    }

    public void RegistrarPadre(Vector2Int hijo, Vector2Int padre)
    {
        Padres[hijo] = padre;
    }

    public bool EsAlcanzable(Vector2Int posicion)
    {
        return Costes.ContainsKey(posicion);
    }

    public int ObtenerCoste(Vector2Int posicion)
    {
        if (Costes.ContainsKey(posicion))
            return Costes[posicion];

        return -1;
    }

    public List<Vector2Int> ObtenerCamino(Vector2Int origen, Vector2Int destino)
    {
        List<Vector2Int> camino = new List<Vector2Int>();

        if (!EsAlcanzable(destino))
            return camino;

        Vector2Int actual = destino;
        camino.Add(actual);

        while (actual != origen && Padres.ContainsKey(actual))
        {
            actual = Padres[actual];
            camino.Add(actual);
        }

        camino.Reverse();
        return camino;
    }

}
