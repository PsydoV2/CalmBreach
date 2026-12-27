using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Zentrale Stelle für alles, was das Spielgefühl bestimmt. Jedes Feld mit [Feel] erscheint
    /// automatisch als Regler im Inspector und wirkt dort auch im laufenden Spiel sofort.
    /// </summary>
    [CreateAssetMenu(menuName = "CalmBreach/Game Feel Config", fileName = "GameFeelConfig")]
    public sealed class GameFeelConfig : ScriptableObject
    {
        [Header("Rückstoß Kamera")]
        [Feel("Hochschlag (Grad/Schuss)", 0f, 4f)] public float recoilUp = 1.3f;
        [Feel("Seitlich (Grad/Schuss)", 0f, 2f)] public float recoilSide = 0.42f;
        [Feel("Härte", 5f, 80f, "Wie schlagartig die Kamera dem Rückstoß folgt")] public float recoilSnap = 38f;
        [Feel("Rückkehr-Tempo", 1f, 25f, "Wie schnell sich der Rückstoß von selbst fängt")] public float recoilRecovery = 7.5f;
        [Feel("Im Anschlag", 0f, 2f, "Anteil, der an der Schulter ankommt")] public float recoilAimFactor = 0.75f;
        [Feel("Gekippt", 0f, 2f, "Schlägt schräg zur Seite statt nach oben")] public float recoilCant = 1.05f;
        [Feel("Aus der Hüfte", 0f, 2f)] public float recoilHip = 1.25f;
        [Feel("Einhändig", 1f, 3f, "Neben dem Schild")] public float recoilOneHand = 1.6f;
        [Feel("Zuschlag beim Gehen", 0f, 1f)] public float recoilMove = 0.3f;
        [Feel("Streuung im Feuerstoß", 0f, 3f, "0 = auch lange Stöße treffen genau die Mitte")] public float recoilBloom = 1f;
        [Feel("Streuung beim Gehen (Grad)", 0f, 2f)] public float moveSpread = 0.5f;

        [Header("Rückstoß Waffe")]
        [Feel("Stoß nach hinten (m)", 0f, 0.2f)] public float gunKickBack = 0.055f;
        [Feel("Aufbäumen (Grad)", 0f, 12f)] public float gunKickPitch = 3.2f;
        [Feel("Verdrehen (Grad)", 0f, 8f)] public float gunKickRoll = 1.8f;
        [Feel("Federtempo (Hz)", 2f, 20f)] public float gunSpringFrequency = 7.5f;
        [Feel("Dämpfung", 0.1f, 1.2f, "Unter 1 schwingt die Waffe nach")] public float gunSpringDamping = 0.6f;

        [Header("Treffer")]
        [Feel("Hitstop Treffer (ms)", 0f, 150f)] public float hitstopHitMs = 12f;
        [Feel("Hitstop Kill (ms)", 0f, 150f)] public float hitstopKillMs = 40f;
        [Feel("Hitmarker-Dauer (s)", 0.05f, 0.6f)] public float hitmarkerTime = 0.2f;
        [Feel("Trefferhilfe (m)", 0f, 0.2f, "Knappe Fehlschüsse zählen noch. 0 = aus")] public float bulletAssist = 0.04f;
        [Feel("Ragdoll-Wucht (m/s)", 0f, 15f, "Stoß am getroffenen Körperteil")] public float ragdollForce = 7.5f;
        [Feel("Ragdoll-Auftrieb (m/s)", 0f, 5f, "Nur bei Druckwellen")] public float ragdollLift = 1.3f;
        [Feel("Ragdoll-Drall", 0f, 12f, "Wie stark der Körper beim Fallen verdreht")] public float ragdollSpin = 4f;
        [Feel("Ragdoll-Spannung (s)", 0f, 2f, "So lange hält der Oberkörper noch, bevor er ganz erschlafft")] public float ragdollTension = 0.4f;
        [Feel("Ragdoll-Gelenkreibung", 0f, 12f, "Größer bewegt sich schwerer")] public float ragdollFriction = 2.6f;
        [Feel("Zucken bei Treffern (Grad)", 0f, 60f)] public float flinchAngle = 26f;
        [Feel("Blutmenge", 0f, 3f, "0 = aus")] public float bloodAmount = 1f;

        [Header("Zerstörung")]
        [Feel("Trümmermenge", 0f, 1.5f, "0 = keine Bruchstücke")] public float debrisAmount = 1f;
        [Feel("Wucht von Sprengungen", 0f, 3f, "Wie weit Druckwellen Möbel und Bilder zerreißen")] public float blastForce = 1f;
        [Feel("Festigkeit der Möbel", 0.2f, 4f, "Kleiner zerbricht schneller")] public float furnitureStrength = 1f;
        [Feel("Löcher in Wänden", 0.5f, 3f, "Faktor auf die Lochgröße jeder Waffe")] public float wallHoles = 1.35f;

        [Header("Kamera")]
        [Feel("Wackeln pro Schuss", 0f, 1f)] public float shakePerShot = 0.1f;
        [Feel("Wackeln Kill", 0f, 1f)] public float shakePerKill = 0.08f;
        [Feel("Wackel-Winkel (Grad)", 0f, 4f)] public float shakeAngle = 0.9f;
        [Feel("Wackel-Tempo", 5f, 40f)] public float shakeFrequency = 13f;
        [Feel("Wackel-Abklingen", 1f, 12f)] public float shakeFalloff = 4.5f;
        [Feel("Sichtfeld (Grad)", 60f, 100f)] public float fovHip = 75f;
        [Feel("Sichtfeld Zielen (Grad)", 35f, 75f)] public float fovAim = 55f;
        [Feel("Anlegezeit (s)", 0.03f, 0.4f)] public float aimTime = 0.13f;
        [Feel("Absehen-Größe", 0.4f, 3f, "Ring und Punkt im Visier")] public float reticleSize = 1f;
        [Feel("Waffe schwingt mit", 0f, 3f)] public float swayAmount = 1f;
        [Feel("Gangbewegung", 0f, 3f)] public float bobAmount = 1f;

        [Header("Lehnen (Q und E)")]
        [Feel("Neigung (Grad)", 0f, 30f)] public float leanAngle = 13f;
        [Feel("Versatz (m)", 0f, 0.8f)] public float leanOffset = 0.45f;
        [Feel("Lehnzeit (s)", 0.03f, 0.5f)] public float leanTime = 0.16f;

        [Header("Bewegungsfluss")]
        [Feel("Antritt (s)", 0.01f, 0.3f, "Kleiner ist direkter")] public float startTime = 0.09f;
        [Feel("Auslauf (s)", 0.01f, 0.3f, "Größer rollt länger aus")] public float stopTime = 0.11f;
        [Feel("Stufen glätten (s)", 0f, 0.25f, "0 = jede Treppenstufe ruckt")] public float stepSmoothing = 0.1f;
        [Feel("Kantenhilfe (m)", 0f, 0.4f, "So weit gleitest du an Türrahmen und Ecken vorbei. 0 = aus")] public float edgeHelp = 0.26f;
        [Feel("Kopfbewegung", 0f, 3f, "0 = aus")] public float headBob = 1f;
        [Feel("Neigung beim Seitgehen (Grad)", 0f, 4f)] public float strafeTilt = 0.9f;
        [Feel("Landung federt", 0f, 3f)] public float landingDip = 1f;
        [Feel("Sichtfeld im Sprint (Grad)", 0f, 15f, "Kommt zum normalen Sichtfeld dazu")] public float sprintFov = 4f;
        [Feel("Trägheit der Waffe", 0f, 3f, "Die Waffe folgt deiner Bewegung und schwingt aus")] public float gunInertia = 1f;
        [Feel("Zug beim Kill (Grad)", 0f, 5f, "Das Bild rückt weich an das Ziel heran")] public float killPull = 1f;

        [Header("Haltung")]
        [Feel("Wechselzeit (s)", 0.05f, 0.8f, "Stehen zu Ducken, Ducken zu Liegen")] public float stanceTime = 0.2f;
        [Feel("Tempo geduckt (m/s)", 0.5f, 5f)] public float crouchSpeed = 1.7f;
        [Feel("Tempo liegend (m/s)", 0.3f, 3f)] public float proneSpeed = 0.8f;
        [Feel("Tempo schleichend (m/s)", 0.5f, 4f)] public float sneakSpeed = 1.3f;
        [Feel("Rückstoß geduckt", 0.2f, 1f)] public float crouchRecoil = 0.85f;
        [Feel("Rückstoß liegend", 0.2f, 1f)] public float proneRecoil = 0.6f;

        [Header("Ausrüstung")]
        [Feel("Waffenwechsel (s)", 0.05f, 1f)] public float swapTime = 0.34f;
        [Feel("Wurfweite (m/s)", 5f, 22f)] public float throwSpeed = 12.5f;
        [Feel("Eigene Blendung", 0f, 1f, "0 = Blendgranaten blenden dich nie")] public float selfFlash = 0.6f;

        [Header("Wegweiser")]
        [Feel("Spürweite (m)", 0f, 40f, "So nah zeigt die Übersicht Geiseln, Beweise und Bombe, solange noch Gegner da sind")] public float leadReach = 13f;
        [Feel("Von selbst alle (s)", 0f, 120f, "Ist das Haus gesichert, erscheinen die Wegweiser ohne Fund so oft von selbst. 0 = nur auf Tastendruck")] public float leadPause = 20f;

        [Header("Granatwerfer und Tränengas")]
        [Feel("Flugtempo (m/s)", 15f, 60f, "Schneller fliegt flacher")] public float launcherSpeed = 32f;
        [Feel("Rückstoß des Werfers", 0f, 2f)] public float launcherKick = 1f;
        [Feel("Tränen im Gas", 0f, 1f, "Bildwirkung ohne Maske, 0 = klare Sicht")] public float gasTears = 0.9f;

        [Header("Fokus (Mausrad drücken)")]
        [Feel("Tempo der Welt", 0.05f, 1f, "Kleiner ist langsamer")] public float focusWorld = 0.22f;
        [Feel("Eigenes Tempo", 0.1f, 1f, "Wie schnell du in der Zeitlupe gehst, schießt und nachlädst")] public float focusPlayer = 0.5f;
        [Feel("Dauer (s)", 2f, 30f, "So lange reicht ein voller Vorrat")] public float focusTime = 9f;
        [Feel("Aufladen (s)", 1f, 60f)] public float focusRecharge = 16f;
        [Feel("Vorrat je Kill", 0f, 1f)] public float focusPerKill = 0.12f;
        [Feel("Bildwirkung", 0f, 1f, "Warme Tönung und dunkler Rand")] public float focusLook = 1f;

        [Header("Steuerung")]
        [Feel("Mausempfindlichkeit", 0.05f, 2f)] public float mouseSensitivity = 0.5f;
        [Feel("Blick glätten (s)", 0f, 0.12f, "Größer dreht weicher, 0 folgt der Maus sofort")] public float lookSmoothing = 0.025f;
        [Feel("Empfindlichkeit beim Zielen", 0.2f, 1.5f)] public float aimSensitivity = 0.75f;
        [Feel("Gehen (m/s)", 1f, 6f)] public float walkSpeed = 2.7f;
        [Feel("Sprinten (m/s)", 2f, 9f)] public float sprintSpeed = 4.6f;

        [Header("Gegner (im Haus)")]
        [Feel("Bemerken (s)", 0f, 2f, "So lange musst du in Sicht sein, bis ein Gegner dich bemerkt")] public float enemyNoticeTime = 0.35f;
        [Feel("Reaktionszeit (s)", 0f, 2f, "Zeit vom Bemerken bis zum ersten Schuss")] public float enemyReactionTime = 0.8f;
        [Feel("Trefferchance", 0f, 1f, "Anteil der Schüsse, die wirklich auf dich zielen")] public float enemyAccuracy = 0.35f;
        [Feel("Schaden je Treffer", 0f, 50f)] public float enemyDamage = 11f;
        [Feel("Gleichzeitige Schützen", 1f, 6f, "Alle anderen warten ab")] public float enemyAttackers = 2f;
        [Feel("Gehör", 0f, 2f, "0 = Gegner hören nichts")] public float enemyHearing = 1f;

        [Header("Gesundheit")]
        [Feel("Treffer: Stoß im Blick (Grad)", 0f, 15f, "Der Kopf schlägt vom Schützen weg")] public float hurtPunch = 7f;
        [Feel("Treffer: Bildwirkung", 0f, 1f, "Kurz unscharf und blass")] public float hurtLook = 0.85f;
        [Feel("Treffer: Spritzer am Visier", 0f, 2f, "0 = aus. Verblassen von selbst")] public float hurtSpatter = 1f;
        [Feel("Treffer: dumpfes Gehör", 0f, 1f)] public float hurtMuffle = 0.45f;
        [Feel("Pause bis zur Erholung (s)", 0f, 10f)] public float healthDelay = 3f;
        [Feel("Erholung (s)", 0.5f, 15f, "Von fast nichts bis voll")] public float healthTime = 4f;

        [Header("Ton")]
        [Feel("Gesamt", 0f, 1f)] public float volumeMaster = 0.85f;
        [Feel("Klangfarbe (kHz)", 1f, 20f, "Kleiner klingt dumpfer, wirkt auf alle Geräusche")] public float soundTone = 18f;
        [Feel("Helm", 0f, 1f, "Taktischer Helm mit Gehörschutz: Lautes gebremst, Leises näher, 0 ist ohne Helm")] public float helmetSound = 0.8f;
        [Feel("Schuss", 0f, 1f)] public float volumeShot = 0.8f;
        [Feel("Raumhall", 0f, 1f)] public float volumeTail = 0.6f;
        [Feel("Treffer und Kill", 0f, 1f)] public float volumeFeedback = 0.7f;
        [Feel("Mechanik und Einschläge", 0f, 1f)] public float volumeMechanics = 0.65f;
        [Feel("Musik", 0f, 1f)] public float volumeMusic = 0.35f;
        [Feel("Musik im Einsatz", 0f, 1f, "Anteil der Musiklautstärke während eines Einsatzes, 0 = aus")] public float missionMusic = 0.3f;
        [Feel("Eigene Schritte", 0f, 1f)] public float volumeSteps = 0.45f;
        [Feel("Hülsen", 0f, 1f)] public float volumeCasings = 0.07f;
        [Feel("Umgebung", 0f, 1f, "Vögel, Grillen, Wind, Regen und Gebälk")] public float volumeAmbience = 0.5f;
        [Feel("Stimmen", 0f, 1f, "Rufe der Gegner")] public float volumeVoices = 0.6f;
        [Feel("Hilferufe der Geiseln (s)", 0f, 60f, "Etwa so lange ist es dazwischen still, 0 = nie")] public float hostageCallPause = 16f;

        /// <summary>Alle regelbaren Felder in Reihenfolge der Deklaration.</summary>
        public static IEnumerable<(FieldInfo field, FeelAttribute feel, string header)> Entries()
        {
            foreach (var field in typeof(GameFeelConfig).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var feel = field.GetCustomAttribute<FeelAttribute>();
                if (feel != null) yield return (field, feel, field.GetCustomAttribute<HeaderAttribute>()?.header);
            }
        }

        public void ResetToDefaults()
        {
            var fresh = CreateInstance<GameFeelConfig>();
            foreach (var (field, _, _) in Entries()) field.SetValue(this, field.GetValue(fresh));
            DestroyImmediate(fresh);
        }
    }
}
