using System;
using System.Collections.Generic;
using MKFinal.Entities;
using MKFinal.Navigation.Graph;

namespace MKFinal.World
{
    public enum TownUnitType
    {
        Villager,
        Constructor,
        Caravan
    }

    public class TownCenter
    {
        public const int ShelterCapacity = 20;

        private Graph<MapNode> graph;
        private List<BaseEntity> units = new List<BaseEntity>();
        private List<Guid> shelteredUnitIds = new List<Guid>();

        public MapNode Location { get; }
        public IReadOnlyList<BaseEntity> Units => units;
        public int Gold { get; private set; }
        public int Wood { get; private set; }
        public int Food { get; private set; }
        public int ShelteredCount => shelteredUnitIds.Count;

        public TownCenter(MapNode location, Graph<MapNode> graph)
        {

            MapNode graphLocation = graph.GetNodeAt(location.GetCoordinate());
            if (graphLocation == null)
                throw new ArgumentException("The town center must be located on a node in the graph.", nameof(location));

            Location = graphLocation;
            this.graph = graph;
        }

        public bool TryDepositResources(int gold, int wood, int food)
        {
            if (gold < 0 || wood < 0 || food < 0)
                return false;

            if (gold > int.MaxValue - Gold ||
                wood > int.MaxValue - Wood ||
                food > int.MaxValue - Food)
            {
                return false;
            }

            Gold += gold;
            Wood += wood;
            Food += food;
            return true;
        }

        public bool TryCreateUnit(
       TownUnitType unitType,
       Func<MapNode, BaseEntity> factory,
       out BaseEntity unit)
        {
            unit = null;

            (int foodCost, int goldCost, int woodCost) = GetTrainingCost(unitType);
            if (Food < foodCost || Gold < goldCost || Wood < woodCost)
                return false;

            MapNode spawnNode = FindSpawnNode(unitType);
            if (spawnNode == null)
                return false;

            BaseEntity createdUnit = factory(spawnNode);
            if (createdUnit == null)
                return false;

            createdUnit.SetTownCenter(this);
            Food -= foodCost;
            Gold -= goldCost;
            Wood -= woodCost;
            units.Add(createdUnit);
            unit = createdUnit;
            createdUnit.NotifySpawned();
            return true;
        }

        public bool CreateStartingPopulation(
            Func<MapNode, BaseEntity> villagerFactory,
            Func<MapNode, BaseEntity> caravanFactory,
            Func<MapNode, BaseEntity> constructorFactory)
        {
            var startingUnits = new List<BaseEntity>(7);

            if (!CreateInitialUnits(5, TownUnitType.Villager, villagerFactory, startingUnits) ||
                !CreateInitialUnits(1, TownUnitType.Caravan, caravanFactory, startingUnits) ||
                !CreateInitialUnits(1, TownUnitType.Constructor, constructorFactory, startingUnits))
            {
                return false;
            }

            units.AddRange(startingUnits);

            foreach (BaseEntity startingUnit in startingUnits)
                startingUnit.NotifySpawned();

            return true;
        }

        public bool TryShelter(BaseEntity unit)
        {
            if (!units.Contains(unit) ||
                shelteredUnitIds.Contains(unit.id) ||
                ShelteredCount >= ShelterCapacity)
            {
                return false;
            }

            shelteredUnitIds.Add(unit.id);
            return true;
        }

        public bool ReleaseFromShelter(BaseEntity unit)
        {   
            return shelteredUnitIds.Remove(unit.id);
        }

        public void ReleaseAllFromShelter()
        {
            shelteredUnitIds.Clear();
        }

        private bool CreateInitialUnits(
            int count,
            TownUnitType unitType,
            Func<MapNode, BaseEntity> factory,
            List<BaseEntity> createdUnits)
        {
            for (int i = 0; i < count; i++)
            {
                MapNode spawnNode = FindSpawnNode(unitType);
                if (spawnNode == null)
                    return false;

                BaseEntity unit = factory(spawnNode);
                if (unit == null)
                    return false;

                unit.SetTownCenter(this);
                createdUnits.Add(unit);
            }

            return true;
        }

        private MapNode FindSpawnNode(TownUnitType unitType)
        {
            foreach (MapNode node in graph.nodes)
            {
                var coordinate = node.GetCoordinate();
                var townCoordinate = Location.GetCoordinate();

                float distance = Math.Abs(coordinate.X - townCoordinate.X) +
                                 Math.Abs(coordinate.Y - townCoordinate.Y);

                if (distance != 1 || node.IsBlocked())
                    continue;

                if (unitType == TownUnitType.Caravan && node.IsMountain())
                    continue;

                return node;
            }

            return null;
        }

        private static (int Food, int Gold, int Wood) GetTrainingCost(TownUnitType unitType)
        {
            return unitType switch
            {
                TownUnitType.Villager => (10, 5, 2),
                TownUnitType.Constructor => (10, 8, 15),
                TownUnitType.Caravan => (5, 20, 30)                
            };
        }

        public int WithdrawFood(int amount)
        {
            if (amount <= 0)
                return 0;

            int withdrawn = Math.Min(amount, Food);
            Food -= withdrawn;
            return withdrawn;
        }
    }
}