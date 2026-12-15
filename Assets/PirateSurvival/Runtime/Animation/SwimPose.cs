using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateSurvival
{
    /// <summary>
    /// Tư thế bơi thủ tục điều khiển bằng hệ cơ humanoid (HumanPoseHandler), chạy sau Animator:
    /// - Bơi tới: thân nằm ngang, tay sải luân phiên (kiểu crawl), chân đập nước, đầu quay lấy hơi.
    /// - Đứng yên: thân gần thẳng, tay khoát, chân đạp nước giữ người.
    /// Chuyển vào/ra nước được trộn mượt, không giật.
    /// </summary>
    [DefaultExecutionOrder(26)]
    public class SwimPose : MonoBehaviour
    {
        public SurvivorMotor motor;
        public float crawlPitch = 72f, treadPitch = 8f, strokeRate = 1.15f;

        Animator animator; HumanPoseHandler handler; HumanPose pose;
        float weight, moveBlend, phase, pitchSmoothed;
        float[] target;
        // chỉ số cơ
        int spineFB, chestFB, neckNod, headNod, headTurn,
            lArmDU, lArmFB, lArmTw, lFore, rArmDU, rArmFB, rArmTw, rFore, lShoulder, rShoulder,
            lLegFB, lLegIO, lKnee, lFoot, rLegFB, rLegIO, rKnee, rFoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; Attach(); }
        static void Loaded(Scene s, LoadSceneMode mode) { Attach(); }
        static void Attach()
        {
            foreach (var mo in FindObjectsByType<SurvivorMotor>(FindObjectsSortMode.None))
            {
                if (mo.animationRig == null || mo.animationRig.animator == null) continue;
                var go = mo.animationRig.animator.gameObject;
                if (go.GetComponent<SwimPose>() == null) go.AddComponent<SwimPose>().motor = mo;
                if (mo.cameraRig != null && mo.cameraRig.GetComponent<UnderwaterView>() == null) mo.cameraRig.gameObject.AddComponent<UnderwaterView>().motor = mo;
            }
        }

        void Start()
        {
            animator = GetComponent<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman) { enabled = false; return; }
            handler = new HumanPoseHandler(animator.avatar, animator.transform);
            spineFB = M("Spine Front-Back"); chestFB = M("Chest Front-Back"); neckNod = M("Neck Nod Down-Up"); headNod = M("Head Nod Down-Up"); headTurn = M("Head Turn Left-Right");
            lArmDU = M("Left Arm Down-Up"); lArmFB = M("Left Arm Front-Back"); lArmTw = M("Left Arm Twist In-Out"); lFore = M("Left Forearm Stretch"); lShoulder = M("Left Shoulder Down-Up");
            rArmDU = M("Right Arm Down-Up"); rArmFB = M("Right Arm Front-Back"); rArmTw = M("Right Arm Twist In-Out"); rFore = M("Right Forearm Stretch"); rShoulder = M("Right Shoulder Down-Up");
            lLegFB = M("Left Upper Leg Front-Back"); lLegIO = M("Left Upper Leg In-Out"); lKnee = M("Left Lower Leg Stretch"); lFoot = M("Left Foot Up-Down");
            rLegFB = M("Right Upper Leg Front-Back"); rLegIO = M("Right Upper Leg In-Out"); rKnee = M("Right Lower Leg Stretch"); rFoot = M("Right Foot Up-Down");
        }
        static int M(string name) { return System.Array.IndexOf(HumanTrait.MuscleName, name); }

        void LateUpdate()
        {
            if (motor == null || handler == null || !animator.enabled) return;
            float dt = Time.deltaTime; if (dt <= 0) return;
            bool swim = motor.Swimming && !motor.Dead;
            weight = Mathf.MoveTowards(weight, swim ? 1 : 0, dt / .35f);
            if (weight <= 0.001f) return;

            var v = motor.Velocity; float horizontal = new Vector2(v.x, v.z).magnitude;
            moveBlend = Mathf.Lerp(moveBlend, Mathf.Clamp01((horizontal - .25f) / 1.2f), 1 - Mathf.Exp(-dt * 4));
            phase += dt * Mathf.Lerp(.55f, strokeRate, moveBlend) * Mathf.PI * 2;
            float w = Mathf.SmoothStep(0, 1, weight);

            handler.GetHumanPose(ref pose);
            if (target == null || target.Length != pose.muscles.Length) target = new float[pose.muscles.Length];
            System.Array.Copy(pose.muscles, target, target.Length);

            // --- Thân ---
            float climb = horizontal > .3f ? -Mathf.Atan2(v.y, horizontal) * Mathf.Rad2Deg * .6f : 0;
            float pitch = Mathf.Lerp(treadPitch, crawlPitch, moveBlend) + Mathf.Clamp(climb, -25, 25);
            pitchSmoothed = Mathf.Lerp(pitchSmoothed == 0 ? pitch : pitchSmoothed, pitch, 1 - Mathf.Exp(-dt * 5));
            float roll = Mathf.Sin(phase) * 14f * moveBlend; // lăn người theo nhịp sải
            Set(target, spineFB, Mathf.Lerp(.05f, -.12f, moveBlend));
            Set(target, chestFB, Mathf.Lerp(.05f, -.1f, moveBlend));
            // ngẩng đầu nhìn tới khi nằm ngang, quay đầu lấy hơi mỗi nhịp
            Set(target, neckNod, Mathf.Lerp(0, .55f, moveBlend));
            Set(target, headNod, Mathf.Lerp(.05f, .45f, moveBlend));
            Set(target, headTurn, Mathf.Lerp(0, Mathf.Max(0, Mathf.Sin(phase)) * .6f, moveBlend));

            // --- Tay: crawl khi bơi, khoát nước khi đứng ---
            Arm(target, rArmDU, rArmFB, rArmTw, rFore, rShoulder, phase);
            Arm(target, lArmDU, lArmFB, lArmTw, lFore, lShoulder, phase + Mathf.PI);

            // --- Chân: đập nước khi bơi, đạp nước khi đứng ---
            float kick = Mathf.Lerp(3.2f, 9f, moveBlend) * Time.time;
            Leg(target, rLegFB, rLegIO, rKnee, rFoot, kick, 1);
            Leg(target, lLegFB, lLegIO, lKnee, lFoot, kick, -1);

            for (int i = 0; i < pose.muscles.Length; i++) pose.muscles[i] = Mathf.Lerp(pose.muscles[i], target[i], w);
            var bodyTarget = Quaternion.Euler(pitchSmoothed, 0, roll);
            pose.bodyRotation = Quaternion.Slerp(pose.bodyRotation, bodyTarget, w);
            handler.SetHumanPose(ref pose);
        }

        void Arm(float[] t, int du, int fb, int tw, int fore, int shoulder, float ph)
        {
            float c = Mathf.Cos(ph), s = Mathf.Sin(ph);
            bool pulling = s >= 0; // nửa đầu: kéo nước dưới thân; nửa sau: vung tay trên lưng
            // Crawl
            // Giá trị cơ đo từ tư thế đứng: tay buông = Down-Up -0.64, tay thẳng = Forearm 0.9.
            float cDU = c >= 0 ? c : c * .72f;                  // +1 vươn qua đầu … -0.72 sát hông
            float cFB = pulling ? .9f * s : -.22f * -s;          // kéo nước dưới thân / thu tay qua lưng
            float cFore = pulling ? .85f : .9f - 1.0f * -s;      // tay thẳng khi kéo, gập khuỷu khi thu
            float cTw = pulling ? .15f : -.25f;
            // Đạp nước (đứng yên): khoát tay trước ngực
            float sc = Mathf.Sin(ph * .9f);
            float tDU = -.3f + .12f * sc, tFB = .5f + .25f * sc, tFore = .6f, tTw = .1f * sc;
            Set(t, du, Mathf.Lerp(tDU, cDU, moveBlend));
            Set(t, fb, Mathf.Lerp(tFB, cFB, moveBlend));
            Set(t, fore, Mathf.Lerp(tFore, cFore, moveBlend));
            Set(t, tw, Mathf.Lerp(tTw, cTw, moveBlend));
            Set(t, shoulder, Mathf.Lerp(0, .35f * Mathf.Max(0, c), moveBlend));
        }

        void Leg(float[] t, int fb, int io, int knee, int foot, float k, float side)
        {
            float s = Mathf.Sin(k + (side > 0 ? 0 : Mathf.PI));
            // Bơi: chân duỗi, đập nhỏ nhanh. Đứng: đạp kiểu đạp xe.
            // Chân thẳng khi đứng: Upper Leg Front-Back 0.46, Lower Leg Stretch ~0.85.
            Set(t, fb, Mathf.Lerp(.72f + .22f * s, .46f + .1f * s, moveBlend));
            Set(t, knee, Mathf.Lerp(.25f + .45f * Mathf.Max(0, -s), .9f + .08f * s, moveBlend));
            Set(t, io, Mathf.Lerp(.12f, .03f, moveBlend));
            Set(t, foot, Mathf.Lerp(-.2f, -.75f, moveBlend)); // duỗi mũi chân khi bơi
        }

        static void Set(float[] t, int index, float value) { if (index >= 0 && index < t.Length) t[index] = Mathf.Clamp(value, -1, 1); }
        void OnDestroy() { if (handler != null) handler.Dispose(); }
    }

    /// <summary>Màu và sương mù dưới nước khi camera chìm xuống mặt nước.</summary>
    public class UnderwaterView : MonoBehaviour
    {
        public SurvivorMotor motor;
        bool under, saved; bool fog; Color fogColor; FogMode fogMode; float fogDensity, fogStart, fogEnd;
        void LateUpdate()
        {
            if (motor == null) return;
            bool now = transform.position.y < motor.waterLevel - .05f;
            if (now == under) return;
            under = now;
            if (under)
            {
                if (!saved) { fog = RenderSettings.fog; fogColor = RenderSettings.fogColor; fogMode = RenderSettings.fogMode; fogDensity = RenderSettings.fogDensity; fogStart = RenderSettings.fogStartDistance; fogEnd = RenderSettings.fogEndDistance; saved = true; }
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = .085f;
                RenderSettings.fogColor = new Color(.06f, .32f, .38f);
            }
            else if (saved) Restore();
        }
        void Restore()
        {
            RenderSettings.fog = fog; RenderSettings.fogColor = fogColor; RenderSettings.fogMode = fogMode;
            RenderSettings.fogDensity = fogDensity; RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
        }
        void OnDisable() { if (under && saved) Restore(); under = false; }
    }
}
