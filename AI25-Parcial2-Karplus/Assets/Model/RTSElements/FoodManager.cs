using KarplusParcial1.RTSElements;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;


public class FoodManager
{
    public List<Food> plants = new List<Food>();
    private readonly Dictionary<Vector2Int, Food> byPosition = new Dictionary<Vector2Int, Food>();
    public IReadOnlyList<Food> Plants => plants;
    private readonly List<Food> activePlants = new List<Food>();
    public IReadOnlyList<Food> ActivePlants => activePlants;

    public void AddPlant(Food plant)
    {
        if (plant == null) return;
        if (!byPosition.ContainsKey(plant.Position))
        {
            plants.Add(plant);
            byPosition[plant.Position] = plant;
            plant.OnDepleted += HandlePlantDepleted;
            if (plant.currentFood > 0 && !activePlants.Contains(plant))
            {
                activePlants.Add(plant);
            }
        }
    }

    private void HandlePlantDepleted(Food food) { 
        activePlants.Remove(food);
    }

    public void CreatePlants(int count, Vector2Int areaSize) {
        for (int i = 0; i < count; i++)
        {
            Vector2Int pos;
            do
            {
                pos = new Vector2Int(UnityEngine.Random.Range(0, areaSize.x), UnityEngine.Random.Range(7, areaSize.y));
            } while (byPosition.ContainsKey(pos));
            Food food = new Food(pos);
            AddPlant(food);
        }
    }

    public bool RemovePlantAt(Vector2Int pos)
    {
        if (byPosition.TryGetValue(pos, out Food plant))
        {
            plants.Remove(plant);
            activePlants.Remove(plant);
            byPosition.Remove(pos);
            plant.OnDepleted -= HandlePlantDepleted;
            return true;
        }
        return false;
    }

    public Food FindNearest(Vector2Int origin)
    {
        Food best = null;
        int bestDist = int.MaxValue;
        foreach (var p in plants)
        {
            if (p == null) continue;
            int dist = Mathf.Abs(p.Position.x - origin.x) + Mathf.Abs(p.Position.y - origin.y);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = p;
            }
        }
        return best;
    }

    public Food GetPlantAt(Vector2Int pos)
    {
        byPosition.TryGetValue(pos, out var food);
        return food;
    }
}
