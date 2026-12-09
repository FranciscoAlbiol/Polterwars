using UnityEngine;
using System.Collections.Generic;

public static class Blackboard
{
    public static int variable_prueba = 0;

    //MANAGERS
    public static Materials_Manager mat_manager;

    //DATABASE
    public static Dictionary<string, object> database = new Dictionary<string, object>();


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

        Debug.Log("Key not in Blackboards");
        value = default;
        return false;
    }
}
