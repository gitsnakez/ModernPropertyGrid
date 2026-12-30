using System;

namespace ModernPropertyGrid;

public class PropertyValueChangedEventArgs : EventArgs
{
    public object Source
    {
        get;
    }
    public string PropertyName
    {
        get;
    }
    public object? OldValue
    {
        get;
    }
    public object? NewValue
    {
        get;
    }

    public PropertyValueChangedEventArgs(
        object source,
        string propertyName,
        object? oldValue,
        object? newValue)
    {
        Source = source;
        PropertyName = propertyName;
        OldValue = oldValue;
        NewValue = newValue;
    }
}