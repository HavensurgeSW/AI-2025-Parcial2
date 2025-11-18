
using KarplusParcial1.RTSElements;
using KarplusParcial1.Graph;
using System;
using System.Collections.Generic;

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

    // one GA instance per role (tweak params as needed)
    private GeneticAlgorithm gaMain;
    private GeneticAlgorithm gaMove;
    private GeneticAlgorithm gaEscape;
    private GeneticAlgorithm gaEat;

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

        // initialize simple GA instances (tweak elite/mutation params as desired)
        gaMain = new GeneticAlgorithm(eliteCount: 1, mutationChance: 0.05f, mutationRate: 0.1f);
        gaMove = new GeneticAlgorithm(eliteCount: 1, mutationChance: 0.05f, mutationRate: 0.1f);
        gaEscape = new GeneticAlgorithm(eliteCount: 1, mutationChance: 0.05f, mutationRate: 0.1f);
        gaEat = new GeneticAlgorithm(eliteCount: 1, mutationChance: 0.05f, mutationRate: 0.1f);
    }

    public void ConfigureDefaultModels(
        BrainModel main = null,
        BrainModel move = null,
        BrainModel eat = null)
    {
        MainBrainModel = main ?? new BrainModel(6, new int[] { 8, 6 }, 4, bias: 1f, sigmoid: 1f);
        MoveBrainModel = move ?? new BrainModel(4, new int[] { 1 }, 2, bias: 1f, sigmoid: 1f);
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

    public Herbivore SpawnHerbivore(GraphView gv, BrainModel mainModel = null, BrainModel moveModel = null, BrainModel eatModel = null)
    {
        if (MainBrainModel == null) ConfigureDefaultModels();

        var mModel = mainModel ?? MainBrainModel;
        var mvModel = moveModel ?? MoveBrainModel;
        var eModel = eatModel ?? EatBrainModel;

        // create brains with nondeterministic weights
        var mainBrain = mModel?.CreateBrain();
        var moveBrain = mvModel?.CreateBrain();
        var escapeBrain = mvModel?.CreateBrain(); // reuse move model for escape if separate model not provided
        var eatBrain = eModel?.CreateBrain();

        if (mainBrain != null) mainBrains.Add(mainBrain);
        if (moveBrain != null) moveToFoodBrains.Add(moveBrain);
        if (escapeBrain != null) moveToEscapeBrains.Add(escapeBrain);
        if (eatBrain != null) eatFoodBrains.Add(eatBrain);

        var herb = new Herbivore(this, gv, mainBrain, moveBrain, escapeBrain, eatBrain);
        RegisterAgent(herb);
        return herb;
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
        else
        {
            Epoch();
        }
    }

    void Epoch()
    {
        EpochHerbivores();
    }

    void EpochHerbivores()
    {
        Debug.Log("[SimulationManager] EpochHerbivores: starting epoch for generation " + generationNumber);
        // 1) collect fitness metrics from all agents
        foreach (var agent in agents)
        {
            agent.ApplyFitness();
        }

        // 2) perform per-role evolution
        EvolveRole(mainBrains, MainBrainModel, gaMain, Role.Main);
        EvolveRole(moveToFoodBrains, MoveBrainModel, gaMove, Role.MoveToFood);
        EvolveRole(moveToEscapeBrains, MoveBrainModel, gaEscape, Role.MoveToEscape);
        EvolveRole(eatFoodBrains, EatBrainModel, gaEat, Role.Eat);

        // 3) reset brains and FSMs for the next generation
        ResetBrains();
        // 4) increment generation number and reset current turn
        generationNumber++;
        currentTurn = 0;
        // 5) notify listeners that the epoch has ended
        OnEpochEnded?.Invoke(generationNumber);

        Debug.Log("[SimulationManager] EpochHerbivores: epoch ended for generation " + generationNumber);
    }

    enum Role { Main, MoveToFood, MoveToEscape, Eat }

    // Build genomes from existing brains, attach fitness from owners, call GA, replace brains with offspring.
    private void EvolveRole(List<Brainframe> brains, BrainModel model, GeneticAlgorithm ga, Role role)
    {
        if (brains == null || brains.Count == 0 || ga == null || model == null) return;

        // build old genomes and fill fitness from owner agents
        Genome[] oldGenomes = new Genome[brains.Count];
        for (int i = 0; i < brains.Count; i++)
        {
            var b = brains[i];
            var genes = b.ToGenome();
            var g = new Genome(genes);

            // find owner and get fitness
            float fit = 0f;
            switch (role)
            {
                case Role.Main:
                    foreach (var a in agents)
                    {
                        if (a.BF != null && a.BF.EntityId == b.EntityId)
                        {
                            if (a is Herbivore h) fit = h.Fitness;
                            break;
                        }
                    }
                    break;
                case Role.MoveToFood:
                    foreach (var a in agents)
                    {
                        if (a is Herbivore hh && hh.moveToFoodBrain != null && hh.moveToFoodBrain.EntityId == b.EntityId)
                        {
                            fit = hh.Fitness;
                            break;
                        }
                    }
                    break;
                case Role.MoveToEscape:
                    foreach (var a in agents)
                    {
                        if (a is Herbivore hh && hh.moveToEscapeBrain != null && hh.moveToEscapeBrain.EntityId == b.EntityId)
                        {
                            fit = hh.Fitness;
                            break;
                        }
                    }
                    break;
                case Role.Eat:
                    foreach (var a in agents)
                    {
                        if (a is Herbivore hh && hh.eatFoodBrain != null && hh.eatFoodBrain.EntityId == b.EntityId)
                        {
                            fit = hh.Fitness;
                            break;
                        }
                    }
                    break;
            }

            g.fitness = fit;
            oldGenomes[i] = g;
        }

        // run epoch
        var newGenomes = ga.Epoch(oldGenomes);

        if (newGenomes == null || newGenomes.Length == 0) return;

        // deactivate old brains and replace with offspring (topology preserved)
        foreach (var b in brains) b?.SetActive(false);
        brains.Clear();

        for (int i = 0; i < newGenomes.Length; i++)
        {
            var ng = newGenomes[i];
            if (ng == null || ng.genome == null) continue;
            var offspring = Brainframe.FromGenome(model, ng.genome);
            if (offspring != null) brains.Add(offspring);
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

    // simple placeholder: perform selection/crossover within same-role list and return new list
    // kept for compatibility with other code; actual evolution is handled by EvolveRole now.
    private List<Brainframe> CrossoverBrains(List<Brainframe> parents)
    {
        return parents;
    }

    // tear down created brains (deactivate)
    public void DestroyCreatedBrains(bool clearAgents = false)
    {
        void DeactivateList(List<Brainframe> list)
        {
            foreach (var b in list) b?.SetActive(false);
            list.Clear();
        }

        DeactivateList(mainBrains);
        DeactivateList(moveToFoodBrains);
        DeactivateList(moveToEscapeBrains);
        DeactivateList(eatFoodBrains);

        if (clearAgents) agents.Clear();
    }

    // Start an epoch by spawning N herbivores (convenience)
    public void StartEpoch(int herbivoreCount, GraphView gv)
    {
        Debug.Log("[SimulationManager] StartEpoch: spawning " + herbivoreCount + " herbivores");
        for (int i = 0; i < herbivoreCount; i++)
        {
            SpawnHerbivore(gv);
        }
        epochRunning = true;
        currentTurn = 0;
    }

    public void StartEpoch()
    {
        Debug.Log("[SimulationManager] StartEpoch");
    }

    public void StopEpoch()
    {
        Debug.Log("[SimulationManager] StopEpoch");
        DestroyCreatedBrains(clearAgents: false);
        epochRunning = false;
    }
}
