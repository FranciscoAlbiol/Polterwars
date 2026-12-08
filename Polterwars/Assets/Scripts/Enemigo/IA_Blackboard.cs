using UnityEngine;
using System.Collections.Generic;

public static class Blackboard
{
    public static int variable_prueba = 0;

    //MANAGERS
    public static Materials_Manager mat_manager;
    public static GestorFabricas gestor_fabricas;
    public static GestorUnidades gestor_unidades;

    //Mapas de influencia
    public static InfluenceMapManager influence_map;

    //DATABASE
    public static Dictionary<string, object> database = new Dictionary<string, object>();
    public static List<Unidad> lista_unidades_IA;

    


    //--------------------------------------------------------------
    public static void EscribirBlackboard<T>(string key, T value)
    {
        database[key] = value;
        Debug.Log($"Escrito en Blackboard: {key} = {value}");
    }

    public static bool TryLeerBlackboard<T>(string key, out T value)
    {
        if (database != null && database.TryGetValue(key, out object raw) && raw is T typedValue)
        {
            value = typedValue;
            return true;
        }

        value = default;
        return false;
    }
}
