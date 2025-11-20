using UnityEngine;
using IA_Library_MK2.Entities;

public class HerbivoreView : MonoBehaviour
{
    public Herbivore h;

    void Start()
    {
        h = new Herbivore();
    }
}
