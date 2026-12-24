using System;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Beweisstück: Laptop, Akten oder Festplatte. Aus der Nähe schimmert sein Band matt, mit gehaltenem F steckt man es ein.</summary>
    public sealed class Evidence : Usable
    {
        public const float TakeTime = 0.8f;
        const float GlowRange = 7f;
        const float PocketTime = 0.13f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Tooltip("Steht im Hinweis neben der Taste")] public string what = "Laptop";
        [Tooltip("Band, das aus der Nähe schimmert")] public Renderer band;
        [ColorUsage(false, true)] public Color glow = Color.yellow;

        MaterialPropertyBlock tint;
        float held;
        float lastTouch = -10f;
        float shown = -1f;
        Vector3 speed;

        public bool Taken { get; private set; }
        public override bool Ready => !Taken;
        public override string UseHint => $"Halten: {what} sichern";
        public override Vector3 UsePoint => transform.position + Vector3.up * 0.08f;
        public override float Progress => held / TakeTime;
        public event Action<Evidence> Secured;

        public override void Use(float seconds)
        {
            if (Taken) return;
            lastTouch = Time.unscaledTime;
            held += seconds;
            if (held < TakeTime) return;
            Taken = true;
            Game.I.sound.Play(Game.I.sounds.evidenceTake, Game.I.feel.volumeMechanics, 0.04f);
            Secured?.Invoke(this);
        }

        void Update()
        {
            var eye = Game.I.look.cam.transform;
            if (Taken)
            {
                // Wandert weich in die Tasche.
                transform.position = Vector3.SmoothDamp(transform.position, eye.position - Vector3.up * 0.55f + eye.forward * 0.15f, ref speed, PocketTime, Mathf.Infinity, Game.I.clock.PlayerDelta + 1e-5f);
                float left = Vector3.Distance(transform.position, eye.position);
                transform.localScale = Vector3.one * Mathf.Clamp(left - 0.45f, 0.05f, 1f);
                if (left < 0.68f) gameObject.SetActive(false);
                return;
            }
            if (Time.unscaledTime > lastTouch + 0.15f) held = Mathf.MoveTowards(held, 0f, Time.deltaTime * 2f);

            float close = Mathf.Clamp01(1f - Vector3.Distance(eye.position, transform.position) / GlowRange);
            float shine = Mathf.Sqrt(close) * (0.65f + 0.35f * Mathf.Sin(Time.time * 1.7f));
            if (Mathf.Abs(shine - shown) < 0.01f) return;
            shown = shine;
            tint ??= new MaterialPropertyBlock();
            tint.SetColor(BaseColor, glow * Mathf.Lerp(0.55f, 1.9f, shine));
            band.SetPropertyBlock(tint);
        }
    }
}
