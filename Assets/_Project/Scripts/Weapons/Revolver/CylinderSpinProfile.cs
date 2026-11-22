using UnityEngine;
using NaughtyAttributes;
using Pistol.Audio;

namespace Pistol.Weapons.Revolver
{
    // How the open cylinder is spun (LMB with the cylinder open): how far, how long, its sound,
    // and the flat left palm that sweeps along the cylinder and sets it spinning. Played by RevolverSpin.
    // Changes made in Play Mode are kept (it is an asset).
    [CreateAssetMenu(menuName = "Pistol/Profiles/Cylinder Spin", fileName = "CylinderSpinProfile")]
    public class CylinderSpinProfile : ScriptableObject
    {
        [BoxGroup("Раскрутка"), Range(1, 120), Tooltip("Меньше всего шагов (шаг — поворот на одну камору)")]
        public int minSteps = 12;
        [BoxGroup("Раскрутка"), Range(1, 120), Tooltip("Больше всего шагов. Каждый раз выбирается случайно от меньшего до большего включительно")]
        public int maxSteps = 34;
        [BoxGroup("Раскрутка"), Range(0.3f, 6f),
         Tooltip("Сколько секунд крутится самая длинная раскрутка (Max Steps). Короткие короче: барабан тормозит равномерно, как от трения, время растёт как корень из числа шагов")]
        public float maxStepsDuration = 2f;
        [BoxGroup("Раскрутка"), Range(0.03f, 0.5f), Tooltip("Если барабан закрывают, пока он крутится: за сколько секунд он останавливается на ближайшей каморе")]
        public float brakeTime = 0.12f;

        [BoxGroup("Звук"), Tooltip("Звук раскрутки. Играет с начала раскрутки и затихает к её концу (поле End Fade в звуке); если клип короче раскрутки — повторяется кусок между Start Time и End Time звука. Пусто — без звука")]
        public SoundEvent sound;
        [BoxGroup("Звук"), Range(0.3f, 1.5f), Tooltip("Высота звука к концу раскрутки: меньше 1 — щелчки ниже и реже, барабан тормозит. 1 — без изменения")]
        public float soundEndPitch = 0.8f;

        [BoxGroup("Левая ладонь — фазы"), Range(0.05f, 1f), Tooltip("Подвод ладони к барабану, сек")]
        public float approachTime = 0.26f;
        [BoxGroup("Левая ладонь — фазы"), Range(0.02f, 0.5f), Tooltip("Мах вдоль барабана, сек. Барабан начинает крутиться в начале маха")]
        public float swipeTime = 0.08f;
        [BoxGroup("Левая ладонь — фазы"), Range(0.05f, 1f), Tooltip("Ладонь уходит от барабана обратно в сторону, сек")]
        public float leaveTime = 0.24f;

        [BoxGroup("Левая ладонь — где и как"), Tooltip("Куда центр ладони касается барабана в середине маха, м, от центра барабана в осях оружия (X вправо, Y вверх, Z к дулу)")]
        public Vector3 palmContact = new Vector3(-0.04f, 0f, 0.015f);
        [BoxGroup("Левая ладонь — где и как"), Range(0.01f, 0.2f), Tooltip("Длина маха, м. Направление считается само — по ходу вращения барабана")]
        public float swipeLength = 0.07f;
        [BoxGroup("Левая ладонь — где и как"), Range(0f, 0.08f), Tooltip("Насколько ладонь отходит от барабана до и после маха, м")]
        public float liftOff = 0.02f;
        [BoxGroup("Левая ладонь — где и как"), Range(0f, 0.2f), Tooltip("Насколько рука поднимается вверх после маха, пока уходит от барабана, м")]
        public float leaveRise = 0.06f;
        [BoxGroup("Левая ладонь — где и как"), Range(-0.08f, 0.08f), Tooltip("Какой частью ладони касаться, м вдоль пальцев от центра ладони: − ближе к запястью, + ближе к пальцам")]
        public float contactAlongFingers = 0f;
        [BoxGroup("Левая ладонь — где и как"), Tooltip("Куда смотрит ладонь, в осях оружия. (1, 0, 0) — вправо, на левый бок барабана")]
        public Vector3 palmFacing = new Vector3(1f, 0f, 0f);
        [BoxGroup("Левая ладонь — где и как"), Tooltip("Куда направлены пальцы, в осях оружия. (0, 0, 1) — вперёд вдоль ствола")]
        public Vector3 fingersPointing = new Vector3(-0.15f, 0.03f, 1f);
        [BoxGroup("Левая ладонь — где и как"), Range(-180f, 180f), Tooltip("Разворот ладони вокруг оси пальцев, градусы")]
        public float palmRoll = 30f;
        [BoxGroup("Левая ладонь — где и как"), Range(-40f, 110f), Tooltip("Сгиб пальцев, градусы на сустав. 0 — поза из модели (полусогнуты), минус — прямая ладонь")]
        public float palmFingerCurl = -15f;

        public int RandomSteps()
        {
            int lo = Mathf.Min(minSteps, maxSteps), hi = Mathf.Max(minSteps, maxSteps);
            return Random.Range(lo, hi + 1);
        }

        // Even friction: angle = a t^2 / 2, so the time grows as the square root of the distance
        public float Duration(int steps) =>
            maxStepsDuration * Mathf.Sqrt(Mathf.Max(steps, 0) / (float)Mathf.Max(Mathf.Max(minSteps, maxSteps), 1));

        public Quaternion PalmRotation() => CylinderCloseMotion.PalmRotation(palmFacing, fingersPointing, palmRoll);

        [ShowNativeProperty] public string DurationRange => $"{Duration(Mathf.Min(minSteps, maxSteps)):0.00} – {Duration(Mathf.Max(minSteps, maxSteps)):0.00} с";
    }
}
