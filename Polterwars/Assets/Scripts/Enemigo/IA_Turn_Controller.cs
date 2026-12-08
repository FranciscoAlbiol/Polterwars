using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class IA_Turn_Controller : MonoBehaviour
{
    private Dictionary<UnitType, Task> behaviour_trees_database;
    [SerializeField] GestorUnidades gestorUnidades;
    [SerializeField] GestorFabricas gestorFabricas;
    [SerializeField] Materials_Manager mat_manager;
    [SerializeField] private float retardoTurnoIA = 1.5f;
    private List<Unidad> lista_unidades_IA;

    void Start()
    {
        //CREAR DICCIONARIO DE ARBOLES DE COMPORTAMIENTO
        behaviour_trees_database = new Dictionary<UnitType, Task>(); //esto a lo mejor tengo que mandarlo al blackboard no se

        Task peon_BT = new Generic_Behaviour_Tree();
        Task aranya_BT = new Aranya_Behaviour_Tree();
        Task bailarina_BT = new Bailarina_Behaviour_Tree();
        Task mono_BT = new Bailarina_Behaviour_Tree();

        peon_BT.create_node();
        aranya_BT.create_node();
        bailarina_BT.create_node();
        mono_BT.create_node();

        behaviour_trees_database.Add(UnitType.Peon, peon_BT);
        behaviour_trees_database.Add(UnitType.Aranya, aranya_BT);
        behaviour_trees_database.Add(UnitType.Bailarina, bailarina_BT);
        behaviour_trees_database.Add(UnitType.Mono, mono_BT);

        //DEBUG: Crear unidades enemigas
        Blackboard.lista_unidades_IA = new List<Unidad>();
        Blackboard.lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Peon, new Vector2Int(5, 8), TurnType.AI));
        Blackboard.lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Aranya, new Vector2Int(20, 9), TurnType.AI));
        lista_unidades_IA = new List<Unidad>();
        lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Peon, new Vector2Int(5, 8), TurnType.AI));
        //lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Aranya, new Vector2Int(20, 9), TurnType.AI));
        //lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Bailarina, new Vector2Int(30, 9), TurnType.AI));
        lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Mono, new Vector2Int(30, 9), TurnType.AI));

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

    public void make_action()
    {
        
        StartCoroutine(MakeActionWithDelay());
    }

    // Aquí ocurre la espera y luego se ejecuta tu lógica original
    private IEnumerator MakeActionWithDelay()
    {
        for (int repeticion = 0; repeticion < 3; repeticion++)
        {

            // Espera los segundos configurados en el Inspector
            yield return new WaitForSeconds(retardoTurnoIA);

        

            Debug.Log("Cantidad de unidades IA: " + lista_unidades_IA.Count);

            for (int i = 0; i < lista_unidades_IA.Count; i++)
            {
                 Debug.Log("Unidad en posición " + i + ": " +
                (lista_unidades_IA[i] == null ? "NULL" : lista_unidades_IA[i].name));
            }

            int index = 1;
            Unidad unidad_aleatoria = lista_unidades_IA[index];

            Task unit_task = behaviour_trees_database[unidad_aleatoria.ObtenerTipo()];

            unit_task.SetUnidad(unidad_aleatoria);
            unit_task.run();

            // EJEMPLO DE BLACKBOARD (es estatica)
            Blackboard.EscribirBlackboard("prueba int", 2);
            Blackboard.EscribirBlackboard("prueba Task", unit_task);
        }

        if (TurnManager.Instance != null && TurnManager.Instance.IsAITurn())
        {
            TurnManager.Instance.textMeshPro.text = "La IA ha terminado su turno.";
            TurnManager.Instance.EndTurn();
        }
    }
}

