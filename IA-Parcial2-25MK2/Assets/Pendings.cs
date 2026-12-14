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
//1.	Audit fitness aggregation: ApplyFitness() folds move/eat rewards into the state brain, then the epoch code sums all three brains’ fitness.Confirm that this double-counting is intended.
//2.	Normalize inputs and align the network outputs with the actions: some coordinates are raw, the eat brain has an unused input and output, and state-action outputs are interpreted inconsistently.
//3.	Stabilize target selection: the nearest herbivore can change while the movement state retains its previous distance, which can produce misleading progress rewards. Lock the target during pursuit or reset the distance when the target changes.
}
