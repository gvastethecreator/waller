using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;

namespace Waller.Native.App.Controls;

/// <summary>Moves values frame by frame. Nothing runs while everything is at rest.</summary>
internal static class Motion
{
    private const double LongestFrame = 1 / 20d;

    private static readonly UISettings Settings = new();
    private static readonly List<MotionValue> Moving = [];
    private static TimeSpan lastFrame;
    private static bool isRunning;

    /// <summary>Windows Settings, Accessibility, Animation effects.</summary>
    public static bool IsEnabled => Settings.AnimationsEnabled;

    public static void Run(MotionValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (Moving.Contains(value))
        {
            return;
        }

        Moving.Add(value);
        if (!isRunning)
        {
            isRunning = true;
            lastFrame = TimeSpan.Zero;
            CompositionTarget.Rendering += OnRendering;
        }
    }

    private static void OnRendering(object? sender, object args)
    {
        var now = ((RenderingEventArgs)args).RenderingTime;
        var elapsed = lastFrame == TimeSpan.Zero ? 1 / 60d : (now - lastFrame).TotalSeconds;
        lastFrame = now;
        foreach (var value in Moving.ToArray())
        {
            if (!value.Advance(Math.Clamp(elapsed, 0, LongestFrame)))
            {
                Moving.Remove(value);
                value.Settle();
            }
        }

        if (Moving.Count == 0)
        {
            isRunning = false;
            CompositionTarget.Rendering -= OnRendering;
        }
    }
}

/// <summary>
/// A number on a spring. A new target continues from the value and speed it has now,
/// so any movement can be interrupted. With animations off it goes straight to the target.
/// </summary>
internal sealed class MotionValue
{
    private const double Step = 1 / 240d;

    private readonly Action<double> apply;
    private readonly double stiffness;
    private readonly double friction;
    private readonly double precision;
    private double velocity;

    /// <param name="seconds">About how long it takes to look settled.</param>
    /// <param name="damping">1 stops without overshoot; less than 1 springs past the target.</param>
    /// <param name="precision">Closer to the target than this is there.</param>
    public MotionValue(double value, Action<double> apply, double seconds, double damping = 1, double precision = 0.01)
    {
        ArgumentNullException.ThrowIfNull(apply);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        Value = Target = value;
        this.apply = apply;
        this.precision = precision;
        var frequency = 2 * Math.PI / seconds;
        stiffness = frequency * frequency;
        friction = 2 * damping * frequency;
    }

    public double Value { get; private set; }

    public double Target { get; private set; }

    /// <summary>Runs once each time the value reaches its target.</summary>
    public Action? Settled { get; set; }

    public void To(double target)
    {
        Target = target;
        if (!Motion.IsEnabled)
        {
            Jump(target);
            Settled?.Invoke();
        }
        else
        {
            Motion.Run(this);
        }
    }

    public void Jump(double value)
    {
        Value = Target = value;
        velocity = 0;
        apply(value);
    }

    internal bool Advance(double seconds)
    {
        for (var left = seconds; left > 0; left -= Step)
        {
            var step = Math.Min(Step, left);
            velocity += (((Target - Value) * stiffness) - (velocity * friction)) * step;
            Value += velocity * step;
        }

        var arrived = Math.Abs(Target - Value) < precision && Math.Abs(velocity) < precision * 10;
        if (arrived)
        {
            Value = Target;
            velocity = 0;
        }

        apply(Value);
        return !arrived;
    }

    internal void Settle() => Settled?.Invoke();
}
