// Editor-side stand-in: same namespace, class and serialized fields as the game's component, so the bundled prefab resolves to the real one.
using UnityEngine;

namespace SDG.Unturned
{
    public class EngineCurvesComponent : MonoBehaviour
    {
        public AnimationCurve engineRpmToTorqueCurve;
        public AnimationCurve engineRpmMismatchTorqueReductionCurve;
        public bool useEngineRpmMismatchTorqueReductionCurve;
    }
}
