using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Assets
{
//    MKGRID TO GRAPH<MAPPED NODE> MIGRATION PENDINGS
//1.	MAKE THE GRAPH THE WORLD MODEL
//•	Assets/GameManager.cs: Replace MKGrid creation with Graph<MapNode> and pass the graph into Simulation.
//•	Assets/Simulation.cs: Replace the MKGrid field and constructor parameter with Graph<MapNode>.Use the graph as the source of map dimensions and resource locations.
//•	Assets/Grid/Graph/Graph.cs: Fix graph dimensions.BuildMapFromArray clears and fills nodes but leaves the stored dimensions at the default 10 x 10. Ensure graph construction and dimension reporting agree.

//2.	REPRESENT WOOD ON GRAPH NODES
//•	Assets/Grid/Graph/MapNode.cs: Add a ResourceNode reference to each node that can contain wood.Decide whether to remove or retain the existing NodeResource enum. Avoid having it conflict with the attached resource object.
//•	Assets/Simulation.cs: Replace plant creation and regeneration with wood ResourceNode placement.Keep depleted nodes on the graph with Amount == 0, and skip them when selecting targets.
//•	Use ResourceNode.Extract to harvest wood. Construct each resource with suitable neighboring work spots, respecting blocked terrain if terrain is in use.

//3.	MIGRATE AGENT TYPES AND MOVEMENT
//•	Assets/Entities/AI_Agent.cs: Replace MKGrid grid with Graph<MapNode> graph and update its constructor.
//•	Assets/Entities/Herbivore.cs and Assets/Entities/Carnivore.cs: Update constructor signatures and replace grid.gridSize usage with graph dimensions.
//•	Assets/Entities/HerbStates.cs: Replace Plant targets and Plant.Eat calls with the selected wood ResourceNode and harvesting behavior.
//•	Centralize coordinate conversion.Agent positions use MKUtil.Vector2, while MapNode coordinates use System.Numerics.Vector2.

//4.	REPLACE PLANT LOOKUP AND PRESENTATION
//•	Assets/Simulation.cs: Replace plant nearest-position and lookup methods, plus plant-specific spawning, randomization, and recreation methods, with graph-node/resource equivalents.
//•	Assets/GameManager.cs: Draw wood resources from graph nodes instead of iterating grid.plants.Confirm rendering scale still matches graph coordinates and cellSize.
//•	Assets/Grid/Grid.cs and Assets/Entities/Plant.cs: Remove or retire these after all references are migrated.

//5.	CONFIRM GAMEPLAY BEHAVIOR AND VALIDATE
//•	Decide whether successful wood harvesting should preserve the current eating effects: hasEaten, fitness rewards, and reproduction eligibility.
//•	Check Graph<MapNode> pathfinding and movement against blocked nodes.
//•	Search for remaining MKGrid, Plant, gridSize, and grid.plants references, then build.

//SUGGESTED IMPLEMENTATION ORDER
//1.	Fix graph dimensions and add resource representation to MapNode.
//2.	Migrate Simulation.
//3.	Update agents and FSM states.
//4.	Update GameManager and remove old plant/grid code.
}
