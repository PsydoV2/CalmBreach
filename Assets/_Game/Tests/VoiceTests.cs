using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Rufe der Gegner und Geräusche der Umgebung.</summary>
    [Category("Stimmen")]
    public sealed class VoiceTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;
        static SoundBank Sounds => Game.I.sounds;

        static bool Playing(params AudioClip[][] clips) => Object.FindObjectsByType<AudioSource>().Any(s => s.isPlaying && clips.Any(c => c.Contains(s.clip)));

        static void Clear()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
        }

        [UnityTest]
        public IEnumerator Gegner_ruft_beim_Bemerken_und_verstummt_wenn_er_faellt()
        {
            var enemy = Only("Wohnzimmer 1", -5f, 5.5f, 180f);
            Stand(-5f, 1.2f, enemy.Head);
            yield return Until(() => enemy.Mood == Mood.Kampf, 3f, "bemerkt");
            Assert.IsTrue(enemy.Voice.Speaking);
            Assert.Contains(enemy.Voice.Last, Sounds.voiceNotice);
            Fell(enemy.dummy);
            yield return null;
            Assert.IsFalse(Playing(Sounds.voiceNotice), "mitten im Wort verstummt");
            Assert.Contains(enemy.Voice.Last, Sounds.voiceDeath);
        }

        [UnityTest]
        public IEnumerator Nie_reden_zwei_zugleich_und_ein_Zeuge_ruft_nach_Hilfe()
        {
            var first = Only("Wohnzimmer 1", -5.5f, 5.5f, 180f);
            var second = Mission.enemies.First(e => e != first);
            second.gameObject.SetActive(true);
            yield return null;
            second.Post(new Vector3(-4f, 0f, 5.5f), 180f);
            second.patrol = new Transform[0];
            Stand(-5f, 1.2f, first.Head);
            yield return Until(() => first.Mood == Mood.Kampf && second.Mood != Mood.Ruhig, 3f, "beide wach");
            Assert.IsFalse(first.Voice.Speaking && second.Voice.Speaking);
            Mission.VoicesFreeAt = 0f;
            Stand(0f, -7f, Vector3.zero);
            yield return new WaitForSeconds(4.2f);
            // Einer sucht inzwischen vielleicht nebenan. Zeuge ist nur, wer es sieht.
            second.Post(first.transform.position + Vector3.right * 1.5f, 270f);
            yield return null;
            Mission.VoicesFreeAt = 0f;
            Fell(first.dummy);
            yield return Until(() => second.Voice.Speaking && Sounds.voiceDown.Contains(second.Voice.Last), 3f, "Zeuge ruft");
        }

        static string Word(AudioClip line) => line.name.Substring(0, line.name.LastIndexOf('_'));

        [UnityTest]
        public IEnumerator Kein_Ruf_kommt_gleich_noch_einmal()
        {
            foreach (var enemy in Mission.enemies) enemy.enabled = false;
            yield return null;
            var said = new List<string>();
            int words = Sounds.voiceNotice.Length / EnemyVoice.Speakers;
            Assert.GreaterOrEqual(words, 4);
            foreach (var enemy in Mission.enemies.Take(words + 1))
            {
                Mission.VoicesFreeAt = 0f;
                Assert.IsTrue(enemy.Voice.Say(Sounds.voiceNotice));
                said.Add(Word(enemy.Voice.Last));
                yield return new WaitForSeconds(0.1f);
            }
            Assert.AreEqual(words, said.Take(words).Distinct().Count(), "lauter verschiedene: " + string.Join(", ", said));
            Assert.AreEqual(said[0], said[words], "Wichtiges nimmt den ältesten");

            var quiet = Mission.enemies[words + 1];
            Mission.VoicesFreeAt = -10f;
            for (int i = 0; i < 20; i++) Assert.IsFalse(quiet.Voice.Say(Sounds.voiceNotice, 0.999f), "Nebensächliches bleibt ungesagt");
            Assert.IsTrue(quiet.Voice.Say(Sounds.voiceCover), "etwas Neues darf er sagen");
        }

        [UnityTest]
        public IEnumerator Wer_aufgibt_sagt_es()
        {
            var enemy = Only("Wohnzimmer 1", -5f, 5.5f, 180f);
            Stand(-5f, 1.2f, enemy.Head);
            enemy.Surrender();
            yield return Until(() => enemy.Voice.Speaking && Sounds.voiceSurrender.Contains(enemy.Voice.Last), 3f, "gibt hörbar auf");
        }

        [UnityTest]
        public IEnumerator Geiseln_bedanken_sich_und_antworten_mit_eigener_Stimme()
        {
            foreach (var enemy in Mission.enemies.Skip(1)) enemy.gameObject.SetActive(false);
            Mission.enemies[0].enabled = false;
            int people = Sounds.voiceHostage.Length;
            Assert.AreEqual(4, people);
            Assert.AreEqual(people, Sounds.voiceFollow.Length);
            Assert.AreEqual(people, Sounds.voiceStay.Length);
            for (int i = 0; i < Mission.hostages.Length; i++)
            {
                var hostage = Mission.hostages[i];
                var at = hostage.transform.position;
                Stand(at.x + 0.9f, at.z, hostage.dummy.head.position);
                Assert.IsNull(hostage.escort.Last);
                hostage.Untie(5f);
                yield return Until(() => hostage.escort.Last != null, 3f, "sagt etwas");
                Assert.AreEqual(Sounds.voiceHostage[i], hostage.escort.Last, "dankt");
                Assert.IsTrue(Playing(new[] { hostage.escort.Last }));
                hostage.escort.Toggle();
                Assert.AreEqual(Sounds.voiceHostage[i], hostage.escort.Last, "redet erst aus");
                yield return new WaitForSeconds(hostage.escort.Last.length + 1.6f);
                hostage.escort.Toggle();
                Assert.AreEqual(Sounds.voiceFollow[i], hostage.escort.Last, "kommt mit");
                yield return new WaitForSeconds(hostage.escort.Last.length + 1.6f);
                hostage.escort.Toggle();
                Assert.IsTrue(hostage.escort.Waiting);
                Assert.AreEqual(Sounds.voiceStay[i], hostage.escort.Last, "wartet");
                foreach (var set in new[] { Sounds.voiceHostage, Sounds.voiceFollow, Sounds.voiceStay }) StringAssert.EndsWith("_" + i, set[i].name);
            }
        }

        [UnityTest]
        public IEnumerator Jeder_Gegner_behaelt_seine_Stimme_und_klagt_nie_zweimal_gleich()
        {
            foreach (var enemy in Mission.enemies) enemy.enabled = false;
            yield return null;
            foreach (var set in new[] { Sounds.voiceNotice, Sounds.voiceHold, Sounds.voiceAlert, Sounds.voiceFire, Sounds.voiceMove, Sounds.voiceCover, Sounds.voiceDown, Sounds.voiceGrenade, Sounds.voiceThreaten, Sounds.voiceSurrender })
            {
                int own = set.Length / EnemyVoice.Speakers;
                Assert.GreaterOrEqual(own, 2);
                for (int i = 0; i < set.Length; i++) Assert.IsTrue(set[i].name.EndsWith("_" + i / own), $"{set[i].name} steht beim falschen Sprecher");
            }
            var speaker = Mission.enemies[0];
            var voices = new HashSet<char>();
            foreach (var set in new[] { Sounds.voiceNotice, Sounds.voiceMove, Sounds.voiceFire, Sounds.voiceDown })
            {
                speaker.Voice.Insist(set);
                yield return Until(() => set.Contains(speaker.Voice.Last), 3f, "gesagt");
                voices.Add(speaker.Voice.Last.name.Last());
                Mission.VoicesFreeAt = 0f;
            }
            Assert.AreEqual(1, voices.Count, "ein Mund, eine Stimme");

            var cries = new List<string>();
            for (int i = 0; i < Sounds.voiceHurt.Length; i++)
            {
                speaker.Voice.Cry(Sounds.voiceHurt);
                cries.Add(speaker.Voice.Last.name);
                yield return null;
            }
            Assert.GreaterOrEqual(cries.Count, 13);
            Assert.AreEqual(cries.Count, cries.Distinct().Count(), string.Join(", ", cries));
        }

        [UnityTest]
        public IEnumerator Schritte_der_Gegner_sind_zu_hoeren()
        {
            var enemy = Only("Wohnzimmer 1", -5f, 6f, 180f);
            Stand(0f, -7f, Vector3.zero);
            yield return null;
            // Der letzte Schritt der eben noch laufenden Streife klingt sonst herein.
            foreach (var source in Object.FindObjectsByType<AudioSource>()) source.Stop();
            for (float end = Time.time + 0.5f; Time.time < end;)
            {
                yield return null;
                Assert.IsFalse(Playing(Sounds.stepWood, Sounds.stepCarpet, Sounds.stepConcrete), "im Stehen still");
            }
            enemy.agent.SetDestination(new Vector3(-5f, 0f, 2.5f));
            yield return Until(() => Playing(Sounds.stepWood, Sounds.stepCarpet, Sounds.stepConcrete), 2f, "Schritt");
        }

        [UnityTest]
        public IEnumerator Umgebung_passt_zu_Zeit_und_Wetter()
        {
            Clear();
            Stand(0f, -7f, Vector3.forward * 5f);
            var seen = new List<string>();
            foreach (var (time, weather) in new[] { (Daytime.Tag, Weather.Klar), (Daytime.Nacht, Weather.Klar), (Daytime.Tag, Weather.Regen) })
            {
                Mission.sky.Apply(time, weather);
                foreach (var source in Object.FindObjectsByType<AudioSource>()) source.Stop();
                bool birds = false, crickets = false, rain = false;
                for (float end = Time.time + 6f; Time.time < end;)
                {
                    birds |= Playing(Sounds.birds);
                    crickets |= Playing(Sounds.crickets);
                    rain |= Playing(new[] { Sounds.rain });
                    yield return null;
                }
                seen.Add($"{time} {weather}: {birds} {crickets} {rain}");
            }
            CollectionAssert.AreEqual(new[] { "Tag Klar: True False False", "Nacht Klar: False True False", "Tag Regen: False False True" }, seen);
        }

        [UnityTest]
        public IEnumerator Zwischen_den_Lauten_ist_es_still()
        {
            Clear();
            Stand(0f, -7f, Vector3.forward * 5f);
            foreach (var time in new[] { Daytime.Tag, Daytime.Nacht })
            {
                Mission.sky.Apply(time, Weather.Klar);
                yield return Record(24f);
                Stop("umgebung_" + time);
                AssertClean(time.ToString());
                int quiet = Enumerable.Range(0, 96).Count(i => Loudness(i * 0.25f, i * 0.25f + 0.25f) < 0.001f);
                Debug.Log($"Umgebung {time}: Spitze {20f * Mathf.Log10(Peak()):0.0} dB, {quiet * 100 / 96} % still");
                Assert.That(quiet, Is.GreaterThan(30), "kein Geräuschteppich");
                Assert.That(Peak(), Is.InRange(0.01f, 0.3f));
            }
        }

        [UnityTest]
        public IEnumerator Regen_rauscht_draussen_und_wird_drinnen_dumpf()
        {
            Clear();
            Feel.hostageCallPause = 0f; // Ein Hilferuf mitten in der Messung wäre lauter als der Regen
            Mission.sky.Apply(Daytime.Abend, Weather.Regen);
            var levels = new List<float>();
            foreach (var (z, name) in new[] { (-7f, "draussen"), (5f, "drinnen") })
            {
                Stand(0f, z, new Vector3(0f, 1.6f, z + 3f));
                yield return new WaitForSeconds(1.2f);
                yield return Record(6f);
                Stop("regen_" + name);
                AssertClean(name);
                levels.Add(Loudness(0f, 3f));
            }
            Debug.Log($"Umgebung Regen: draußen {20f * Mathf.Log10(levels[0]):0.0} dB, drinnen {20f * Mathf.Log10(levels[1]):0.0} dB");
            Assert.That(levels[0], Is.InRange(0.004f, 0.08f));
            Assert.That(levels[1], Is.LessThan(levels[0] * 0.6f));
            Assert.That(levels[1], Is.GreaterThan(0.0005f));
        }

        [UnityTest]
        public IEnumerator Rufe_sind_verstaendlich_aber_leiser_als_Schuesse()
        {
            var enemy = Only("Wohnzimmer 1", -5f, 5.5f, 0f);
            Stand(-5f, 1.2f, enemy.Head);
            enemy.enabled = false;
            yield return new WaitForSeconds(0.3f);
            var every = new[] { Sounds.voiceNotice, Sounds.voiceHold, Sounds.voiceAlert, Sounds.voiceFire, Sounds.voiceMove, Sounds.voiceCover, Sounds.voiceDown, Sounds.voiceGrenade, Sounds.voiceThreaten, Sounds.voiceHurt, Sounds.voiceDeath, Sounds.voiceSurrender, Sounds.voiceHostage, Sounds.voiceFollow, Sounds.voiceStay }.SelectMany(c => c).Distinct();
            yield return Record(0.1f);
            foreach (var line in every)
            {
                Game.I.sound.Say(line, Feel.volumeVoices, 1f, enemy.Head);
                yield return Continue(line.length + 0.3f);
            }
            Stop("rufe");
            AssertClean("Rufe");
            float calls = Peak();
            StopRecording();
            yield return Record(0.1f);
            Weapon.SetTrigger(false, true);
            yield return Continue(0.5f);
            Debug.Log($"Umgebung Rufe: {20f * Mathf.Log10(calls):0.0} dB, Schuss {20f * Mathf.Log10(Peak()):0.0} dB");
            Assert.That(calls, Is.InRange(0.06f, Peak() * 0.8f));
        }
    }
}
