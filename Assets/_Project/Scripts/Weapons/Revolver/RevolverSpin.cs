using UnityEngine;
using NaughtyAttributes;
using Pistol.Audio;
using Pistol.Core;
using Pistol.Items;

namespace Pistol.Weapons.Revolver
{
    // Spinning the open cylinder (LMB while it is open). Goes on Revolver (next to RevolverFire).
    //
    // The flat left palm comes to the side of the cylinder, sweeps along it in the direction it turns and
    // goes back aside; the cylinder starts spinning at the start of the sweep. How far it spins is random
    // (CylinderSpinProfile: from Min to Max Steps, a step = one chamber); it slows down evenly and stops on a
    // chamber, so the chamber under the hammer changes. The spin sound lasts exactly as long as the spin.
    // Closing the cylinder (R) mid-spin: the palm lets go and the cylinder catches on the next chamber.
    [DefaultExecutionOrder(-20)]   // before RevolverClose and ItemGrip: the palm target is fresh this frame, and a close takes over the hand after us
    [RequireComponent(typeof(RevolverFire))]
    public class RevolverSpin : MonoBehaviour, IItemContextUser
    {
        [BoxGroup("Профиль"), Required("Назначьте профиль: раскрутка барабана"), SerializeField, Expandable]
        [Tooltip("Сколько шагов, как долго, звук и движение ладони")]
        CylinderSpinProfile profile;

        [BoxGroup("Подстройка ладони (Play)")]
        [Tooltip("Вкл: при открытом барабане ладонь стоит на барабане и не уходит, барабан не крутится. Правьте поля «Левая ладонь — где и как» в профиле и смотрите сразу. Выключите, когда закончите")]
        public bool holdPalm;
        [BoxGroup("Подстройка ладони (Play)"), Range(0f, 1f), ShowIf("holdPalm")]
        [Tooltip("Где на пути маха держать ладонь: 0 — начало маха, 0.5 — точка касания (Palm Contact), 1 — конец маха")]
        public float holdAt = 0.5f;

        enum Phase { None, Approach, Swipe, Leave }

        [ShowNativeProperty] public bool IsBusy => phase != Phase.None || (cylinder != null && cylinder.IsSpinning);
        [ShowNativeProperty] public string Last => lastSteps > 0 ? $"{lastSteps} шагов, {lastDuration:0.00} с" : "—";

        RevolverFire fire;
        RevolverCylinder cylinder;
        ItemGrip grip;
        GameAudio gameAudio;
        DebugSettings debug;

        Phase phase;
        float phaseTime;
        bool palmSent;              // we hold the left-hand override (and must give it back once)
        bool braked;                // this spin was already told to stop on the next chamber
        bool holding;               // tuning: the palm is held on the cylinder (holdPalm)
        int soundId;
        int lastSteps;
        float lastDuration;

        public void Bind(ItemContext context)
        {
            gameAudio = context.Audio;
            debug = context.Debug;
        }

        // Out of the hands mid-spin: the cylinder stops where it was going, the hand and the sound let go
        public void Unbind()
        {
            Cancel();
            if (cylinder != null) cylinder.FinishSpinNow();
            if (gameAudio != null) gameAudio.Stop(soundId, 0.05f);
            soundId = 0;
            gameAudio = null;
            debug = null;
        }

        void Start()
        {
            fire = GetComponent<RevolverFire>();
            cylinder = GetComponent<RevolverCylinder>();
            grip = GetComponent<ItemGrip>();
            if (profile == null) Debug.LogWarning("RevolverSpin: no profile assigned, the cylinder won't spin.", this);
            if (cylinder == null) Debug.LogWarning("RevolverSpin: no RevolverCylinder, the cylinder won't spin.", this);
        }

        // RevolverFire: LMB with the cylinder open and still
        public void Begin()
        {
            if (profile == null || cylinder == null || IsBusy) return;
            if (holdPalm) { Debug.Log("RevolverSpin: the palm is held for tuning (Hold Palm), switch it off to spin.", this); return; }
            phase = grip != null ? Phase.Approach : Phase.Swipe;
            phaseTime = 0f;
            if (phase == Phase.Swipe) StartSpin();
        }

        void Update()
        {
            // R mid-spin: let go of the hand (the close takes it), the cylinder catches on the next chamber
            if (fire != null && !fire.IsOpen)
            {
                if (holding) { holding = false; Cancel(); }   // the close takes the hand
                if (phase != Phase.None || (cylinder != null && cylinder.IsSpinning && !braked)) BrakeForClose();
                return;
            }
            if (holdPalm) { HoldPalm(); return; }
            if (holding) { holding = false; Cancel(); }   // tuning switched off: the hand goes back aside
            if (phase == Phase.None) return;

            phaseTime += Time.deltaTime;
            float length = phase == Phase.Approach ? profile.approachTime : phase == Phase.Swipe ? profile.swipeTime : profile.leaveTime;
            if (phaseTime >= length)
            {
                phaseTime -= length;
                if (phase == Phase.Approach) { phase = Phase.Swipe; StartSpin(); }
                else if (phase == Phase.Swipe) phase = Phase.Leave;
                else { Cancel(); return; }
            }
            SendPalm();
        }

