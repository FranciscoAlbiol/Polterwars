using UnityEngine;
using System.Collections.Generic;

public enum Estados_IAGeneral { //siendo que es un arbol a lo mejor ni nos hace falta pero mas vale prevenir que curar
    None,
    Economia,
    Defensa,
    Ataque
}

public static class Blackboard
{
    public static int current_IA_turns;

    //MANAGERS
    public static Materials_Manager mat_manager;
    public static GestorFabricas gestor_fabricas;
    public static GestorUnidades gestor_unidades;
    public static GridManager grid_manager;

    //Mapas de influencia
    public static InfluenceMapManager influence_map;

    //DATABASE
    public static Dictionary<string, object> database = new Dictionary<string, object>();
    public static List<Unidad> lista_unidades_IA = new List<Unidad>();
    public static Estados_IAGeneral estado_actual = Estados_IAGeneral.Economia;

    public static Vector2Int brasero_IA;
    public static Vector2Int brasero_jugador;


    //--------------------------------------------------------------
    public static void EscribirBlackboard<T>(string key, T value)
    {
        database[key] = value;
        Debug.Log($"Escrito en Blackboard: {key} = {value}");
    }

    public static bool TryLeerBlackboard<T>(string key, out T value)
    {
        Debug.Log("Todo lo que hay en la BB:");
        foreach (KeyValuePair<string, object> entry in database)
        {
            Debug.Log("BB Key: " + entry.Key + "Value: " + entry.Value);
        }

        if (database != null && database.TryGetValue(key, out object raw) && raw is T typedValue)
        {
            value = typedValue;
            return true;
        }

        Debug.Log("Key not in Blackboards: " + key);
        value = default;
        return false;
    }

    public static bool BorrarBlackboard(string key) {
        return database.Remove(key); //devuelve true si la borra; false si no existe
    }

    public static void PonerEstado(Estados_IAGeneral estado) {
        estado_actual = estado;
    }

    public static bool AsignarOrden(OrdenUnidad orden) {
        return false; //no hay unidades a las que asignarselo
    }

}
