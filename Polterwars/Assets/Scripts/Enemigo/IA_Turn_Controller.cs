using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class IA_Turn_Controller : MonoBehaviour
{
    private Dictionary<UnitType, Task> behaviour_trees_database;
    [SerializeField] GestorUnidades gestorUnidades;
    [SerializeField] GestorFabricas gestorFabricas;
    [SerializeField] Materials_Manager mat_manager;
    [SerializeField] private float retardoTurnoIA = 1.5f;
    private List<Unidad> lista_unidades_IA;

    private Task general_BT;

    void Start()
    {
        //CREAR DICCIONARIO DE ARBOLES DE COMPORTAMIENTO
        behaviour_trees_database = new Dictionary<UnitType, Task>(); //esto a lo mejor tengo que mandarlo al blackboard no se

        Task peon_BT = new Peon_Behaviour_Tree();
        Task aranya_BT = new Aranya_Behaviour_Tree();
        Task oso_BT = new Oso_Behaviour_Tree();
        Task vudu_BT = new Vudu_Behaviour_Tree();
        Task bailarina_BT = new Bailarina_Behaviour_Tree();
        Task mono_BT = new Mono_Behaviour_Tree();
        Task explorador_BT = new Explorador_Behaviour_Tree();
        general_BT = new IAGeneral_Behaviour_Tree();

        peon_BT.create_node();
        aranya_BT.create_node();
        oso_BT.create_node();
        vudu_BT.create_node();
        bailarina_BT.create_node();
        mono_BT.create_node();
        explorador_BT.create_node();
        general_BT.create_node();


        behaviour_trees_database.Add(UnitType.Peon, peon_BT);
        behaviour_trees_database.Add(UnitType.Aranya, aranya_BT);
        behaviour_trees_database.Add(UnitType.Oso, oso_BT);
        behaviour_trees_database.Add(UnitType.Vudu, vudu_BT);
        behaviour_trees_database.Add(UnitType.Bailarina, bailarina_BT);
        behaviour_trees_database.Add(UnitType.Mono, mono_BT);
        behaviour_trees_database.Add(UnitType.Explorador, explorador_BT);

        //DEBUG: Crear unidades enemigas
        Blackboard.lista_unidades_IA = new List<Unidad>();
        /*Blackboard.lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Peon, new Vector2Int(5, 8), TurnType.AI));
        Blackboard.lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Aranya, new Vector2Int(20, 9), TurnType.AI));
        Blackboard.lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Oso, new Vector2Int(20, 16), TurnType.AI));
        Blackboard.lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Explorador, new Vector2Int(18, 16), TurnType.AI));
        Blackboard.lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Bailarina, new Vector2Int(20, 9), TurnType.AI));
        Blackboard.lista_unidades_IA.Add(gestorUnidades.CrearUnidad(UnitType.Mono, new Vector2Int(20, 10), TurnType.AI));*/

        //Inicializar blackboard
        Blackboard.gestor_fabricas = gestorFabricas; //esto con que se lo de una vez vamos que chutamos
        getBraseros();
        UpdateBlackboard();
    }

    private void UpdateBlackboard() {
        Blackboard.mat_manager = mat_manager;
        Blackboard.influence_map = FindObjectOfType<InfluenceMapManager>();
        Blackboard.grid_manager = FindObjectOfType<GridManager>();
        Blackboard.gestor_unidades = gestorUnidades;

        Blackboard.current_IA_turns = 3;
    }

    private void getBraseros() {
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
                Blackboard.brasero_jugador = pos;
            }
            else if (brasero.equipo == TurnType.AI)
            {
                Blackboard.brasero_IA = pos;
            }
        }
    }

    public void make_action()
    {
        UpdateBlackboard();
        StartCoroutine(MakeActionWithDelay());
    }

    // Aquí ocurre la espera y luego se ejecuta tu lógica original
    private IEnumerator MakeActionWithDelay()
    {
        yield return new WaitForSeconds(retardoTurnoIA);
        general_BT.run(); //primero, miramos la situacion
        
        for (int repeticion = 0; repeticion < Blackboard.current_IA_turns; repeticion++)
        {
            ResetUnits(); //Para poder volver a moverlas

            int index = 3;
            // Espera los segundos configurados en el Inspector
            yield return new WaitForSeconds(retardoTurnoIA);

            Debug.Log("Unidades en la lista:");
            foreach (Unidad u in Blackboard.lista_unidades_IA) {
                if(u == null) continue;

                Debug.Log(u.ObtenerTipo());
            }


            //PRIMERO: vemos si hay una accion global que tenga que hacerse (crear unidades)
            UnitType accion_global;
            if(Blackboard.TryLeerBlackboard("accion_global", out accion_global)){
                Blackboard.BorrarBlackboard("accion_global");
                
                Blackboard.EscribirBlackboard("crear_unidad", accion_global);
                new General_CrearUnidad().run();
                
            }

            //SEGUNDO: Elige una unidad; segun el estado, tiene una prioridad:
            //  * ECONOMIA: Aranya / Explorador
            //  * ATAQUE:   Vudu / Oso / Bailarina / Mono
            //  * DEFENSA:  Oso / Mono / Bailarina

            List<UnitType> prioridades = ObtenerPrioridadesUnidades(Blackboard.estado_actual);

            //SEGUNDO (Y MEDIO): Si no hay unidades en la lista, nos la puto megasopla, creamos una unidad
            if(Blackboard.lista_unidades_IA.Count <= 0) {
                Blackboard.EscribirBlackboard("crear_unidad", prioridades[Random.Range(0, prioridades.Count)]); //crea una de tipo aleatorio
                new General_CrearUnidad().run();
                continue;
            }

            Unidad u_elegida = null;
            UnitType unidad_aleatoria = default;

            //Estaria bien mezclarla para que no elija siempre a la misma unidad
            List<UnitType> mezclados = prioridades.OrderBy(_ => Random.value).ToList();
            List<Unidad> unidades_mezcladas = Blackboard.lista_unidades_IA.OrderBy(_ => Random.value).ToList();

            int intentos = mezclados.Count - 1;
            while(u_elegida == null && intentos >= 0){
                unidad_aleatoria = mezclados[intentos]; //elige una aleatoria de la lista de prioridades (asi hay un poco de movimiento)
                Debug.Log("ESTADO: " + Blackboard.estado_actual + " Unidad elegida: " + unidad_aleatoria + " Intentos: " + intentos);

                foreach (Unidad u in unidades_mezcladas) {
                    if(u == null) continue;

                    if(u.ObtenerTipo() == unidad_aleatoria) {
                        u_elegida = u;
                        break;
                    }
                }

                if(u_elegida == null) Debug.Log("No tenemos unidad de ese tipo");
                else Debug.Log("Hemos encontrado una unidad de ese tipo");

                intentos--;
            }

            if (u_elegida == null)
            {
                Debug.Log("No se ha encontrado ninguna unidad de las prioridades actuales.");
                continue;
            }

            Task unit_task = behaviour_trees_database[unidad_aleatoria];
            unit_task.SetUnidad(u_elegida);
            yield return EjecutarFasesUnidad(unit_task, u_elegida);
        }

        if (TurnManager.Instance != null && TurnManager.Instance.IsAITurn())
        {
            TurnManager.Instance.textMeshPro.text = "La IA ha terminado su turno.";
            TurnManager.Instance.EndTurn();
        }
    }

    private void ResetUnits() {
        foreach (Unidad u in Blackboard.lista_unidades_IA) {
            if (u == null)
            {
                //Blackboard.lista_unidades_IA.Remove(u);
                continue;
            }

            u.haMovido = false;
            u.haAtacado = false;
        }
    }

    private IEnumerator EjecutarFasesUnidad(Task arbol, Unidad unidad)//nuevo
    {
        // 1. Primero intenta atacar.
        arbol.EjecutarAtaque();

        // 2. Después ejecuta sus prioridades si todavía no ha movido.
        if (unidad != null && !unidad.haMovido)
        {
            arbol.EjecutarPrioridad();

            // 3. Esperar a que termine el movimiento.
            while (unidad != null && unidad.EstaMoviendo)
            {
                yield return null;
            }

            // La unidad ya ha consumido su oportunidad de movimiento.
            if (unidad != null)
                unidad.haMovido = true;
        }

        // 4. Si todavía no ha atacado, vuelve a intentarlo.
        if (unidad != null && !unidad.haAtacado)
        {
            arbol.EjecutarAtaque();
        }
    }//nuevo

    private List<UnitType> ObtenerPrioridadesUnidades(Estados_IAGeneral estado)
    {
        switch (estado)
        {
            case Estados_IAGeneral.Economia:
                return new List<UnitType> { UnitType.Aranya, UnitType.Explorador, UnitType.Peon};

            case Estados_IAGeneral.Ataque:
                return new List<UnitType> { UnitType.Vudu, UnitType.Oso, UnitType.Bailarina, UnitType.Mono, UnitType.Peon };

            case Estados_IAGeneral.Defensa:
                return new List<UnitType> { UnitType.Oso, UnitType.Mono, UnitType.Bailarina, UnitType.Peon };

            default:
                return new List<UnitType> { UnitType.Peon };
        }
    }
}

