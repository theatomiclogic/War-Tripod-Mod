// Editor-side stand-in for Unturned's vanilla component (same namespace, class and fields). Never ships.
using System.Collections; using UnityEngine; using UnityEngine.Events;
namespace SDG.Unturned
{
    public class TimerEventHook : MonoBehaviour
    {
        public UnityEvent OnTimerTriggered; public float DefaultDuration; public bool DefaultLooping; IEnumerator co;
        public void SetTimer(float duration) { SetTimer(duration, false); }
        public void SetTimer(float duration, bool looping) { CancelTimer(); if (gameObject.activeInHierarchy) { co = Run(duration, looping); StartCoroutine(co); } }
        public void SetDefaultTimer() { SetTimer(DefaultDuration, DefaultLooping); }
        public void CancelTimer() { if (co != null) StopCoroutine(co); co = null; }
        IEnumerator Run(float d, bool loop) { do { yield return new WaitForSeconds(d); OnTimerTriggered.Invoke(); } while (loop); co = null; }
    }
}
