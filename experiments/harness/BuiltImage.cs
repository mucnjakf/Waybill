namespace Waybill.Harness;

/// <summary>One image of a stage, as recorded with every trial (preregistration §6.5).</summary>
public sealed record BuiltImage
{
    /// <summary>The variable of the env file that names it.</summary>
    public required string Variable { get; init; }

    /// <summary>The name the stage runs it by.</summary>
    public required string Image { get; init; }

    /// <summary>The image's content digest.</summary>
    public required string Id { get; init; }

    /// <summary>amd64 on the laptop, arm64 on the Mac.</summary>
    public required string Architecture { get; init; }
}
