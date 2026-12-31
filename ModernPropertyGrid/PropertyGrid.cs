using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace ModernPropertyGrid;

[TemplatePart(Name = "PART_List", Type = typeof(ListView))]
[TemplatePart(Name = "PART_BtnCategories", Type = typeof(RadioButton))]
[TemplatePart(Name = "PART_BtnAlphabetical", Type = typeof(RadioButton))]
[TemplatePart(Name = "PART_ClearSearch", Type = typeof(Button))]
public class PropertyGrid : Control
{
    static PropertyGrid()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(PropertyGrid),
            new FrameworkPropertyMetadata(typeof(PropertyGrid)));
    }

    public event EventHandler<PropertyValueChangedEventArgs>? PropertyValueChanged;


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

    public static readonly DependencyProperty GroupModeProperty =
        DependencyProperty.Register(
            nameof(GroupMode),
            typeof(PropertyGroupMode),
            typeof(PropertyGrid),
            new PropertyMetadata(PropertyGroupMode.Categories, OnGroupModeChanged));

    public PropertyGroupMode GroupMode
    {
        get => (PropertyGroupMode)GetValue(GroupModeProperty);
        set => SetValue(GroupModeProperty, value);
    }

    public static readonly DependencyProperty SearchTextProperty =
        DependencyProperty.Register(
            nameof(SearchText),
            typeof(string),
            typeof(PropertyGrid),
            new PropertyMetadata(string.Empty, OnSearchTextChanged));

    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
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

    public static readonly DependencyProperty IsTypeNameVisibleProperty =
    DependencyProperty.Register(
        nameof(IsTypeNameVisible),
        typeof(bool),
        typeof(PropertyGrid),
        new PropertyMetadata(true));

    public bool IsTypeNameVisible
    {
        get => (bool)GetValue(IsTypeNameVisibleProperty);
        set => SetValue(IsTypeNameVisibleProperty, value);
    }

    private ListView? _list;
    private RadioButton? _btnCategories;
    private RadioButton? _btnAlphabetical;
    private Button? _btnClearSearch;

    public PropertyGrid()
    {
        SetValue(PropertiesPropertyKey, new ObservableCollection<PropertyItemViewModel>());
        ApplyGroupMode();
        ApplyFilter();
    }

    private ScrollContentPresenter? _scrollPresenter;
    private DependencyPropertyDescriptor? _colWidthDescriptor;
    private bool _updatingWidths;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _list = GetTemplateChild("PART_List") as ListView;
        if (_list != null)
        {
            _list.SizeChanged += OnListSizeChanged;
            _list.Loaded += OnListLoaded;
            UpdateColumnWidths();

            if (_list.View is GridView gv && gv.Columns.Count >= 2)
            {
                _colWidthDescriptor ??= DependencyPropertyDescriptor.FromProperty(
                    GridViewColumn.WidthProperty, typeof(GridViewColumn));

                _colWidthDescriptor?.AddValueChanged(gv.Columns[0], OnColumnWidthChanged);
                _colWidthDescriptor?.AddValueChanged(gv.Columns[1], OnColumnWidthChanged);
            }
        }

        _btnCategories = GetTemplateChild("PART_BtnCategories") as RadioButton;
        _btnAlphabetical = GetTemplateChild("PART_BtnAlphabetical") as RadioButton;
        _btnClearSearch = GetTemplateChild("PART_ClearSearch") as Button;

        if (_btnCategories != null)
            _btnCategories.Checked += OnCategoriesChecked;
        if (_btnAlphabetical != null)
            _btnAlphabetical.Checked += OnAlphabeticalChecked;
        if (_btnClearSearch != null)
            _btnClearSearch.Click += OnClearSearchClick;

        UpdateModeButtons();
    }

    private void OnListLoaded(object sender, RoutedEventArgs e)
    {
        EnsureScrollPresenter();
        UpdateColumnWidths();
    }

    private void EnsureScrollPresenter()
    {
        if (_scrollPresenter != null || _list == null) return;

        _scrollPresenter = FindVisualChild<ScrollContentPresenter>(_list);
        if (_scrollPresenter != null)
            _scrollPresenter.SizeChanged += OnScrollPresenterSizeChanged;
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T t) return t;

            var result = FindVisualChild<T>(child);
            if (result != null) return result;
        }
        return null;
    }

    private void OnScrollPresenterSizeChanged(object sender, SizeChangedEventArgs e)
        => UpdateColumnWidths();

    private void OnColumnWidthChanged(object? sender, EventArgs e)
    {
        if (_updatingWidths) return;
        UpdateColumnWidths();
    }

    private void OnListSizeChanged(object sender, SizeChangedEventArgs e)
    {
        EnsureScrollPresenter();
        UpdateColumnWidths();
    }

    private void UpdateColumnWidths()
    {
        if (_updatingWidths) return;
        if (_list?.View is not GridView gv || gv.Columns.Count < 2) return;

        EnsureScrollPresenter();

        double available = _scrollPresenter?.ActualWidth ?? _list.ActualWidth;
        if (available <= 0) return;

        const double minValueWidth = 80;
        double nameWidth = gv.Columns[0].Width;
        if (double.IsNaN(nameWidth) || nameWidth <= 0)
            nameWidth = 180;

        nameWidth = Math.Clamp(nameWidth, 60, Math.Max(60, available - minValueWidth));

        _updatingWidths = true;
        try
        {
            gv.Columns[0].Width = nameWidth;
            gv.Columns[1].Width = Math.Max(minValueWidth, available - nameWidth);
        }
        finally
        {
            _updatingWidths = false;
        }
    }


    private void OnClearSearchClick(object sender, RoutedEventArgs e)
        => SearchText = string.Empty;

    private static void OnSearchTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((PropertyGrid)d).ApplyFilter();

    private static void OnGroupModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var pg = (PropertyGrid)d;
        pg.ApplyGroupMode();
        pg.UpdateModeButtons();
    }

    private void OnCategoriesChecked(object? sender, RoutedEventArgs e)
        => GroupMode = PropertyGroupMode.Categories;

    private void OnAlphabeticalChecked(object? sender, RoutedEventArgs e)
        => GroupMode = PropertyGroupMode.Alphabetical;

    private void UpdateModeButtons()
    {
        if (_btnCategories != null)
            _btnCategories.IsChecked = GroupMode == PropertyGroupMode.Categories;
        if (_btnAlphabetical != null)
            _btnAlphabetical.IsChecked = GroupMode == PropertyGroupMode.Alphabetical;
    }

    private void ApplyGroupMode()
    {
        var view = CollectionViewSource.GetDefaultView(Properties);
        view.GroupDescriptions.Clear();
        view.SortDescriptions.Clear();

        if (GroupMode == PropertyGroupMode.Categories)
        {
            view.GroupDescriptions.Add(
                new PropertyGroupDescription(nameof(PropertyItemViewModel.Category)));

            view.SortDescriptions.Add(
                new SortDescription(nameof(PropertyItemViewModel.Category), ListSortDirection.Ascending));
            view.SortDescriptions.Add(
                new SortDescription(nameof(PropertyItemViewModel.SortKey), ListSortDirection.Ascending));
        }
        else
        {
            view.SortDescriptions.Add(
                new SortDescription(nameof(PropertyItemViewModel.SortKey), ListSortDirection.Ascending));
        }

        view.Refresh();
    }

    private void ApplyFilter()
    {
        var view = CollectionViewSource.GetDefaultView(Properties);

        if (string.IsNullOrWhiteSpace(SearchText))
        {
            view.Filter = null;
        }
        else
        {
            string query = SearchText.Trim();
            view.Filter = item =>
            {
                if (item is not PropertyItemViewModel vm) return false;

                return (vm.DisplayName?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                       (vm.Name?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                       (vm.Category?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
            };
        }

        view.Refresh();
    }

    private static void OnSelectedObjectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((PropertyGrid)d).Rebuild((object?)e.NewValue);

    private void Rebuild(object? obj)
    {
        SelectedProperty = null;

        foreach (var p in Properties)
        {
            p.ValueChanged -= OnItemValueChanged;
            p.ExpandChanged -= OnItemExpandChanged;
        }

        Properties.Clear();
        SetValue(SelectedTypeNamePropertyKey, obj?.GetType().Name ?? string.Empty);

        if (obj is null)
        {
            ApplyFilter();
            return;
        }

        AddProperties(obj, 0);
        ApplyFilter();
    }

    private void AddProperties(object obj, int indent)
    {
        foreach (PropertyDescriptor pd in TypeDescriptor.GetProperties(obj))
        {
            if (!pd.IsBrowsable) continue;

            var vm = new PropertyItemViewModel(obj, pd) { IndentLevel = indent };
            vm.ValueChanged += OnItemValueChanged;
            vm.ExpandChanged += OnItemExpandChanged;
            Properties.Add(vm);
        }
    }

    private void OnItemExpandChanged(object? sender, bool expanded)
    {
        if (sender is not PropertyItemViewModel vm) return;

        // Удаляем всех потомков этого элемента (рекурсивно)
        RemoveDescendants(vm);

        if (!expanded) return;

        var value = vm.Value;
        if (value == null) return;

        var children = new List<PropertyItemViewModel>();
        foreach (PropertyDescriptor pd in TypeDescriptor.GetProperties(value))
        {
            if (!pd.IsBrowsable) continue;
            var child = new PropertyItemViewModel(value, pd)
            {
                IndentLevel = vm.IndentLevel + 1,
                Parent = vm
            };
            child.ValueChanged += OnItemValueChanged;
            child.ExpandChanged += OnItemExpandChanged;
            children.Add(child);
        }

        int idx = Properties.IndexOf(vm);
        if (idx < 0) return;

        for (int i = 0; i < children.Count; i++)
            Properties.Insert(idx + 1 + i, children[i]);
    }

    private void RemoveDescendants(PropertyItemViewModel parent)
    {
        int idx = Properties.IndexOf(parent);
        if (idx < 0) return;

        while (idx + 1 < Properties.Count &&
               Properties[idx + 1].IndentLevel > parent.IndentLevel)
        {
            var child = Properties[idx + 1];
            child.ValueChanged -= OnItemValueChanged;
            child.ExpandChanged -= OnItemExpandChanged;
            Properties.RemoveAt(idx + 1);
        }
    }

    private void OnItemValueChanged(object? sender, PropertyValueChangedEventArgs e)
        => PropertyValueChanged?.Invoke(this, e);
}