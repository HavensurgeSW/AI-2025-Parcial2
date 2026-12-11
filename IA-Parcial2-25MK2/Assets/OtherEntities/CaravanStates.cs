using MKFinal.FSM.Core;
using MKFinal.Navigation;
using MKFinal.Navigation.Graph;
using MKFinal.World;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace MKFinal.Entities.States
{
    public class CaravanIdle : State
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
    public class CaravanMoveToTarget : State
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

            pathfinder = new Pathfinder<MapNode>(
                graph?.nodes,
                0,
                0,
                (int)graph.GetGraphDimensions().X,
                (int)graph.GetGraphDimensions().Y,
                PathfinderMovementType.Caravan);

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
                    Console.WriteLine($"[FSM] Enter MoveToTarget. Start: {startNode.GetCoordinate().X},{startNode.GetCoordinate().Y}");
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
                Console.WriteLine($"[FSM] Caravan moved to {coord.X},{coord.Y}");
                currentIndex++;

                // If we have arrived at the last node, raise flag
                if (currentIndex >= path.Count)
                {
                    OnFlag?.Invoke(MKFinal.Entities.BaseEntity.Flags.OnTargetReach);
                    Console.WriteLine("[FSM] Caravan reached target.");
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

    public class CaravanMoveToTown : State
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

            pathfinder = new Pathfinder<MapNode>(
                graph?.nodes,
                0,
                0,
                (int)graph.GetGraphDimensions().X,
                (int)graph.GetGraphDimensions().Y,
                PathfinderMovementType.Caravan);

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
                Console.WriteLine($"[FSM] Caravan moved to {coord.X},{coord.Y}");
                currentIndex++;

                // If we have arrived at the last node, raise flag
                if (currentIndex >= path.Count)
                {
                    OnFlag?.Invoke(MKFinal.Entities.BaseEntity.Flags.OnTargetReach);
                    Console.WriteLine("[FSM] Caravan reached target.");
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

    public class CaravanDeposit : State
    {
        private Inventory inventory;
        private ResourceNode destination;

        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            inventory = parameters[0] as Inventory;
            destination = parameters[1] as ResourceNode;

            bool depositSucceeded = false;
            var behaviourActions = new BehaviourActions();

            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                depositSucceeded = TryDepositFood();
            });

            behaviourActions.SetTransitionBehaviour(() =>
            {
                if (depositSucceeded)
                    OnFlag?.Invoke(BaseEntity.Flags.OnDepositComplete);
            });

            return behaviourActions;
        }

        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            bool depositSucceeded = false;
            var behaviourActions = new BehaviourActions();

            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                depositSucceeded = TryDepositFood();
            });

            behaviourActions.SetTransitionBehaviour(() =>
            {
                if (depositSucceeded)
                    OnFlag?.Invoke(BaseEntity.Flags.OnDepositComplete);
            });

            return behaviourActions;
        }

        public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
        {
            var behaviourActions = new BehaviourActions();

            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                inventory = null;
                destination = null;
            });

            behaviourActions.SetTransitionBehaviour(() => { });

            return behaviourActions;
        }

        private bool TryDepositFood()
        {
            if (inventory == null ||
                destination == null ||
                destination.IsDepleted ||
                inventory.Food <= 0)
            {
                return false;
            }

            int foodAmount = inventory.Food;

            if (!inventory.TryConsumeFood(foodAmount))
                return false;

            if (destination.TryDepositFood(foodAmount))
                return true;

            inventory.AddFood(foodAmount);
            return false;
        }
    }

    public class CaravanExtract : State
    {
        private Inventory inventory;
        private TownCenter townCenter;

        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            inventory = parameters[0] as Inventory;
            townCenter = parameters[1] as TownCenter;

            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
            });

            return behaviourActions;
        }

        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            bool loadCompleted = false;
            Func<bool> canLoadFood = parameters[2] as Func<bool>;

            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                if (inventory == null ||
                    townCenter == null ||
                    canLoadFood == null ||
                    !canLoadFood())
                {
                    return;
                }

                int foodCapacity = inventory.RemainingFoodCapacity;
                int withdrawnFood = townCenter.WithdrawFood(foodCapacity);

                if (withdrawnFood > 0)
                    inventory.AddFood(withdrawnFood);

                loadCompleted = inventory.Food > 0;
            });
            behaviourActions.SetTransitionBehaviour(() =>
            {
                if (loadCompleted)
                    OnFlag?.Invoke(BaseEntity.Flags.OnInventoryFull);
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
    }
}
