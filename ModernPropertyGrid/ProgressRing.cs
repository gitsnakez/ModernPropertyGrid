using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ModernPropertyGrid;

public sealed class ProgressRing : Control
{
    static ProgressRing()
    {
        // Устанавливаем значения по умолчанию через метаданные
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ProgressRing),
            new FrameworkPropertyMetadata(typeof(ProgressRing)));

        // Переопределяем Brush'и (если нужно) – лучше делать в стиле
        BackgroundProperty.OverrideMetadata(typeof(ProgressRing),
            new FrameworkPropertyMetadata(Brushes.Transparent));
        ForegroundProperty.OverrideMetadata(typeof(ProgressRing),
            new FrameworkPropertyMetadata(SystemColors.HighlightBrush));
        // Можно также установить другие свойства, но обычно это делается в Generic.xaml

    }

    // Свойство IsActive – управляет видимостью / анимацией
    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(ProgressRing),
            new PropertyMetadata(false, OnIsActiveChanged));

    private static void OnIsActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ring = (ProgressRing)d;
        ring.UpdateTemplateSettings();
        // Здесь можно запустить или остановить анимацию в коде,
        // но лучше сделать это через VisualState в шаблоне
    }

    // Свойство TemplateSettings – для привязки в шаблоне
    public ProgressRingTemplateSettings TemplateSettings
    {
        get => (ProgressRingTemplateSettings)GetValue(TemplateSettingsProperty);
        set => SetValue(TemplateSettingsProperty, value);
    }

    public static readonly DependencyProperty TemplateSettingsProperty =
        DependencyProperty.Register(nameof(TemplateSettings), typeof(ProgressRingTemplateSettings),
            typeof(ProgressRing), new PropertyMetadata(null));

    // Внутренний класс с данными для шаблона
    public class ProgressRingTemplateSettings : DependencyObject
    {
        public static readonly DependencyProperty MaxSideLengthProperty =
            DependencyProperty.Register(nameof(MaxSideLength), typeof(double), typeof(ProgressRingTemplateSettings),
                new PropertyMetadata(20.0));

        public double MaxSideLength
        {
            get => (double)GetValue(MaxSideLengthProperty);
            set => SetValue(MaxSideLengthProperty, value);
        }

        public static readonly DependencyProperty EllipseDiameterProperty =
            DependencyProperty.Register(nameof(EllipseDiameter), typeof(double), typeof(ProgressRingTemplateSettings),
                new PropertyMetadata(4.0));

        public double EllipseDiameter
        {
            get => (double)GetValue(EllipseDiameterProperty);
            set => SetValue(EllipseDiameterProperty, value);
        }

        public static readonly DependencyProperty EllipseOffsetProperty =
            DependencyProperty.Register(nameof(EllipseOffset), typeof(Thickness), typeof(ProgressRingTemplateSettings),
                new PropertyMetadata(new Thickness(0)));

        public Thickness EllipseOffset
        {
            get => (Thickness)GetValue(EllipseOffsetProperty);
            set => SetValue(EllipseOffsetProperty, value);
        }
    }

    // Обработчик изменения размера – пересчитываем параметры шаблона
    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateTemplateSettings();
    }

    private void UpdateTemplateSettings()
    {
        if (TemplateSettings == null) return;

        // Берём актуальный размер элемента (ширина или высота, что меньше)
        double size = Math.Min(ActualWidth, ActualHeight);
        // Если размер ещё не установлен, используем MinWidth/MinHeight (если заданы)
        if (double.IsNaN(size) || size == 0)
        {
            size = Math.Max(MinWidth, MinHeight);
            if (size == 0) size = 20; // значение по умолчанию
        }

        // MaxSideLength – сторона квадрата, в который вписано кольцо
        TemplateSettings.MaxSideLength = size;

        // Диаметр каждого эллипса – обычно 1/5 от размера (как в UWP)
        double diameter = size / 5.0;
        TemplateSettings.EllipseDiameter = diameter;

        // Отступ для позиционирования эллипса – смещение от центра (половина размера минус половина диаметра)
        double offset = (size - diameter) / 2.0;
        TemplateSettings.EllipseOffset = new Thickness(offset);
        System.Diagnostics.Debug.WriteLine($"Size={size}, Diameter={diameter}, Offset={offset}");
    }

    // Переопределяем OnApplyTemplate, чтобы применить начальные значения после загрузки шаблона
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateTemplateSettings();
        // Принудительно применяем начальное состояние IsActive
        VisualStateManager.GoToState(this, IsActive ? "Active" : "Inactive", false);
    }
}
