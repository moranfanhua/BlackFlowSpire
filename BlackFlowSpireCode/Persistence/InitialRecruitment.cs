namespace BlackFlowSpire.Persistence;

public sealed class InitialRecruitment
{
    public int SetId { get; set; }
    public long TemporaryId { get; set; }
    public List<BlackFlowSpireStashedTicket> Tickets { get; set; } = [];
    public Dictionary<long, System.Text.Json.JsonElement> Recruited { get; set; } = [];
    public bool Finished => SetId != 0 && Tickets.Count == 0;
}
