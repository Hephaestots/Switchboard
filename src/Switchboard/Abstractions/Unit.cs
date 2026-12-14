namespace Switchboard.Abstractions;

public readonly record struct Unit
{
    public static Unit Value { get; } = new();
}