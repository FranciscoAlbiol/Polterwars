
using UnityEngine;
using System;
using TMPro;

// Tipos de turno disponibles
    public enum TurnType
    {
        None,
        Player,
        AI
    }

public class TurnManager : MonoBehaviour
{

    public TextMeshProUGUI textMeshPro;

    public static TurnManager Instance { get; private set; }
    [SerializeField] private GridManager grid_manager;
    [SerializeField] private IA_Turn_Controller ia_turn;
    [SerializeField] private NieblaManager nieblaManager;             
    [SerializeField] private InfluenceMapManager influenceMapManager;

    [Header("Turn Settings")]
    [SerializeField] private TurnType currentTurn = TurnType.Player;
    [SerializeField] private int currentRound = 1;

    [Header("Action Settings")]
    [SerializeField] private int playerActionsPerTurn = 3;
    private int remainingPlayerActions;

    // Propiedades de acceso
    public TurnType CurrentTurn => currentTurn;
    public int CurrentRound => currentRound;
    public int RemainingPlayerActions => remainingPlayerActions;

    // Avisa cuando cambia el turno
    public event Action<TurnType, int> OnTurnChanged;

    private void Update(){
        // Solo permitir finalizar el turno de la IA con Space
        if (IsAITurn() && Input.GetKeyDown(KeyCode.Space))
        {
            textMeshPro.text = "La IA ha terminado su turno.";

            EndTurn();
        }
    }

    private void Awake()
    {
        // Evita que existan varios TurnManagers
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        StartGame();
    }

    // Iniciar partida
    public void StartGame()
    {
        currentRound = 1;
        currentTurn = TurnType.Player;
        if(remainingPlayerActions <= 0) remainingPlayerActions = playerActionsPerTurn;
        print("Acciones del jugador: " + remainingPlayerActions);

        StartTurn();
    }

    // Iniciar turno actual
    private void StartTurn(){
        // Si comienza el turno del jugador, recuperar sus acciones
        if (currentTurn == TurnType.Player)
        {
            foreach (Refineria refineria in grid_manager.refinerias) {
                refineria.crear_materiales();
            }

            grid_manager.brasero_jugador.dar_almas();

            remainingPlayerActions = playerActionsPerTurn;
            textMeshPro.text = "Acciones disponibles: "
                + remainingPlayerActions;
        }

        else if (currentTurn == TurnType.AI)
        {
            if (nieblaManager != null)
            {
                nieblaManager.AvanzarTurnoMemoria();//actualizar memoria de la ia al cambiar de turno
            }

            if (influenceMapManager != null)
            {
                influenceMapManager.RecalculateInfluenceMap();//reflejar la memoria en el mapa de influencia
            }
            ia_turn.make_action();
        }

        textMeshPro.text = "RONDA: " + currentRound;
        textMeshPro.text = "TURNO: " + currentTurn;

        


        OnTurnChanged?.Invoke(currentTurn, currentRound);
    }

    // Finalizar turno actual
    public void EndTurn()
    {
        if (currentTurn == TurnType.Player)
        {
            currentTurn = TurnType.AI;
        }
        else
        {
            currentTurn = TurnType.Player;
            currentRound++;
        }

        StartTurn();
    }

    public void PerformPlayerAction(){

        // Comprobar que es el turno del jugador
        if (!IsPlayerTurn())
        {
            textMeshPro.text = "No es el turno del jugador.";
            return;
        }

        // Comprobar que quedan acciones
        if (remainingPlayerActions <= 0)
        {
            textMeshPro.text = "No quedan acciones disponibles.";
            return;
        }

        // Consumir una acción
        remainingPlayerActions-=1;

        textMeshPro.text = "Acción realizada. Acciones restantes: "
            + remainingPlayerActions;

        // Si no quedan acciones, finalizar turno
        if (remainingPlayerActions == 0){
            textMeshPro.text = "El jugador ha agotado sus acciones.";
            EndTurn();
        }
    }

    // Comprobar de quién es el turno
    public bool IsPlayerTurn()
    {
        return currentTurn == TurnType.Player;
    }

    public bool IsAITurn()
    {
        return currentTurn == TurnType.AI;
    }
}
