using UnityEngine;

public static class TacticalEvaluator
{
    
     //Devuelve un coste normalizado entre 0.0 (casilla ideal) y 1.0 (casilla pésima) combinando todas las capas activas del PerfilTactico.
    
    public static float EvaluarCosteCasilla(
        Tile tile,
        TurnType bando,
        PerfilTactico perfil,
        InfluenceMapManager map)
    {
        if (tile == null || map == null)
            return 0f;

        bool esIA = (bando == TurnType.AI);

        // 1. Tropas
        float enemigos = esIA ? map.GetPlayerInfluenceNormalized(tile) : map.GetAIInfluenceNormalized(tile);
        float aliados = esIA ? map.GetAIInfluenceNormalized(tile) : map.GetPlayerInfluenceNormalized(tile);
        float peligro = esIA ? map.GetInfluenceDifferenceNormalized(tile) : (1f - map.GetInfluenceDifferenceNormalized(tile));
        float tension = map.GetInfluenceTensionNormalized(tile);

        // 2. Fábricas
        float fabEnemiga = esIA ? map.GetPlayerFactoryInfluenceNormalized(tile) : map.GetAIFactoryInfluenceNormalized(tile);
        float fabAliada = esIA ? map.GetAIFactoryInfluenceNormalized(tile) : map.GetPlayerFactoryInfluenceNormalized(tile);

        // 3. Refinerías
        float refLibre = map.GetNeutralResourceInfluenceNormalized(tile);
        float refEnemiga = esIA ? map.GetPlayerRefineryInfluenceNormalized(tile) : map.GetAIRefineryInfluenceNormalized(tile);
        float refAliada = esIA ? map.GetAIRefineryInfluenceNormalized(tile) : map.GetPlayerRefineryInfluenceNormalized(tile);

        // 4. Braseros (normalizados de 0-100 a 0-1)
        float braseroEnemigo = (esIA ? map.GetPlayerBraseroValue(tile) : map.GetAIBraseroValue(tile)) / 100f;
        float braseroAliado = (esIA ? map.GetAIBraseroValue(tile) : map.GetPlayerBraseroValue(tile)) / 100f;

        // 5. Suma ponderada normalizada
        float sumaPonderada = 0f;
        float sumaPesosAbs = 0f;

        Acumular(enemigos, perfil.pesoEnemigos, ref sumaPonderada, ref sumaPesosAbs);
        Acumular(aliados, perfil.pesoAliados, ref sumaPonderada, ref sumaPesosAbs);
        Acumular(peligro, perfil.pesoDiferenciaPeligro, ref sumaPonderada, ref sumaPesosAbs);
        Acumular(tension, perfil.pesoTension, ref sumaPonderada, ref sumaPesosAbs);

        Acumular(fabEnemiga, perfil.pesoFabricasEnemigas, ref sumaPonderada, ref sumaPesosAbs);
        Acumular(fabAliada, perfil.pesoFabricasAliadas, ref sumaPonderada, ref sumaPesosAbs);

        Acumular(refLibre, perfil.pesoRefineriasLibres, ref sumaPonderada, ref sumaPesosAbs);
        Acumular(refEnemiga, perfil.pesoRefineriasEnemigas, ref sumaPonderada, ref sumaPesosAbs);
        Acumular(refAliada, perfil.pesoRefineriasAliadas, ref sumaPonderada, ref sumaPesosAbs);

        Acumular(braseroEnemigo, perfil.pesoBraseroEnemigo, ref sumaPonderada, ref sumaPesosAbs);
        Acumular(braseroAliado, perfil.pesoBraseroAliado, ref sumaPonderada, ref sumaPesosAbs);

        if (Mathf.Approximately(sumaPesosAbs, 0f))
            return 0f;

        return sumaPonderada / sumaPesosAbs;
    }

    private static void Acumular(float valorCapa, float peso, ref float suma, ref float totalPesos)
    {
        if (Mathf.Approximately(peso, 0f))
            return;

        // Peso positivo = penaliza (evitar) | Peso negativo = premia (atraer: 1 - valor)
        float termino = (peso > 0f) ? valorCapa : (1f - valorCapa);
        float absPeso = Mathf.Abs(peso);

        suma += termino * absPeso;
        totalPesos += absPeso;
    }

    public static float EvaluarUtilidadCasilla(
        Tile tile,
        TurnType bando,
        PerfilTactico perfil,
        InfluenceMapManager map)
    {
        return 1f - EvaluarCosteCasilla(tile, bando, perfil, map);
    }
}