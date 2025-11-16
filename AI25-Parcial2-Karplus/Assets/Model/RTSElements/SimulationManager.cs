using Codice.CM.Common;
using KarplusParcial1.RTSElements;
using System;
using System.Collections.Generic;
using UnityEditor.PackageManager;
using UnityEngine;

public class SimulationManager
{
    private readonly List<AI_Agent> agents = new List<AI_Agent>();

    // track created brains per role so mating only happens within the same type
    private readonly List<Brainframe> mainBrains = new List<Brainframe>();
    private readonly List<Brainframe> moveToFoodBrains = new List<Brainframe>();
    private readonly List<Brainframe> moveToEscapeBrains = new List<Brainframe>();
    private readonly List<Brainframe> eatFoodBrains = new List<Brainframe>();

    private bool epochRunning = false;
    private int maxTurnsPerGen;
    int currentTurn = 0;
    private int generationNumber = 0;

    public BrainModel MainBrainModel { get; private set; }
    public BrainModel MoveBrainModel { get; private set; }
    public BrainModel EatBrainModel { get; private set; }

    public event Action<int> OnEpochEnded;

    public void Init(int turnsPerGen)
    {
        ECSManager.Init();
        agents.Clear();
        mainBrains.Clear();
        moveToFoodBrains.Clear();
        moveToEscapeBrains.Clear();
        eatFoodBrains.Clear();
        epochRunning = false;
        maxTurnsPerGen = turnsPerGen;
        currentTurn = 0;
        generationNumber = 0;
        ConfigureDefaultModels();
    }

    public void ConfigureDefaultModels(
        BrainModel main = null,
        BrainModel move = null,
        BrainModel eat = null)
    {
        MainBrainModel = main ?? new BrainModel(6, new int[] { 8, 6 }, 4, bias: 1f, sigmoid: 1f);
        MoveBrainModel = move ?? new BrainModel(4, new int[] { 6 }, 2, bias: 1f, sigmoid: 1f);
        EatBrainModel = eat ?? new BrainModel(3, new int[] { 4 }, 1, bias: 1f, sigmoid: 1f);
    }

    // Register an agent so the SimulationManager will update its FSM
    public void RegisterAgent(AI_Agent agent)
    {
        if (agent == null) return;
        if (!agents.Contains(agent)) agents.Add(agent);
    }

    public void UnregisterAgent(AI_Agent agent)
    {
        if (agent == null) return;
        agents.Remove(agent);
    }

    // Main per-frame tick: apply pending moves -> prepare inputs -> run ECS -> update FSMs
    public void Tick(float deltaTime)
    {
        if (currentTurn < maxTurnsPerGen)
        {
            for (int i = 0; i < agents.Count; i++)
            {
                var agent = agents[i];
                if (agent is Herbivore herb)
                {
                    herb.ApplyPendingMove();
                }
            }

            for (int i = 0; i < agents.Count; i++)
            {
                agents[i].SettingBrainUpdate(deltaTime);
            }

            ECSManager.Tick(deltaTime);

            for (int i = 0; i < agents.Count; i++)
            {
                agents[i].Update(deltaTime);
            }
            currentTurn++;
        }
        else {
            Epoch();           
        }
            // 0) APPLY pending moves requested by states during the previous frame.
            // This ensures agent positions are updated before SettingBrainUpdate runs,
            // so brains compute outputs based on the latest positions.
            // 1) Let agents prepare their brain inputs (must happen BEFORE ECSManager.Tick)
            // 2) advance all ECS systems (includes Brain_System) so outputs are produced
            // 3) then update each agent's FSM (states can read brain.GetOutputs())
    }

    void Epoch() {
        //EpochHerbivores();
    }

    void EpochHerbivores()
    {
        Debug.Log("[SimulationManager] EpochHerbivores: starting epoch for generation " + generationNumber);
        // 1) collect fitness metrics from all agents
        foreach (var agent in agents)
        {
            agent.ApplyFitness();
        }
        // 2) reset brains and FSMs for the next generation
        ResetBrains();
        // 3) increment generation number and reset current turn
        generationNumber++;
        currentTurn = 0;
        // 4) notify listeners that the epoch has ended
        OnEpochEnded?.Invoke(generationNumber);
        
        Debug.Log("[SimulationManager] EpochHerbivores: epoch ended for generation " + generationNumber);
    }

