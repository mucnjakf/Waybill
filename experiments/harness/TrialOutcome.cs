namespace Waybill.Harness;

/// <summary>How one attempt at a campaign's trial ended.</summary>
public union TrialOutcome(TrialKept, TrialExcluded, TrialRefused);
