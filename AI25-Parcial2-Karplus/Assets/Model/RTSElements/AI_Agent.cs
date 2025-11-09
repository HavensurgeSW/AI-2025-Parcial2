using KarplusParcial1.Graph;
using KarplusParcial1.Graph.Core;
using KarplusParcial1.Management;
using KarplusParcial1.RTSElements;
using Model;
using Model.NeuralNet;
using UnityEditor.Build.Content;
using UnityEngine;

public abstract class AI_Agent
{
    public enum Behaviours
    {
        MoveToFood,
        MoveEscape,
        Eat,
        Death,
        Corpse
    }

    public enum Flags
    {
        None,
        OnTransitionMoveToEat,
        OnTransitionMoveEscape,
        OnTransitionEat,
        OnTransitionDeath,
        OnTransitionCorpse,
    }

    public NeuralNetwork brain;
    protected FSM<Behaviours, Flags> fsm;
    protected GameManager GM;
    protected GraphView GV;

    Node<Vector2Int> graphPos = new Node<Vector2Int>();
    public Model.ModelVector3 pos = new ModelVector3(0, 0, 0);

    public bool eaten = false;
    public int maxFood;
    public int currentFood;

    public AI_Agent(GameManager gm, GraphView gv, NeuralNetwork nn) {
        GM = gm;
        GV = gv;
        brain = nn;
        graphPos.SetCoordinate(new Vector2Int(0,0));

        fsm = new FSM<Behaviours, Flags>(Behaviours.MoveToFood);
    }

    public abstract void Reset();
    public abstract void Update(float deltaTime);
    public abstract void ChooseNextState(float[] outputs);
    public abstract void MoveTo(Vector2Int direction);
    public abstract Vector2Int GetNearestFoodPosition();
    public abstract void SettingBrainUpdate(float deltaTime);
    public abstract void SetEatState(bool state);
    public abstract void ApplyFitness();  

}
