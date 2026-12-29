// Editor-side stand-in for Unturned's vanilla component of the same name: same namespace, class
// name and serialized fields as Assembly-CSharp in Unturned 3.26.3.13 (see Study/decomp), so a
// prefab built here resolves to the real component when the game loads the bundle. One class per
// file, named after the class: Unity only links a MonoScript to the class matching its file name.
using UnityEngine;
using UnityEngine.Events;

namespace SDG.Unturned
{
    [AddComponentMenu("Unturned/Weather Event Hook")]
    public class WeatherEventHook : MonoBehaviour
    {
        public UnityEvent OnDay;
        public UnityEvent OnNight;
        public UnityEvent OnFullMoonBegin;
        public UnityEvent OnFullMoonEnd;
        public UnityEvent OnRainBegin;
        public UnityEvent OnRainEnd;
        public UnityEvent OnSnowBegin;
        public UnityEvent OnSnowEnd;
    }
}
