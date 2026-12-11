using System;

namespace MKFinal.Entities
{
    public class Inventory
    {
        public const int DefaultCapacityPerResource = 15;

        private int gold;
        private int wood;
        private int food;

        public int CapacityPerResource { get; }
        public int FoodCapacity { get; }
        public int Gold => gold;
        public int Wood => wood;
        public int Food => food;
        public int RemainingFoodCapacity => FoodCapacity - food;

        public Inventory(int capacityPerResource = DefaultCapacityPerResource)
            : this(capacityPerResource, DefaultCapacityPerResource)
        {
        }

        public Inventory(int capacityPerResource, int foodCapacity)
        {
            CapacityPerResource = capacityPerResource;
            FoodCapacity = foodCapacity;
        }

        public bool AddGold(int amount)
        {
            if (amount > 0)
                gold += Math.Min(amount, CapacityPerResource - gold);

            return IsGoldFull;
        }

        public bool AddWood(int amount)
        {
            if (amount > 0)
                wood += Math.Min(amount, CapacityPerResource - wood);

            return IsWoodFull;
        }

        public bool AddFood(int amount)
        {
            if (amount > 0)
                food += Math.Min(amount, FoodCapacity - food);

            return IsFoodFull;
        }

        public bool TryConsumeFood(int amount)
        {
            if (amount <= 0)
                return true;

            if (food < amount)
                return false;

            food -= amount;
            return true;
        }

        public bool TryConsumeMaterials(int goldAmount, int woodAmount)
        {
            if (goldAmount < 0 || woodAmount < 0 ||
                gold < goldAmount || wood < woodAmount)
            {
                return false;
            }

            gold -= goldAmount;
            wood -= woodAmount;
            return true;
        }

        public void Clear()
        {
            gold = 0;
            wood = 0;
            food = 0;
        }

        public bool IsGoldFull => gold >= CapacityPerResource;
        public bool IsWoodFull => wood >= CapacityPerResource;
        public bool IsFoodFull => food >= FoodCapacity;
        public bool IsAnyFull => IsGoldFull || IsWoodFull || IsFoodFull;
    }
}