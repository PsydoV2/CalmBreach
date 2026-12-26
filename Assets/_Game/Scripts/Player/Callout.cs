using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Der Spieler fordert laut zum Aufgeben auf. Wer ihn dabei sieht oder dicht vor ihm steht, bekommt es mit der Angst, am meisten im Visier.
    /// Dafür hören es alle in der Nähe.
    /// </summary>
    public sealed class Callout
    {
        const float Pause = 1.7f, Loudness = 13f;

        float next;

        /// <summary>Wie oft gerufen wurde.</summary>
        public int Count { get; private set; }

        public void Call()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + Pause;
            Count++;
            var game = Game.I;
            var lines = game.sounds.voiceCall;
            if (lines != null && lines.Length > 0)
            {
                var line = lines[Count % lines.Length];
                game.sound.Play(line, game.feel.volumeVoices, 0.02f, null, 0.8f);
                game.hud.Captions.Say(line);
            }
            if (game.mission == null) return;
            // Erst die Aufforderung, dann der Lärm: Sonst wäre schon alles in Deckung, bevor jemand überlegt.
            foreach (var enemy in game.mission.enemies) if (enemy.isActiveAndEnabled) enemy.Challenged();
            game.Noise(game.mission.Eye, Loudness);
        }
    }
}
