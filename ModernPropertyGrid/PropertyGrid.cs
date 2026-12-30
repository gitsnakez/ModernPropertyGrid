using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace ModernPropertyGrid;

[TemplatePart(Name = "PART_List", Type = typeof(ListView))]
public class PropertyGrid : Control
{
    static PropertyGrid()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(PropertyGrid),
            new FrameworkPropertyMetadata(typeof(PropertyGrid)));
    }

    public static readonly DependencyProperty SelectedObjectProperty =
        DependencyProperty.Register(
            nameof(SelectedObject),
            typeof(object),
            typeof(PropertyGrid),
            new PropertyMetadata(null, OnSelectedObjectChanged));

    public object? SelectedObject
    {
        get => GetValue(SelectedObjectProperty);
        set => SetValue(SelectedObjectProperty, value);
    }

    public static readonly DependencyProperty SelectedPropertyProperty =
        DependencyProperty.Register(
            nameof(SelectedProperty),
            typeof(PropertyItemViewModel),
            typeof(PropertyGrid),
            new PropertyMetadata(null));

    public PropertyItemViewModel? SelectedProperty
    {
        get => (PropertyItemViewModel?)GetValue(SelectedPropertyProperty);
        set => SetValue(SelectedPropertyProperty, value);
    }

    private static readonly DependencyPropertyKey PropertiesPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(Properties),
            typeof(ObservableCollection<PropertyItemViewModel>),
            typeof(PropertyGrid),
            new PropertyMetadata(null));

    public static readonly DependencyProperty PropertiesProperty =
        PropertiesPropertyKey.DependencyProperty;

    public ObservableCollection<PropertyItemViewModel> Properties =>
        (ObservableCollection<PropertyItemViewModel>)GetValue(PropertiesProperty);

    private static readonly DependencyPropertyKey SelectedTypeNamePropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(SelectedTypeName),
            typeof(string),
            typeof(PropertyGrid),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty SelectedTypeNameProperty =
        SelectedTypeNamePropertyKey.DependencyProperty;

    public string SelectedTypeName =>
        (string)GetValue(SelectedTypeNameProperty);

    private ListView? _list;

    public PropertyGrid()
    {
        SetValue(PropertiesPropertyKey, new ObservableCollection<PropertyItemViewModel>());

        var view = CollectionViewSource.GetDefaultView(Properties);
        view.GroupDescriptions.Add(
            new PropertyGroupDescription(nameof(PropertyItemViewModel.Category)));
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _list = GetTemplateChild("PART_List") as ListView;
        if (_list != null)
        {
            _list.SizeChanged += OnListSizeChanged;
            UpdateColumnWidths();
        }
    }

    private void OnListSizeChanged(object sender, SizeChangedEventArgs e)
        => UpdateColumnWidths();

    private void UpdateColumnWidths()
    {
        if (_list?.View is GridView gv && gv.Columns.Count >= 2)
        {
            const double nameWidth = 180;
            const double scrollbarReserve = 24;
            double valueWidth = _list.ActualWidth - nameWidth - scrollbarReserve;
            if (valueWidth < 100) valueWidth = 100;

            gv.Columns[0].Width = nameWidth;
            gv.Columns[1].Width = valueWidth;
        }
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        if (_list == null) return;

        if (e.OriginalSource is DependencyObject source)
        {
            var item = ItemsControl.ContainerFromElement(_list, source) as ListViewItem;
            if (item != null)
                item.IsSelected = true;
        }
    }

    private static void OnSelectedObjectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((PropertyGrid)d).Rebuild((object?)e.NewValue);

    private void Rebuild(object? obj)
    {
        SelectedProperty = null;
        Properties.Clear();
        SetValue(SelectedTypeNamePropertyKey, obj?.GetType().Name ?? string.Empty);

        if (obj is null) return;

        foreach (PropertyDescriptor pd in TypeDescriptor.GetProperties(obj))
        {
            if (!pd.IsBrowsable) continue;
            Properties.Add(new PropertyItemViewModel(obj, pd));
        }
    }
}