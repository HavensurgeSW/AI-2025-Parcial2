using System;
using MKUtil;


namespace IA_Library_MK2.Entities
{
    //public class Plant
    //{
    //    public int maxFood = 5;
    //    public int currentFood;

    //    public Vector2 position;

    //    public bool isDepleted = false;
    //    public event Action<Plant> OnDepleted;
    //    public Vector2 Position { get; }

    //    Plant()
    //    {
    //        currentFood = maxFood;
    //        position = new Vector2(0, 0);
    //    }

    //    public Plant(Vector2 position)
    //    {
    //        this.maxFood = 5;
    //        this.currentFood = maxFood;
    //        this.position = position;
    //    }

    //    public int Eat(int amount)
    //    {
    //        int eaten = Math.Min(amount, currentFood);
    //        currentFood -= eaten;

    //        if (currentFood <= 0)
    //        {
    //            isDepleted = true;
    //            OnDepleted?.Invoke(this);
    //        }

    //        return currentFood;
    //    }

    //    public void Die()
    //    {
    //        isDepleted = true;
    //        OnDepleted?.Invoke(this);
    //    }
    //}
}
