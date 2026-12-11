using MKFinal.FSM.Core;
using MKFinal.Navigation;
using MKFinal.Navigation.Graph;
using MKFinal.World;
using System.Numerics;
using System.Collections.Generic;
using System;

namespace MKFinal.Entities.States
{
    public class BuilderIdle : State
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

    public class BuilderMoveToTarget : State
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
                PathfinderMovementType.Builder);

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
                    //Console.WriteLine($"[FSM] Enter MoveToTarget. Start: {startNode.GetCoordinate().X},{startNode.GetCoordinate().Y}");
                    if (destinationNode != null)
                        //Console.WriteLine($"[FSM] Target: {destinationNode.GetCoordinate().X},{destinationNode.GetCoordinate().Y}");
                        if (path == null) ;
                    //Console.WriteLine("[FSM] No path found on enter.");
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
           
                currentIndex++;

                // If we have arrived at the last node, raise flag
                if (currentIndex >= path.Count)
                {
                    OnFlag?.Invoke(MKFinal.Entities.BaseEntity.Flags.OnTargetReach);
                   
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
               
            });
            behaviourActions.SetTransitionBehaviour(() => { });
            return behaviourActions;
        }
    }

    public class BuilderBuilding : State
    {
        private const float SecondsPerContribution = 30.0f;

        private Wonder wonder;
        private Inventory builderInventory;
        private Guid builderId;
        private float elapsedSeconds;
        private bool hasReservedWorkSpot;

        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            wonder = parameters != null && parameters.Length > 0
                ? parameters[0] as Wonder
                : null;

            builderInventory = parameters != null && parameters.Length > 1
                ? parameters[1] as Inventory
                : null;

            builderId = parameters != null && parameters.Length > 2 && parameters[2] is Guid id
                ? id
                : Guid.Empty;

            var workSpot = parameters != null && parameters.Length > 3
                ? parameters[3] as MapNode
                : null;

            elapsedSeconds = 0.0f;
            hasReservedWorkSpot =
                wonder != null &&
                builderInventory != null &&
                wonder.TryReserveWorkSpot(builderId, workSpot);

            var behaviourActions = new BehaviourActions();
            behaviourActions.SetTransitionBehaviour(() =>
            {
                if (wonder?.IsComplete == true)
                    OnFlag?.Invoke(BaseEntity.Flags.OnTargetReach);
                else if (!hasReservedWorkSpot)
                    OnFlag?.Invoke(BaseEntity.Flags.OnNoAvailableWorkSpot);
            });

            return behaviourActions;
        }

        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            float deltaTime = parameters != null &&
                              parameters.Length > 0 &&
                              parameters[0] is float value
                ? value
                : 0.0f;

            var behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                if (!hasReservedWorkSpot || wonder == null || builderInventory == null)
                    return;

                if (wonder.IsComplete)
                {
                    OnFlag?.Invoke(BaseEntity.Flags.OnTargetReach);
                    return;
                }

                elapsedSeconds += Math.Max(0.0f, deltaTime);

                while (elapsedSeconds >= SecondsPerContribution)
                {
                    if (!wonder.TryAdvanceProgress(builderInventory))
                    {
                        if (wonder.IsComplete)
                            OnFlag?.Invoke(BaseEntity.Flags.OnTargetReach);
                        else
                            elapsedSeconds = SecondsPerContribution;

                        return;
                    }

                    elapsedSeconds -= SecondsPerContribution;

                    if (wonder.IsComplete)
                    {
                        OnFlag?.Invoke(BaseEntity.Flags.OnTargetReach);
                        return;
                    }
                }
            });

            behaviourActions.SetTransitionBehaviour(() => { });
            return behaviourActions;
        }

        public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
        {
            var behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
                wonder?.ReleaseWorkSpot(builderId);
                hasReservedWorkSpot = false;
                elapsedSeconds = 0.0f;
            });
            behaviourActions.SetTransitionBehaviour(() => { });
            return behaviourActions;
        }
    }
}