namespace CalmBreach
{
    /// <summary>Einsatztafel im Schießstand. Wer davorsteht und F drückt, öffnet die Einsatzauswahl.</summary>
    public sealed class MissionBoard : Station
    {
        public override string UseHint => "Einsatz wählen";
        public override void Open() => Game.I.hud.MissionsOpen = true;
    }
}
