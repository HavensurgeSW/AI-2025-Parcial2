using System.Numerics;

namespace MKFinal.Navigation.Graph
{
    public class MapNode : INode, INode<Vector2>
    {
        public NodeTerrain Terrain { get; private set; }
        public NodeResource Resource { get; set; }
        public int OccupantCount { get; private set; }

        private Vector2 coordinate;

        public MapNode() { }

        public MapNode(Vector2 coord, NodeTerrain terrain, NodeResource resource = NodeResource.None)
        {
            coordinate = coord;
            Terrain = terrain;
            Resource = resource;
        }

        public void SetCoordinate(Vector2 coordinateType) => coordinate = coordinateType;
        public Vector2 GetCoordinate() => coordinate;

        public bool IsPlains()   => Terrain == NodeTerrain.Plains;
        public bool IsLake() => Terrain == NodeTerrain.Water;
        public bool IsMountain() => Terrain == NodeTerrain.Mountain;
        public bool IsDesert()   => Terrain == NodeTerrain.Desert;
        public bool IsBlocked()  => Terrain == NodeTerrain.Water;

        public void AddOccupant()    => OccupantCount++;
        public void RemoveOccupant() { if (OccupantCount > 0) OccupantCount--; }
    }

    public enum NodeTerrain
    {
        Plains,
        Mountain,
        Desert,
        Water
    }

    public enum NodeResource
    {
        None,
        GoldMine,
        Tree
    }

    public interface INode
    {
        bool IsPlains();
        bool IsLake();
        bool IsMountain();
        bool IsDesert();
        bool IsBlocked();
    }

    public interface INode<Coordinate>
    {
        void SetCoordinate(Coordinate coordinateType);
        Coordinate GetCoordinate();
    }
}

//Proposed map

//int[,] map = new int[20, 20]
//{
//    { 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0 },
//    { 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0 },
//    { 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 2, 0, 0 },
//    { 1, 1, 0, 0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 2, 0, 0 },
//    { 1, 1, 1, 0, 1, 0, 0, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0 },
//    { 1, 0, 0, 0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 2, 2, 0, 0, 0, 0, 0 },
//    { 0, 0, 0, 0, 0, 0, 1, 2, 0, 3, 0, 0, 1, 2, 0, 0, 0, 3, 0, 0 },
//    { 0, 0, 0, 1, 1, 0, 0, 2, 0, 3, 3, 0, 2, 0, 0, 0, 0, 0, 0, 0 },
//    { 0, 0, 0, 0, 0, 0, 0, 0, 2, 3, 0, 2, 2, 0, 1, 1, 0, 0, 0, 0 },
//    { 0, 0, 2, 1, 0, 0, 0, 0, 0, 3, 3, 3, 0, 2, 0, 1, 1, 0, 0, 1 },
//    { 0, 0, 0, 2, 1, 0, 3, 0, 0, 0, 3, 3, 3, 2, 0, 0, 0, 0, 0, 0 },
//    { 0, 0, 0, 0, 0, 0, 0, 3, 3, 0, 3, 3, 3, 3, 0, 0, 1, 0, 0, 0 },
//    { 0, 0, 0, 1, 0, 0, 0, 3, 3, 0, 3, 3, 3, 2, 0, 0, 1, 1, 2, 0 },
//    { 0, 0, 0, 1, 1, 0, 0, 0, 3, 3, 0, 3, 0, 3, 0, 0, 0, 0, 0, 0 },
//    { 0, 0, 0, 0, 0, 1, 0, 0, 0, 3, 0, 0, 0, 3, 0, 0, 0, 0, 0, 2 },
//    { 0, 2, 0, 0, 0, 0, 1, 0, 0, 3, 0, 0, 0, 0, 0, 0, 1, 2, 2, 2 },
//    { 0, 0, 1, 2, 0, 0, 1, 0, 2, 0, 0, 0, 1, 0, 0, 1, 2, 2, 2, 2 },
//    { 0, 0, 2, 2, 0, 1, 0, 0, 0, 0, 0, 0, 1, 2, 2, 2, 2, 2, 2, 2 },
//    { 0, 0, 2, 0, 0, 0, 2, 0, 0, 0, 0, 0, 2, 2, 2, 2, 2, 1, 2, 2 },
//    { 0, 0, 0, 0, 0, 2, 2, 0, 0, 0, 1, 0, 2, 2, 2, 2, 2, 2, 2, 2 }
//};

