
using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class InfluenceMapManager : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;

    private const int MAX_INFLUENCE_DISTANCE = 4;

    // Mapas de influencia de seguridad
    private Dictionary<Tile, float> playerInfluence;
    private Dictionary<Tile, float> aiInfluence;

    // Mapas de influencia de visibilidad
    private Dictionary<Tile, float> playerVisibility;
    private Dictionary<Tile, float> aiVisibility;

    private List<Unidad> units;
    private float minSecurity;
    private float maxSecurity;

    private void Start()
    {
    }

    public void RecalculateInfluenceMap()
    {
        playerInfluence = new Dictionary<Tile, float>();
        aiInfluence = new Dictionary<Tile, float>();
        playerVisibility = new Dictionary<Tile, float>();
        aiVisibility = new Dictionary<Tile, float>();

        List<Tile> tiles = gridManager.GetAllTiles();

        // Inicializar los mapas de influencia.
        foreach (Tile tile in tiles)
        {
            playerInfluence[tile] = 0f;
            aiInfluence[tile] = 0f;

            playerVisibility[tile] = 0f;
            aiVisibility[tile] = 0f;
        }

        // Obtener las unidades actuales
        units = new List<Unidad>(
            FindObjectsByType<Unidad>(
            FindObjectsSortMode.None
            )
        );
        Debug.Log("UNIDADES ENCONTRADAS: " + units.Count);

        // Calcular la influencia de cada unidad
        foreach (Unidad unit in units)
        {
            ApplyUnitInfluence(unit, tiles);
            ApplyUnitVisibility(unit, tiles);
        }

        CalculateSecurityLimits();
        //MostrarResultadosVisibilidad();
        VisualizarMapa();
    }

    private void ApplyUnitInfluence(Unidad unit, List<Tile> tiles)
    {
        Vector2Int unitPosition = unit.Posicion;

        float force = unit.ObtenerDatos().alcance; //Usa el alcance como potencia / fuerza

        Debug.Log("Unidad: " + unit.name);
        Debug.Log("Equipo: " + unit.owner);
        Debug.Log("Posición: " + unitPosition);
        Debug.Log("Alcance / fuerza: " + force);

        foreach (Tile tile in tiles)
        {
            Vector2Int tilePosition = new Vector2Int(
                Mathf.RoundToInt(tile.transform.position.x),
                Mathf.RoundToInt(tile.transform.position.y)
            );

            // Distancia de Manhattan
            int distance =
                Mathf.Abs(unitPosition.x - tilePosition.x) +
                Mathf.Abs(unitPosition.y - tilePosition.y);

            // Fórmula de influencia
            float influence = 0f;

            if (distance < MAX_INFLUENCE_DISTANCE)
            {
                influence = force *
                    (1f - (float)distance / MAX_INFLUENCE_DISTANCE);
            }

            // Acumular influencia según el equipo
            if (unit.owner == TurnType.Player)
            {
                playerInfluence[tile] += influence;
            }
            else if (unit.owner == TurnType.AI)
            {
                aiInfluence[tile] += influence;
            }
        }
    }

    private void ApplyUnitVisibility(Unidad unit, List<Tile> tiles)
    {
        Vector2Int unitPosition = unit.Posicion;
        int visibility = unit.ObtenerDatos().visibilidad; //Usa la visibilidad como potencia / fuerza

        foreach (Tile tile in tiles)
        {
            Vector2Int tilePosition = new Vector2Int(
                Mathf.RoundToInt(tile.transform.position.x),
                Mathf.RoundToInt(tile.transform.position.y)
            );

            int distance =
                Mathf.Abs(unitPosition.x - tilePosition.x) +
                Mathf.Abs(unitPosition.y - tilePosition.y);

            // Comprobar si la casilla está dentro del alcance visual
            if (distance <= visibility)
            {
                if (unit.owner == TurnType.Player)
                    playerVisibility[tile] = 100f;

                else if (unit.owner == TurnType.AI)
                    aiVisibility[tile] = 100f;
            }
        }
    }

    private void CalculateSecurityLimits()
    {
        minSecurity = float.MaxValue;
        maxSecurity = 0f;

        foreach (Tile tile in gridManager.GetAllTiles())
        {
            float security = Mathf.Abs(
                playerInfluence[tile] - aiInfluence[tile]
            );

            if (security > 0)
            {
                minSecurity = Mathf.Min(minSecurity, security);
                maxSecurity = Mathf.Max(maxSecurity, security);
            }
        }
    }

    public float GetSecurity(Tile tile)
    {
        float security = playerInfluence[tile] - aiInfluence[tile];

        // Si no existe diferencia, devuelve 0
        if (Mathf.Approximately(security, 0f))
            return 0f;

        // Si todos los valores son iguales, devuelve el extremo
        if (Mathf.Approximately(minSecurity, maxSecurity))
            return Mathf.Sign(security) * 100f;

        // Interpolación lineal entre 1 y 100
        float normalized = Mathf.InverseLerp(
            minSecurity,
            maxSecurity,
            Mathf.Abs(security)
        );

        float interpolated = Mathf.Lerp(1f, 100f, normalized);
        return Mathf.Sign(security) * interpolated;
    }

    public float GetPlayerVisibility(Tile tile)
    {
        return playerVisibility[tile];
    }

    public float GetAIVisibility(Tile tile)
    {
        return aiVisibility[tile];
    }

    public float GetPlayerInfluence(Tile tile)
    {
        if (tile == null || !playerInfluence.ContainsKey(tile))
            return 0f;

        return playerInfluence[tile];
    }

    public float GetAIInfluence(Tile tile)
    {
        if (tile == null || !aiInfluence.ContainsKey(tile))
            return 0f;

        return aiInfluence[tile];
    }

    private void VisualizarMapa()
    {
        foreach (Tile tile in gridManager.GetAllTiles())
        {
            float player = playerInfluence[tile];
            float ai = aiInfluence[tile];

            bool hasPlayer = player > 0;
            bool hasAI = ai > 0;

            // Intensidad de influencia
            float playerIntensity = Mathf.Clamp01(player / 5f);
            float aiIntensity = Mathf.Clamp01(ai / 5f);

            // Colores base
            Color playerLight = new Color(0.55f, 0.75f, 1f, 1f);
            Color playerDark = new Color(0.05f, 0.25f, 0.8f, 1f);

            Color aiLight = new Color(1f, 0.65f, 0.65f, 1f);
            Color aiDark = new Color(0.8f, 0.05f, 0.05f, 1f);

            Color purple = new Color(0.55f, 0.15f, 0.75f, 1f);

            // Interpolar tonos según intensidad
            Color playerColor = Color.Lerp(playerLight, playerDark, playerIntensity);
            Color aiColor = Color.Lerp(aiLight, aiDark, aiIntensity);

            // Aplicar colores
            tile.SetPlayerInfluenceColor(playerColor);
            tile.SetAIInfluenceColor(aiColor);

            // Si ambos equipos tienen influencia, mostrar morado
            if (hasPlayer && hasAI)
            {
                tile.SetPlayerInfluenceColor(purple);
                tile.SetAIInfluenceColor(Color.clear);
            }

            tile.SetPlayerInfluence(hasPlayer);
            tile.SetAIInfluence(hasAI);
        }
    }


    public void SuscribirUnidades()
    {
        Unidad[] unidades = FindObjectsByType<Unidad>(FindObjectsSortMode.None);

        foreach (Unidad unidad in unidades)
        {
            unidad.AlMoverse -= AlMoverseUnidad;
            unidad.AlMoverse += AlMoverseUnidad;
        }
    }

    public void SuscribirUnidad(Unidad unidad) //unidad nueva
    {
        if (unidad == null) return;

        unidad.AlMoverse -= AlMoverseUnidad;
        unidad.AlMoverse += AlMoverseUnidad;
    }

    private void AlMoverseUnidad(Unidad unidad)
    {
        RecalculateInfluenceMap();
    }

    public void ActualizarMapaTrasEliminarUnidad()
    {
        StartCoroutine(RecalcularSiguienteFrame());
    }

    private IEnumerator RecalcularSiguienteFrame()
    {
        yield return null;

        RecalculateInfluenceMap();
    }

    //DEBUG VISIBILIDAD
    private void MostrarResultadosVisibilidad()
    {
        Debug.Log("========== MAPA DE VISIBILIDAD ==========");

        foreach (Tile tile in gridManager.GetAllTiles())
        {
            Debug.Log(
                "Casilla: " + tile.transform.position +
                " | Jugador: " + GetPlayerVisibility(tile) +
                " | IA: " + GetAIVisibility(tile)
            );
        }

        Debug.Log("=========================================");
    }
}
