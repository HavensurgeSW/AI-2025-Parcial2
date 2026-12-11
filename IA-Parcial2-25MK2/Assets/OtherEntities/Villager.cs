using MKFinal.FSM.Core;
using MKFinal.Entities.States;
using MKFinal.Utils;
using System.Numerics;
using MKFinal.Navigation.Graph;
using MKFinal.Navigation;
using MKFinal.World;
using System;

namespace MKFinal.Entities
{
    public class Villager : BaseEntity
    {
        public const int CarryCapacityPerResource = 15;
        public const int CarryCapacityFood = 30;

        public Villager(Vector2 position, int moveSpeed, Graph<MapNode> graph)
            : base(position, moveSpeed, graph, CarryCapacityPerResource, CarryCapacityFood)
        {
            fsm = new FSM<State, Flags>(State.Idle);
            fsm.AddState<VillagerIdle>(State.Idle);

            fsm.AddState<VillagerMoveToTarget>(State.MoveToTarget,
                onTickParameters: () => new object[] {
                    new Action<Vector2>((v) => this.position = v), // move callback
                    Time.deltaTime
                },
                onEnterParameters: () => new object[] {
                    graph.GetNodeAt(this.position), // start node
                    this.targetPosition,            // destination MapNode (set via SetTargetPosition)
                    graph,
                    PathfinderMovementType.Villager
                });

            fsm.AddState<VillagerMoveToTown>(State.MoveToTown,
                onTickParameters: () => new object[] {
                    new Action<Vector2>((v) => this.position = v), // move callback
                    Time.deltaTime
                },
                onEnterParameters: () => new object[] {
                    graph.GetNodeAt(this.position), // start node
                    this.townCenter.Location,       // destination MapNode
                    graph,                           // graph
                    PathfinderMovementType.Villager
                });

            fsm.AddState<VillagerExtract>(State.Extracting,
                onTickParameters: () => new object[] { this.inventory, 1.0f },
                onEnterParameters: () => new object[] { this.currentResource, this.inventory, this.id });

            fsm.AddState<VillagerDepositing>(State.Depositing,
                onEnterParameters: () => new object[] {
                    this.inventory,
                    this.townCenter,
                    this.currentResource
                });

            fsm.AddState<VillagerSeekingRefuge>(State.Fleeing,
                onTickParameters: () => new object[] {
                    new Action<Vector2>((v) => this.position = v), // move callback
                    Time.deltaTime
                },
                onEnterParameters: () => new object[] {
                    graph.GetNodeAt(this.position), // start node
                    this.townCenter.Location,       // destination MapNode
                    graph,                           // graph
                    PathfinderMovementType.Villager

                });
            fsm.AddState<VillagerSheltered>(State.Sheltered);

            fsm.SetTransition(State.Idle, Flags.OnSpawned, State.MoveToTarget);
            fsm.SetTransition(State.MoveToTarget, Flags.OnTargetReach, State.Extracting);
            fsm.SetTransition(State.Extracting, Flags.OnInventoryFull, State.MoveToTown);
            fsm.SetTransition(State.MoveToTown, Flags.OnTargetReach, State.Depositing);
            fsm.SetTransition(State.Depositing, Flags.OnDepositComplete, State.MoveToTarget);

            // Fleeing transitions
            fsm.SetTransition(State.Idle, Flags.AlarmRaised, State.Fleeing);
            fsm.SetTransition(State.MoveToTarget, Flags.AlarmRaised, State.Fleeing);
            fsm.SetTransition(State.Extracting, Flags.AlarmRaised, State.Fleeing);
            fsm.SetTransition(State.Depositing, Flags.AlarmRaised, State.Fleeing);
            fsm.SetTransition(State.MoveToTown, Flags.AlarmRaised, State.Fleeing);
            fsm.SetTransition(
                State.Fleeing,
                Flags.OnTargetReach,
                State.Sheltered,
                () => townCenter?.TryShelter(this));

            fsm.SetTransition(
                State.Sheltered,
                Flags.AlarmCleared,
                State.MoveToTarget,
                () => townCenter?.ReleaseFromShelter(this));

            // No available work spot transitions
            fsm.SetTransition(State.Idle, Flags.OnNoAvailableWorkSpot, State.Idle);
            fsm.SetTransition(State.MoveToTarget, Flags.OnNoAvailableWorkSpot, State.Idle);
            fsm.SetTransition(State.Extracting, Flags.OnTargetDepleted, State.MoveToTown);
            fsm.SetTransition(State.Depositing, Flags.OnTargetDepleted, State.Idle);
        }

        public void Tick(float deltaTime)
        {
            if (currentResource != null && currentResource.IsDepleted)
                townCenter?.TryAssignResourceNode(this);

            currentDeltaTime = deltaTime;
            fsm.Tick();
        }



        public void TriggerFlag(Flags flag)
        {
            fsm.Transition(flag);
        }

        public bool TryAssignResource(ResourceNode resource)
        {
            MapNode startNode = graph.GetNodeAt(position);
            if (!TryReserveReachableWorkSpot(resource, startNode, out MapNode workSpot))
                return false;

            ResourceNode previousResource = currentResource;
            currentResource = resource;

            if (!ReferenceEquals(previousResource, resource))
                previousResource?.ReleaseReservation(id);

            SetTargetPosition(workSpot);
            return true;
        }
    }
}
