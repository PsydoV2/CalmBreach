using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CalmBreach
{
    /// <summary>Nachtsichtgerät am Helm. Klappt mit N herunter, verstärkt Restlicht und leuchtet mit unsichtbarem Infrarot nach.</summary>
    [DefaultExecutionOrder(60)]
    public sealed class NightVision : MonoBehaviour
    {
        const float FlipTime = 0.26f;

        public Volume image;
        [Tooltip("Infrarotlicht, nur bei heruntergeklapptem Gerät an")] public Light infrared;

        ColorAdjustments gain;
        float flip;

        public bool On { get; private set; }
        /// <summary>0 = hochgeklappt, 1 = vor den Augen.</summary>
        public float Flip => flip;
        public bool Showing => image.weight > 0f;
        /// <summary>Kurz ganz dunkel, während das Gerät ins Bild schwenkt.</summary>
        public float Cover => Mathf.Clamp01(1.25f - Mathf.Abs(flip * 2f - 1f) * 1.6f);

        void Awake()
        {
            image.weight = 0f;
            infrared.enabled = false;
            image.profile.TryGet(out gain);
        }

        void OnDestroy() => Destroy(image.profile);

        /// <summary>Nur der Helm mit Nachtsicht hat das Gerät.</summary>
        static bool Fitted => Game.I.look.arsenal.Loadout.helmet == Helmet.Nachtsicht;

        public void Toggle()
        {
            if (!Fitted) return;
            On = !On;
            var game = Game.I;
            game.sound.Play(On ? game.sounds.aimIn : game.sounds.aimOut, game.feel.volumeMechanics * 0.9f, 0.03f, null, 0f);
            game.sound.Play(game.sounds.switchClick, game.feel.volumeMechanics * 0.7f, 0.03f, null, 0f);
        }

        void LateUpdate()
        {
            On &= Fitted;
            flip = Mathf.MoveTowards(flip, On ? 1f : 0f, Time.unscaledDeltaTime / FlipTime);
            bool active = flip > 0.5f;
            image.weight = active ? 1f : 0f;
            infrared.enabled = active;
            if (!active) return;
            var sky = Game.I.mission != null ? Game.I.mission.sky : null;
            // Bei Helligkeit regelt das Gerät ab, sonst wäre das Bild nur noch weiß.
            float dark = sky != null ? sky.Darkness : 0.1f;
            gain.postExposure.value = Mathf.Lerp(-0.5f, 1.9f, dark);
            infrared.intensity = Mathf.Lerp(0f, 13f, dark);
            // Etwas hinter dem Kopf, sonst überstrahlt die Waffe vor der Kamera alles andere.
            var eye = Game.I.look.cam.transform;
            infrared.transform.SetPositionAndRotation(eye.position - eye.forward * 1.6f, eye.rotation);
        }
    }
}
