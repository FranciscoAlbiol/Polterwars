/*using UnityEngine;
using System.Collections.Generic;

//NOTA DEL DESARROLLADOR: Tener cuidado al hacer testing porque capaz algo no funciona si devuelvo por defecto una lista vacia en lugar de null

public class HierarchicalStateMachine : HSMBase
{
    //List of states at this level of the hierarchy
    public List<HSMState> state_list;

    //The initial state for when the machine has no current state.
    public HSMState initial_state;
    
    //The current state of the machine.
    //currentState = initialState
    public HSMState current_state;


    public override List<HSMState> getStates() {
        if(current_state != null) return current_state.getStates();
        return new List<HSMState>();
    }

    //Actualiza de forma recursiva la maquina de estados
    public UpdateResult Update() {
        //Si no esta en ningun estado, usar el estado inicial
        if(current_state == null) {
            current_state = initial_state;
            return current_state.getEntryAction();
        }

        // Try to find a transition in the current state
        HSMTransition triggeredTransition = null;
        foreach(HSMTransition transition in current_state.getTransitions()) {
            if (transition.isTriggered()) {
                triggeredTransition = transition;
                break;
            }
        }

        UpdateResult result;
        // Si encuentra una transicion, hace un result
        if(triggeredTransition != null) {
            result = new UpdateResult();
            result.actions = new List<HSMAction>();
            result.transition = triggeredTransition;
            result.level = triggeredTransition.getLevel();
        }
        
        // Si no, bajamos un nivel
        else {
            result = current_state.Update();
        }

        // Mirar si el resultado tiene transicion
        if(result.transition != null) {
            //Actuar segun su nivel
            if (result.level == 0) { //esta en el NIVEL ACTUAL
                HSMState targetState = result.transition.getTargetState();
                result.actions.Add(current_state.getExitAction());
                result.actions.Add(result.transition.getAction());
                result.actions.Add(targetState.getEntryAction());

                // Actualiza el estado actual
                current_state = targetState;

                // Meter las acciones por si estamos en un estado y no en una sub-maquina
                foreach (HSMAction action in getAction())
                    result.actions.Add(action);

                // Borrar la transicion para que no se haga otra vez
                result.transition = null;
            }

            else if (result.level > 0) { //esta en un NIVEL SUPERIOR
                //Sealimos de nuestro nivel
                result.actions.Add(current_state.getExitAction());
                current_state = null;

                // Bajar en uno la cantidad de niveles que tenemos para salir
                result.level--; //no entiendo que narices hace esto
            }

            else { //esta en un NIVEL INFERIOR
                HSMState targetState = result.transition.getTargetState();
                HierarchicalStateMachine targetMachine = targetState.parent; //????
                result.actions.Add(current_state.getExitAction());
                foreach (HSMAction action in targetMachine.updateDown(targetState, -result.level))
                    result.actions.Add(action);

                // Borrar la transicion para que no se haga otra vez
                result.transition = null;
            }
        }

        else { //NO hay transicion
            //Hacemos nuestra accion normal
            foreach (HSMAction action in getAction())
                result.actions.Add(action);
        }

        //return result; (Lo que deberia ser)
        return result;
        
    }

    // Recurses up the parent hierarchy, transitioning into each state in turn for the given number of levels
    public List<HSMAction> updateDown(HSMState state, int level) {
        List<HSMAction> actions = new List<HSMAction>();

        // If we're not at top level, continue recursing
        if(level > 0) {
            //Pass ourself as the transition state to our parent
            actions = parent.updateDown(this.current_state, level - 1);
        }
        
        // Si lo estamos, no hay mas acciones que meter

        //Si tenemos un estado actual -> salir
        if(current_state != null)
            actions.Add(current_state.getExitAction());
        
        // Move to the new state, and return all the actions
        current_state = state;
        actions.Add(state.getEntryAction());

        return actions;

    }

}*/
