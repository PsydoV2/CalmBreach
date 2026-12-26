using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Mischt alle Spielgeräusche aus echten Aufnahmen (Ordner Aufnahmen neben Assets, Herkunft in QUELLEN.md).
    /// Kommt ohne Unity aus, damit sich eine Mischung in Sekunden prüfen lässt.
    /// </summary>
    public static class SoundMixer
    {
        internal const int Rate = 48000;

        static string source;
        static string target;
        static readonly Dictionary<string, Sound> loaded = new Dictionary<string, Sound>();
        static float[][] hall;

        public static void Build(string sourceFolder, string targetFolder)
        {
            Open(sourceFolder, targetFolder);
            hall = Room(new Random(7), 14, 5, 42, 1.2);

            Guns();
            HeavyGuns();
            Handling();
            Impacts();
            Body();
            Grenades();
            Interface();
            Voices();
            Nature();
            Shotgun();
            Arrest();
            Devices();
            Launcher();
            Goals();
        }

        internal static void Open(string sourceFolder, string targetFolder)
        {
            source = sourceFolder;
            target = targetFolder;
            loaded.Clear();
        }

        // --- Schüsse ---------------------------------------------------------

        static void Guns()
        {
            for (int i = 0; i < 4; i++)
            {
                var shot = Shot("ar_nah_" + i % 2, "ak_nah_" + i, "ar_mitte_" + i % 2, 1 + 0.012 * (i - 1.5), 0.9, 0.86, 0.075);
                var full = Mix(0.45, (shot, 0, 0), (S("griff_" + i % 3).High(700).Low(6500), 0.036, -19), (shot.In(hall, 0.11), 0, -11));
                Save("rifle_shot_" + i, full.Drive(5), -0.4);
                if (i < 2) Save("rifle_tail_" + i, shot.In(hall, 1.7).Drive(11).High(80).Low(9000), -2);

                var quiet = Quiet("ar_nah_" + i % 2, "ar_mitte_" + i % 2, 1 + 0.02 * (i - 1.5));
                Save("rifle_quiet_" + i, Mix(0.32, (quiet, 0, 0), (S("ar_verschluss").High(400).Low(7000), 0.012, -9), (S("griff_" + i % 3).High(700), 0.05, -14)).Drive(2.5), -1.5);
            }
            for (int i = 0; i < 4; i++)
            {
                var shot = Shot("ppq_nah_" + i % 3, i % 2 == 0 ? "colt_nah_0" : "colt_nah_1", "bersa_nah_" + i % 2, 1 + 0.014 * (i - 1.5), 0.94, 0.8, 0.05);
                var full = Mix(0.4, (shot, 0, 0), (S("griff_" + (i + 1) % 3).High(1200).Low(8000), 0.03, -20), (shot.In(hall, 0.1), 0, -12));
                Save("pistol_shot_" + i, full.Drive(4).Shelf(7500, -1), -0.6);
                if (i < 2) Save("pistol_tail_" + i, shot.In(hall, 1.5).Drive(10).High(90).Low(9000), -2.5);

                var quiet = Quiet("ppq_nah_" + i % 3, "bersa_nah_" + i % 2, 1.03 + 0.02 * i);
                Save("pistol_quiet_" + i, Mix(0.26, (quiet, 0, 0), (S("pistole_schlitten_vor").High(700).Low(4500), 0.022, -11)).Drive(2), -2);
            }
            // Maschinenpistole: trocken und kurz, heller als das Gewehr
            for (int i = 0; i < 4; i++)
            {
                var shot = Shot("bersa_nah_" + i % 2, "ppq_nah_" + i % 3, "colt_nah_" + i % 2, 0.96 + 0.014 * i, 0.88, 0.76, 0.045);
                var full = Mix(0.36, (shot, 0, 0), (S("ar_verschluss").High(600).Low(6500), 0.024, -17), (shot.In(hall, 0.09), 0, -12));
                Save("smg_shot_" + i, full.Drive(4).Shelf(7000, -2), -1.2);
                if (i < 2) Save("smg_tail_" + i, shot.In(hall, 1.4).Drive(10).High(95).Low(8500), -3);
                Save("smg_quiet_" + i, Mix(0.26, (Quiet("bersa_nah_" + i % 2, "colt_nah_" + i % 2, 0.94 + 0.02 * i), 0, 0), (S("ar_verschluss").High(500).Low(6000), 0.014, -10)).Drive(2), -2.5);
            }
            // Präzisionsgewehr: großes Kaliber mit viel Druck und langem Raum
            for (int i = 0; i < 3; i++)
            {
                var shot = Shot("ak_nah_" + i, "nova_nah_" + i % 2, "nova_mitte", 0.9 + 0.012 * i, 0.9, 0.66, 0.12);
                var full = Mix(0.6, (shot, 0, 0), (S("ar_verschluss").High(350).Low(6000), 0.05, -18), (shot.In(hall, 0.14), 0, -9));
                Save("dmr_shot_" + i, full.Drive(6).Shelf(7000, -1.5), -0.3);
                if (i < 2) Save("dmr_tail_" + i, shot.In(hall, 2.1).Drive(12).High(70).Low(8000), -1.2);
                Save("dmr_quiet_" + i, Mix(0.36, (Quiet("ak_nah_" + i, "nova_mitte", 0.82 + 0.02 * i), 0, 0), (S("ar_verschluss").High(350).Low(6000), 0.02, -9)).Drive(2.5), -1.5);
            }
            for (int i = 0; i < 3; i++)
            {
                var shot = Shot(i % 2 == 0 ? "nova_nah_0" : "nova_nah_1", "daly_nah_" + i % 2, "nova_mitte", 0.97 + 0.012 * i, 0.88, 0.72, 0.13);
                Save("shotgun_shot_" + i, Mix(0.6, (shot, 0, 0), (shot.In(hall, 0.13), 0, -9)).Bell(3600, 0.7, -5).Drive(8).Shelf(7500, -2), -0.3);
                if (i < 2) Save("shotgun_tail_" + i, shot.In(hall, 2).Drive(12).High(65).Low(8000), -1);
            }
        }

        /// <summary>Revolver, Scharfschützengewehr und leichtes MG.</summary>
        static void HeavyGuns()
        {
            var weight = S("holz_hammer").Low(500).Norm();
            // Revolver: runder, schwerer Schlag ohne mechanisches Nachklappern
            for (int i = 0; i < 4; i++)
            {
                var shot = Shot("colt_nah_" + i % 2, "daly_nah_" + i / 2, "nova_mitte", 0.86 + 0.014 * i, 0.94, 0.74, 0.085);
                Save("revolver_shot_" + i, Mix(0.5, (shot, 0, 0), (shot.In(hall, 0.12), 0, -10)).Drive(5).Shelf(7000, -1.5), -0.4);
                if (i < 2) Save("revolver_tail_" + i, shot.In(hall, 1.8).Drive(11).High(75).Low(8500), -1.8);
            }
            SaveEven("revolver_open", Mix(0.26, (S("pistole_raste").High(260).Low(8000), 0, 0), (S("ratsche").Cut(0, 0.09).High(500).Low(7000).Norm(), 0.045, -10), (weight.Pitch(1.4), 0.07, -10)), -19);
            SaveEven("revolver_eject", Mix(0.24, (S("schleifen").Pitch(1.2).High(500).Low(7000).Env(0.002, 0.02, 0.03), 0, -4), (S("raste_b").High(300).Low(7000), 0.02, 0)), -20);
            SaveEven("revolver_load", Mix(0.36, (S("patrone_0").Cut(0.38, 0.2).Env(0.004, 1, 1).High(300).Low(8000).Level(), 0, 0), (S("patrone_1").Cut(0.42, 0.2).Env(0.004, 1, 1).High(300).Low(7000).Level(), 0.03, -3),
                (S("raste_a").High(300).Low(7000).Level(), 0.075, -2), (weight.Pitch(1.3).Level(), 0.02, -8)), -18);
            SaveEven("revolver_close", Mix(0.3, (S("pistole_schlitten_vor").Pitch(1.12).High(160).Shelf(4500, -8), 0, 0), (S("raste_c").High(300).Low(7000), 0.012, -6), (weight.Pitch(1.2), 0.004, -9)), -17);
            // Scharfschützengewehr: das größte Kaliber, der Raum rollt lange nach
            for (int i = 0; i < 3; i++)
            {
                var shot = Shot("ak_nah_" + (i + 1), "daly_nah_" + i % 2, "nova_mitte", 0.8 + 0.012 * i, 0.84, 0.58, 0.15);
                Save("sniper_shot_" + i, Mix(0.75, (shot, 0, 0), (shot.In(hall, 0.18), 0, -8)).Drive(7).Shelf(6500, -2), -0.3);
                if (i < 2) Save("sniper_tail_" + i, shot.In(hall, 2.7).Drive(13).High(55).Low(7000), -0.8);
                Save("sniper_quiet_" + i, Quiet("ak_nah_" + (i + 1), "nova_mitte", 0.74 + 0.02 * i).Drive(2.5), -1.5);
            }
            SaveEven("sniper_bolt_back", Mix(0.36, (S("raste_a").Pitch(0.85).High(250).Low(7000).Level(), 0, -3), (S("schleifen").Pitch(0.85).High(350).Low(6500).Level(), 0.03, -5), (S("ar_verschluss").Pitch(0.82).High(180).Low(8000).Level(), 0.13, 0), (weight.Level(), 0.135, -9)), -17);
            SaveEven("sniper_bolt_forward", Mix(0.38, (S("ar_schlag").Pitch(0.84).High(160).Low(8000).Level(), 0, 0), (S("schleifen").Pitch(0.95).High(400).Low(6000).Level(), 0, -9), (weight.Pitch(0.95).Level(), 0.006, -6), (S("raste_b").Pitch(0.85).High(250).Low(7000).Level(), 0.1, -4)), -16);
            // Leichtes MG: satt und tief, dazu klappert leise der Gurt
            for (int i = 0; i < 4; i++)
            {
                var shot = Shot("ak_nah_" + i, "ar_mitte_" + i % 2, "nova_mitte", 0.93 + 0.012 * i, 0.84, 0.72, 0.07);
                Save("lmg_shot_" + i, Mix(0.46, (shot, 0, 0), (S("ar_verschluss").Pitch(0.9).High(400).Low(6000), 0.03, -17), (S("messing_" + i).High(900).Low(8000).Norm(), 0.045, -24), (shot.In(hall, 0.11), 0, -11)).Drive(5).Shelf(7500, -1.5), -0.6);
                if (i < 2) Save("lmg_tail_" + i, shot.In(hall, 1.8).Drive(11).High(75).Low(8500), -1.8);
                Save("lmg_quiet_" + i, Mix(0.32, (Quiet("ak_nah_" + i, "ar_mitte_" + i % 2, 0.88 + 0.02 * i), 0, 0), (S("ar_verschluss").Pitch(0.9).High(400).Low(6500), 0.014, -8)).Drive(2.5), -1.5);
            }
            SaveEven("lmg_mag_out", Mix(0.5, (S("raste_a").Pitch(0.85).High(250).Level(), 0, -3), (S("ar_magazin_raus").Pitch(0.82).High(200).Low(8000).Level(), 0.04, 0), (S("messing_1").Pitch(0.9).High(700).Low(7000).Level(), 0.12, -13), (Rustle(61, 0.35), 0.08, -20)), -17);
            SaveEven("lmg_mag_in", Mix(0.5, (S("ar_magazin_rein").Pitch(0.8).High(140).Low(8500).Level(), 0, 0), (weight.Pitch(0.85).Level(), 0.01, -6), (S("messing_2").Pitch(0.9).High(700).Low(7000).Level(), 0.06, -13), (S("raste_b").Pitch(0.85).High(300).Level(), 0.13, -4)), -16);
        }

        /// <summary>Schrotflinte als Hauptwaffe: größer und runder als die kurze für Türschlösser, mit schwerem Vorderschaft und einzelnen Patronen.</summary>
        static void Shotgun()
        {
            var weight = S("holz_hammer").Low(500).Norm();
            for (int i = 0; i < 4; i++)
            {
                var shot = Shot("nova_nah_" + i % 2, "daly_nah_" + (i / 2 + i) % 2, "ak_nah_" + i, 0.9 + 0.012 * i, 0.84, 0.62, 0.16);
                Save("shotgun_main_shot_" + i, Mix(0.7, (shot, 0, 0), (S("griff_" + i % 3).High(600).Low(5000), 0.045, -21), (shot.In(hall, 0.16), 0, -8)).Bell(3600, 0.7, -4).Drive(8).Shelf(7500, -2), -0.3);
                if (i < 2) Save("shotgun_main_tail_" + i, shot.In(hall, 2.2).Drive(12).High(60).Low(7500), -1);
                if (i < 3) Save("shotgun_main_quiet_" + i, Mix(0.4, (Quiet("nova_nah_" + i % 2, "nova_mitte", 0.8 + 0.02 * i), 0, 0), (S("griff_" + i % 3).High(600).Low(5000), 0.04, -13)).Drive(2.5), -1.5);
                // Patrone: Daumen schiebt sie ins Rohr, die Sperre rastet ein. Beginnt kurz vor dem Einrasten.
                double tune = 0.92 + 0.045 * i, from = i % 2 == 0 ? 0.385 : 0.42, catchAt = 0.047 / tune;
                Sound shell = S("patrone_" + i % 2).Cut(from, 0.2).Env(0.006, 1, 1).Pitch(tune), push = weight.Pitch(1.15 + 0.06 * i);
                var pushed = Mix(0.3, (shell.High(350).Low(6000).Shelf(3500, -5).Level(), 0, -2), (S("raste_" + "abc"[i % 3]).High(250).Low(4500).Level(), catchAt, -3),
                    (push.Level(), catchAt, -3), (Rustle(200 + i, 0.3), 0, -24));
                SaveEven("shotgun_main_shell_" + i, pushed, -18);
                if (i == 0) SaveEven("shotgun_main_shell", pushed, -18); // für Waffen mit nur einem Klang je Handgriff
            }
            Save("shotgun_main_pump_back", Mix(0.34, (S("pumpe").Cut(0, 0.165).Pitch(0.86).Env(0, 0.15, 0.014).High(65).Shelf(5500, -3), 0, 0), (weight.Pitch(0.8), 0.07, -8)), -1.5);
            Save("shotgun_main_pump_forward", Mix(0.38, (S("pumpe").Cut(0.165, 0.3).Pitch(0.86).Env(0.002, 1, 1).High(65).Shelf(5500, -3), 0, 0), (weight.Pitch(0.8), 0.024, -7), (S("metall_dumpf").Low(700).Env(0, 0.02, 0.06), 0.026, -14)), -1);
            Save("shotgun_main_dry", Mix(0.16, (S("klick_trocken").Pitch(0.85).High(200).Low(7000), 0, 0), (weight.Pitch(1.4), 0.002, -14)), -5);
        }

        /// <summary>Drei Schichten: der echte Knall aus der Nähe, ein größeres Kaliber als Körper und der Druck im Bauch.</summary>
        static Sound Shot(string crack, string body, string push, double tune, double bodyTune, double pushTune, double pushLength) => Mix(0.4,
            (S(crack).Pitch(tune).High(80).Shelf(8500, -1.5).Bell(3400, 0.7, 3), 0, 0),
            (S(body).Pitch(bodyTune * tune).High(75).Low(3600).Env(0, 0.02, 0.05).Norm(), 0, -5),
            (S(push).Mono().Pitch(pushTune).High(48).High(48).Low(170).Env(0, 0.03, pushLength).Norm(), 0, -10)).High(45);

        /// <summary>Mit Schalldämpfer bleibt ein weicher Druckstoß mit Gaszischen. Den Rest hört man von der Mechanik.</summary>
        static Sound Quiet(string crack, string push, double tune) => Mix(0.3,
            (S(crack).Pitch(tune).Low(2600).Env(0.0012, 0.012, 0.035).Norm(), 0, 0),
            (S(crack).Pitch(tune * 0.9).High(1800).Low(8500).Env(0.004, 0.015, 0.05).Norm(), 0.002, -9),
            (S(push).Mono().Pitch(0.9).High(50).Low(180).Env(0.001, 0.02, 0.04).Norm(), 0, -7)).High(45);

        // --- Handhabung ------------------------------------------------------

        static void Handling()
        {
            var weight = S("holz_hammer").Low(500).Norm();
            Save("rifle_dry", Mix(0.12, (S("klick_trocken").High(250), 0, 0), (S("griff_1").High(900), 0.004, -9)), -5);
            Save("rifle_mag_out", Mix(0.42, (S("raste_a").High(300), 0, -5), (S("ar_magazin_raus").High(260).Low(9000), 0.02, 0), (Rustle(11, 0.3), 0.08, -20)), -3);
            Save("rifle_mag_in", Mix(0.36, (S("ar_magazin_rein").High(180).Low(9500), 0, 0), (weight, 0.01, -9), (S("raste_b").High(400), 0.03, -8)), -1.5);
            Save("rifle_bolt_back", Mix(0.3, (S("schleifen").High(500).Low(8000), 0, -8), (S("ar_verschluss").High(220), 0.05, 0), (weight, 0.055, -14)), -3);
            Save("rifle_bolt_forward", Mix(0.36, (S("verschluss_schlag").High(70).Shelf(6000, -1), 0, 0), (S("ar_schlag").High(250), 0.004, -6)), -1);
            Save("pistol_mag_out", Mix(0.3, (S("pistole_raste").High(350), 0, 0), (S("raste_c").High(500), 0.05, -9), (Rustle(12, 0.2), 0.05, -22)), -4);
            Save("pistol_mag_in", Mix(0.3, (S("pistole_magazin").High(250).Low(10000), 0, 0), (weight.Pitch(1.2), 0.06, -11)), -2);
            Save("pistol_slide_back", Mix(0.2, (S("pistole_schlitten_zurueck").High(300).Shelf(4200, -9), 0, 0)), -4);
            Save("pistol_slide_forward", Mix(0.28, (S("pistole_schlitten_vor").High(120).Shelf(4200, -9), 0, 0), (weight.Pitch(1.3), 0.002, -13)), -2);
            Save("pump_back", Mix(0.3, (S("pumpe").Cut(0, 0.165).Env(0, 0.13, 0.012).High(70).Shelf(6000, -2), 0, 0), (weight, 0.06, -12)), -1.5);
            Save("pump_forward", Mix(0.32, (S("pumpe").Cut(0.165, 0.3).Env(0.002, 1, 1).High(70).Shelf(6000, -2), 0, 0), (weight, 0.02, -10)), -1);
            Save("switch_click", Mix(0.12, (S("schalter").High(250).Low(9000), 0, 0)), -6);

            for (int i = 0; i < 2; i++)
            {
                Save("aim_in_" + i, Mix(0.22, (Rustle(20 + i, 0.18), 0, 0), (S("griff_" + i).High(400).Low(4900.0), 0.07, -9)), -9);
                Save("aim_out_" + i, Mix(0.2, (Rustle(24 + i, 0.16).Low(3600.0), 0, 0), (S("raste_c").High(400).Low(3900.0), 0.05, -14)), -11);
                Save("whoosh_" + i, Mix(0.3, (S("rauschen").Cut(0.3 + i, 0.3).Env(0.09, 0.02, 0.045).High(180).Low(1100).Norm(), 0, 0), (Rustle(44 + i, 0.24), 0, -18)), -8);
                Save("gear_switch_" + i, Mix(0.45, (Rustle(28 + i, 0.4), 0, -2), (S("griff_2").High(300).Low(8400.0), 0.1, -7), (S("raste_a").High(300).Low(9800.0), 0.24 + 0.02 * i, -3), (weight, 0.25, -12)), -4);
                Save("stance_" + i, Mix(0.5, (Rustle(32 + i, 0.45).Low(4500.0), 0, 0), (S("tritt_" + i).Pitch(1.2).High(70).Low(500).Norm(), 0.2, -9)), -10);
            }
        }

        // --- Einschläge ------------------------------------------------------

        static void Impacts()
        {
            var stones = new[] { "stein_treffer", "stein_bruch", "stein_fall_a", "steine" };
            var crumbs = new[] { "broesel_a", "broesel_b", "broesel_c", "broesel_a" };
            for (int i = 0; i < 4; i++)
            {
                Save("impact_" + i, Mix(0.5, (S(stones[i]).High(120).Shelf(6500, -2).Env(0, 0.03, 0.06), 0, 0),
                    (S("schlag_mitte").Pitch(1 + 0.06 * i).Low(1600).Env(0, 0.02, 0.05), 0, -3), (S(crumbs[i]).High(500).Shelf(6000, -1), 0.07, -17)), -2);
                SaveEven("impact_wood_" + i, Mix(0.4, (S("holz_treffer_" + i).Shelf(6000, -1), 0, 0),
                    (S("holz_dumpf").Pitch(1.05 - 0.05 * i).Low(900), 0, -4), (S("holz_splitter_" + i % 2).Shelf(6000, -2), 0.012, -11)), -17.4);
                // Gipskarton: hohler, matter Schlag, danach rieseln Brösel
                Save("impact_drywall_" + i, Mix(0.6, (S(i % 2 == 0 ? "schlag_a" : "schlag_b").Pitch(0.95 + 0.05 * i).Low(5300.0).Env(0, 0.03, 0.05), 0, 0),
                    (S("holz_hohl").Pitch(0.8 + 0.05 * i).Low(900).Env(0, 0.03, 0.06), 0, -4), (S(crumbs[(i + 1) % 4]).High(400).Low(9100.0), 0.06, -14), (S(crumbs[(i + 2) % 4]).High(400).Low(7700.0), 0.2, -20)), -2);
            }
            for (int i = 0; i < 3; i++)
            {
                Save("impact_metal_" + i, Mix(0.6, (S("metall_" + i).High(90).Shelf(5500, -2), 0, 0), (S("metall_klang").Pitch(1 + 0.08 * i).High(300).Low(7000.0), 0, -8)), -2);
                Save("impact_body_" + i, Mix(0.3, (S(i == 1 ? "koerper_b" : "koerper_a").Pitch(1.1 + 0.08 * i).High(60).Low(1800).Env(0, 0.03, 0.05), 0, 0),
                    (S("nass_" + i).High(300).Low(6300.0), 0.004, -9), (S("schlag_mitte").Low(1200).Env(0, 0.01, 0.03), 0, -6)), -2);
                Save("shatter_" + i, Mix(1.0, (S("glas_" + i).Shelf(7000, -2), 0, 0), (S("glas_scherben_" + i % 2).Shelf(7000, -3), 0.16, -9)), -3);
            }
            for (int i = 0; i < 4; i++)
            {
                // Holz bricht: Schlag, Krachen der Fasern und ein Splittern hinterher, jedes Mal anders gestimmt
                double tune = 0.88 + 0.09 * i;
                SaveEven("wood_break_" + i, Mix(0.9, (S("holz_krachen").Pitch(tune).Shelf(7000, -2), 0, 0), (S("holz_treffer_" + i).Pitch(0.85).Low(2600), 0, -3),
                    (S("holz_splitter_" + i % 2).Pitch(tune).Shelf(6500, -2), 0.05 + 0.02 * i, -7), (S("wucht_holz").Pitch(0.9 + 0.05 * i).Low(700).Env(0, 0.04, 0.08), 0, -6)), -18);
                SaveEven("wood_fall_" + i, Mix(0.45, (S(i % 2 == 0 ? "holz_dumpf" : "holz_hohl").Pitch(0.95 + 0.12 * i).Low(3600), 0, 0), (S("holz_klang").Pitch(0.8 + 0.1 * i).High(200).Low(4200).Env(0, 0.02, 0.05), 0.006, -9),
                    (S("holz_hammer").Pitch(1.2).Low(2400).Env(0, 0.015, 0.04), 0.07 + 0.015 * i, -10)), -21);
                SaveEven("rubble_fall_" + i, Mix(0.45, (S(stones[(i + 1) % 4]).Pitch(1.05 + 0.08 * i).High(140).Low(5200).Env(0, 0.03, 0.07), 0, 0), (S(crumbs[i]).High(400).Low(6500), 0.02, -9)), -22);
            }
            Save("ram", Mix(0.8, (S("wucht_holz").Pitch(0.86).Low(8400.0).Env(0, 0.08, 0.13), 0, 0), (S("metall_schlag").Pitch(0.8).Low(4900.0), 0, -5), (S("holz_krachen").Low(9800.0), 0.03, -10)).Drive(3), -0.8);
            Save("kick", Mix(0.5, (S("koerper_b").Pitch(0.8).Low(1200).Env(0, 0.05, 0.08).Norm(), 0, 0), (S("holz_dumpf").Low(3500), 0, -4), (S("sohle_0").High(300).Low(5000), 0, -9)).Drive(2), -1.5);
            Save("door_open", Mix(1.0, (S("raste_c").High(250).Low(6500), 0, -2), (S("griff_0").High(300).Low(6000), 0.02, -6), (S("schleifen").Pitch(0.5).High(150).Low(1600).Env(0.12, 0.2, 0.25).Norm(), 0.12, -15), (S("holz_hohl").Pitch(0.8).Low(1500), 0.5, -12)), -7);
            Save("shield_hit", Mix(0.5, (S("koerper_b").Pitch(0.85).Low(1600), 0, 0), (S("schild_platte").High(120).Low(6300.0), 0, -4)), -2);
            Save("door_burst", Mix(1.3, (S("tuer_schlag").Shelf(6000, -1), 0, 0), (S("wucht_holz").Low(1500).Env(0, 0.05, 0.1), 0, -2), (S("metall_1").High(300).Low(9800.0), 0.006, -9),
                (S("holz_krachen").Shelf(7000, -1), 0.025, -5), (S("holz_faellt").Shelf(6000, -1), 0.36, -13)).Drive(3), -0.6);
        }

        // --- Schritte, Hülsen, Körper -----------------------------------------

        static void Body()
        {
            // Ein Schritt besteht aus dem Gewicht (dumpfer Tritt), dem Kontakt der Sohle und dem Ballen, der kurz danach abrollt.
            for (int i = 0; i < 8; i++)
            {
                double tune = 0.94 + 0.13 * (i * 5 % 8) / 7, roll = 0.078 + 0.004 * (i * 3 % 8);
                Sound Weight(int n, double pitch, double top) => S("tritt_" + n % 3).Pitch(pitch * tune).High(105).High(105).Low(top).Level();
                Sound Sole(int n, double pitch, double low, double high) => S("sohle_" + n % 2).Pitch(pitch * tune).High(low).Low(high).Low(high).Level();
                Sound Board(int n, double pitch, double high) => S("holzschritt_" + n % 2).Pitch(pitch * tune).High(75).Low(high).Env(0.002, 0.05, 0.045).Level();

                SaveEven("step_wood_" + i, Mix(0.34, (Weight(i, 1.5, 600), 0, -5), (Board(i, 1.02, 2200), 0, 0), (Sole(i, 0.85, 350, 3600), 0.004, -9),
                    (Board(i + 1, 1.24, 1500), roll, -9), (Sole(i + 1, 1.05, 400, 3000), roll, -14)), -21);
                SaveEven("step_concrete_" + i, Mix(0.32, (Weight(i, 1.7, 900), 0, 0), (Sole(i, 0.8, 250, 3800), 0.002, -4),
                    (Weight(i + 1, 2.1, 900), roll, -10), (Sole(i + 1, 0.98, 300, 3200), roll, -11)), -21);
                SaveEven("step_carpet_" + i, Mix(0.32, (Weight(i, 1.5, 560), 0, 0), (Sole(i, 0.7, 200, 1700), 0.006, -9),
                    (Weight(i + 1, 1.9, 600), roll + 0.01, -9), (Sole(i + 1, 0.8, 220, 1400), roll + 0.01, -15)), -25);
                SaveEven("step_gear_" + i, Mix(0.34, (Rustle(160 + i, 0.3).Low(2600), 0, 0), (S("tritt_" + (i + 2) % 3).Pitch(1.9 * tune).High(180).Low(900).Level(), 0.02, -9)), -31);
            }
            for (int i = 0; i < 4; i++)
            {
                // Messing: hell und kurz, aber nicht schrill. Pistolenhülsen sind kleiner und klingen höher.
                var brass = S("messing_" + i).High(600).Shelf(5000, -7).Env(0, 0.02, 0.05);
                Save("casing_rifle_" + i, Mix(0.3, (brass.Pitch(0.8), 0, 0), (S("messing_" + (i + 1) % 4).Pitch(0.85).High(700).Shelf(5000, -8).Env(0, 0.01, 0.03), 0.045 + 0.012 * i, -12)), -4);
                Save("casing_pistol_" + i, Mix(0.24, (brass.Pitch(0.96).Env(0, 0.015, 0.035), 0, 0)), -5);
                Save("casing_soft_" + i, Mix(0.18, (brass.Low(1500).Norm(), 0, -5), (S("ferse_" + i % 3).Pitch(1.8).Low(600).Env(0, 0.01, 0.02).Norm(), 0, -7)), -9);
            }
            for (int i = 0; i < 3; i++)
            {
                SaveEven("casing_shell_" + i, Mix(0.26, (S("huelse_plastik_" + i).High(250).Low(6000).Env(0, 0.02, 0.04), 0, 0), (S("messing_" + i).Pitch(0.75).High(500).Low(5000).Env(0, 0.01, 0.03), 0.002, -8)), -23);
                Save("body_fall_" + i, Mix(0.8, (S(i == 1 ? "koerper_a" : "koerper_b").Pitch(0.78 + 0.07 * i).Low(1100), 0, 0), (S("stoss_dumpf").Pitch(0.8).Low(800), 0.11 + 0.03 * i, -5),
                    (Rustle(80 + i, 0.5), 0, -15), (S("raste_" + "abc"[i]).High(500).Low(4500), 0.14, -17)), -2);
            }
            for (int i = 0; i < 2; i++)
                Save("land_" + i, Mix(0.5, (S("tritt_" + i).Pitch(1.3).High(75).High(75).Low(700).Level(), 0, 0), (S("sohle_" + i).Pitch(0.8).High(220).Low(2600).Level(), 0.01, -9),
                    (S("tritt_" + (i + 1)).Pitch(1.5).High(75).High(75).Low(700).Level(), 0.06, -4), (Rustle(90 + i, 0.4).Low(3000), 0.03, -12)), -5);
        }

        // --- Granaten --------------------------------------------------------

        static void Grenades()
        {
            Save("grenade_pin", Mix(0.45, (S("ring").High(600).Shelf(7000, -6), 0, 0), (S("feder").High(800).Low(7000), 0.13, -8), (Rustle(40, 0.3), 0, -20)), -6);
            Save("grenade_spoon", Mix(0.35, (S("buegel").High(700).Shelf(7000, -5), 0, 0)), -7);
            for (int i = 0; i < 3; i++)
                Save("grenade_bounce_" + i, Mix(0.35, (S("metall_" + i).Pitch(1.25).High(200).Low(5000).Env(0, 0.02, 0.05), 0, 0), (S("stoss_dumpf").Pitch(1.4).Low(1200), 0, -4)), -3);

            var blast = Mix(1.5, (S("nova_mitte").Pitch(0.45).Low(3000).Env(0, 0.08, 0.16).Norm(), 0, 0), (S("ak_nah_0").Pitch(0.7).Shelf(7000, -2), 0, -2),
                (S("druckwelle").Notch(1090).Low(2600).Env(0, 0.15, 0.3), 0.004, -2), (S("wucht_holz").Pitch(0.5).Low(900).Env(0, 0.12, 0.22), 0.008, -3),
                (S("stein_bruch").High(300).Low(6000), 0.28, -16), (S("broesel_b").High(400).Low(6000), 0.5, -20), (S("broesel_c").High(400).Low(5500), 0.75, -24));
            Save("explosion", blast.High(50).Drive(7), -0.2);
            Save("explosion_tail", blast.Mono().In(hall, 2.8).Drive(9).High(45).Low(6000), -0.8);
            var flash = Mix(0.8, (S("ppq_nah_0").Pitch(0.82), 0, 0), (S("nova_nah_0").Pitch(1.1), 0.001, -2), (S("druckwelle").Notch(1090).Low(5000).Env(0, 0.05, 0.12), 0.002, -4));
            Save("flashbang", flash.Drive(7), -0.4);
            Save("flashbang_tail", flash.Mono().In(hall, 2).Drive(10).High(80).Low(9000), -1.5);
        }

        // --- Rückmeldung und Menü ----------------------------------------------

        static void Interface()
        {
            for (int i = 0; i < 3; i++)
                Save("hit_" + i, Mix(0.14, (S("koerper_a").Pitch(1.5 + 0.1 * i).High(90).Low(2200).Env(0, 0.012, 0.022).Norm(), 0, 0), (S("raste_b").High(900).Low(5000).Env(0, 0.004, 0.01), 0, -9)), -5);
            Save("headshot", Mix(0.3, (S("holz_klang").Pitch(1.15).High(300).Low(5000).Env(0, 0.02, 0.05), 0, 0), (S("messing_1").High(900).Low(7000).Env(0, 0.01, 0.04), 0, -12)), -6);
            // Kill: ein satter, tiefer Schlag mit kurzem dunklen Nachklang
            Save("kill", Mix(0.7, (S("koerper_b").Pitch(0.72).Low(420).Env(0, 0.05, 0.1).Norm(), 0, 0), (S("metall_klang").Pitch(0.7).High(140).Low(2800), 0.004, -7), (S("raste_b").High(600).Low(4500), 0, -11)), -2);

            // Fokus: tiefer Sog hinein, kurzes Aufschnappen heraus
            Save("focus_in", Mix(1.1, (S("druckwelle").Pitch(0.6).Low(700).Env(0.02, 0.2, 0.3).Norm(), 0, -2), (S("rauschen").Cut(1.0, 0.9).Env(0.3, 0.05, 0.2).High(120).Low(1500).Norm(), 0, -5), (S("metall_klang").Pitch(0.5).High(120).Low(1800).Env(0.05, 0.2, 0.3).Norm(), 0.02, -14)), -5);
            Save("focus_out", Mix(0.6, (S("rauschen").Cut(2.0, 0.5).Env(0.26, 0.02, 0.06).High(200).Low(2600).Norm(), 0, -2), (S("stoss_dumpf").Pitch(0.8).Low(700).Norm(), 0.27, -4)), -8);
            Save("untie", Mix(1.0, (Rustle(80, 0.9), 0, 0), (S("griff_1").High(400).Low(5000), 0.2, -8), (S("griff_0").High(400).Low(5000), 0.62, -8)), -8);
            Save("freed", Mix(0.8, (S("messing_2").Pitch(0.6).High(250).Low(4500), 0, -4), (S("messing_0").Pitch(0.75).High(250).Low(4500), 0.13, -5), (S("raste_a").High(300).Low(6000), 0, -9)), -7);

            Save("ui_hover", Mix(0.06, (S("tick").High(500).Low(5000).Env(0, 0.004, 0.012), 0, 0)), -16);
            Save("ui_click", Mix(0.12, (S("schalter").High(200).Low(6500), 0, 0)), -8);
            Save("ui_tab", Mix(0.22, (Rustle(50, 0.16), 0, -10), (S("klick_trocken").High(250).Low(6000), 0.04, 0)), -9);
            Save("ui_equip", Mix(0.3, (S("raste_b").High(250).Low(8000), 0, 0), (S("schleifen").High(600).Low(6000).Env(0.01, 0.03, 0.03), 0, -9), (S("holz_hammer").Low(600), 0.03, -12)), -6);
            Save("ui_back", Mix(0.16, (S("tick").High(200).Low(3500), 0, 0)), -10);
            Save("ui_confirm", Mix(0.5, (S("verschluss_schlag").High(90).Low(7000), 0.03, 0), (S("raste_a").High(300), 0, -8), (Rustle(52, 0.3), 0.05, -16)), -5);
        }

        // --- Festnehmen, Einsatzgerät, Ziele -----------------------------------

        static void Arrest()
        {
            for (int i = 0; i < 3; i++)
            {
                // Waffe fällt: Griffstück und Metall schlagen auf, kippen nach und bleiben liegen
                double tune = 0.94 + 0.07 * i;
                SaveEven("gun_drop_" + i, Mix(0.75, (S("metall_" + i).Pitch(1.12 * tune).High(150).Shelf(4500, -4).Env(0, 0.03, 0.07).Level(), 0, 0), (S("holz_dumpf").Pitch(tune).Low(700).Level(), 0, -3),
                    (S("griff_2").Pitch(tune).High(300).Low(5500).Level(), 0.015, -8), (S("huelse_plastik_" + i).Pitch(0.6).High(200).Low(4000).Level(), 0.13 + 0.025 * i, -6),
                    (S("metall_" + (i + 1) % 3).Pitch(1.35 * tune).High(200).Low(4500).Env(0, 0.015, 0.05).Level(), 0.135 + 0.025 * i, -9), (S("griff_1").High(400).Low(4500).Level(), 0.27 + 0.02 * i, -13)), -16.5);
            }
            // Kabelbinder: Zähne ratschen immer dichter, dann ein kurzer fester Zug
            SaveEven("zip_tie", Mix(0.75, (Rustle(210, 0.65), 0, -12), (S("ratsche").High(500).Low(6500).Shelf(4000, -5).Swell(0.03, 0.02).Level(), 0.03, -3), (S("ratsche").Pitch(1.5).High(600).Low(6500).Shelf(4000, -5).Level(), 0.34, 0),
                (S("raste_b").High(300).Low(5000).Level(), 0.575, -2), (S("tritt_1").Pitch(1.8).High(150).Low(600).Level(), 0.57, -10)), -19);
        }

        static void Devices()
        {
            Save("smoke_pop", Mix(0.6, (S("plopp").Pitch(0.62).Low(2200).Norm(), 0, 0), (S("koerper_b").Pitch(1.15).High(60).Low(700).Env(0, 0.03, 0.06).Norm(), 0, -3), (S("metall_klang").Pitch(1.2).High(250).Low(4000), 0.004, -12),
                (S("gas_stoss").High(300).Low(4500).Shelf(3000, -4), 0.01, -9)).Drive(2), -3);
            // Rauch: weiches Ausströmen, das von selbst versiegt
            var gas = new List<(Sound, double, double)>();
            for (int i = 0; i < 12; i++)
                gas.Add((S("rauschen").Cut(0.05 + 0.09 * (i * 5 % 12), 1.1).Pitch(0.62 + 0.05 * (i * 7 % 5) / 4).High(220).Low(3400 - 170 * i).Swell(0.55, 0.85).Level(), i == 0 ? 0 : 0.5 * i, -1.15 * i));
            SaveEven("smoke_hiss", Mix(7.4, gas.ToArray()).Swell(0.12, 2.5).Shelf(2500, -4), -25);

            SaveEven("charge_place", Mix(0.75, (Rustle(214, 0.5), 0, -10), (S("klett").High(350).Low(5000).Shelf(3000, -5).Swell(0.02, 0.05).Level(), 0.02, -7), (S("schloss").High(100).Low(2600).Level(), 0.29, 0),
                (S("tritt_0").Pitch(1.5).High(80).Low(500).Level(), 0.3, -5), (S("tritt_2").Pitch(1.7).High(90).Low(500).Level(), 0.5, -9)), -17);
            SaveEven("charge_arm", Mix(0.5, (S("feder").High(500).Low(5000).Shelf(3000, -4).Env(0, 0.05, 0.05).Level(), 0, -9), (S("kippschalter_1").High(200).Low(5500).Level(), 0.1, 0), (S("raste_a").High(300).Low(6000).Level(), 0.26, -3)), -20);

            // Türsprengung: kürzer und trockener als die Granate, dafür bricht hörbar Holz
            var blast = Mix(1.2, (S("nova_mitte").Pitch(0.55).Low(3500).Env(0, 0.06, 0.12).Norm(), 0, 0), (S("daly_nah_0").Pitch(0.8).Shelf(7000, -2), 0, -1), (S("druckwelle").Notch(1090).Low(2200).Env(0, 0.08, 0.16), 0.003, -4),
                (S("tuer_schlag").Low(3000), 0.006, -3), (S("holz_krachen").Shelf(6500, -2), 0.035, -9), (S("holz_faellt").Shelf(6000, -2), 0.34, -15), (S("broesel_b").High(400).Low(5500), 0.42, -21));
            Save("charge_blast", blast.High(48).Drive(6), -0.3);
            Save("charge_tail", blast.Mono().In(hall, 2.3).Drive(9).High(50).Low(6500), -1);

            // Türkamera: biegsamer Schaft schabt unter dem Türblatt durch
            var cable = Mix(0.8, (S("schleifen").Pitch(0.42).High(250).Low(2600).Swell(0.1, 0.12).Level(), 0, 0), (S("tuete").Cut(0.1, 0.7).High(500).Low(3000).Swell(0.15, 0.2).Level(), 0.05, -9), (Rustle(218, 0.6), 0.05, -14));
            SaveEven("camera_in", Mix(0.85, (cable, 0, 0), (S("tick").High(300).Low(4000).Level(), 0.6, -4), (S("holz_hohl").Pitch(1.2).Low(1200).Level(), 0.03, -11)), -23);
            SaveEven("camera_out", Mix(0.7, (cable.Pitch(1.25), 0.04, 0), (S("raste_c").High(300).Low(4500).Level(), 0.52, -4)), -23);
        }

        /// <summary>Granatwerfer, Gasmaske und Stromkasten.</summary>
        static void Launcher()
        {
            for (int i = 0; i < 2; i++)
            {
                // Hohler, tiefer Abschuss: Luftstoß aus einem weiten Rohr, kein Knall
                var shot = Mix(0.8, (S("plopp").Pitch(0.42 + 0.03 * i).Low(1500).Env(0, 0.06, 0.12).Norm(), 0, 0), (S("nova_mitte").Pitch(0.62 + 0.04 * i).Low(1700).Env(0, 0.03, 0.07).Norm(), 0, -4),
                    (S("koerper_b").Pitch(0.7).Low(500).Env(0, 0.05, 0.09).Norm(), 0.002, -3), (S("gas_stoss").High(350).Low(4200).Env(0, 0.04, 0.09).Norm(), 0.006, -12), (S("raste_b").High(400).Low(5000), 0.045, -14));
                Save("launcher_shot_" + i, shot.High(45).Drive(3), -2);
                Save("launcher_tail_" + i, shot.Mono().In(hall, 2).Drive(4).High(60).Low(4200), -4);
                SaveEven("launcher_turn_" + i, Mix(0.3, (S("ratsche").Pitch(0.8 + 0.05 * i).High(250).Low(4800).Cut(0.02, 0.12).Swell(0.005, 0.03).Level(), 0, -5), (S("raste_" + (i == 0 ? "a" : "c")).Pitch(0.85).High(200).Low(5000).Level(), 0.1, 0), (S("metall_1").Pitch(1.1).High(200).Low(3000).Env(0, 0.012, 0.03).Level(), 0.102, -8)), -19);
            }
            SaveEven("launcher_open", Mix(0.55, (S("raste_b").Pitch(0.8).High(180).Low(4800).Level(), 0, 0), (S("metall_0").Pitch(0.95).High(160).Low(3200).Env(0, 0.03, 0.06).Level(), 0.09, -3), (Rustle(230, 0.4), 0.02, -13)), -17);
            for (int i = 0; i < 3; i++)
                SaveEven("launcher_load_" + i, Mix(0.4, (S("patrone_" + i).Pitch(0.62).High(140).Low(4200).Level(), 0, 0), (S("holz_hohl").Pitch(1.3 + 0.05 * i).Low(1100).Env(0, 0.02, 0.05).Level(), 0.02, -5), (Rustle(232 + i, 0.25), 0, -14)), -18);
            SaveEven("launcher_close", Mix(0.5, (S("metall_2").Pitch(0.85).High(130).Low(3600).Env(0, 0.03, 0.07).Level(), 0, 0), (S("verschluss_schlag").Pitch(0.8).High(90).Low(4500).Level(), 0.012, -3)), -15.5);

            // Husten: zwei bis drei kurze Stöße, jeder mit Luft davor
            for (int i = 0; i < 6; i++)
            {
                var voice = S("schmerz_" + (i * 2 + 1)).Pitch(0.86 + 0.02 * (i % 3));
                Sound Bark(double at, double pitch) => Mix(0.3, (voice.Cut(at, 0.13).Pitch(pitch).High(160).Low(2600).Env(0.004, 0.035, 0.035).Level(), 0, 0), (S("rauschen").Cut(0.3 + 0.2 * i, 0.12).High(500).Low(3200).Env(0.003, 0.03, 0.03).Level(), 0, -7),
                    (S("koerper_a").Pitch(1.1).Low(600).Env(0, 0.02, 0.03).Level(), 0, -11));
                SaveEven("cough_" + i, i % 2 == 0 ? Mix(0.85, (Bark(0.02, 1), 0, 0), (Bark(0.05, 0.94), 0.25, -1.5)) : Mix(1.1, (Bark(0.02, 1.04), 0, -1), (Bark(0.05, 0.98), 0.21, 0), (Bark(0.03, 0.9), 0.5, -3)), -19);
            }

            SaveEven("mask_on", Mix(0.95, (Rustle(236, 0.8), 0, -7), (S("tuete").Cut(0.2, 0.4).Pitch(0.6).High(200).Low(2600).Swell(0.1, 0.15).Level(), 0.1, -6), (S("klett").Pitch(0.9).High(300).Low(4200).Cut(0.05, 0.25).Swell(0.03, 0.08).Level(), 0.42, -6), (S("raste_c").High(200).Low(4000).Level(), 0.7, -5), (S("rauschen").Cut(1, 0.35).High(200).Low(1300).Swell(0.08, 0.2).Level(), 0.55, -11)), -20);
            SaveEven("mask_off", Mix(0.8, (S("klett").High(300).Low(4500).Cut(0.1, 0.3).Swell(0.02, 0.1).Level(), 0, -5), (Rustle(238, 0.7), 0.05, -8), (S("rauschen").Cut(1.6, 0.4).High(250).Low(2200).Swell(0.03, 0.3).Level(), 0.28, -9)), -21);
            // Ein Zug hinein durch den Filter, einer hinaus durchs Ventil
            for (int i = 0; i < 3; i++)
                SaveEven("mask_breath_" + i, Mix(2.5, (S("rauschen").Cut(0.2 + 0.5 * i, 1).Pitch(0.8).High(420).Low(1900).Swell(0.35, 0.35).Level(), 0, 0), (S("raste_a").Pitch(1.4).High(300).Low(2500).Env(0, 0.006, 0.012).Level(), 1.12, -16),
                    (S("rauschen").Cut(0.9 + 0.4 * i, 1.1).Pitch(0.55).High(160).Low(900).Swell(0.18, 0.7).Level(), 1.18, -2)), -27);

            // Schwerer Hebel, dann fällt die Spannung ab
            SaveEven("power_off", Mix(1.5, (S("kippschalter_0").Pitch(0.55).High(110).Low(3600).Level(), 0, 0), (S("metall_dumpf").Pitch(0.9).Low(1800).Level(), 0.015, -3), (S("druckwelle").Notch(1090).Pitch(0.7).Low(320).Env(0.01, 0.25, 0.4).Level(), 0.05, -5), (S("metall_klang").Pitch(0.42).High(70).Low(700).Env(0.02, 0.3, 0.4).Level(), 0.06, -10)), -16);
            SaveEven("power_on", Mix(1.2, (S("kippschalter_1").Pitch(0.6).High(110).Low(3800).Level(), 0, 0), (S("metall_schlag").Pitch(0.8).Low(2000).Env(0, 0.05, 0.1).Level(), 0.015, -4), (S("metall_klang").Pitch(0.55).High(90).Low(900).Env(0.15, 0.2, 0.3).Level(), 0.05, -9)), -16.5);
        }

        static void Goals()
        {
            for (int i = 0; i < 3; i++)
                SaveEven("evidence_take_" + i, Mix(0.8, (S("papier_" + i).High(250).Low(6000).Shelf(3500, -4).Level(), 0, 0), (S("tuete").Cut(0.25 * i, 0.5).High(400).Low(5000).Shelf(3500, -4).Swell(0.08, 0.2).Level(), 0.16, -5),
                    (Rustle(222 + i, 0.35), 0.34, -10), (S("tritt_" + i).Pitch(1.6).High(100).Low(600).Level(), 0.42, -6)), -20);

            // Ein Uhrwerk in Holz, kein Piepen
            SaveEven("bomb_tick", Mix(0.12, (S("kippschalter_0").Pitch(1.5).High(300).Low(3200).Env(0, 0.008, 0.016).Level(), 0, 0), (S("holz_klang").Pitch(1.6).Low(1800).Env(0, 0.004, 0.012).Level(), 0, -8)), -30);
            SaveEven("bomb_snip", Mix(0.3, (S("schleifen").Pitch(1.1).High(500).Low(4500).Env(0.005, 0.02, 0.02).Level(), 0, -12), (S("zange").High(250).Low(6000).Shelf(3500, -4).Env(0.001, 0.035, 0.03).Level(), 0.03, 0), (S("raste_b").Pitch(0.9).High(250).Low(4500).Level(), 0.045, -5)), -19);
            // Entschärft: das Werk läuft aus und legt sich
            SaveEven("bomb_safe", Mix(1.1, (S("raste_a").High(250).Low(5000).Level(), 0, 0), (S("kippschalter_0").Pitch(1.15).Low(2600).Level(), 0.13, -4), (S("kippschalter_1").Pitch(0.82).Low(2200).Level(), 0.33, -5),
                (S("metall_klang").Pitch(0.75).High(130).Low(1800).Level(), 0.34, -10)), -19);

            // Glaswand: Bruch über die ganze Fläche, dann regnen große und kleine Stücke
            for (int i = 0; i < 3; i++)
                SaveEven("glass_pane_" + i, Mix(2.4, (S("scheibe_3").Pitch(0.8 + 0.05 * i).High(120).Shelf(4500, -7).Level(), 0, 0), (S("glas_" + i).Pitch(0.75).Shelf(4500, -7).Level(), 0.004, -2), (S("koerper_b").Low(500).Env(0, 0.03, 0.06).Level(), 0, -6),
                    (S("scheibe_" + i).Env(0.004, 9, 1).Pitch(0.72).Shelf(4500, -7).Level(), 0.17, -5), (S("scheibe_" + (i + 1) % 3).Env(0.004, 9, 1).Pitch(0.86).Shelf(4500, -7).Level(), 0.46 + 0.05 * i, -8), (S("glas_scherben_" + i % 2).Pitch(0.9).Shelf(4500, -7).Level(), 0.74, -11),
                    (S("scheibe_" + (i + 2) % 3).Env(0.004, 9, 1).Shelf(4500, -7).Level(), 1.15 + 0.06 * i, -17)), -15.5);
        }

        /// <summary>Rufe und Laute der Gegner, so gefärbt, als kämen sie aus einem Zimmer.</summary>
        static void Voices()
        {
            // Jeder Ruf einmal je Sprecher. Der zweite ist im Original eine Frau, tiefer gestimmt wird daraus ein anderer Mann.
            foreach (var word in new[] { "ziel", "achtung", "halt", "verstaerkung", "deckung", "los", "feuer", "nachladen", "sanitaeter", "runter", "ruecken", "beeilung", "bereit", "vor" })
            {
                Save($"voice_{word}_0", Mix(1.5, (S("stimme_" + word).High(170).Low(5200).Drive(3), 0, 0)), -3);
                Save($"voice_{word}_1", Mix(1.6, (S("stimme2_" + word).Pitch(0.8).High(150).Low(4600).Drive(3), 0, 0)), -3);
                // Dieselben beiden noch einmal mit anderem Brustkorb: ein Schwerer mit viel Bauch und eine Helle, die durch die Nase spricht.
                Save($"voice_{word}_2", Mix(1.8, (S("stimme_" + word).Pitch(0.86).High(120).Bell(260, 0.9, 4).Bell(2100, 0.9, -5).Low(4200).Drive(3), 0, 0)), -3);
                Save($"voice_{word}_3", Mix(1.5, (S("stimme2_" + word).Pitch(0.94).High(210).Bell(1350, 1.1, 5).Bell(500, 1, -3).Low(4800).Drive(3), 0, 0)), -3);
            }
            // Leise Aufnahmen aus dem Zimmer: das ganze Wort auf gleiche Stärke, dann so weit gesättigt, dass es neben den Rufen besteht.
            Sound Voice(Sound take)
            {
                double strength = Math.Sqrt(take.ch[0].Average(x => (double)x * x));
                return take.Drive(20 * Math.Log10(take.Peak() * 0.42 / strength));
            }
            // Gleiches Wort, zwei Männer.
            void Yield(string word, int speaker, string take, double pitch) => Save($"voice_{word}_{speaker}", Mix(1.2, (Voice(S(take).Pitch(pitch).High(150).Low(5000)), 0, 0)), -3.5);
            Yield("okay", 0, "okay_0", 1.14);
            Yield("okay", 1, "okay_1", 1.2);
            Yield("gnade", 0, "gnade", 1.12);
            Yield("gnade", 1, "gnade", 0.94);
            Yield("schongut", 0, "okay_2", 1.1);
            Yield("schongut", 1, "schon_gut", 0.8);
            Yield("okay", 2, "okay_2", 0.94);
            Yield("okay", 3, "okay_0", 1.28);
            Yield("gnade", 2, "gnade", 0.84);
            Yield("gnade", 3, "gnade", 1.24);
            Yield("schongut", 2, "okay_1", 0.96);
            Yield("schongut", 3, "schon_gut", 0.98);
            // Der Spieler selbst: dieselbe Aufnahme wie beim zweiten Sprecher, aber höher und nah am Mikrofon statt aus dem Nebenzimmer.
            Save("voice_ruf_0", Mix(1.4, (S("stimme2_runter").Pitch(0.92).High(130).Low(7500).Drive(4), 0, 0)), -4);
            Save("voice_ruf_1", Mix(1.4, (S("stimme2_halt").Pitch(0.92).High(130).Low(7500).Drive(4), 0, 0)), -4);
            // Vier Geiseln mit eigener Stimme: Dank, "Komm mit" und "Warte hier". Die Nummer ist immer derselbe Mensch.
            Sound Person(string take, double pitch = 1) => Voice(S(take).Pitch(pitch).High(140).Low(6500));
            void Say(string line, int person, Sound sound) => Save($"voice_{line}_{person}", sound, -4.5);
            Say("danke", 0, Mix(1.6, (Person("danke_0"), 0, 0)));
            Say("danke", 1, Mix(1.1, (Person("danke_3", 1.06), 0, 0)));
            Say("danke", 2, Mix(1.5, (Person("endlich", 1.04), 0, 0), (Person("danke_2", 1.04), 0.72, -1)));
            Say("danke", 3, Mix(1.1, (Person("danke_1"), 0, 0)));
            Say("mitkommen", 0, Mix(1.2, (Person("gehen_wir"), 0, 0)));
            Say("mitkommen", 1, Mix(1, (Person("okay_0", 1.06), 0, 0)));
            Say("mitkommen", 2, Mix(1, (Person("okay_1", 1.12), 0, 0)));
            Say("mitkommen", 3, Mix(0.8, (Person("okay_2", 1.22), 0, 0)));
            Say("warten", 0, Mix(1, (Person("schon_gut"), 0, 0)));
            Say("warten", 1, Mix(1, (Person("okay_0", 1), 0, 0)));
            Say("warten", 2, Mix(1, (Person("okay_1", 1.04), 0, 0)));
            Say("warten", 3, Mix(0.8, (Person("okay_2", 1.14), 0, 0)));
            // Gefesselt und geknebelt: Man hört, dass jemand ruft, aber keine Worte. Eine echte Aufnahme "hilfe_<Mensch>.wav" in Aufnahmen hat Vorrang.
            var cries = new[] { ("stimme2_beeilung", "stimme2_sanitaeter", 1.12), ("stimme_beeilung", "stimme_sanitaeter", 1.1), ("stimme_achtung", "stimme_deckung", 0.92), ("stimme_verstaerkung", "stimme_achtung", 1.24) };
            for (int person = 0; person < cries.Length; person++)
                for (int take = 0; take < 2; take++)
                {
                    bool real = File.Exists(Path.Combine(source, $"hilfe_{person}.wav"));
                    var cry = real ? Person($"hilfe_{person}", take == 0 ? 1 : 1.05) : S(take == 0 ? cries[person].Item1 : cries[person].Item2).Pitch(cries[person].Item3).High(190).Bell(430, 1, 6).Low(820).Drive(5);
                    Save($"voice_hilfe_{person * 2 + take}", Mix(1.6, (cry, 0, 0)), -4);
                }
            for (int i = 0; i < 13; i++) Save("voice_hurt_" + i, Mix(0.6, (S("schmerz_" + i).High(140).Low(3600), 0, 0)), -5);
            for (int i = 0; i < 9; i++) Save("voice_death_" + i, Mix(0.8, (S("getroffen_" + i).Pitch(0.94).High(120).Low(2600), 0, 0)), -6);
        }

        /// <summary>Einzelne Laute von draußen und aus dem Gebälk. Nur Regen und Rotor laufen als Schleife.</summary>
        static void Nature()
        {
            for (int i = 0; i < 8; i++) Save("bird_" + i, Mix(3, (S("vogel_" + i).High(1100).Low(7500), 0, 0)), -6);
            for (int i = 0; i < 3; i++) Save("cricket_" + i, Mix(2, (S("grille_" + i).High(2200).Low(7000).Swell(0.35, 0.5), 0, 0)), -10);
            for (int i = 0; i < 3; i++) Save("wind_" + i, Mix(8, (S("wind_" + i).Pitch(0.8).Low(700).High(60).Swell(0.6, 1.4), 0, 0)), -8);
            Save("thunder_0", Mix(5.5, (S("donner").Pitch(0.86).Low(900), 0, 0)), -4);
            Save("thunder_1", Mix(6.5, (S("donner").Pitch(0.68).Low(420).Swell(0.5, 1.5), 0, 0)), -6);
            Save("creak_0", Mix(2.2, (S("knarren_0").Pitch(0.8).High(160).Low(3200), 0, 0)), -9);
            Save("creak_1", Mix(0.9, (S("knarren_1").Pitch(0.7).High(160).Low(2800), 0, 0)), -9);
            Save("creak_2", Mix(0.8, (S("knarren_0").Cut(0, 0.6).Pitch(0.62).High(140).Low(2400), 0, 0)), -9);
            Write("rotor", Loop(S("rotor").High(45).Low(4200), 0.6, true), -3);
            Save("rope_slide", Mix(2.1, (Rustle(60, 1.9), 0, 0), (S("rauschen").Cut(0.1, 1.8).High(700).Low(3800).Swell(0.7, 0.35), 0, -6), (S("schleifen").Pitch(0.6).High(200).Low(3000), 1.5, -4)), -7);
            Write("rain", Loop(S("regen").High(90).Low(9000), 2, false), -6);
        }

        // --- Bausteine -------------------------------------------------------

        /// <summary>
        /// Macht aus einer Aufnahme eine nahtlose Schleife, indem ihr Ende in den Anfang überblendet.
        /// Bei gleichmäßig schlagenden Geräuschen wird die Länge so gewählt, dass die Schläge aufeinander fallen.
        /// </summary>
        static Sound Loop(Sound sound, double fadeSeconds, bool rhythmic)
        {
            int fade = (int)(fadeSeconds * Rate), length = sound.ch[0].Length - fade;
            if (rhythmic)
            {
                var d = sound.ch[0];
                double best = double.MinValue;
                int longest = length;
                for (int n = longest - Rate / 3; n <= longest; n += 8)
                {
                    double match = 0;
                    for (int i = 0; i < fade; i += 24) match += d[i] * d[n + i];
                    if (match <= best) continue;
                    best = match;
                    length = n;
                }
            }
            return new Sound(sound.ch.Select(d =>
            {
                var result = d.Take(length).ToArray();
                for (int i = 0; i < fade; i++)
                {
                    double t = i / (double)fade;
                    double up = rhythmic ? t : Math.Sin(t * Math.PI / 2), down = rhythmic ? 1 - t : Math.Cos(t * Math.PI / 2);
                    result[i] = (float)(d[i] * up + d[length + i] * down);
                }
                return result;
            }).ToArray());
        }

        internal static Sound S(string name)
        {
            if (!loaded.TryGetValue(name, out var sound)) loaded[name] = sound = Read(Path.Combine(source, name + ".wav"));
            return sound;
        }

        internal static Sound Mix(double seconds, params (Sound sound, double at, double db)[] parts)
        {
            int count = (int)(seconds * Rate), channels = parts.Max(p => p.sound.ch.Length);
            var result = new float[channels][];
            for (int c = 0; c < channels; c++)
            {
                result[c] = new float[count];
                foreach (var (sound, at, db) in parts)
                {
                    var from = sound.ch[Math.Min(c, sound.ch.Length - 1)];
                    int start = (int)(at * Rate);
                    float gain = (float)Math.Pow(10, db / 20);
                    for (int i = 0; i < from.Length && start + i < count; i++) result[c][start + i] += from[i] * gain;
                }
            }
            return new Sound(result);
        }

        /// <summary>Stoffrascheln: Ausschnitte aus echten Stoffaufnahmen, weich ineinander geblendet.</summary>
        static Sound Rustle(int seed, double seconds)
        {
            var random = new Random(seed);
            var parts = new List<(Sound, double, double)>();
            for (double at = 0; at < seconds * 0.85; at += seconds * 0.45)
            {
                var cloth = S("stoff_" + random.Next(2)).Pitch(0.9 + 0.3 * random.NextDouble()).High(240).High(240);
                double length = Math.Min(seconds * 0.75, cloth.Seconds * 0.8);
                parts.Add((cloth.Cut(random.NextDouble() * (cloth.Seconds - length), length).Swell(length * 0.35, length * 0.5).Level(), at, -4 * random.NextDouble()));
            }
            return Mix(seconds, parts.ToArray()).Low(4200).Norm();
        }

        /// <summary>
        /// Raumantwort eines Quaders. Die ersten Rückwürfe folgen aus der Geometrie, der Nachhall danach ist
        /// Rauschen, das in den Höhen schneller abklingt als in den Tiefen.
        /// </summary>
        static float[][] Room(Random random, double width, double height, double length, double seconds)
        {
            const int orders = 7;
            const double sound = 343, early = 0.14;
            int count = (int)((seconds + 0.35) * Rate);
            var ear = (x: width * 0.47, y: 1.65, z: length * 0.1);
            var gun = (x: ear.x + 0.15, y: 1.5, z: ear.z + 0.6);
            var bounces = new float[orders * 3 + 1][][];
            for (int n = 0; n < bounces.Length; n++) bounces[n] = new[] { new float[count], new float[count] };

            for (int ix = -orders; ix <= orders; ix++)
                for (int iy = -orders * 2; iy <= orders * 2; iy++)
                    for (int iz = -3; iz <= 3; iz++)
                    {
                        int order = Math.Abs(ix) + Math.Abs(iy) + Math.Abs(iz);
                        if (order == 0 || order >= bounces.Length) continue;
                        double dx = Mirror(ix, width, gun.x) - ear.x, dy = Mirror(iy, height, gun.y) - ear.y, dz = Mirror(iz, length, gun.z) - ear.z;
                        double distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                        // Balken, Kisten und Möbel verschmieren die Rückwürfe etwas.
                        double time = distance / sound + random.NextDouble() * 0.0012;
                        if (time > early) continue;
                        double strength = Math.Pow(0.8, order) / distance * (random.Next(2) == 0 ? 1 : -1);
                        double side = 0.75 * dx / distance;
                        for (int c = 0; c < 2; c++)
                        {
                            double pan = Math.Sqrt(0.5 * (1 + (c == 0 ? -side : side)));
                            double at = (time + (c == 0 ? side : -side) * 0.0003) * Rate;
                            int i = Math.Max(0, (int)at);
                            float part = (float)(at - i);
                            bounces[order][c][i] += (float)(strength * pan) * (1 - part);
                            bounces[order][c][i + 1] += (float)(strength * pan) * part;
                        }
                    }

            var result = new[] { new float[count], new float[count] };
            for (int n = 1; n < bounces.Length; n++)
            {
                var softer = new Sound(bounces[n]).Low(9000.0 / (1 + 0.55 * n), 0.6);
                for (int c = 0; c < 2; c++)
                    for (int i = 0; i < count; i++) result[c][i] += softer.ch[c][i];
            }

            var bands = new (double low, double high, double decay)[] { (40, 250, 1.05), (250, 1000, 1), (1000, 3500, 0.72), (3500, 9000, 0.42) };
            for (int c = 0; c < 2; c++)
            {
                double level = 0;
                int from = (int)(0.07 * Rate), to = (int)(0.12 * Rate);
                for (int i = from; i < to; i++) level += result[c][i] * result[c][i];
                level = Math.Sqrt(level / (to - from));

                var late = new float[count];
                foreach (var (low, high, decay) in bands)
                {
                    var noise = new float[count];
                    for (int i = 0; i < count; i++) noise[i] = (float)(random.NextDouble() * 2 - 1);
                    var band = new Sound(noise).High(low).Low(high).ch[0];
                    for (int i = 0; i < count; i++)
                    {
                        double t = i / (double)Rate;
                        double rise = Math.Min(1, Math.Max(0, (t - 0.03) / 0.09));
                        late[i] += (float)(band[i] * rise * Math.Exp(-6.91 * (t - 0.1) / (seconds * decay)));
                    }
                }
                double own = 0;
                for (int i = to; i < to * 2 - from; i++) own += late[i] * late[i];
                float gain = (float)(level / Math.Sqrt(own / (to - from) + 1e-12));
                for (int i = 0; i < count; i++) result[c][i] += late[i] * gain;
            }
            return result;
        }

        static double Mirror(int cell, double size, double at) => cell % 2 == 0 ? cell * size + at : cell * size + size - at;

        internal sealed class Sound
        {
            public readonly float[][] ch;
            public double Seconds => ch[0].Length / (double)Rate;

            public Sound(params float[][] channels) => ch = channels;

            Sound Each(Func<float[], float[]> change) => new Sound(ch.Select(change).ToArray());

            public Sound Mono()
            {
                var result = new float[ch[0].Length];
                foreach (var channel in ch)
                    for (int i = 0; i < result.Length; i++) result[i] += channel[i] / ch.Length;
                return new Sound(result);
            }

            public Sound Cut(double from, double seconds) => Each(d => d.Skip((int)(from * Rate)).Take((int)(seconds * Rate)).ToArray());

            /// <summary>Schneller und höher oder langsamer und tiefer, mit kubischer Zwischenrechnung.</summary>
            public Sound Pitch(double factor) => Each(d =>
            {
                var result = new float[(int)(d.Length / factor)];
                for (int i = 0; i < result.Length; i++)
                {
                    double at = i * factor;
                    int k = (int)at;
                    float t = (float)(at - k);
                    float a = d[Math.Max(0, k - 1)], b = d[Math.Min(d.Length - 1, k)], c = d[Math.Min(d.Length - 1, k + 1)], e = d[Math.Min(d.Length - 1, k + 2)];
                    result[i] = b + 0.5f * t * (c - a + t * (2 * a - 5 * b + 4 * c - e + t * (3 * (b - c) + e - a)));
                }
                return result;
            });

            public Sound Env(double attack, double hold, double decay) => Each(d =>
            {
                var result = new float[d.Length];
                for (int i = 0; i < d.Length; i++)
                {
                    double t = i / (double)Rate;
                    double level = t < attack ? t / attack : t < attack + hold ? 1 : Math.Exp(-(t - attack - hold) / decay);
                    result[i] = (float)(d[i] * level);
                }
                return result;
            });

            /// <summary>Weich ein- und ausblenden.</summary>
            public Sound Swell(double rise, double fall) => Each(d =>
            {
                var result = new float[d.Length];
                for (int i = 0; i < d.Length; i++)
                {
                    double level = Math.Min(1, Math.Min(i / (rise * Rate), (d.Length - 1 - i) / (fall * Rate)));
                    result[i] = (float)(d[i] * (0.5 - 0.5 * Math.Cos(Math.PI * level)));
                }
                return result;
            });

            public Sound Norm()
            {
                float max = Peak();
                return Each(d => d.Select(x => x / max).ToArray());
            }

            /// <summary>Lautester Abschnitt von 40 ms auf gleiche Stärke gebracht. Anders als bei Norm sind so auch spitze und runde Klänge gleich laut.</summary>
            public Sound Level()
            {
                double strength = Strength();
                return Each(d => d.Select(x => (float)(x * 0.2 / strength)).ToArray());
            }

            public double Strength()
            {
                int window = Rate / 25, step = window / 4;
                double best = 1e-9;
                foreach (var d in ch)
                    for (int from = 0; from < Math.Max(1, d.Length - window); from += step)
                    {
                        double sum = 0;
                        for (int i = from; i < Math.Min(d.Length, from + window); i++) sum += d[i] * d[i];
                        best = Math.Max(best, sum / window);
                    }
                return Math.Sqrt(best);
            }

            public float Peak() => Math.Max(1e-6f, ch.Max(d => d.Max(x => Math.Abs(x))));

            /// <summary>Weiche Sättigung: hebt den Körper an und rundet Spitzen ab, so wie Ohr und Mikrofon bei großer Lautstärke.</summary>
            public Sound Drive(double db)
            {
                float gain = (float)Math.Pow(10, db / 20) / Peak();
                return Each(d => d.Select(x => (float)Math.Tanh(x * gain)).ToArray());
            }

            public Sound Low(double hz, double q = 0.707) => Filter(hz, q, 0, 'T');
            public Sound High(double hz) => Filter(hz, 0.707, 0, 'H');
            public Sound Notch(double hz) => Filter(hz, 6, 0, 'K').Filter(hz, 6, 0, 'K');
            public Sound Bell(double hz, double q, double db) => Filter(hz, q, db, 'G');
            public Sound Shelf(double hz, double db) => Filter(hz, 0.707, db, 'R');

            Sound Filter(double hz, double q, double db, char kind)
            {
                double w = 2 * Math.PI * Math.Min(hz, Rate * 0.45) / Rate, cos = Math.Cos(w), alpha = Math.Sin(w) / (2 * q);
                double g = Math.Pow(10, db / 40), root = 2 * Math.Sqrt(g) * alpha;
                double b0, b1, b2, a0 = 1 + alpha, a1 = -2 * cos, a2 = 1 - alpha;
                switch (kind)
                {
                    case 'T': b1 = 1 - cos; b0 = b2 = b1 / 2; break;
                    case 'H': b1 = -(1 + cos); b0 = b2 = -b1 / 2; break;
                    case 'K': b0 = b2 = 1; b1 = a1; break;
                    case 'G': b0 = 1 + alpha * g; b1 = a1; b2 = 1 - alpha * g; a0 = 1 + alpha / g; a2 = 1 - alpha / g; break;
                    default:
                        b0 = g * (g + 1 + (g - 1) * cos + root);
                        b1 = -2 * g * (g - 1 + (g + 1) * cos);
                        b2 = g * (g + 1 + (g - 1) * cos - root);
                        a0 = g + 1 - (g - 1) * cos + root;
                        a1 = 2 * (g - 1 - (g + 1) * cos);
                        a2 = g + 1 - (g - 1) * cos - root;
                        break;
                }
                return Each(d =>
                {
                    var result = new float[d.Length];
                    double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
                    for (int i = 0; i < d.Length; i++)
                    {
                        double x = d[i], y = (b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2) / a0;
                        x2 = x1; x1 = x; y2 = y1; y1 = y;
                        result[i] = (float)y;
                    }
                    return result;
                });
            }

            /// <summary>Nur der Raumanteil, in Stereo.</summary>
            public Sound In(float[][] room, double seconds)
            {
                int count = (int)(seconds * Rate), size = 1;
                while (size < count + ch[0].Length) size <<= 1;
                var result = new float[2][];
                for (int c = 0; c < 2; c++)
                {
                    double[] ar = new double[size], ai = new double[size], br = new double[size], bi = new double[size];
                    var dry = ch[Math.Min(c, ch.Length - 1)];
                    for (int i = 0; i < dry.Length; i++) ar[i] = dry[i];
                    for (int i = 0; i < Math.Min(count, room[c].Length); i++) br[i] = room[c][i];
                    Fourier(ar, ai, false);
                    Fourier(br, bi, false);
                    for (int i = 0; i < size; i++) (ar[i], ai[i]) = (ar[i] * br[i] - ai[i] * bi[i], ar[i] * bi[i] + ai[i] * br[i]);
                    Fourier(ar, ai, true);
                    result[c] = new float[count];
                    for (int i = 0; i < count; i++) result[c][i] = (float)ar[i];
                }
                return new Sound(result).Norm();
            }
        }

        static void Fourier(double[] re, double[] im, bool inverse)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
            }
            for (int size = 2; size <= n; size <<= 1)
            {
                double angle = (inverse ? 2 : -2) * Math.PI / size;
                int half = size / 2;
                for (int k = 0; k < half; k++)
                {
                    double wr = Math.Cos(angle * k), wi = Math.Sin(angle * k);
                    for (int i = k; i < n; i += size)
                    {
                        double tr = re[i + half] * wr - im[i + half] * wi, ti = re[i + half] * wi + im[i + half] * wr;
                        re[i + half] = re[i] - tr; im[i + half] = im[i] - ti;
                        re[i] += tr; im[i] += ti;
                    }
                }
            }
            if (!inverse) return;
            for (int i = 0; i < n; i++) re[i] /= n;
        }

        // --- Dateien ---------------------------------------------------------

        static Sound Read(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Aufnahme fehlt: " + path);
            using var reader = new BinaryReader(File.OpenRead(path));
            reader.ReadBytes(22);
            int channels = reader.ReadInt16();
            if (reader.ReadInt32() != Rate) throw new InvalidDataException("Aufnahme braucht 48 kHz: " + path);
            reader.ReadBytes(12);
            int frames = reader.ReadInt32() / 2 / channels;
            var result = new float[channels][];
            for (int c = 0; c < channels; c++) result[c] = new float[frames];
            for (int i = 0; i < frames; i++)
                for (int c = 0; c < channels; c++) result[c][i] = reader.ReadInt16() / 32768f;
            return new Sound(result);
        }

        /// <summary>Kürzt stille Enden, blendet aus und bringt die Spitze auf den gewünschten Pegel.</summary>
        static void Save(string name, Sound sound, double peakDb)
        {
            float quiet = sound.Peak() * 0.0012f;
            int end = sound.ch.Max(d => Array.FindLastIndex(d, x => Math.Abs(x) > quiet)) + 1;
            int fade = Math.Min(end / 3, Rate / 25);
            var result = sound.ch.Select(d => d.Take(end).ToArray()).ToArray();
            foreach (var channel in result)
                for (int i = 0; i < fade; i++) channel[end - 1 - i] *= (float)(0.5 - 0.5 * Math.Cos(Math.PI * i / fade));
            Write(name, new Sound(result), peakDb);
        }

        /// <summary>Alle Varianten einer Reihe gleich laut fürs Ohr, tiefe Anteile zählen dabei weniger.</summary>
        static void SaveEven(string name, Sound sound, double levelDb)
        {
            double gain = Math.Pow(10, levelDb / 20) / sound.High(150).Strength();
            Save(name, sound, Math.Min(-1.5, 20 * Math.Log10(sound.Peak() * gain)));
        }

        internal static void Write(string name, Sound sound, double peakDb, int rate = Rate)
        {
            float gain = (float)Math.Pow(10, peakDb / 20) / sound.Peak();
            int channels = sound.ch.Length, frames = sound.ch[0].Length, bytes = frames * channels * 2;
            using var writer = new BinaryWriter(File.Create(Path.Combine(target, name + ".wav")));
            writer.Write("RIFF".ToCharArray());
            writer.Write(36 + bytes);
            writer.Write("WAVEfmt ".ToCharArray());
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)channels);
            writer.Write(rate);
            writer.Write(rate * channels * 2);
            writer.Write((short)(channels * 2));
            writer.Write((short)16);
            writer.Write("data".ToCharArray());
            writer.Write(bytes);
            for (int i = 0; i < frames; i++)
                for (int c = 0; c < channels; c++) writer.Write((short)(Math.Max(-1f, Math.Min(1f, sound.ch[c][i] * gain)) * short.MaxValue));
        }
    }
}
