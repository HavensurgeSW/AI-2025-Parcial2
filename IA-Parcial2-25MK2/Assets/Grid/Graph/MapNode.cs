using System.Numerics;
using MKFinal.World;

namespace MKFinal.Navigation.Graph
{
    public class MapNode : INode, INode<Vector2>
    {
        public NodeTerrain Terrain { get; private set; }
        public int OccupantCount { get; private set; }

        private Vector2 coordinate;
        private ResourceNode resourceNode;

        public MapNode()
        {
        }

        public MapNode(Vector2 coordinate, NodeTerrain terrain, ResourceNode resourceNode = null)
        {
            this.coordinate = coordinate;
            Terrain = terrain;
            ResourceNode = resourceNode;
        }

        public void SetCoordinate(Vector2 coordinate)
        {
            this.coordinate = coordinate;
        }

        public Vector2 GetCoordinate()
        {
            return coordinate;
        }

        public bool IsPlains() => Terrain == NodeTerrain.Plains;
        public bool IsLake() => Terrain == NodeTerrain.Water;
        public bool IsMountain() => Terrain == NodeTerrain.Mountain;
        public bool IsDesert() => Terrain == NodeTerrain.Desert;
        public bool IsBlocked() => Terrain == NodeTerrain.Water;

        public void AddOccupant()
        {
            OccupantCount++;
        }

        public void RemoveOccupant()
        {
            if (OccupantCount > 0)
                OccupantCount--;
        }

        public ResourceNode ResourceNode
        {
            get => resourceNode;
            set
            {
                if (value == null)
                {
                    resourceNode = null;
                    return;
                }

                bool isValidTerrain = value.Kind switch
                {
                    ResourceKind.Gold => Terrain == NodeTerrain.Mountain,
                    ResourceKind.Wood => Terrain == NodeTerrain.Plains,
                    ResourceKind.Food => Terrain == NodeTerrain.Water,
                    _ => false
                };

                if (!isValidTerrain)
                {
                    throw new System.InvalidOperationException(
                        $"Cannot place a {value.Kind} resource on {Terrain} terrain.");
                }

                resourceNode = value;
            }
        }
    }

    public enum NodeTerrain
    {
        Plains,
        Mountain,
        Desert,
        Water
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

