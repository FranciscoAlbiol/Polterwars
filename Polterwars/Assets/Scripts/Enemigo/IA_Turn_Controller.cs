using UnityEngine;
using System.Collections.Generic;

public class IA_Turn_Controller : MonoBehaviour
{
    private Dictionary<UnitType, Task> behaviour_trees_database;
    [SerializeField] GestorUnidades gestorUnidades;
    [SerializeField] GestorFabricas gestorFabricas;
    [SerializeField] Materials_Manager mat_manager;

    void Start()
    {
        //CREAR DICCIONARIO DE ARBOLES DE COMPORTAMIENTO
        behaviour_trees_database = new Dictionary<UnitType, Task>(); //esto a lo mejor tengo que mandarlo al blackboard no se

        Task peon_BT = new Generic_Behaviour_Tree();
        Task aranya_BT = new Aranya_Behaviour_Tree();

        peon_BT.create_node();
        aranya_BT.create_node();
        //hacer lo mismo para el oso


        behaviour_trees_database.Add(UnitType.Peon, peon_BT);
        behaviour_trees_database.Add(UnitType.Aranya, aranya_BT);

        //DEBUG: Crear unidades enemigas
        Blackboard.lista_unidades_IA = new List<Unidad>();
        Blackboard.lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Peon, new Vector2Int(5, 8), TurnType.AI));
        Blackboard.lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Aranya, new Vector2Int(20, 9), TurnType.AI));

        //Inicializar blackboard
        Blackboard.gestor_fabricas = gestorFabricas; //esto con que se lo de una vez vamos que chutamos
        UpdateBlackboard();
    }

    private void UpdateBlackboard() {
        Blackboard.mat_manager = mat_manager;
        Blackboard.influence_map = FindObjectOfType<InfluenceMapManager>();
        Blackboard.grid_manager = FindObjectOfType<GridManager>();
        Blackboard.gestor_unidades = gestorUnidades;
    }

    public void make_action() {
        //AHORA MISMO LO HACE ALEATORIAMENTE, LA IDEA ES QUE LA IA GENERAL SEPA QUE ES MEJOR MOVER
        //int index = Random.Range(0, lista_unidades_IA.Count -1);
        Debug.Log("Cantidad de unidades IA: " + Blackboard.lista_unidades_IA.Count);

        for (int i = 0; i < Blackboard.lista_unidades_IA.Count; i++)
        {
            Debug.Log("Unidad en posición " + i + ": " +
                (Blackboard.lista_unidades_IA[i] == null ? "NULL" : Blackboard.lista_unidades_IA[i].name));
        }

        int index = 1;
        Unidad unidad_aleatoria = Blackboard.lista_unidades_IA[index];

        print("thinking about my next move. one moment./");
        
        Task unit_task = new General_Economia();
        unit_task.create_node();

        //unit_task.SetUnidad(unidad_aleatoria); //de esta manera, obtiene los datos de esa unidad en concreto. 
        unit_task.run();

        print("y'all just pawns to me.");

        //EJEMPLO DE BLACKBOARD (es estatica)
        Blackboard.EscribirBlackboard("prueba int", 2);
        Blackboard.EscribirBlackboard("prueba Task", unit_task);
    }
}
