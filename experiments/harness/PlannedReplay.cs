namespace Waybill.Harness;

/// <summary>One replay in the order of a run: its number, its round and the extraction.</summary>
public sealed record PlannedReplay(int Number, int Round, string Extraction);
