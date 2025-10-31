using UnityEngine;

public class TrainableEntity
{
  ECSEntity ECSEntity { get; set; }
  public TrainableEntity()
  {
        ECSEntity = new ECSEntity();
        Debug.Log("BASE TrainableEntity created");
  }
}

