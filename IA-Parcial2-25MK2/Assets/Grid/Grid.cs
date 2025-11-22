using System;
using System.Collections.Generic;
using IA_Library_MK2.Entities;
using MKUtil;

namespace IA_Library_MK2.Grid
{
    public class MKGrid
    {
        public Vector2 gridSize;
        public float cellSize;

        public List<Plant> plants = new List<Plant>();

        private Random random = new Random();
        public MKGrid(Vector2 gridSize, float cellSize)
        {
            this.gridSize = gridSize;
            this.cellSize = cellSize;
        }
        public MKGrid(int x, int y, float cellsize)
        {
            this.gridSize = new Vector2(x, y);
            this.cellSize = cellsize;
        }

        public Vector2 GetRandomValuePositionGrid()
        {
            int xIndex = random.Next(0, (int)gridSize.x);
            int yIndex = random.Next(0, (int)gridSize.y);

            float x = xIndex * cellSize + cellSize / 2;
            float y = yIndex * cellSize + cellSize / 2;

            return new Vector2((int)x, (int)y);
        }

        public Plant GetPlantAtCoord(Vector2 coord)
        {
            return plants.Find(p => p.position.x == coord.x && p.position.y == coord.y);
        }

        public Vector2 GetRandomCellIndex()
        {
            int xIndex = random.Next(0, (int)gridSize.x);
            int yIndex = random.Next(0, (int)gridSize.y);
            return new Vector2(xIndex, yIndex);
        }

        void CreatePlants()
        {

        }

        public void AddPlant(Plant plant)
        {
            if (plant == null) return;
            // subscribe to depletion so grid can remove the plant automatically
            plant.OnDepleted += Plant_OnDepleted;
            plants.Add(plant);
        }

        public bool RemovePlant(Plant plant)
        {
            if (plant == null) return false;
            bool removed = plants.Remove(plant);
            if (removed)
            {
                plant.OnDepleted -= Plant_OnDepleted;
            }
            return removed;
        }

        private void Plant_OnDepleted(Plant plant)
        {
            if (plant == null) return;
            // Ensure we unsubscribe first to avoid re-entrancy or multiple calls
            plant.OnDepleted -= Plant_OnDepleted;
            RemovePlant(plant);
        }

        public List<Vector2> GetPlantPositions()
        {
            List<Vector2> positions = new List<Vector2>(plants.Count);
            foreach (var p in plants)
            {
                positions.Add(p.position);
            }
            return positions;
        }

        public Plant GetNearestPlant(Vector2 position)
        {
            Plant best = null;
            double bestDistSq = double.MaxValue;

            foreach (var plant in plants)
            {
                var dx = plant.position.x - position.x;
                var dy = plant.position.y - position.y;
                double distSq = (double)dx * dx + (double)dy * dy;

                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = plant;
                }
            }

            return best;
        }
        public Vector2 NearestPlantByGrid(Vector2 origin)
        {
            if (plants == null || plants.Count == 0)
                return new Vector2(-1, -1);

            double bestDistSq = double.MaxValue;
            Vector2 bestPos = new Vector2(-1, -1);

            foreach (var plant in plants)
            {
                var dx = plant.position.x - origin.x;
                var dy = plant.position.y - origin.y;
                double distSq = (double)dx * dx + (double)dy * dy;

                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestPos = plant.position;
                }
            }

            return bestPos;
        }



    }
}

namespace MKUtil {
    public struct Vector2
    {
        public int x;
        public int y;
        public Vector2(int x, int y)
        {
            this.x = x;
            this.y = y;
        }
    }

    public static class MKMath
    {
        public static float Sigmoid(float a, float p)
        {
            return (float)Math.Tanh(a / p);
        }
        public static int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                value = min;
            }
            else if (value > max)
            {
                value = max;
            }

            return value;
        }

        public static float GetLinearDistanceFrom(Vector2 origin, Vector2 target)
        {
            return (float)Math.Sqrt(Math.Pow(target.x - origin.x, 2) + Math.Pow(target.y - origin.y, 2));
        }
    }


    public class MoveUtil
    {
        public float positiveHalf;
        public float negativeHalf;

        public Vector2 GetDir(float x)
        {
            Vector2 dir = new Vector2();
            if (x > positiveHalf)
            {
                dir = new Vector2(1, 0);
            }
            else if (x < positiveHalf && x > 0)
            {
                dir = new Vector2(-1, 0);
            }
            else if (x < 0 && x < negativeHalf)
            {
                dir = new Vector2(0, 1);
            }
            else if (x < negativeHalf)
            {
                dir = new Vector2(0, -1);
            }
            return dir;
        }
        public Vector2 GetDirOnOutput(int choice) {

            Vector2 dir = new Vector2();
            if (choice == 1)
            {
                dir = new Vector2(1, 0);
            }
            else if (choice == 2)
            {
                dir = new Vector2(-1, 0);
            }
            else if (choice == 3)
            {
                dir = new Vector2(0, 1);
            }
            else if (choice == 4)
            {
                dir = new Vector2(0, -1);
            }
            return dir;
        }
    }

}