        void StartSpin()
        {
            lastSteps = profile.RandomSteps();
            lastDuration = profile.Duration(lastSteps);
            braked = false;
            cylinder.StartSpin(lastSteps, lastDuration);
            if (debug != null && debug.WeaponEvents) Debug.Log($"Cylinder spin: {lastSteps} chambers, {lastDuration:0.00} s", this);
            if (profile.sound == null) return;
            if (gameAudio == null) { Debug.LogWarning("RevolverSpin: no GameAudio in the item context, the spin is silent.", this); return; }
            if (!profile.sound.HasClips) return;   // the slot is there, the clip is not yet
            Transform at = cylinder.CylinderTransform != null ? cylinder.CylinderTransform : transform;
            soundId = gameAudio.PlayFor(profile.sound, at, lastDuration, 1f, profile.soundEndPitch);
        }

        void BrakeForClose()
        {
            Cancel();
            if (!cylinder.IsSpinning || braked) return;
            braked = true;
            cylinder.BrakeSpin(profile.brakeTime);
            if (gameAudio != null) gameAudio.Stop(soundId, profile.brakeTime);
        }

        // Tuning: the palm stays on the cylinder at the chosen point of the sweep, nothing spins
        void HoldPalm()
        {
            if (phase != Phase.None || (cylinder != null && cylinder.IsSpinning) || fire == null || !fire.IsOpen || profile == null) return;
            if (!PalmPath(out Vector3 from, out Vector3 to, out _, out _)) return;
            holding = true;
            SendPalmAt(Vector3.Lerp(from, to, holdAt), 1f);
        }

        // Palm path in weapon space: the sweep from -> to through the contact point, along the cylinder's turn;
        // outward = away from the cylinder axis
        bool PalmPath(out Vector3 from, out Vector3 to, out Vector3 along, out Vector3 outward)
        {
            from = to = along = outward = Vector3.zero;
            if (grip == null || cylinder == null || cylinder.CylinderTransform == null) return false;
            var cyl = cylinder.CylinderTransform;
            Vector3 center = transform.InverseTransformPoint(cyl.position);
            Vector3 contact = center + profile.palmContact;
            // Which way the cylinder's surface moves under the palm: the spin turns it by StepAngle around its local Z
            Vector3 axis = transform.InverseTransformDirection(cyl.forward) * Mathf.Sign(cylinder.StepAngle);
            Vector3 radial = profile.palmContact;
            along = Vector3.Cross(axis, radial);
            along = along.sqrMagnitude > 1e-8f ? along.normalized : Vector3.up;
            outward = Vector3.ProjectOnPlane(radial, axis);
            outward = outward.sqrMagnitude > 1e-8f ? outward.normalized : Vector3.left;
            from = contact - along * (profile.swipeLength * 0.5f);
            to = contact + along * (profile.swipeLength * 0.5f);
            return true;
        }

        void SendPalm()
        {
            if (!PalmPath(out Vector3 from, out Vector3 to, out Vector3 along, out Vector3 outward)) return;
            Vector3 point;
            float weight;
            switch (phase)
            {
                case Phase.Approach:
                {
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseTime / Mathf.Max(profile.approachTime, 0.001f)));
                    point = from + outward * (profile.liftOff * (1f - t));
                    weight = t;
                    break;
                }
                case Phase.Swipe:
                {
                    float t = Mathf.Clamp01(phaseTime / Mathf.Max(profile.swipeTime, 0.001f));
                    point = Vector3.Lerp(from, to, t);
                    weight = 1f;
                    break;
                }
                default:
                {
                    float t = Mathf.Clamp01(phaseTime / Mathf.Max(profile.leaveTime, 0.001f));
                    // The hand keeps going a little with the sweep, comes off the cylinder and rises
                    float rise = Mathf.Sin(t * Mathf.PI * 0.5f);   // up fast right after the sweep, then easing
                    point = to + along * (profile.swipeLength * 0.3f * t) + outward * (profile.liftOff * t)
                          + Vector3.up * (profile.leaveRise * rise);
                    // First the hand rises off the cylinder, only then it goes back aside
                    weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.25f) / 0.75f));
                    break;
                }
            }
            SendPalmAt(point, weight);
        }

        void SendPalmAt(Vector3 point, float weight)
        {
            Quaternion hand = profile.PalmRotation();
            Vector3 palmCentre = point - hand * new Vector3(0f, 0f, profile.contactAlongFingers);
            grip.SetLeftHandOverride(weight, palmCentre, hand, profile.palmFingerCurl);
            palmSent = true;
        }

        // Scene view (revolver selected, Play): the sweep path, yellow; the contact point, red
        void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || profile == null || !PalmPath(out Vector3 from, out Vector3 to, out _, out _)) return;
            Vector3 a = transform.TransformPoint(from), b = transform.TransformPoint(to);
            Gizmos.color = new Color(1f, 0.85f, 0.2f);
            Gizmos.DrawLine(a, b);
            Gizmos.DrawWireSphere(a, 0.003f);
            Gizmos.DrawSphere(b, 0.003f);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(Vector3.Lerp(a, b, 0.5f), 0.004f);
        }

        void Cancel()
        {
            phase = Phase.None;
            phaseTime = 0f;
            if (palmSent && grip != null) grip.ClearLeftHandOverride();
            palmSent = false;
        }

        // ---------- Test buttons (Play Mode) ----------
        [Button("Тест: раскрутить")]
        void TestSpin()
        {
            if (Application.isPlaying && fire != null) fire.Spin();
        }
    }
}
