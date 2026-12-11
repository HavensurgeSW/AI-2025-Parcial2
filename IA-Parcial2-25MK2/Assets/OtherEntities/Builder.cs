using System;
using System.Numerics;
using MKFinal.Entities.States;
using MKFinal.FSM.Core;
using MKFinal.Navigation;
using MKFinal.Navigation.Graph;
using MKFinal.Utils;
using MKFinal.World;

namespace MKFinal.Entities
{
    public class Builder : BaseEntity
    {
        private Wonder assignedWonder;
        private MapNode assignedWorkSpot;
        public Builder(Vector2 position, int moveSpeed, Graph<MapNode> graph) : base(position, moveSpeed, graph)
        {
            fsm = new FSM<State, Flags>(State.Idle);
            fsm.AddState<BuilderIdle>(State.Idle);

            fsm.AddState<BuilderMoveToTarget>(
                State.MoveToTarget,
                onTickParameters: () => new object[]
                {
                    new Action<Vector2>(value => this.position = value),
                    currentDeltaTime
                },
                onEnterParameters: () => new object[]
                {
                    graph.GetNodeAt(this.position),
                    targetPosition,
                    graph,
                    PathfinderMovementType.Builder
                });

            fsm.AddState<BuilderBuilding>(
                State.Building,
                onEnterParameters: () => new object[]
                {
                    assignedWonder,
                    inventory,
                    id,
                    graph.GetNodeAt(this.position)
                },
                onTickParameters: () => new object[]
                {
                    currentDeltaTime
                });

            fsm.AddState<VillagerSeekingRefuge>(
                State.Fleeing,
                onTickParameters: () => new object[]
                {
                    new Action<Vector2>(value => this.position = value),
                    currentDeltaTime
                },
                onEnterParameters: () => new object[]
                {
                    graph.GetNodeAt(this.position),
                    townCenter?.Location,
                    graph,
                    PathfinderMovementType.Builder
                });

            fsm.AddState<VillagerSheltered>(State.Sheltered);

            fsm.SetTransition(State.Idle, Flags.OnSpawned, State.MoveToTarget);
            fsm.SetTransition(State.Idle, Flags.AlarmRaised, State.Fleeing);
            fsm.SetTransition(State.MoveToTarget, Flags.OnTargetReach, State.Building);
            fsm.SetTransition(State.MoveToTarget, Flags.AlarmRaised, State.Fleeing);
            fsm.SetTransition(State.Building, Flags.OnTargetReach, State.Idle);
            fsm.SetTransition(State.Building, Flags.OnNoAvailableWorkSpot, State.Idle);
            fsm.SetTransition(State.Building, Flags.AlarmRaised, State.Fleeing);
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

        public bool AssignWonder(Wonder wonder, MapNode workSpot)
        {
            if (wonder == null || workSpot == null || wonder.IsComplete)
                return false;

            if (ReferenceEquals(wonder, assignedWonder))
                return ReferenceEquals(workSpot, assignedWorkSpot);

            if (!wonder.TryReserveWorkSpot(id, workSpot))
                return false;

            assignedWonder?.ReleaseWorkSpot(id);
            assignedWonder = wonder;
            assignedWorkSpot = workSpot;
            SetTargetPosition(workSpot);
            return true;
        }

        public void Tick()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime < 0.0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime))
                throw new ArgumentOutOfRangeException(nameof(deltaTime));

            currentDeltaTime = deltaTime;
            fsm.Tick();
        }

        public void TriggerFlag(Flags flag)
        {
            fsm.Transition(flag);
        }
    }
}