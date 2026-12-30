using System;

namespace ModernPropertyGrid;

[AttributeUsage(AttributeTargets.Property)]
public sealed class ClippedValueAttribute : Attribute
{
    public double Min
    {
        get;
    }
    public double Max
    {
        get;
    }

    public ClippedValueAttribute(double min, double max)
    {
        Min = min;
        Max = max;
    }
}