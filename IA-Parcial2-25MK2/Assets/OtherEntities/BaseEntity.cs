using MKFinal.FSM.Core;
using MKFinal.Navigation;
using MKFinal.Navigation.Graph;
using System.Numerics;
using System.Collections.Generic;
using MKFinal.World;
using System;

namespace MKFinal.Entities
{
    public class BaseEntity
    {
        public int moveSpeed;
        public float currentDeltaTime;
        public Vector2 position;
        public Guid id;

        public Inventory inventory;
        public ResourceNode currentResource;
        protected TownCenter townCenter;
        protected MapNode targetPosition;

        protected Graph<MapNode> graph;

        protected FSM<State, Flags> fsm;

        private bool spawnNotified;

        public BaseEntity(
            Vector2 position,
            int moveSpeed,
            Graph<MapNode> graph,
            int inventoryCapacityPerResource = Inventory.DefaultCapacityPerResource,
            int inventoryFoodCapacity = Inventory.DefaultCapacityPerResource)
        {
            this.position = position;
            this.moveSpeed = moveSpeed;
            this.graph = graph;
            this.id = Guid.NewGuid();
            inventory = new Inventory(inventoryCapacityPerResource, inventoryFoodCapacity);
        }

        public void SetTargetPosition(MapNode target)
        {
            targetPosition = target;

            if (spawnNotified && targetPosition != null)
                fsm?.Transition(Flags.OnSpawned);
        }

        public void SetTownCenter(TownCenter townCenter) {
            this.townCenter = townCenter;
        }

        public void NotifySpawned()
        {
            spawnNotified = true;

            if (targetPosition != null)
                fsm?.Transition(Flags.OnSpawned);
        }

        protected bool TryReserveReachableWorkSpot(ResourceNode resource,MapNode startNode, out MapNode workSpot)
        {
            workSpot = null;

            Pathfinder <MapNode> pathfinder = new Pathfinder<MapNode>(graph?.nodes, 0, 0, (int)graph.GetGraphDimensions().X, (int)graph.GetGraphDimensions().Y);
            var reachableSpots = new List<(MapNode Spot, int PathLength)>();

            foreach (MapNode candidate in resource.AvailableNeighbors)
            {
                List<MapNode> path = pathfinder.FindPath(
                    startNode,
                    candidate,
                    graph.nodes);

                if (path != null)
                    reachableSpots.Add((candidate, path.Count));
            }

            reachableSpots.Sort(
                (left, right) => left.PathLength.CompareTo(right.PathLength));

            foreach (var candidate in reachableSpots)
            {
                if (!resource.TryReserveSpot(id, candidate.Spot))
                    continue;

                workSpot = candidate.Spot;
                return true;
            }

            return false;
        }


        public void NotifyAlarmRaised()
        {
            fsm?.Transition(Flags.AlarmRaised);
        }

        public void NotifyAlarmCleared()
        {
            fsm?.Transition(Flags.AlarmCleared);
        }

        public enum State
        {
            MoveToTarget,
            MoveToTown,
            Depositing,
            Extracting,
            Building,
            Fleeing,
            Waiting,
            Sheltered,
            Eating,
            Idle
        }

        public enum Flags
        {
            OnInventoryEmpty,
            OnInventoryFull,
            OnTargetReach,
            OnReachedTown,
            OnSpawned,
            OnTargetDepleted,
            OnStomachEmpty,
            AlarmRaised,
            AlarmCleared,
            OnNoAvailableWorkSpot,
            OnDepositComplete
        }
    }
}
