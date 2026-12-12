
using UnityEngine;
public enum CriterioTactico
{
    Ninguno,
    EvitarEnemigos,
    BuscarAliados,
    ValorarAmbos,
    Tension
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
            influenciaEnemiga = influenceMap.GetPlayerInfluenceNormalized(tile);
            influenciaAliada = influenceMap.GetAIInfluenceNormalized(tile);
        }
        else
        {
            influenciaEnemiga = influenceMap.GetAIInfluenceNormalized(tile);
            influenciaAliada = influenceMap.GetPlayerInfluenceNormalized(tile);
        }

        switch (criterio)
        {
            case CriterioTactico.Ninguno:
                return 0f;

            case CriterioTactico.EvitarEnemigos:
                return influenciaEnemiga;

            case CriterioTactico.BuscarAliados:
                return 1f - influenciaAliada;

            case CriterioTactico.ValorarAmbos: // favorece las dominadas por su bando
                {
                    float peligroParaIA = influenceMap.GetInfluenceDifferenceNormalized(tile);

                    if (unidad.owner == TurnType.AI)
                        return peligroParaIA;

                    return 1f - peligroParaIA;
                }

            case CriterioTactico.Tension:
                return influenceMap.GetInfluenceTensionNormalized(tile);

            default:
                return 0f;
        }
    }


}