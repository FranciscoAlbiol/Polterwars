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

public class NieblaManager : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;

    [Header("Configuración de Memoria IA")]
    [SerializeField] private float factorDecaimiento = 0.7f;
    [SerializeField] private float confianzaMinima = 0.1f;

    private Dictionary<Tile, EstadoNiebla> estadoNieblaIA;
    private Dictionary<Tile, RegistroEnemigoMemoria> memoriaEnemigosIA;
    private bool inicializado = false;

    public void InicializarNiebla()
    {
        if (inicializado) return;

        estadoNieblaIA = new Dictionary<Tile, EstadoNiebla>();
        memoriaEnemigosIA = new Dictionary<Tile, RegistroEnemigoMemoria>();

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
}