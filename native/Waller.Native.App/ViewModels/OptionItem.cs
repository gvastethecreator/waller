namespace Waller.Native.App.ViewModels;

/// <summary>A choice and the name people see for it.</summary>
public sealed record OptionItem<T>(T Value, string DisplayName)
{
    public override string ToString() => DisplayName;
}
