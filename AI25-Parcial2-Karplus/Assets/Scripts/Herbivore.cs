using KarplusParcial1.FSM.Core;
using KarplusParcial1.RTSElements;
using UnityEngine;

public class Herbivore : TrainableEntity
{
    FSM<State, Flags> fsmHerbivore;

    public Herbivore()
    {        
        fsmHerbivore = new FSM<State, Flags>(State.Idle);
        fsmHerbivore.AddState<HerbivoreMove>(State.Move, onTickParameters: () => new object[] { this }, onEnterParameters: () => new object[] { this });
        fsmHerbivore.AddState<HerbivoreEat>(State.Eat, onTickParameters: () => new object[] { this }, onEnterParameters: () => new object[] { this });
        fsmHerbivore.AddState<HerbivoreIdle>(State.Idle, onTickParameters: () => new object[] { this }, onEnterParameters: () => new object[] { this });
        Debug.Log("Herbivore created with FSM");
    }

}

#region FSM_RELATED
public enum State
{
    Move,
    Eat,
    Idle

}

public enum Flags
{

}

public class HerbivoreMove : KarplusParcial1.FSM.Core.State
{
    public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
    {


        BehaviourActions behaviourActions = new BehaviourActions();


        behaviourActions.AddMainThreadableBehaviour(0, () =>
        {

        });

        behaviourActions.SetTransitionBehaviour(() =>
        {
            //OnFlag?.Invoke(Miner.Flags.OnSpawned);            
        });

        return behaviourActions;
    }
}
public class HerbivoreEat : KarplusParcial1.FSM.Core.State
{
    public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
    {


        BehaviourActions behaviourActions = new BehaviourActions();


        behaviourActions.AddMainThreadableBehaviour(0, () =>
        {

        });

        behaviourActions.SetTransitionBehaviour(() =>
        {
            //OnFlag?.Invoke(Miner.Flags.OnSpawned);            
        });

        return behaviourActions;
    }
}
public class HerbivoreIdle : KarplusParcial1.FSM.Core.State
{
    public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
    {


        BehaviourActions behaviourActions = new BehaviourActions();


        behaviourActions.AddMainThreadableBehaviour(0, () =>
        {

        });

        behaviourActions.SetTransitionBehaviour(() =>
        {
            //OnFlag?.Invoke(Miner.Flags.OnSpawned);            
        });

        return behaviourActions;
    }
}
#endregion