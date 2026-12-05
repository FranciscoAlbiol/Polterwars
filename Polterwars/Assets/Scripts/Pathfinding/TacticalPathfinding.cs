public enum CriterioTactico
{
    Ninguno,
    EvitarEnemigos,
    BuscarAliados,
    ValorarAmbos,
    PreferirAlfombra //araña
}

public static class TacticalPathfinding
{
    public static float CalcularCosteTactico(
    Tile tile,
    Unidad unidad,
    CriterioTactico criterio,
    InfluenceMapManager influenceMap)
    {
        if (tile == null || unidad == null || influenceMap == null)
            return 0f;

        float influenciaEnemiga;
        float influenciaAliada;

        if (unidad.owner == TurnType.AI)
        {
            influenciaEnemiga = influenceMap.GetPlayerInfluence(tile);
            influenciaAliada = influenceMap.GetAIInfluence(tile);
        }
        else
        {
            influenciaEnemiga = influenceMap.GetAIInfluence(tile);
            influenciaAliada = influenceMap.GetPlayerInfluence(tile);
        }

        // Normalizamos ambas influencias a valores entre 0 y 1.
        float peligro = influenciaEnemiga / (1f + influenciaEnemiga);
        float apoyo = 1f / (1f + influenciaAliada);

        switch (criterio)
        {
            case CriterioTactico.Ninguno:
                return 0f;

            case CriterioTactico.EvitarEnemigos:
                return peligro;

            case CriterioTactico.BuscarAliados:
                return apoyo;

            case CriterioTactico.ValorarAmbos:
                return peligro + apoyo;

            case CriterioTactico.PreferirAlfombra: //araña

                switch (tile.terrainType)
                {
                    case TerrainType.Alfombra:
                        return 0f;

                    case TerrainType.Caja:
                        return 0.25f;

                    case TerrainType.Suelo:
                        return 1f;

                    case TerrainType.Gotera:
                        return 2f;

                    default:
                        return 0f;
                }
            //acaba araña
            default:
                return 0f;
        }
    }
}