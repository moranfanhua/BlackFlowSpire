namespace BlackFlowSpire.Incidents.Definitions;

// Portal and main-map visits have separate once-per-run keys.
internal sealed class Bat6bIncident : Bat6Incident
{
    public override string Id => "bat6b";
    public override int Order => 21;
}
