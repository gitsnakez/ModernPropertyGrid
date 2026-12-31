using System;
using System.Windows;
using System.Windows.Controls;

namespace ModernPropertyGrid;

public class ValueTemplateSelector : DataTemplateSelector
{
    public DataTemplate? StringTemplate
    {
        get; set;
    }
    public DataTemplate? BoolTemplate
    {
        get; set;
    }
    public DataTemplate? NumberTemplate
    {
        get; set;
    }
    public DataTemplate? EnumTemplate
    {
        get; set;
    }
    public DataTemplate? ClippedTemplate
    {
        get; set;
    }
    public DataTemplate? ComplexTemplate
    {
        get; set;
    }
    public DataTemplate? CollectionTemplate
    {
        get; set;
    }
    public DataTemplate? FallbackTemplate
    {
        get; set;
    }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        if (item is not PropertyItemViewModel vm)
            return base.SelectTemplate(item, container);

        if (vm.IsCollection)
            return CollectionTemplate ?? FallbackTemplate ?? ComplexTemplate ?? StringTemplate;

        if (vm.HasClipRange)
            return ClippedTemplate ?? NumberTemplate ?? FallbackTemplate ?? StringTemplate;

        if (vm.IsComplex)
            return ComplexTemplate ?? FallbackTemplate ?? StringTemplate;

        var t = vm.PropertyType;
        if (t == typeof(bool) || t == typeof(bool?)) return BoolTemplate;
        if (t.IsEnum) return EnumTemplate;
        if (t == typeof(int) || t == typeof(int?) ||
            t == typeof(double) || t == typeof(double?) ||
            t == typeof(float) || t == typeof(float?) ||
            t == typeof(decimal) || t == typeof(decimal?)) return NumberTemplate;
        if (t == typeof(string)) return StringTemplate;

        return FallbackTemplate ?? StringTemplate;
    }
}