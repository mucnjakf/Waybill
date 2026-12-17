namespace Waybill.Application.Common;

/// <summary>The resource a command refers to does not exist.</summary>
public sealed record NotFound(string Resource, string Key);
