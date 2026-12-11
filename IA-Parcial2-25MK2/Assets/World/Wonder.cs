using System;
using System.Collections.Generic;
using System.Numerics;
using MKFinal.Entities;
using MKFinal.Navigation.Graph;

namespace MKFinal.World
{
    public class Wonder
    {
        private const int GoldCostPerNode = 200;
        private const int WoodCostPerNode = 400;
        private const int ProgressPerContribution = 1;

        private readonly object constructionLock = new();
        private readonly List<MapNode> footprint = new();
        private readonly Dictionary<MapNode, Guid> workSpotReservations = new();
        private readonly Dictionary<Guid, MapNode> builderWorkSpots = new();

        //PENDING Sacarle el parametro al constructor de Inventory y dejarlo vacio para default
        private readonly Inventory inventory = new Inventory(WoodCostPerNode);
        private int progressPercentage;

        public Inventory Inventory => inventory;

        public int ProgressPercentage
        {
            get
            {
                lock (constructionLock)
                    return progressPercentage;
            }
        }

        public bool IsComplete => ProgressPercentage >= 100;

        public IReadOnlyList<MapNode> Footprint => footprint;

        public Wonder(IEnumerable<MapNode> footprint)
        {
            if (footprint == null)
                throw new ArgumentNullException(nameof(footprint));

            foreach (MapNode node in footprint)
            {
                if (node == null)
                    throw new ArgumentException("The Wonder footprint cannot contain null nodes.", nameof(footprint));

                if (!node.IsPlains())
                    throw new ArgumentException("Every Wonder footprint node must be plains.", nameof(footprint));

                if (this.footprint.Contains(node))
                    throw new ArgumentException("The Wonder footprint cannot contain duplicate nodes.", nameof(footprint));

                this.footprint.Add(node);
            }

            if (this.footprint.Count != 1 && this.footprint.Count != 4)
                throw new ArgumentException("A Wonder must occupy either one node or four nodes.", nameof(footprint));
        }

        public bool TryReserveWorkSpot(Guid builderId, MapNode workSpot)
        {
            if (builderId == Guid.Empty || workSpot == null)
                return false;

            lock (constructionLock)
            {
                if (progressPercentage >= 100 || footprint.Contains(workSpot))
                    return false;

                if (builderWorkSpots.TryGetValue(builderId, out MapNode existingSpot))
                    return ReferenceEquals(existingSpot, workSpot);

                if (!IsOrthogonallyAdjacentToFootprint(workSpot) ||
                    workSpotReservations.ContainsKey(workSpot))
                {
                    return false;
                }

                workSpotReservations.Add(workSpot, builderId);
                builderWorkSpots.Add(builderId, workSpot);
                return true;
            }
        }

        public void ReleaseWorkSpot(Guid builderId)
        {
            if (builderId == Guid.Empty)
                return;

            lock (constructionLock)
            {
                if (builderWorkSpots.Remove(builderId, out MapNode workSpot))
                    workSpotReservations.Remove(workSpot);
            }
        }

        public bool TryDepositMaterials(int gold, int wood)
        {
            if (gold < 0 || wood < 0)
                return false;

            lock (constructionLock)
            {
                if (progressPercentage >= 100 ||
                        gold > inventory.CapacityPerResource - inventory.Gold ||
                    wood > inventory.CapacityPerResource - inventory.Wood)
                {
                    return false;
                }

                inventory.AddGold(gold);
                inventory.AddWood(wood);
                return true;
            }
        }

        public bool TryAdvanceProgress(Inventory builderInventory)
        {
            if (builderInventory == null)
                return false;

            lock (constructionLock)
            {
                if (progressPercentage >= 100)
                    return false;

                int goldRequired = footprint.Count * GoldCostPerNode / 100;
                int woodRequired = footprint.Count * WoodCostPerNode / 100;

                if (inventory.Gold < goldRequired ||
                    inventory.Wood < woodRequired ||
                    builderInventory.Food < 1)
                {
                    return false;
                }

                if (!builderInventory.TryConsumeFood(1))
                    return false;

                if (!inventory.TryConsumeMaterials(goldRequired, woodRequired))
                {
                    builderInventory.AddFood(1);
                    return false;
                }

                progressPercentage += ProgressPerContribution;
                return true;
            }
        }

        private bool IsOrthogonallyAdjacentToFootprint(MapNode workSpot)
        {
            Vector2 workCoordinate = workSpot.GetCoordinate();

            foreach (MapNode footprintNode in footprint)
            {
                Vector2 footprintCoordinate = footprintNode.GetCoordinate();
                float distance =
                    Math.Abs(workCoordinate.X - footprintCoordinate.X) +
                    Math.Abs(workCoordinate.Y - footprintCoordinate.Y);

                if (distance == 1.0f)
                    return true;
            }

            return false;
        }
    }
}