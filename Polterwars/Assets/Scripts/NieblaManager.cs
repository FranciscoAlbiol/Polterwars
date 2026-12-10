using UnityEngine;
using System.Collections.Generic;

public enum EstadoNiebla
{
    Inexplorado, // U: Nunca vista por la IA
    Memoria,     // M: Vista en turnos anteriores
    Visible      // V: En rango de visión de alguna unidad de la IA ahora mismo
}

[System.Serializable]
public class RegistroEnemigoMemoria
{
    public Vector2Int posicion;
    public float fuerza;
    public float confianza;
    public int turnosAntiguedad;
}

[System.Serializable]
public class RegistroRefineriaMemoria
{
    public Vector2Int posicion;
    public TurnType owner;
    public Tipos_Material material;
}



public class NieblaManager : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;

    [Header("Configuración de Memoria IA")]
    [SerializeField] private float factorDecaimiento = 0.7f;
    [SerializeField] private float confianzaMinima = 0.1f;

    private Dictionary<Tile, EstadoNiebla> estadoNieblaIA;
    private Dictionary<Tile, RegistroEnemigoMemoria> memoriaEnemigosIA; //Es lo que la IA sabe de mis unidades
    private Dictionary<Tile, Vector2Int> memoriaFabricasIA; //Es lo que la IA sabe de mis fabricas
    private Dictionary<Tile, RegistroRefineriaMemoria> memoriaRefineriasIA; // Lo que la IA sabe de las refinerías
    private bool inicializado = false;

    public void InicializarNiebla()
    {
        if (inicializado) return;

        estadoNieblaIA = new Dictionary<Tile, EstadoNiebla>();
        memoriaEnemigosIA = new Dictionary<Tile, RegistroEnemigoMemoria>();
        memoriaFabricasIA = new Dictionary<Tile, Vector2Int>();
        memoriaRefineriasIA = new Dictionary<Tile, RegistroRefineriaMemoria>();


        foreach (Tile tile in gridManager.GetAllTiles())
        {
            estadoNieblaIA[tile] = EstadoNiebla.Inexplorado;
        }

        inicializado = true;
    }

    public void ActualizarNieblaYMemoria(Dictionary<Tile, float> visibilidadInstantaneaIA)
    {
        if (!inicializado) InicializarNiebla();

        foreach (Tile tile in gridManager.GetAllTiles())
        {
            bool esVisibleAhora = visibilidadInstantaneaIA.ContainsKey(tile) && visibilidadInstantaneaIA[tile] > 0f;

            if (esVisibleAhora)
            {
                estadoNieblaIA[tile] = EstadoNiebla.Visible;

                if (memoriaEnemigosIA.ContainsKey(tile))
                {
                    memoriaEnemigosIA.Remove(tile);
                }
            }
            else if (estadoNieblaIA[tile] == EstadoNiebla.Visible)//pasa a memoria si ya no es visible
            {
                estadoNieblaIA[tile] = EstadoNiebla.Memoria;
            }
        }

        // Registrar unidades del jugador que estén en casillas actualmente Visibles
        if (GameManager.gameManager != null && GameManager.gameManager.lista_unidades_jugador != null)
        {
            foreach (Tile tile in gridManager.GetAllTiles())
            {
                if (estadoNieblaIA[tile] != EstadoNiebla.Visible) continue;

                Vector2Int posTile = new Vector2Int(
                    Mathf.RoundToInt(tile.transform.position.x),
                    Mathf.RoundToInt(tile.transform.position.y)
                );

                foreach (Unidad enemigo in GameManager.gameManager.lista_unidades_jugador)
                {
                    if (enemigo != null && enemigo.Posicion == posTile)
                    {
                        memoriaEnemigosIA[tile] = new RegistroEnemigoMemoria
                        {
                            posicion = posTile,
                            fuerza = enemigo.ObtenerDatos().alcance,
                            confianza = 1.0f,
                            turnosAntiguedad = 0
                        };
                        Debug.Log($"[NieblaManager] Recuerdo guardado en {posTile} con fuerza {enemigo.ObtenerDatos().alcance}");
                    }
                }
            }
        }

        if (gridManager.fabricas != null)
        {
            foreach (Tile tile in gridManager.GetAllTiles())
            {
                if (estadoNieblaIA[tile] != EstadoNiebla.Visible) continue;

                Vector2Int posTile = new Vector2Int(
                    Mathf.RoundToInt(tile.transform.position.x),
                    Mathf.RoundToInt(tile.transform.position.y)
                );

                bool hayFabricaJugador = false;
                foreach (Fabrica fab in gridManager.fabricas)
                {
                    if (fab == null || fab.owner != TurnType.Player) continue;

                    Vector2Int posFab = new Vector2Int(
                        Mathf.RoundToInt(fab.transform.position.x),
                        Mathf.RoundToInt(fab.transform.position.y)
                    );

                    if (posFab == posTile)
                    {
                        memoriaFabricasIA[tile] = posTile;
                        hayFabricaJugador = true;
                        break;
                    }
                }

                // Si la IA mira la casilla y ya no hay fábrica del jugador, se elimina del recuerdo
                if (!hayFabricaJugador && memoriaFabricasIA.ContainsKey(tile))
                {
                    memoriaFabricasIA.Remove(tile);
                }
            }
        }

        if (gridManager.refinerias != null)
        {
            foreach (Tile tile in gridManager.GetAllTiles())
            {
                if (estadoNieblaIA[tile] != EstadoNiebla.Visible) continue;

                Vector2Int posTile = new Vector2Int(
                    Mathf.RoundToInt(tile.transform.position.x),
                    Mathf.RoundToInt(tile.transform.position.y)
                );

                bool hayRefineria = false;
                foreach (Refineria refi in gridManager.refinerias)
                {
                    if (refi == null) continue;
                    Vector2Int posRefi = new Vector2Int(
                        Mathf.RoundToInt(refi.transform.position.x),
                        Mathf.RoundToInt(refi.transform.position.y)
                    );

                    if (posRefi == posTile)
                    {
                        memoriaRefineriasIA[tile] = new RegistroRefineriaMemoria
                        {
                            posicion = posTile,
                            owner = refi.owner,
                            material = refi.material
                        };
                        hayRefineria = true;
                        break;
                    }
                }

                if (!hayRefineria && memoriaRefineriasIA.ContainsKey(tile))
                {
                    memoriaRefineriasIA.Remove(tile);
                }
            }
        }
    }

    public void AvanzarTurnoMemoria()
    {
        if (!inicializado) return;

        List<Tile> registrosParaBorrar = new List<Tile>();

        foreach (KeyValuePair<Tile, RegistroEnemigoMemoria> entrada in memoriaEnemigosIA)
        {
            Tile tile = entrada.Key;
            RegistroEnemigoMemoria registro = entrada.Value;

            if (estadoNieblaIA[tile] == EstadoNiebla.Memoria)
            {
                registro.confianza *= factorDecaimiento;
                registro.turnosAntiguedad++;

                if (registro.confianza < confianzaMinima)
                {
                    registrosParaBorrar.Add(tile);
                }
            }
        }

        foreach (Tile tile in registrosParaBorrar)
        {
            memoriaEnemigosIA.Remove(tile);
        }
    }

    public EstadoNiebla ObtenerEstadoNiebla(Tile tile)
    {
        if (tile == null || estadoNieblaIA == null || !estadoNieblaIA.ContainsKey(tile))
            return EstadoNiebla.Inexplorado;

        return estadoNieblaIA[tile];
    }

    public IEnumerable<RegistroEnemigoMemoria> ObtenerContactosPercibidos()
    {
        if (memoriaEnemigosIA == null)
            return new List<RegistroEnemigoMemoria>();

        return memoriaEnemigosIA.Values;
    }

    public float ObtenerConfianzaEnemigo(Tile tile)
    {
        if (tile != null && memoriaEnemigosIA != null && memoriaEnemigosIA.TryGetValue(tile, out RegistroEnemigoMemoria registro))
            return registro.confianza;

        return 0f;
    }

    public IEnumerable<Vector2Int> ObtenerFabricasPercibidas()
    {
        if (memoriaFabricasIA == null)
            return new List<Vector2Int>();

        return memoriaFabricasIA.Values;
    }

    public IEnumerable<RegistroRefineriaMemoria> ObtenerRefineriasPercibidas()
    {
        if (memoriaRefineriasIA == null)
            return new List<RegistroRefineriaMemoria>();

        return memoriaRefineriasIA.Values;
    }
}