using KarplusParcial1.RTSElements;
using System;
using System.Collections.Generic;
using UnityEditor.PackageManager;
using UnityEngine;

public class SimulationManager
{
    private readonly List<AI_Agent> agents = new List<AI_Agent>();
    private bool epochRunning = false;
    private int turnsRemaining = 0;
    private int generationNumber = 0;

    public event Action<int> OnEpochEnded;

    public void Init()
    {
        ECSManager.Init();
        agents.Clear();
        epochRunning = false;
        turnsRemaining = 0;
        generationNumber = 0;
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
        // 0) APPLY pending moves requested by states during the previous frame.
        // This ensures agent positions are updated before SettingBrainUpdate runs,
        // so brains compute outputs based on the latest positions.
        for (int i = 0; i < agents.Count; i++)
        {
            try
            {
                var agent = agents[i];
                if (agent is Herbivore herb)
                {
                    herb.ApplyPendingMove();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SimulationManager] ApplyPendingMove failed for agent {i}: {ex.Message}");
            }
        }

        // 1) Let agents prepare their brain inputs (must happen BEFORE ECSManager.Tick)
        for (int i = 0; i < agents.Count; i++)
        {
            try
            {
                agents[i].SettingBrainUpdate(deltaTime);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SimulationManager] SettingBrainUpdate failed for agent {i}: {ex.Message}");
            }
        }

        // 2) advance all ECS systems (includes Brain_System) so outputs are produced
        ECSManager.Tick(deltaTime);

        // 3) then update each agent's FSM (states can read brain.GetOutputs())
        for (int i = 0; i < agents.Count; i++)
        {
            try
            {
                agents[i].Update(deltaTime);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SimulationManager] Agent Update failed for agent {i}: {ex.Message}");
            }
        }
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
