using IA_Library_MK2.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Unity.Burst.Intrinsics;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.VersionControl;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;
using static Unity.Collections.AllocatorManager;
using static UnityEditor.Rendering.CameraUI;
using static UnityEngine.GraphicsBuffer;

namespace Assets
{
//1.	Enable genetic evolution: the population is 5 and the elite count is 5, leaving no room for crossover or mutation.Reduce the elite count below the population size.
//2.	Fix movement and collision handling: CarnMoveState can move past a herbivore during a multi-step turn, and it may reward a planned position even when MoveTo() blocks the move. Check the actual position and target collision after each step.
//3.	Balance movement and hunt rewards: penalize moving farther as well as rewarding progress, and make the kill/eat reward outweigh the total movement-shaping reward.
//4.	Audit fitness aggregation: ApplyFitness() folds move/eat rewards into the state brain, then the epoch code sums all three brains’ fitness.Confirm that this double-counting is intended.
//5.	Normalize inputs and align the network outputs with the actions: some coordinates are raw, the eat brain has an unused input and output, and state-action outputs are interpreted inconsistently.
//6.	Stabilize target selection: the nearest herbivore can change while the movement state retains its previous distance, which can produce misleading progress rewards. Lock the target during pursuit or reset the distance when the target changes.
}
