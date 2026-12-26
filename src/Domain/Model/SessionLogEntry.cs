namespace RESessionSheet.Domain.Model;

public class SessionLogEntry
{
	public int SessionNumber { get; set; }
	public int XpAwarded { get; set; }
	/// <summary>Computed at entry-time and stored, so historical entries display correctly even as later sessions are added.</summary>
	public int RunningXpTotal { get; set; }
	/// <summary>Sheet.Xp.Available right after this entry was logged. Null for entries logged before
	/// this field existed - the UI just omits it for those rather than back-filling a guess.</summary>
	public int? AvailableXpAfter { get; set; }
	public string Notes { get; set; } = "";
	public DateTime? PlayedOnUtc { get; set; }
}
