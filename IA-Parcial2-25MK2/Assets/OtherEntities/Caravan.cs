using MKFinal.FSM.Core;
using MKFinal.Entities.States;
using MKFinal.Utils;
using MKFinal.Navigation.Graph;
using MKFinal.World;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace MKFinal.Entities
{
    public class Caravan : BaseEntity
    {
        public const int DefaultCarryCapacityPerResource = 30;

        private ResourceNode assignedFoodNode;

        public ResourceKind CargoKind { get; }
        public ResourceNode AssignedFoodNode => assignedFoodNode;

        public Caravan(
            Vector2 position,
            int moveSpeed,
            Graph<MapNode> graph,
            ResourceKind cargoKind)
            : base(position, moveSpeed, graph, DefaultCarryCapacityPerResource)
        {
            if (!Enum.IsDefined(typeof(ResourceKind), cargoKind))
                throw new ArgumentOutOfRangeException(nameof(cargoKind));

            CargoKind = cargoKind;

            fsm = new FSM<State, Flags>(State.Idle);
            fsm.AddState<CaravanIdle>(State.Idle);
            fsm.AddState<CaravanMoveToTarget>(State.MoveToTarget,
                onTickParameters: () => new object[]
                {
                    new Action<Vector2>(value => this.position = value),
                    Time.deltaTime
                },
                onEnterParameters: () => new object[]
                {
                    graph.GetNodeAt(this.position),
                    targetPosition,
                    graph
                });

            fsm.AddState<CaravanDeposit>(
                State.Depositing,
                onEnterParameters: () => new object[] { inventory, currentResource },
                onTickParameters: () => new object[] { inventory, currentResource });

            fsm.AddState<CaravanMoveToTown>(State.MoveToTown,
                onTickParameters: () => new object[]
                {
                    new Action<Vector2>(value => this.position = value),
                    Time.deltaTime
                },
                onEnterParameters: () => new object[]
                {
                    graph.GetNodeAt(this.position),
                    townCenter?.Location,
                    graph
                });
            fsm.AddState<CaravanExtract>(
                State.Extracting,
                onEnterParameters: () => new object[] { inventory, townCenter },
                onTickParameters: () => new object[] { inventory, townCenter });
            fsm.AddState<VillagerSeekingRefuge>(
                State.Fleeing,
                onTickParameters: () => new object[]
                {
                    new Action<Vector2>(value => this.position = value),
                    Time.deltaTime
                },
                onEnterParameters: () => new object[]
                {
                    graph.GetNodeAt(this.position),
                    townCenter?.Location,
                    graph
                });
            fsm.AddState<VillagerSheltered>(State.Sheltered);

            fsm.SetTransition(State.Idle, Flags.OnSpawned, State.MoveToTarget);
            fsm.SetTransition(State.MoveToTarget, Flags.OnTargetReach, State.Depositing);
            fsm.SetTransition(State.Depositing, Flags.OnInventoryEmpty, State.MoveToTown);
            fsm.SetTransition(State.MoveToTown, Flags.OnTargetReach, State.Extracting);

            fsm.SetTransition(State.Depositing, Flags.OnDepositComplete, State.MoveToTown);
            fsm.SetTransition(State.Extracting, Flags.OnInventoryFull, State.MoveToTarget);


            fsm.SetTransition(State.Idle, Flags.AlarmRaised, State.Fleeing);
            fsm.SetTransition(State.MoveToTarget, Flags.AlarmRaised, State.Fleeing);
            fsm.SetTransition(State.Depositing, Flags.AlarmRaised, State.Fleeing);
            fsm.SetTransition(State.Extracting, Flags.AlarmRaised, State.Fleeing);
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
        }

        public bool TryClaimFoodNode(ResourceNode node)
        {
            if (CargoKind != ResourceKind.Food || node == null)
                return false;

            if (ReferenceEquals(assignedFoodNode, node))
                return node.TryReserveCaravan(id);

            if (!node.TryReserveCaravan(id))
                return false;

            ResourceNode previousNode = assignedFoodNode;
            assignedFoodNode = node;
            currentResource = node;

            previousNode?.ReleaseCaravanReservation(id);
            return true;
        }

        public bool TryClaimFoodNode(IEnumerable<ResourceNode> candidates)
        {
            if (CargoKind != ResourceKind.Food || candidates == null)
                return false;

            foreach (ResourceNode candidate in candidates)
            {
                if (TryClaimFoodNode(candidate))
                    return true;
            }

            return false;
        }

        public void ReleaseFoodNodeClaim()
        {
            ResourceNode previousNode = assignedFoodNode;
            assignedFoodNode = null;

            if (ReferenceEquals(currentResource, previousNode))
                currentResource = null;

            previousNode?.ReleaseCaravanReservation(id);
        }

        public void Tick()
        {
            fsm.Tick();
        }
    }
}
