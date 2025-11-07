using KarplusParcial1.FSM.States;
using KarplusParcial1.RTSElements;
using System;
using UnityEngine;

public class Food
{

    public int maxFood = 5;
    public int currentFood;
    public Vector2Int Position { get; }
    public event Action<Food> OnDepleted;

    public Food() {
        maxFood = 5;
        currentFood = maxFood;
    }
    public Food(Vector2Int position)
    {
        this.maxFood = 5;
        this.currentFood = maxFood;
        this.Position = position;
    }

    public int Eat(int amount) {
        int eaten = Mathf.Min(amount, currentFood);
        currentFood -= eaten;

        if (currentFood <= 0)
        {
            OnDepleted?.Invoke(this);
        }

        return currentFood;
    }
}
