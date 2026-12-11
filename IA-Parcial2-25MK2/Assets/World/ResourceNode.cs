using System;
using System.Collections.Generic;
using MKFinal.Navigation.Graph;

namespace MKFinal.World
{
    public enum ResourceKind
    {
        Gold,
        Wood,
        Food
    }

    public sealed class ResourceGatherRule
    {
        public float UnitsPerSecond { get; }
        public int UnitsPerFood { get; }

        public ResourceGatherRule(float unitsPerSecond, int unitsPerFood)
        {
            UnitsPerSecond = unitsPerSecond;
            UnitsPerFood = unitsPerFood;
        }
    }

    public static class ResourceGatherRules
    {
        public static ResourceGatherRule Get(ResourceKind kind) =>
            kind switch
            {
                ResourceKind.Gold => new ResourceGatherRule(unitsPerSecond: 1.0f, unitsPerFood: 3),
                ResourceKind.Wood => new ResourceGatherRule(unitsPerSecond: 1.0f, unitsPerFood: 5),
                ResourceKind.Food => new ResourceGatherRule(unitsPerSecond: 1.0f / 3.0f, unitsPerFood: 3),
                _ => throw new ArgumentOutOfRangeException(nameof(kind))
            };
    }

    public class ResourceNode
    {
        private readonly object reservationLock = new();
        private readonly object foodStockpileLock = new();
        private readonly List<MapNode> neighbors = new();
        private readonly Dictionary<MapNode, Guid> spotReservations = new();
        private readonly Dictionary<Guid, MapNode> workerReservations = new();

        private int foodStockpile;

        public ResourceKind Kind { get; }
        public int Amount { get; private set; }

        public int FoodStockpile
        {
            get
            {
                lock (foodStockpileLock)
                    return foodStockpile;
            }
        }

        public IReadOnlyList<MapNode> AvailableNeighbors
        {
            get
            {
                lock (reservationLock)
                {
                    var availableNeighbors = new List<MapNode>();

                    foreach (MapNode neighbor in neighbors)
                    {
                        if (!spotReservations.ContainsKey(neighbor))
                            availableNeighbors.Add(neighbor);
                    }

                    return availableNeighbors;
                }
            }
        }

        public const int MaxCaravansPerNode = 2;

        private readonly HashSet<Guid> caravanReservations = new();

        public int AssignedCaravanCount
        {
            get
            {
                lock (reservationLock)
                    return caravanReservations.Count;
            }
        }

        public ResourceNode(ResourceKind kind, int initialAmount, IEnumerable<MapNode> neighbors)
        {
            if (neighbors == null)
                throw new ArgumentNullException(nameof(neighbors));

            Kind = kind;
            Amount = Math.Max(0, initialAmount);

            foreach (MapNode neighbor in neighbors)
            {
                if (neighbor != null && !this.neighbors.Contains(neighbor))
                    this.neighbors.Add(neighbor);
            }
        }

        public bool IsDepleted => Amount <= 0;

        public bool TryReserve(Guid workerId, out MapNode workSpot)
        {
            workSpot = null;

            if (workerId == Guid.Empty || IsDepleted)
                return false;

            lock (reservationLock)
            {
                if (workerReservations.TryGetValue(workerId, out workSpot))
                    return true;

                foreach (MapNode neighbor in neighbors)
                {
                    if (spotReservations.ContainsKey(neighbor))
                        continue;

                    ReserveSpot(workerId, neighbor);
                    workSpot = neighbor;
                    return true;
                }
            }

            return false;
        }

        public bool TryReserveSpot(Guid workerId, MapNode workSpot)
        {
            if (workerId == Guid.Empty || workSpot == null || IsDepleted)
                return false;

            lock (reservationLock)
            {
                if (workerReservations.TryGetValue(workerId, out MapNode existingSpot))
                    return ReferenceEquals(existingSpot, workSpot);

                if (!neighbors.Contains(workSpot) || spotReservations.ContainsKey(workSpot))
                    return false;

                ReserveSpot(workerId, workSpot);
                return true;
            }
        }

        public void ReleaseReservation(Guid workerId)
        {
            lock (reservationLock)
            {
                if (workerReservations.Remove(workerId, out MapNode workSpot))
                    spotReservations.Remove(workSpot);
            }
        }

        public int Extract(int requested)
        {
            if (requested <= 0 || IsDepleted)
                return 0;

            int taken = Math.Min(requested, Amount);
            Amount -= taken;

            if (IsDepleted)
                Depleted?.Invoke(this);

            return taken;
        }

        public bool TryDeposit(int amount)
        {
            if (amount <= 0 || amount > int.MaxValue - Amount)
                return false;

            Amount += amount;
            return true;
        }

        public bool TryDepositFood(int amount)
        {
            if (amount <= 0)
                return false;

            lock (foodStockpileLock)
            {
                if (amount > int.MaxValue - foodStockpile)
                    return false;

                foodStockpile += amount;
                return true;
            }
        }

        public int WithdrawFood(int amount)
        {
            if (amount <= 0)
                return 0;

            lock (foodStockpileLock)
            {
                int withdrawn = Math.Min(amount, foodStockpile);
                foodStockpile -= withdrawn;
                return withdrawn;
            }
        }

        private void ReserveSpot(Guid workerId, MapNode workSpot)
        {
            spotReservations.Add(workSpot, workerId);
            workerReservations.Add(workerId, workSpot);
        }

        public bool TryReserveCaravan(Guid caravanId)
        {
            if (caravanId == Guid.Empty || IsDepleted)
                return false;

            lock (reservationLock)
            {
                if (caravanReservations.Contains(caravanId))
                    return true;

                if (caravanReservations.Count >= MaxCaravansPerNode)
                    return false;

                return caravanReservations.Add(caravanId);
            }
        }

        public bool ReleaseCaravanReservation(Guid caravanId)
        {
            if (caravanId == Guid.Empty)
                return false;

            lock (reservationLock)
                return caravanReservations.Remove(caravanId);
        }

        public event Action<ResourceNode, Guid> WorkerStarted;
        public event Action<ResourceNode> Depleted;

        public void NotifyWorkerStarted(Guid workerId)
        {
            if (workerId == Guid.Empty || IsDepleted)
                return;

            WorkerStarted?.Invoke(this, workerId);
        }
    }
}
