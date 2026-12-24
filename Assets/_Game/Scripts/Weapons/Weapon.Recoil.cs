using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Rückstoß: Jede Waffe hat ihr eigenes Muster, das sich im Feuerstoß aufbaut. Haltung und Anbauten entscheiden, wie viel davon
    /// beim Spieler ankommt. Einzelne Schüsse fangen sich von selbst, lange Stöße muss er mit der Maus halten.
    /// </summary>
    public sealed partial class Weapon
    {
        const float CoolRate = 4.5f;
        const float LeanLoose = 0.15f, RestCrouched = 0.5f;

        float sinceShot = 10f;
        int burst;

        /// <summary>0 = ausgeruht, 1 = langer Feuerstoß. Danach kühlt sie in einer guten halben Sekunde ab.</summary>
        public float Heat { get; private set; }
        /// <summary>Nur die Schusshand hält die Waffe, etwa neben dem Schild.</summary>
        public bool OneHanded => view.LeftAway > 0.5f;
        /// <summary>Faktor des sichtbaren Stoßes der Waffe.</summary>
        public float Jolt => data.kickFactor * Stats.kick * Mathf.Lerp(1f, Hold.x, 0.6f);

        /// <summary>So viel kommt in der aktuellen Haltung an: x = hoch, y = seitlich, z = Streuung im Feuerstoß.</summary>
        public Vector3 Hold
        {
            get
            {
                var feel = Game.I.feel;
                // An der Schulter fängt der Körper viel ab, aus der Hüfte und gekippt nur die Arme.
                float free = Mathf.Lerp(feel.recoilHip, feel.recoilCant, cantBlend);
                float up = Mathf.Lerp(free, feel.recoilAimFactor, aimBlend);
                float side = up * Mathf.Lerp(1.4f, 1f, aimBlend);
                float bloom = Mathf.Lerp(Mathf.Lerp(1f, 0.6f, cantBlend), 0.35f, aimBlend);

                float loose = 1f + feel.recoilMove * motor.MoveWeight + LeanLoose * Mathf.Abs(look.Lean);
                if (OneHanded) loose *= feel.recoilOneHand;
                // Ein Zweibein hilft nur, wenn es aufliegt: ganz im Liegen, halb auf dem Knie, nie im Gehen.
                float rest = Mathf.Lerp(RestCrouched * motor.CrouchBlend, 1f, motor.ProneBlend) * (1f - motor.MoveWeight);
                float all = motor.RecoilFactor * loose * Mathf.Lerp(1f, Stats.rested, rest);
                return new Vector3(up, side, bloom) * all;
            }
        }

        void Cool(float dt)
        {
            sinceShot += dt;
            // Im Takt der Waffe bleibt der Stoß erhalten, erst eine Pause beruhigt sie.
            if (sinceShot < 60f / data.roundsPerMinute * 1.15f + 0.03f) return;
            Heat *= Mathf.Exp(-CoolRate * dt);
            if (Heat > 0.03f) return;
            Heat = 0f;
            burst = 0;
        }

        void Recoil()
        {
            var feel = Game.I.feel;
            var hold = Hold;
            float up = feel.recoilUp * Stats.recoil * hold.x * (1f + 0.3f * Heat) * Random.Range(0.92f, 1.08f);
            // Zuerst zieht sie in ihre Richtung, dann pendelt sie. Das Muster ist bei jedem Stoß dasselbe und lässt sich lernen.
            float pattern = data.recoilDrift * (0.4f + Heat) + Mathf.Sin(burst * 0.7f) * Heat + Random.Range(-0.5f, 0.5f);
            float side = feel.recoilSide * Stats.recoilSide * hold.y * pattern;

            // Gekippt schlägt die Mündung nicht nach oben, sondern schräg zur Seite.
            var kick = Quaternion.Euler(0f, 0f, 45f * cantBlend * (1f - aimBlend)) * new Vector3(side, up, 0f);
            look.Kick(kick.y, kick.x, data.recoilStay * Heat, data.recoilRecovery);

            burst++;
            sinceShot = 0f;
            Heat = Mathf.Min(1f, Heat + data.recoilHeat);
        }

        void Settle()
        {
            Heat = 0f;
            burst = 0;
            sinceShot = 10f;
        }
    }
}
