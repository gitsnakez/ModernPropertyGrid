using System;
using System.ComponentModel;
using ModernPropertyGrid;

namespace MPG_test;

public class TransformSettings
{
    [Category("Transform"), Description("Прозрачность от 0 до 1.")]
    [ClippedValue(0, 1)]
    public float Opacity { get; set; } = 0.5f;

    [Category("Transform"), Description("Приоритет от 1 до 10.")]
    [ClippedValue(1, 10)]
    public int Priority { get; set; } = 5;

    [Category("Transform"), Description("Угол поворота.")]
    public float Rotation { get; set; } = 0f;
}


public class SampleObject
{
    [Category("General"), Description("Имя объекта.")]
    public string Name { get; set; } = "Hello";

    [Category("General"), Description("Возраст в годах.")]
    [ClippedValue(1, 100)]
    public int Age { get; set; } = 25;

    [Category("General"), Description("День недели.")]
    public DayOfWeek Day { get; set; } = DayOfWeek.Monday;

    [Category("Transform"), Description("Прозрачность от 0 до 1.")]
    [ClippedValue(0, 1)]
    public float Opacity { get; set; } = 0.5f;

    [Category("Transform"), Description("Приоритет от 1 до 10.")]
    [ClippedValue(1, 10)]
    public int Priority { get; set; } = 5;

    [Category("State"), Description("Активен ли объект.")]
    public bool IsActive { get; set; } = true;

    [Browsable(false)]
    public string Hidden { get; set; } = "not shown";

    [Category("General"), Description("Список строчных элементов.")]
    public List<String> Strings { get; set; } = new List<String>() { "str", "hello", "world" };

    [Category("Transform"), Description("Настройки трансформации.")]
    public TransformSettings Transform { get; set; } = new();
}