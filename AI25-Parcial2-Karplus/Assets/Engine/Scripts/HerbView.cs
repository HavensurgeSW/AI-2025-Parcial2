using UnityEngine;
using KarplusParcial1.RTSElements;
using KarplusParcial1.Graph;

public class HerbView : MonoBehaviour
{
    public Herbivore herb;
    void LateUpdate()
    {     
        this.transform.position = new Vector3(herb.pos.X, herb.pos.Y, herb.pos.Z);
    }
    private void Start()
    {
        //herb.Start();
    }
    private void OnDestroy()
    {
       // herb.OnDestroy();
    }

    public void CreateAgent(SimulationManager sm, GraphView gv, Brainframe bf,
                Brainframe moveToFoodBrain, Brainframe moveToEscapeBrain, Brainframe eatFoodBrain) { 
        herb = new Herbivore(sm, gv, bf,moveToFoodBrain, moveToEscapeBrain, eatFoodBrain);
    }
}