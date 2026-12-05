/*using UnityEngine;
using System.Collections.Generic;

public struct UpdateResult
{
    public List<HSMAction> actions;
    public HSMTransition transition;
    public int level;
}

public class HSMBase
{
    public HierarchicalStateMachine parent;

    public virtual List<HSMAction> getAction()
    {
        return new List<HSMAction>();
    }

    public virtual UpdateResult Update()
    {
        UpdateResult result = new UpdateResult
        {
            actions = getAction(),
            transition = null,
            level = 0
        };
        return result;
    }

    public virtual List<HSMState> getStates()
    {
        return new List<HSMState>();
    }
}

public class HSMState : HSMBase
{
    public override List<HSMState> getStates()
    {
        return new List<HSMState>();
    }

    public override List<HSMAction> getAction()
    {
        return new List<HSMAction>();
    }

    public virtual List<HSMAction> getExitAction()
    {
        return new List<HSMAction>();
    }

    public virtual List<HSMAction> getEntryAction()
    {
        return new List<HSMAction>();
    }

    public virtual HSMTransition[] getTransitions()
    {
        return new HSMTransition[0];
    }
}

public class SubMachineState : HSMState
{
    public HierarchicalStateMachine subMachine;

    public SubMachineState(HierarchicalStateMachine machine = null)
    {
        SetSubMachine(machine);
    }

    public void SetSubMachine(HierarchicalStateMachine machine)
    {
        subMachine = machine;
        if (subMachine != null)
        {
            subMachine.parent = parent;
        }
    }

    public override List<HSMState> getStates()
    {
        List<HSMState> states = new List<HSMState> { this };
        if (subMachine != null)
        {
            states.AddRange(subMachine.getStates());
        }
        return states;
    }

    public override UpdateResult Update()
    {
        if (subMachine == null)
        {
            return base.Update();
        }

        // Keep subMachine's parent synced in case this state's parent was assigned later
        subMachine.parent = parent;
        return subMachine.Update();
    }

    public override List<HSMAction> getAction()
    {
        if (subMachine != null)
        {
            return subMachine.getAction();
        }
        return base.getAction();
    }

    public override List<HSMAction> getExitAction()
    {
        List<HSMAction> actions = new List<HSMAction>();
        if (subMachine != null && subMachine.current_state != null)
        {
            actions.AddRange(subMachine.current_state.getExitAction());
            subMachine.current_state = null;
        }
        actions.AddRange(base.getExitAction());
        return actions;
    }

    public override List<HSMAction> getEntryAction()
    {
        List<HSMAction> actions = new List<HSMAction>(base.getEntryAction());
        if (subMachine != null && subMachine.initial_state != null)
        {
            subMachine.current_state = subMachine.initial_state;
            actions.AddRange(subMachine.current_state.getEntryAction());
        }
        return actions;
    }
}*/