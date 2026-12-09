using MKFinal.World;
using MKFinal.FSM.Core;
using MKFinal.Navigation;
using MKFinal.Navigation.Graph;
using System.Collections.Generic;
using System.Numerics;

namespace MKFinal.Entities.States
{
    public class VillagerIdle : State {
        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {

            });

            behaviourActions.SetTransitionBehaviour(() =>
            {

            });

            return behaviourActions;
        }
        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {

            });

            behaviourActions.SetTransitionBehaviour(() =>
            {
                            
            });

            return behaviourActions;
        }
        public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
            });
            behaviourActions.SetTransitionBehaviour(() =>
            {
            });
            return behaviourActions;
        }
    }

    public class VillagerMoveToTarget : State
    {
        private MapNode startNode = new MapNode();
        private MapNode destinationNode = new MapNode();
        private Graph<MapNode> graph = new Graph<MapNode>();
        private Pathfinder<MapNode> pathfinder;
        private List<MapNode> path;
        private int currentIndex; 

        // OnEnter expects: (MapNode start, MapNode destination, Graph<MapNode> graph)
        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            startNode = parameters[0] as MapNode;
            destinationNode = parameters[1] as MapNode;
            graph = parameters[2] as Graph<MapNode>;

            pathfinder = new Pathfinder<MapNode>(graph?.nodes, 0, 0, (int)graph.GetGraphDimensions().X, (int)graph.GetGraphDimensions().Y);

            path = null;
            currentIndex = 0;
            if (startNode != null && destinationNode != null && graph != null)
            {
                path = pathfinder.FindPath(startNode, destinationNode, graph.nodes);
            }

            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {

            });
            behaviourActions.SetTransitionBehaviour(() => { });
            return behaviourActions;
        }

        // OnTick expects: (Action<Vector2> moveCallback, float deltaTime)
        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            var moveCallback = parameters.Length > 0 ? parameters[0] as Action<Vector2> : null;

            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                if (path == null || moveCallback == null)
                    return;

                // If we've already consumed all nodes, trigger target reached
                if (currentIndex >= path.Count)
                {
                    OnFlag?.Invoke(MKFinal.Entities.BaseEntity.Flags.OnTargetReach);
                    return;
                }

                // Move one step along path
                var next = path[currentIndex];
                var coord = next.GetCoordinate();
                moveCallback(coord); // request entity to move
                Console.WriteLine($"[FSM] Villager moved to {coord.X},{coord.Y}");
                currentIndex++;

                // If we have arrived at the last node, raise flag
                if (currentIndex >= path.Count)
                {
                    OnFlag?.Invoke(MKFinal.Entities.BaseEntity.Flags.OnTargetReach);
                    Console.WriteLine("[FSM] Villager reached target.");
                }
            });
            behaviourActions.SetTransitionBehaviour(() => {
            
            });
            return behaviourActions;
        }

        public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                Console.WriteLine("[FSM] Exiting MoveToTarget");
            });
            behaviourActions.SetTransitionBehaviour(() => { });
            return behaviourActions;
        }
    }

    public class VillagerMoveToTown : State
    {
        private MapNode startNode = new MapNode();
        private MapNode destinationNode = new MapNode();
        private Graph<MapNode> graph = new Graph<MapNode>();
        private Pathfinder<MapNode> pathfinder;
        private List<MapNode> path;
        private int currentIndex;

        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            startNode = parameters[0] as MapNode;
            destinationNode = parameters[1] as MapNode;
            graph = parameters[2] as Graph<MapNode>;

            pathfinder = new Pathfinder<MapNode>(graph?.nodes, 0, 0, (int)graph.GetGraphDimensions().X, (int)graph.GetGraphDimensions().Y);

            path = null;
            currentIndex = 0;
            if (startNode != null && destinationNode != null && graph != null)
            {
                path = pathfinder.FindPath(startNode, destinationNode, graph.nodes);
            }

            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                if (startNode != null)
                    Console.WriteLine($"[FSM] Enter MoveToTown. Start: {startNode.GetCoordinate().X},{startNode.GetCoordinate().Y}");
                if (destinationNode != null)
                    Console.WriteLine($"[FSM] Target: {destinationNode.GetCoordinate().X},{destinationNode.GetCoordinate().Y}");
                if (path == null)
                    Console.WriteLine("[FSM] No path found on enter.");
            });
            behaviourActions.SetTransitionBehaviour(() => { });
            return behaviourActions;
        }

        // OnTick expects: (Action<Vector2> moveCallback, float deltaTime)
        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            var moveCallback = parameters.Length > 0 ? parameters[0] as Action<Vector2> : null;

            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                if (path == null || moveCallback == null)
                    return;

                // If we've already consumed all nodes, trigger target reached
                if (currentIndex >= path.Count)
                {
                    OnFlag?.Invoke(MKFinal.Entities.BaseEntity.Flags.OnTargetReach);
                    return;
                }

                // Move one step along path
                var next = path[currentIndex];
                var coord = next.GetCoordinate();
                moveCallback(coord); // request entity to move
                Console.WriteLine($"[FSM] Villager moved to {coord.X},{coord.Y}");
                currentIndex++;

                // If we have arrived at the last node, raise flag
                if (currentIndex >= path.Count)
                {
                    OnFlag?.Invoke(MKFinal.Entities.BaseEntity.Flags.OnTargetReach);
                    Console.WriteLine("[FSM] Villager reached Town.");
                }
            });
            behaviourActions.SetTransitionBehaviour(() => {

            });
            return behaviourActions;
        }

        public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                Console.WriteLine("[FSM] Exiting MoveToTown");
            });
            behaviourActions.SetTransitionBehaviour(() => { });
            return behaviourActions;
        }
    }

    public class VillagerSeekingRefuge : State
    {
        private MapNode startNode = new MapNode();
        private MapNode destinationNode = new MapNode();
        private Graph<MapNode> graph = new Graph<MapNode>();
        private Pathfinder<MapNode> pathfinder;
        private List<MapNode> path;
        private int currentIndex;

        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            startNode = parameters[0] as MapNode;
            destinationNode = parameters[1] as MapNode;
            graph = parameters[2] as Graph<MapNode>;

            pathfinder = new Pathfinder<MapNode>(graph?.nodes, 0, 0, (int)graph.GetGraphDimensions().X, (int)graph.GetGraphDimensions().Y);

            path = null;
            currentIndex = 0;
            if (startNode != null && destinationNode != null && graph != null)
            {
                path = pathfinder.FindPath(startNode, destinationNode, graph.nodes);
            }

            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                if (startNode != null)
                    Console.WriteLine($"[FSM] Enter SeekingRefuge. Start: {startNode.GetCoordinate().X},{startNode.GetCoordinate().Y}");
                if (destinationNode != null)
                    Console.WriteLine($"[FSM] Target: {destinationNode.GetCoordinate().X},{destinationNode.GetCoordinate().Y}");
                if (path == null)
                    Console.WriteLine("[FSM] No path found on enter.");
            });
            behaviourActions.SetTransitionBehaviour(() => { });
            return behaviourActions;
        }

        // OnTick expects: (Action<Vector2> moveCallback, float deltaTime)
        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            var moveCallback = parameters.Length > 0 ? parameters[0] as Action<Vector2> : null;

            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                if (path == null || moveCallback == null)
                    return;

                // If we've already consumed all nodes, trigger target reached
                if (currentIndex >= path.Count)
                {
                    OnFlag?.Invoke(BaseEntity.Flags.OnTargetReach);
                    return;
                }

                // Move one step along path
                var next = path[currentIndex];
                var coord = next.GetCoordinate();
                moveCallback(coord); // request entity to move
                Console.WriteLine($"[FSM] Villager moved to {coord.X},{coord.Y}");
                currentIndex++;

                // If we have arrived at the last node, raise flag
                if (currentIndex >= path.Count)
                {
                    OnFlag?.Invoke(BaseEntity.Flags.OnTargetReach);
                    Console.WriteLine("[FSM] Villager reached Safety.");
                }
            });
            behaviourActions.SetTransitionBehaviour(() => {

            });
            return behaviourActions;
        }

        public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                Console.WriteLine("[FSM] Exiting SeekingRefuge");
            });
            behaviourActions.SetTransitionBehaviour(() => { });
            return behaviourActions;
        }
    }
    public class VillagerExtract : State
    {
        private ResourceNode resource;
        private Inventory inventory;
        private Guid villagerId;
        private ResourceGatherRule gatherRule;
        private float gatherAccumulator = 0.0f;
        private int unitsSinceLastFoodCost;

        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            resource = parameters.Length > 0 ? parameters[0] as ResourceNode : null;
            inventory = parameters.Length > 1 ? parameters[1] as Inventory : null;
            villagerId = parameters.Length > 2 ? (Guid)parameters[2] : Guid.Empty;
            gatherRule = resource != null ? ResourceGatherRules.Get(resource.Kind) : null;
            gatherAccumulator = 0.0f;
            unitsSinceLastFoodCost = 0;

            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                if (resource != null)
                {
                    resource.TryReserveSpot(villagerId, resource.AvailableNeighbors.FirstOrDefault());
                    //resource.TryReserve(villagerId);
                    Console.WriteLine($"[FSM] Enter Extract. Resource: {resource.Kind}, Amount: {resource.Amount}");
                }
            });
            behaviourActions.SetTransitionBehaviour(() => { });
            return behaviourActions;
        }

        // OnTick expects: (Inventory inventory, float delta)
        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            inventory = parameters[0] as Inventory;
            float delta = (float)parameters[1];

            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                if (inventory == null || resource == null)
                    return;

                if (inventory.IsAnyFull)
                {
                    OnFlag?.Invoke(BaseEntity.Flags.OnInventoryFull);
                    return;
                }
                else if (resource.IsDepleted)
                {
                    OnFlag?.Invoke(BaseEntity.Flags.OnTargetDepleted);
                    return;
                }

                if (gatherRule == null)
                    gatherRule = ResourceGatherRules.Get(resource.Kind);

                gatherAccumulator += delta * gatherRule.UnitsPerSecond;

                int unitsToExtract = (int)gatherAccumulator;
                int extracted = 0;

                while (extracted < unitsToExtract && resource.Amount > 0)
                {
                    bool foodDue = gatherRule.UnitsPerFood > 0 &&
                        unitsSinceLastFoodCost + 1 >= gatherRule.UnitsPerFood;

                    if (foodDue)
                    {
                        int foodFromStockpile = resource.WithdrawFood(1);
                        if (foodFromStockpile == 0 && !inventory.TryConsumeFood(1))
                            break;
                    }

                    int taken = resource.Extract(1);
                    if (taken <= 0)
                        break;

                    extracted += taken;
                    gatherAccumulator -= 1.0f;

                    if (gatherRule.UnitsPerFood > 0)
                    {
                        unitsSinceLastFoodCost = foodDue
                            ? 0
                            : unitsSinceLastFoodCost + 1;
                    }
                }

                if (extracted <= 0)
                    return;

                switch (resource.Kind)
                {
                    case ResourceKind.Gold:
                        inventory.AddGold(extracted);
                        break;
                    case ResourceKind.Wood:
                        inventory.AddWood(extracted);
                        break;
                    case ResourceKind.Food:
                        inventory.AddFood(extracted);
                        break;
                }

                Console.WriteLine(
                    $"[FSM] Extracted {extracted} {resource.Kind}. Inventory now: " +
                    $"Gold={inventory.Gold}, Wood={inventory.Wood}, Food={inventory.Food}");

                if (inventory.IsAnyFull)
                    OnFlag?.Invoke(MKFinal.Entities.BaseEntity.Flags.OnInventoryFull);
            });

            behaviourActions.SetTransitionBehaviour(() => { });
            return behaviourActions;
        }

        public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                if (resource != null)
                    resource.ReleaseReservation(villagerId);
            });
            behaviourActions.SetTransitionBehaviour(() => { });
            return behaviourActions;
        }
    }

    public class VillagerWaitForResource : State
    {
        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
            });
            behaviourActions.SetTransitionBehaviour(() =>
            {
            });
            return behaviourActions;
        }
        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
            });
            behaviourActions.SetTransitionBehaviour(() =>
            {
            });
            return behaviourActions;
        }
        public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
            });
            behaviourActions.SetTransitionBehaviour(() =>
            {
            });
            return behaviourActions;
        }
    }
    public class VillagerDepositing : State
    {
        private Inventory inventory;
        private TownCenter townCenter;
        private ResourceNode resource;

        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            inventory = parameters[0] as Inventory;
            townCenter = parameters[1] as TownCenter;
            resource = parameters[2] as ResourceNode;

            bool depositSucceeded = false;

            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                depositSucceeded = TryDepositResources();
            });
            behaviourActions.SetTransitionBehaviour(() =>
            {
                CompleteDeposit(depositSucceeded);
            });
            return behaviourActions;
        }

        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            bool depositSucceeded = false;

            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                depositSucceeded = TryDepositResources();
            });
            behaviourActions.SetTransitionBehaviour(() =>
            {
                CompleteDeposit(depositSucceeded);
            });
            return behaviourActions;
        }

        public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                inventory = null;
                townCenter = null;
            });
            behaviourActions.SetTransitionBehaviour(() => { });
            return behaviourActions;
        }

        private bool TryDepositResources()
        {
            if (inventory == null || townCenter == null)
                return false;

            if (!townCenter.TryDepositResources(
                inventory.Gold,
                inventory.Wood,
                inventory.Food))
            {
                return false;
            }

            inventory.Clear();
            return true;
        }

        private void CompleteDeposit(bool depositSucceeded)
        {
            if (!depositSucceeded)
                return;

            int foodNeeded = Inventory.DefaultCapacityPerResource - inventory.Food;
            int foodWithdrawn = townCenter.WithdrawFood(foodNeeded);
            inventory.AddFood(foodWithdrawn);

            OnFlag?.Invoke(resource == null || resource.IsDepleted ? BaseEntity.Flags.OnTargetDepleted : BaseEntity.Flags.OnDepositComplete);
        }
    }

    public class VillagerSheltered : State
    {
        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {

            });

            behaviourActions.SetTransitionBehaviour(() =>
            {

            });

            return behaviourActions;
        }
        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {

            });

            behaviourActions.SetTransitionBehaviour(() =>
            {

            });

            return behaviourActions;
        }
        public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
        {
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
            });
            behaviourActions.SetTransitionBehaviour(() =>
            {
            });
            return behaviourActions;
        }
    }
}