    // Reset/deactivate all brains attached to registered agents (minimum viable)
    public void ResetBrains()
    {
        foreach (var agent in agents)
        {
            // deactivate the agent-level Brainframe if present
            agent.BF?.SetActive(false);

            // if this is a Herbivore, deactivate its state brains as well
            if (agent is Herbivore herb)
            {
                herb.moveToFoodBrain?.SetActive(false);
                herb.moveToEscapeBrain?.SetActive(false);
                herb.eatFoodBrain?.SetActive(false);
            }
        }

        Debug.Log("[SimulationManager] ResetBrains: all registered brains deactivated.");
    }

    // Minimal epoch control placeholders
    public void StartEpoch()
    {
        Debug.Log("[SimulationManager] StartEpoch");
        // add epoch start logic here (spawn agents, enable initial brains, etc.)
    }

    public void StopEpoch()
    {
        Debug.Log("[SimulationManager] StopEpoch");
        // add epoch stop logic here (collect metrics, disable systems, etc.)
    }
}

 // === DEBUG: verify OutputComponent exists and print outputs for each agent's brains ===
//        try
//{
//    for (int i = 0; i < agents.Count; i++)
//    {
//        var agent = agents[i];
//        if (agent == null) continue;

//        // main agent Brainframe (AI_Agent.BF)
//        var bf = agent.BF;
//        if (bf != null)
//        {
//            bool hasOutComp = false;
//            try { hasOutComp = ECSManager.ContainsComponent<OutputComponent>(bf.EntityId); } catch { }
//            var outputs = bf.GetOutputs();
//            string outStr = outputs != null && outputs.Length > 0 ? string.Join(", ", outputs) : "null/empty";
//            Debug.Log($"[SimulationManager] Agent[{i}] {agent.GetType().Name} BF Entity={bf.EntityId} HasOutputComp={hasOutComp} outputs=[{outStr}]");
//        }

//        // if agent is Herbivore, check its state brains too
//        if (agent is Herbivore herb)
//        {
//            var mBrain = herb.moveToFoodBrain;
//            if (mBrain != null)
//            {
//                bool hasOutComp = false;
//                try { hasOutComp = ECSManager.ContainsComponent<OutputComponent>(mBrain.EntityId); } catch { }
//                var outputs = mBrain.GetOutputs();
//                string outStr = outputs != null && outputs.Length > 0 ? string.Join(", ", outputs) : "null/empty";
//                Debug.Log($"[SimulationManager] Herbivore[{i}] moveToFoodBrain Entity={mBrain.EntityId} HasOutputComp={hasOutComp} outputs=[{outStr}]");
//            }
//            var eBrain = herb.eatFoodBrain;
//            if (eBrain != null)
//            {
//                bool hasOutComp = false;
//                try { hasOutComp = ECSManager.ContainsComponent<OutputComponent>(eBrain.EntityId); } catch { }
//                var outputs = eBrain.GetOutputs();
//                string outStr = outputs != null && outputs.Length > 0 ? string.Join(", ", outputs) : "null/empty";
//                Debug.Log($"[SimulationManager] Herbivore[{i}] eatFoodBrain Entity={eBrain.EntityId} HasOutputComp={hasOutComp} outputs=[{outStr}]");
//            }
//            var escBrain = herb.moveToEscapeBrain;
//            if (escBrain != null)
//            {
//                bool hasOutComp = false;
//                try { hasOutComp = ECSManager.ContainsComponent<OutputComponent>(escBrain.EntityId); } catch { }
//                var outputs = escBrain.GetOutputs();
//                string outStr = outputs != null && outputs.Length > 0 ? string.Join(", ", outputs) : "null/empty";
//                Debug.Log($"[SimulationManager] Herbivore[{i}] moveToEscapeBrain Entity={escBrain.EntityId} HasOutputComp={hasOutComp} outputs=[{outStr}]");
//            }
//        }
//    }
