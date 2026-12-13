
using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class InfluenceMapManager : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private NieblaManager nieblaManager;
    public bool usarNieblaEnMapa = true;
    public bool mostrarMapaUnidades = true;
    public bool mostrarMapaFabricas = false;
    public bool mostrarMapaRecursos = false;

    private const int MAX_INFLUENCE_DISTANCE = 4;
    [Header("Topes fijos de normalización")]
    [SerializeField] private float maxUnitInfluenceRef = 5f;
    [SerializeField] private float maxFactoryInfluenceRef = 4f;
    [SerializeField] private float maxNeutralRefineryRef = 5f;
    [SerializeField] private float maxOwnedRefineryRef = 2f;

    // Mapas de influencia de seguridad
    private Dictionary<Tile, float> playerInfluence;
    private Dictionary<Tile, float> aiInfluence;

    // Mapas de influencia normalizada
    private Dictionary<Tile, float> playerInfluenceNormalized;
    private Dictionary<Tile, float> aiInfluenceNormalized;

    // Mapas de diferencia y tensión normalizadas
    private Dictionary<Tile, float> influenceDifferenceNormalized;
    private Dictionary<Tile, float> influenceTensionNormalized;

    // Mapas de influencia de visibilidad
    private Dictionary<Tile, float> playerVisibility;
    private Dictionary<Tile, float> aiVisibility;

    // Mapa de influencia de brasero
    private Dictionary<Tile, float> playerBrasero;
    private Dictionary<Tile, float> AIBrasero;
    // Mapas de influencia de fábricas
    private Dictionary<Tile, float> playerFactoryInfluence;
    private Dictionary<Tile, float> aiFactoryInfluence;

    // Mapas de influencia de refinerías / recursos
    private Dictionary<Tile, float> neutralResourceInfluence; // Sin dueño (TurnType.None)
    private Dictionary<Tile, float> playerRefineryInfluence;  // Tomadas por Player
    private Dictionary<Tile, float> aiRefineryInfluence;      // Tomadas por AI

    private List<Unidad> units;
    private float minSecurity;
    private float maxSecurity;
    

    private void Start()
    {
    }

    private void OnEnable()
    {
        Refineria.AlTomarRefineria += AlTomarRefineria;
    }

    private void OnDisable()
    {
        Refineria.AlTomarRefineria -= AlTomarRefineria;
    }

    private void AlTomarRefineria(Refineria refineria)
    {
        RecalculateInfluenceMap();
    }

    public void RecalculateInfluenceMap()
    {
        playerInfluence = new Dictionary<Tile, float>();
        aiInfluence = new Dictionary<Tile, float>();

        playerInfluenceNormalized = new Dictionary<Tile, float>();
        aiInfluenceNormalized = new Dictionary<Tile, float>();

        influenceDifferenceNormalized = new Dictionary<Tile, float>();
        influenceTensionNormalized = new Dictionary<Tile, float>();

        playerVisibility = new Dictionary<Tile, float>();
        aiVisibility = new Dictionary<Tile, float>();
        playerFactoryInfluence = new Dictionary<Tile, float>();
        aiFactoryInfluence = new Dictionary<Tile, float>();
        neutralResourceInfluence = new Dictionary<Tile, float>();
        playerRefineryInfluence = new Dictionary<Tile, float>();
        aiRefineryInfluence = new Dictionary<Tile, float>();

        playerBrasero = new Dictionary<Tile, float>();
        AIBrasero = new Dictionary<Tile, float>();

        List<Tile> tiles = gridManager.GetAllTiles();

       

        // Inicializar los mapas de influencia.
        foreach (Tile tile in tiles)
        {
            playerInfluence[tile] = 0f;
            aiInfluence[tile] = 0f;

            playerVisibility[tile] = 0f;
            aiVisibility[tile] = 0f;

            playerBrasero[tile] = 0f;
            AIBrasero[tile] = 0f;

            playerFactoryInfluence[tile] = 0f;
            aiFactoryInfluence[tile] = 0f;

            neutralResourceInfluence[tile] = 0f;
            playerRefineryInfluence[tile] = 0f;
            aiRefineryInfluence[tile] = 0f;
        }
        
        AplicarVisibilidadBasePermanente(tiles);
        // Obtener las unidades actuales
        units = new List<Unidad>(
            FindObjectsByType<Unidad>(
            FindObjectsSortMode.None
            )
        );
        Debug.Log("UNIDADES ENCONTRADAS: " + units.Count);

        // Calcular la influencia de cada unidad
        //foreach (Unidad unit in units)
        //{
        //    ApplyUnitInfluence(unit, tiles);
        //    ApplyUnitVisibility(unit, tiles);
        //}

        // 1. Calcular primero la visibilidad de todas las unidades
        foreach (Unidad unit in units)
        {
            ApplyUnitVisibility(unit, tiles);
        }

        if (gridManager.fabricas != null)
        {
            foreach (Fabrica fab in gridManager.fabricas)
            {
                if (fab != null)
                {
                    ApplyFactoryVisibility(fab, tiles);
                }
            }
        }

        if (gridManager.refinerias != null)
        {
            foreach (Refineria refi in gridManager.refinerias)
            {
                if (refi != null && refi.owner != TurnType.None)
                {
                    ApplyRefineryVisibility(refi, tiles);
                }
            }
        }

        // 2. Actualizar NieblaManager con lo que ve la IA ahora mismo
        if (nieblaManager != null)
        {
            nieblaManager.ActualizarNieblaYMemoria(aiVisibility, playerVisibility);
        }

        // 3. Calcular la influencia propia de la IA (unidades reales de la IA)
        foreach (Unidad unit in units)
        {
            if (unit.owner == TurnType.AI)
            {
                ApplyInfluenceFromSource(unit.Posicion, unit.ObtenerDatos().alcance, aiInfluence, tiles);
            }
        }

        // 4. Aqui es donde playerInfluence pasa a ser solo lo que ve la IA
        if (nieblaManager != null && usarNieblaEnMapa)
        {
            foreach (RegistroEnemigoMemoria contacto in nieblaManager.ObtenerContactosPercibidos())
            {
                ApplyInfluenceFromSource(contacto.posicion, contacto.fuerza * contacto.confianza, playerInfluence, tiles);
            }
        }
        else
        {
            foreach (Unidad unit in units)
            {
                if (unit.owner == TurnType.Player)
                {
                    ApplyInfluenceFromSource(unit.Posicion, unit.ObtenerDatos().alcance, playerInfluence, tiles);
                }
            }
        }

        float fuerzaFabrica = 4f;

        // 5. Calcular la influencia propia de la IA (fábricas reales de la IA)
        if (gridManager.fabricas != null)
        {
            foreach (Fabrica fab in gridManager.fabricas)
            {
                if (fab != null && fab.owner == TurnType.AI)
                {
                    Vector2Int pos = new Vector2Int(
                        Mathf.RoundToInt(fab.transform.position.x),
                        Mathf.RoundToInt(fab.transform.position.y)
                    );
                    ApplyInfluenceFromSource(pos, fuerzaFabrica, aiFactoryInfluence, tiles);
                }
            }
        }

        // 6. Calcular la influencia de fábricas del Jugador (percibidas por niebla o reales)
        if (nieblaManager != null && usarNieblaEnMapa)
        {
            foreach (Vector2Int posFabrica in nieblaManager.ObtenerFabricasPercibidas())
            {
                ApplyInfluenceFromSource(posFabrica, fuerzaFabrica, playerFactoryInfluence, tiles);
            }
        }
        else if (gridManager.fabricas != null)
        {
            foreach (Fabrica fab in gridManager.fabricas)
            {
                if (fab != null && fab.owner == TurnType.Player)
                {
                    Vector2Int pos = new Vector2Int(
                        Mathf.RoundToInt(fab.transform.position.x),
                        Mathf.RoundToInt(fab.transform.position.y)
                    );
                    ApplyInfluenceFromSource(pos, fuerzaFabrica, playerFactoryInfluence, tiles);
                }
            }
        }

        float fuerzaRefineriaLibre = 5f;
        float fuerzaRefineriaConquistada = 2f;

        if (nieblaManager != null && usarNieblaEnMapa)
        {
            foreach (RegistroRefineriaMemoria refi in nieblaManager.ObtenerRefineriasPercibidas())
            {
                if (refi.owner == TurnType.None)
                    ApplyInfluenceFromSource(refi.posicion, fuerzaRefineriaLibre, neutralResourceInfluence, tiles);
                else if (refi.owner == TurnType.Player)
                    ApplyInfluenceFromSource(refi.posicion, fuerzaRefineriaConquistada, playerRefineryInfluence, tiles);
                else if (refi.owner == TurnType.AI)
                    ApplyInfluenceFromSource(refi.posicion, fuerzaRefineriaConquistada, aiRefineryInfluence, tiles);
            }
        }
        else if (gridManager.refinerias != null)
        {
            foreach (Refineria refi in gridManager.refinerias)
            {
                if (refi == null) continue;
                Vector2Int pos = new Vector2Int(
                    Mathf.RoundToInt(refi.transform.position.x),
                    Mathf.RoundToInt(refi.transform.position.y)
                );

                if (refi.owner == TurnType.None)
                    ApplyInfluenceFromSource(pos, fuerzaRefineriaLibre, neutralResourceInfluence, tiles);
                else if (refi.owner == TurnType.Player)
                    ApplyInfluenceFromSource(pos, fuerzaRefineriaConquistada, playerRefineryInfluence, tiles);
                else if (refi.owner == TurnType.AI)
                    ApplyInfluenceFromSource(pos, fuerzaRefineriaConquistada, aiRefineryInfluence, tiles);
            }
        }

        CalculateSecurityLimits();
        //MostrarResultadosVisibilidad();

        CalculateNormalizedInfluenceMaps();
        CalculateBraseroInfluenceMaps(tiles);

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

    private void ApplyInfluenceFromSource(
        Vector2Int sourcePosition,
        float force,
        Dictionary<Tile, float> targetMap,
        List<Tile> tiles)
    {
        foreach (Tile tile in tiles)
        {
            Vector2Int tilePosition = new Vector2Int(
                Mathf.RoundToInt(tile.transform.position.x),
                Mathf.RoundToInt(tile.transform.position.y)
            );

            // Distancia de Manhattan
            int distance =
                Mathf.Abs(sourcePosition.x - tilePosition.x) +
                Mathf.Abs(sourcePosition.y - tilePosition.y);

            // Fórmula de influencia
            if (distance < MAX_INFLUENCE_DISTANCE)
            {
                float influence = force *
                    (1f - (float)distance / MAX_INFLUENCE_DISTANCE);

                targetMap[tile] += influence;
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

    private void ApplyFactoryVisibility(Fabrica fab, List<Tile> tiles)
    {
        Vector2Int fabPosition = new Vector2Int(
            Mathf.RoundToInt(fab.transform.position.x),
            Mathf.RoundToInt(fab.transform.position.y)
        );
        int visibility = 3; 

        foreach (Tile tile in tiles)
        {
            Vector2Int tilePosition = new Vector2Int(
                Mathf.RoundToInt(tile.transform.position.x),
                Mathf.RoundToInt(tile.transform.position.y)
            );

            int distance =
                Mathf.Abs(fabPosition.x - tilePosition.x) +
                Mathf.Abs(fabPosition.y - tilePosition.y);

            if (distance <= visibility)
            {
                if (fab.owner == TurnType.Player)
                    playerVisibility[tile] = 100f;
                else if (fab.owner == TurnType.AI)
                    aiVisibility[tile] = 100f;
            }
        }
    }

    private void ApplyRefineryVisibility(Refineria refi, List<Tile> tiles)
    {
        Vector2Int refiPosition = new Vector2Int(
            Mathf.RoundToInt(refi.transform.position.x),
            Mathf.RoundToInt(refi.transform.position.y)
        );
        int visibility = 2;

        foreach (Tile tile in tiles)
        {
            Vector2Int tilePosition = new Vector2Int(
                Mathf.RoundToInt(tile.transform.position.x),
                Mathf.RoundToInt(tile.transform.position.y)
            );

            int distance =
                Mathf.Abs(refiPosition.x - tilePosition.x) +
                Mathf.Abs(refiPosition.y - tilePosition.y);

            if (distance <= visibility)
            {
                if (refi.owner == TurnType.Player)
                    playerVisibility[tile] = 100f;
                else if (refi.owner == TurnType.AI)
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

    public float GetPlayerInfluenceNormalized(Tile tile)
    {
        if (tile == null || !playerInfluenceNormalized.ContainsKey(tile))
            return 0f;

        return playerInfluenceNormalized[tile];
    }

    public float GetAIInfluenceNormalized(Tile tile)
    {
        if (tile == null || !aiInfluenceNormalized.ContainsKey(tile))
            return 0f;

        return aiInfluenceNormalized[tile];
    }

    public float GetInfluenceDifferenceNormalized(Tile tile)
    {
        if (tile == null || !influenceDifferenceNormalized.ContainsKey(tile))
            return 0.5f;

        return influenceDifferenceNormalized[tile];
    }

    public float GetInfluenceTensionNormalized(Tile tile)
    {
        if (tile == null || !influenceTensionNormalized.ContainsKey(tile))
            return 0f;

        return influenceTensionNormalized[tile];
    }

    public float GetPlayerFactoryInfluence(Tile tile)
    {
        if (tile == null || playerFactoryInfluence == null || !playerFactoryInfluence.ContainsKey(tile))
            return 0f;
        return playerFactoryInfluence[tile];
    }

    public float GetAIFactoryInfluence(Tile tile)
    {
        if (tile == null || aiFactoryInfluence == null || !aiFactoryInfluence.ContainsKey(tile))
            return 0f;
        return aiFactoryInfluence[tile];
    }

    public float GetNeutralResourceInfluence(Tile tile)
    {
        if (tile == null || neutralResourceInfluence == null || !neutralResourceInfluence.ContainsKey(tile))
            return 0f;
        return neutralResourceInfluence[tile];
    }

    public float GetPlayerRefineryInfluence(Tile tile)
    {
        if (tile == null || playerRefineryInfluence == null || !playerRefineryInfluence.ContainsKey(tile))
            return 0f;
        return playerRefineryInfluence[tile];
    }

    public float GetAIRefineryInfluence(Tile tile)
    {
        if (tile == null || aiRefineryInfluence == null || !aiRefineryInfluence.ContainsKey(tile))
            return 0f;
        return aiRefineryInfluence[tile];
    }

    public float GetPlayerFactoryInfluenceNormalized(Tile tile)
    {
        return Mathf.InverseLerp(0f, maxFactoryInfluenceRef, GetPlayerFactoryInfluence(tile));
    }

    public float GetAIFactoryInfluenceNormalized(Tile tile)
    {
        return Mathf.InverseLerp(0f, maxFactoryInfluenceRef, GetAIFactoryInfluence(tile));
    }

    public float GetNeutralResourceInfluenceNormalized(Tile tile)
    {
        return Mathf.InverseLerp(0f, maxNeutralRefineryRef, GetNeutralResourceInfluence(tile));
    }

    public float GetPlayerRefineryInfluenceNormalized(Tile tile)
    {
        return Mathf.InverseLerp(0f, maxOwnedRefineryRef, GetPlayerRefineryInfluence(tile));
    }

    public float GetAIRefineryInfluenceNormalized(Tile tile)
    {
        return Mathf.InverseLerp(0f, maxOwnedRefineryRef, GetAIRefineryInfluence(tile));
    }

    private void VisualizarMapa()
    {
        foreach (Tile tile in gridManager.GetAllTiles())
        {
            float player = 0f;
            float ai = 0f;

            if (mostrarMapaUnidades)
            {
                player += playerInfluence[tile];
                ai += aiInfluence[tile];
            }

            if (mostrarMapaFabricas)
            {
                player += playerFactoryInfluence[tile];
                ai += aiFactoryInfluence[tile];
            }

            if (mostrarMapaRecursos)
            {
                player += playerRefineryInfluence[tile];
                ai += aiRefineryInfluence[tile];
            }

            bool hasPlayer = player > 0;
            bool hasAI = ai > 0;

            // Intensidad de influencia
            float playerIntensity = Mathf.Clamp01(player / 5f);
            float aiIntensity = Mathf.Clamp01(ai / 5f);

            // Colores base
            Color playerLight = new Color(0.55f, 0.75f, 1f, 0.7f);
            Color playerDark = new Color(0.05f, 0.25f, 0.8f, 0.7f);

            Color aiLight = new Color(1f, 0.65f, 0.65f, 0.7f);
            Color aiDark = new Color(0.8f, 0.05f, 0.05f, 0.7f);

            Color purple = new Color(0.55f, 0.15f, 0.75f, 0.7f);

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

            float neutral = mostrarMapaRecursos ? neutralResourceInfluence[tile] : 0f;
            if (neutral > 0f && !hasPlayer && !hasAI)
            {
                float neutralIntensity = Mathf.Clamp01(neutral / 5f);
                Color yellowLight = new Color(1f, 0.95f, 0.55f, 0.7f);
                Color yellowDark = new Color(0.95f, 0.7f, 0.05f, 0.7f);
                tile.SetPlayerInfluenceColor(Color.Lerp(yellowLight, yellowDark, neutralIntensity));
                hasPlayer = true;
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


    private void CalculateNormalizedInfluenceMaps()
    {
        Dictionary<Tile, float> differenceMap = new Dictionary<Tile, float>();
        Dictionary<Tile, float> tensionMap = new Dictionary<Tile, float>();

        foreach (Tile tile in gridManager.GetAllTiles())
        {
            float player = playerInfluence[tile];
            float ai = aiInfluence[tile];

            // Diferencia: IA (propia) menos Jugador (enemiga) -> (A - E)
            differenceMap[tile] = ai - player;

            // Tensión: suma de ambas influencias
            tensionMap[tile] = ai + player;
        }

        // 1. Unidades individuales
        NormalizeMap(playerInfluence, playerInfluenceNormalized, 0f, maxUnitInfluenceRef);
        NormalizeMap(aiInfluence, aiInfluenceNormalized, 0f, maxUnitInfluenceRef);

        // 2. Peligro (A - E) 
        NormalizeMap(
            differenceMap,
            influenceDifferenceNormalized,
            maxUnitInfluenceRef,
            -maxUnitInfluenceRef
        );

        // 3. Tensión
        NormalizeMap(tensionMap, influenceTensionNormalized, 0f, maxUnitInfluenceRef * 2f);
    }


    private void NormalizeMap(
    Dictionary<Tile, float> original,
    Dictionary<Tile, float> normalized,
    float zeroPointValue,
    float onePointValue)
    {
        if (original.Count == 0)
            return;

        foreach (KeyValuePair<Tile, float> entry in original)
        {
            normalized[entry.Key] = Mathf.InverseLerp(zeroPointValue, onePointValue, entry.Value);
        }
    }


    //-----------------------------
    //     BRASERO
    //-----------------------------
    private void CalculateBraseroInfluenceMaps(List<Tile> tiles)
    {
        Brasero[] braseros = FindObjectsByType<Brasero>(FindObjectsSortMode.None);

        foreach (Brasero brasero in braseros)
        {
            if (brasero == null) continue;

            Vector2Int pos = new Vector2Int(
                Mathf.RoundToInt(brasero.transform.position.x),
                Mathf.RoundToInt(brasero.transform.position.y)
            );

            if (brasero.equipo == TurnType.Player)
            {
                ApplyBraseroInfluenceFromSource(pos, 100f, playerBrasero, tiles, MAX_INFLUENCE_DISTANCE);
            }
            else if (brasero.equipo == TurnType.AI)
            {
                ApplyBraseroInfluenceFromSource(pos, 100f, AIBrasero, tiles, MAX_INFLUENCE_DISTANCE);
            }
        }
    }

    private void ApplyBraseroInfluenceFromSource(
        Vector2Int sourcePosition,
        float maxValue,
        Dictionary<Tile, float> targetMap,
        List<Tile> tiles,
        int maxDistance)
    {
        foreach (Tile tile in tiles)
        {
            Vector2Int tilePosition = new Vector2Int(
                Mathf.RoundToInt(tile.transform.position.x),
                Mathf.RoundToInt(tile.transform.position.y)
            );

            int distance =
                Mathf.Abs(sourcePosition.x - tilePosition.x) +
                Mathf.Abs(sourcePosition.y - tilePosition.y);

            if (distance <= maxDistance)
            {
                float value = maxValue * (1f - (float)distance / maxDistance);
                targetMap[tile] = Mathf.Max(targetMap[tile], value);
            }
        }

    }

    public float GetPlayerBraseroValue(Tile tile)
    {
        if (tile == null || playerBrasero == null || !playerBrasero.ContainsKey(tile))
            return 0f;

        return playerBrasero[tile];
    }

    public float GetAIBraseroValue(Tile tile)
    {
        if (tile == null || AIBrasero == null || !AIBrasero.ContainsKey(tile))
            return 0f;

        return AIBrasero[tile];
    }

    // Mqxima cercania de alguna unidad de la IA al brasero del jugador (0 a 100)
    public float GetMaxAIProximityToPlayerBrasero()
    {
        if (units == null || playerBrasero == null) return 0f;

        float maxProximity = 0f;
        foreach (Unidad u in units)
        {
            if (u == null || u.owner != TurnType.AI) continue;

            Tile tile = gridManager.GetTile(u.Posicion); // Ajusta al método real de tu GridManager
            maxProximity = Mathf.Max(maxProximity, GetPlayerBraseroValue(tile));
        }
        return maxProximity;
    }

    // Maxima cercania de unidades enemigas al brasero de la IA (0 a 100)
    public float GetMaxEnemyProximityToAIBrasero()
    {
        if (AIBrasero == null) return 0f;

        float maxThreat = 0f;

        if (nieblaManager != null && usarNieblaEnMapa)
        {
            foreach (RegistroEnemigoMemoria contacto in nieblaManager.ObtenerContactosPercibidos())
            {
                Tile tile = gridManager.GetTile(contacto.posicion); // Ajusta si usa Vector2Int/Vector3
                maxThreat = Mathf.Max(maxThreat, GetAIBraseroValue(tile) * contacto.confianza);
            }
        }
        else if (units != null)
        {
            foreach (Unidad u in units)
            {
                if (u == null || u.owner != TurnType.Player) continue;

                Tile tile = gridManager.GetTile(u.Posicion);
                maxThreat = Mathf.Max(maxThreat, GetAIBraseroValue(tile));
            }
        }

        return maxThreat;
    }

    //Franja de visibilidad base
    private void AplicarVisibilidadBasePermanente(List<Tile> allTiles)
    {
        int minY = int.MaxValue, maxY = int.MinValue;

        foreach (Tile t in allTiles)
        {
            int y = Mathf.RoundToInt(t.transform.position.y);
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }

        int alturaCuarto = Mathf.RoundToInt((maxY - minY + 1) * 0.25f);

        foreach (Tile t in allTiles)
        {
            int y = Mathf.RoundToInt(t.transform.position.y);

            // Cuarto inferior para el Jugador (ajusta si el Jugador empieza arriba)
            if (y < minY + alturaCuarto)
                playerVisibility[t] = 100f;

            // Cuarto superior para la IA (ajusta si la IA empieza abajo)
            if (y > maxY - alturaCuarto)
                aiVisibility[t] = 100f;
        }
    }




}
