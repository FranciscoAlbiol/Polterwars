using UnityEngine;
using System.Collections.Generic;

public class IA_Turn_Controller : MonoBehaviour
{
    private Dictionary<UnitType, Task> behaviour_trees_database;
    [SerializeField] GestorUnidades gestorUnidades;
    [SerializeField] Materials_Manager mat_manager;
    private List<Unidad> lista_unidades_IA;

    void Start()
    {
        //CREAR DICCIONARIO DE ARBOLES DE COMPORTAMIENTO
        behaviour_trees_database = new Dictionary<UnitType, Task>();

        Task peon_BT = new Peon_Behaviour_Tree();
        Task aranya_BT = new Aranya_Behaviour_Tree();
        Task oso_BT = new Oso_Behaviour_Tree();
        Task vudu_BT = new Vudu_Behaviour_Tree();

        peon_BT.create_node();
        aranya_BT.create_node();
        oso_BT.create_node();
        vudu_BT.create_node();

        behaviour_trees_database.Add(UnitType.Peon, peon_BT);
        behaviour_trees_database.Add(UnitType.Aranya, aranya_BT);
        behaviour_trees_database.Add(UnitType.Oso, oso_BT);
        behaviour_trees_database.Add(UnitType.Vudu, vudu_BT);


        //DEBUG: Crear unidades enemigas
        lista_unidades_IA = new List<Unidad>();
        lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Peon, new Vector2Int(5, 8), TurnType.AI));
        lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Aranya, new Vector2Int(20, 9), TurnType.AI));
        lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Oso, new Vector2Int(20, 16), TurnType.AI));
        lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Vudu, new Vector2Int(18, 16), TurnType.AI));

        //Inicializar blackboard
        Blackboard.mat_manager = mat_manager;
        
    }

    public void make_action() {
        //AHORA MISMO LO HACE ALEATORIAMENTE, LA IDEA ES QUE LA IA GENERAL SEPA QUE ES MEJOR MOVER
        //int index = Random.Range(0, lista_unidades_IA.Count -1);
        Debug.Log("Cantidad de unidades IA: " + lista_unidades_IA.Count);

        for (int i = 0; i < lista_unidades_IA.Count; i++)
        {
            Debug.Log("Unidad en posición " + i + ": " +
                (lista_unidades_IA[i] == null ? "NULL" : lista_unidades_IA[i].name));
        }

        int index = 3;
        Unidad unidad_aleatoria = lista_unidades_IA[index];

        print("thinking about my next move. one moment./");
        
        Task unit_task = behaviour_trees_database[unidad_aleatoria.ObtenerTipo()];

        unit_task.SetUnidad(unidad_aleatoria); //de esta manera, obtiene los datos de esa unidad en concreto. 
        unit_task.run();

        print("y'all just pawns to me.");

        //EJEMPLO DE BLACKBOARD (es estatica)
        Blackboard.EscribirBlackboard("prueba int", 2);
        Blackboard.EscribirBlackboard("prueba Task", unit_task);
    }
}
