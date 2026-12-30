using System;
using System.ComponentModel;
using System.Globalization;

namespace ModernPropertyGrid;

public class PropertyItemViewModel : INotifyPropertyChanged
{
    // 3 знака после запятой (поставьте 2, если нужно строго 2)
    private const int FloatDecimals = 3;
    public object Source => _source;

    public event EventHandler<PropertyValueChangedEventArgs>? ValueChanged;
    private readonly object _source;
    private readonly PropertyDescriptor _descriptor;

    public PropertyItemViewModel(object source, PropertyDescriptor descriptor)
    {
        _source = source;
        _descriptor = descriptor;
    }

    public string Name => _descriptor.Name;
    public string DisplayName => _descriptor.DisplayName;
    public string Description => _descriptor.Description ?? string.Empty;

    public string Category =>
        string.IsNullOrWhiteSpace(_descriptor.Category) ? "Misc" : _descriptor.Category;

    public Type PropertyType => _descriptor.PropertyType;
    public bool IsReadOnly => _descriptor.IsReadOnly;
    public bool IsEditable => !_descriptor.IsReadOnly;

    public ClippedValueAttribute? ClipRange =>
        _descriptor.Attributes[typeof(ClippedValueAttribute)] as ClippedValueAttribute;

    private static bool IsNumericType(Type t)
    {
        t = Nullable.GetUnderlyingType(t) ?? t;
        return t == typeof(int) || t == typeof(float) || t == typeof(double) || t == typeof(decimal);
    }

    public bool HasClipRange => ClipRange != null && IsNumericType(PropertyType);
    public double Min => ClipRange?.Min ?? 0;
    public double Max => ClipRange?.Max ?? 1;

    public bool IsComplex =>
        PropertyType == typeof(object) ||
        (!PropertyType.IsPrimitive &&
         !PropertyType.IsEnum &&
         PropertyType != typeof(string) &&
         !TypeDescriptor.GetConverter(PropertyType).CanConvertFrom(typeof(string)));

    public object? Value
    {
        get => _descriptor.GetValue(_source);
        set
        {
            try
            {
                object? oldValue = _descriptor.GetValue(_source);

                if (value is string s && PropertyType != typeof(string))
                {
                    if (string.IsNullOrEmpty(s)) return;
                    var conv = TypeDescriptor.GetConverter(PropertyType);
                    if (conv.CanConvertFrom(typeof(string)))
                        value = conv.ConvertFromString(null, CultureInfo.CurrentCulture, s);
                }

                if (value != null && ClipRange != null && IsNumericType(PropertyType))
                {
                    double d = Convert.ToDouble(value, CultureInfo.CurrentCulture);
                    d = Math.Clamp(d, ClipRange.Min, ClipRange.Max);
                    value = ConvertNumeric(d);
                }

                _descriptor.SetValue(_source, value);

                OnPropertyChanged(nameof(Value));
                OnPropertyChanged(nameof(SliderValue));
                OnPropertyChanged(nameof(ValueText));

                if (!Equals(oldValue, value))
                {
                    ValueChanged?.Invoke(
                        this,
                        new PropertyValueChangedEventArgs(_source, Name, oldValue, value));
                }
            }
            catch
            {
                OnPropertyChanged(nameof(Value));
                OnPropertyChanged(nameof(SliderValue));
                OnPropertyChanged(nameof(ValueText));
            }
        }
    }

    public string ValueText
    {
        get
        {
            var v = Value;
            if (v == null) return string.Empty;
            try
            {
                return v switch
                {
                    float f => Math.Round(f, FloatDecimals).ToString("0.###", CultureInfo.CurrentCulture),
                    double d => Math.Round(d, FloatDecimals).ToString("0.###", CultureInfo.CurrentCulture),
                    decimal m => Math.Round(m, FloatDecimals).ToString("0.###", CultureInfo.CurrentCulture),
                    _ => v.ToString() ?? string.Empty
                };
            }
            catch
            {
                return string.Empty;
            }
        }
        set
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            Value = value;
        }
    }

    public double SliderValue
    {
        get
        {
            var v = Value;
            if (v == null) return Min;
            try { return Convert.ToDouble(v, CultureInfo.CurrentCulture); }
            catch { return Min; }
        }
        set
        {
            double clamped = Math.Clamp(value, Min, Max);
            var t = Nullable.GetUnderlyingType(PropertyType) ?? PropertyType;
            if (t == typeof(float) || t == typeof(double) || t == typeof(decimal))
                clamped = Math.Round(clamped, FloatDecimals, MidpointRounding.AwayFromZero);

            Value = ConvertNumeric(clamped);
        }
    }

    private object ConvertNumeric(double d)
    {
        var t = Nullable.GetUnderlyingType(PropertyType) ?? PropertyType;
        if (t == typeof(int)) return (int)Math.Round(d, MidpointRounding.AwayFromZero);
        if (t == typeof(float)) return (float)Math.Round(d, FloatDecimals, MidpointRounding.AwayFromZero);
        if (t == typeof(decimal)) return Math.Round((decimal)d, FloatDecimals, MidpointRounding.AwayFromZero);
        if (t == typeof(double)) return Math.Round(d, FloatDecimals, MidpointRounding.AwayFromZero);
        return d;
    }

    public Array? EnumValues =>
        PropertyType.IsEnum ? Enum.GetValues(PropertyType) : null;

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}