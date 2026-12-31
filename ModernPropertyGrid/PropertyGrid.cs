using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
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

    private Dictionary<PropertyItemViewModel, bool>? _preSearchExpandState;
    private CancellationTokenSource? _searchCts;
    private int _searchVersion;
    private const int SearchDebounceMs = 200;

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

    // ==================== ПОИСК ====================

    private void ApplyFilter()
    {
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            CancelPendingSearch();
            var view = CollectionViewSource.GetDefaultView(Properties);
            view.Filter = null;
            RestoreExpandState();
            view.Refresh();
            return;
        }

        ScheduleSearch();
    }

    private void CancelPendingSearch()
    {
        _searchVersion++;
        _searchCts?.Cancel();
        _searchCts = null; // не Dispose сразу — GC соберёт; избегаем гонок с активными регистрациями
    }

    private void ScheduleSearch()
    {
        CancelPendingSearch();
        var cts = new CancellationTokenSource();
        _searchCts = cts;
        int version = _searchVersion;
        _ = DebouncedSearchAsync(version, cts.Token);
    }

    private async Task DebouncedSearchAsync(int version, CancellationToken token)
    {
        // Отмена без исключений: WhenAny завершается, когда сработает либо таймер, либо токен.
        var delayTask = Task.Delay(SearchDebounceMs);
        var cancelTask = Task.Delay(Timeout.Infinite, token);

        var finished = await Task.WhenAny(delayTask, cancelTask);
        if (finished != delayTask) return;
        if (token.IsCancellationRequested || version != _searchVersion) return;

        await RunSearchAsync(version, token);
    }

    private async Task RunSearchAsync(int version, CancellationToken token)
    {
        string query = SearchText.Trim();
        object? root = SelectedObject;

        if (root == null)
        {
            if (version != _searchVersion) return;
            var view0 = CollectionViewSource.GetDefaultView(Properties);
            view0.Filter = item => false;
            view0.Refresh();
            return;
        }

        HashSet<(object Source, string Name)>? subtree;
        try
        {
            // НЕ передаём token в Task.Run — иначе при отмене до старта await бросит TaskCanceledException.
            subtree = await Task.Run(() => ComputeSubtreeMatches(root, query, token));
        }
        catch (Exception)
        {
            return;
        }

        if (subtree == null) return; // отменено
        if (token.IsCancellationRequested || version != _searchVersion) return;
        if (!ReferenceEquals(root, SelectedObject)) return;

        ApplySearchResults(query, subtree);
    }

    private void ApplySearchResults(string query, HashSet<(object Source, string Name)> subtree)
    {
        var view = CollectionViewSource.GetDefaultView(Properties);
        _preSearchExpandState ??= new Dictionary<PropertyItemViewModel, bool>();

        using (view.DeferRefresh())
        {
            // 1) Раскрываем complex-свойства, в чьём поддереве есть совпадения
            //    (или у которых совпала категория).
            for (int i = 0; i < Properties.Count; i++)
            {
                var vm = Properties[i];
                if (vm.IsExpanded || !vm.CanExpand || vm.Value == null) continue;

                bool shouldExpand = subtree.Contains((vm.Source, vm.Name));
                if (!shouldExpand && !string.IsNullOrEmpty(vm.Category) &&
                    vm.Category.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    shouldExpand = true;
                }

                if (!shouldExpand) continue;

                if (!_preSearchExpandState.ContainsKey(vm))
                    _preSearchExpandState[vm] = false;

                vm.IsExpanded = true; // вставит детей после i, цикл подхватит их
            }

            // 2) Строим множество видимых элементов.
            var matched = new HashSet<PropertyItemViewModel>();
            foreach (var vm in Properties)
            {
                if (Matches(vm, query) || subtree.Contains((vm.Source, vm.Name)))
                    matched.Add(vm);
            }

            view.Filter = item => item is PropertyItemViewModel vm && matched.Contains(vm);
        }

        view.Refresh();
    }

    private static bool Matches(PropertyItemViewModel vm, string query)
    {
        return (vm.DisplayName?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
               (vm.Name?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
               (vm.Category?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
    }

    private static bool IsComplexType(Type pt)
    {
        if (pt == typeof(string)) return false;
        if (typeof(System.Collections.IEnumerable).IsAssignableFrom(pt)) return false;
        if (typeof(Type).IsAssignableFrom(pt)) return false;
        if (pt.IsPrimitive || pt.IsEnum) return false;
        if (TypeDescriptor.GetConverter(pt).CanConvertFrom(typeof(string))) return false;
        return true;
    }

    /// <summary>
    /// Выполняется в фоновом потоке. Возвращает множество (source, propertyName)
    /// complex-свойств, в поддереве которых есть совпадения.
    /// </summary>
    private static HashSet<(object Source, string Name)>? ComputeSubtreeMatches(object root, string query, CancellationToken token)
    {
        var subtree = new HashSet<(object, string)>(SourceNameComparer.Instance);
        var visited = new HashSet<object>(ReferenceComparer.Instance);

        if (token.IsCancellationRequested) return null;

        Walk(root, 0);
        return token.IsCancellationRequested ? null : subtree;

        bool Walk(object obj, int depth)
        {
            if (token.IsCancellationRequested) return false;
            if (depth > 8) return false;
            if (!visited.Add(obj)) return false;

            PropertyDescriptorCollection props;
            try { props = TypeDescriptor.GetProperties(obj); }
            catch { return false; }

            bool anyMatch = false;

            foreach (PropertyDescriptor pd in props)
            {
                if (token.IsCancellationRequested) return false;

                try
                {
                    if (!pd.IsBrowsable) continue;

                    string name = pd.Name;
                    string display = string.IsNullOrEmpty(pd.DisplayName) ? name : pd.DisplayName;

                    if (display.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        anyMatch = true;
                    }

                    if (!IsComplexType(pd.PropertyType)) continue;

                    object? value;
                    try { value = pd.GetValue(obj); }
                    catch { continue; }

                    if (value == null) continue;

                    if (Walk(value, depth + 1))
                    {
                        subtree.Add((obj, name));
                        anyMatch = true;
                    }
                }
                catch
                {
                    // геттеры/атрибуты могут кидать — пропускаем свойство
                }
            }

            return anyMatch;
        }
    }

    private sealed class ReferenceComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceComparer Instance = new();
        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);
        public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
    }

    private sealed class SourceNameComparer : IEqualityComparer<(object Source, string Name)>
    {
        public static readonly SourceNameComparer Instance = new();

        public bool Equals((object Source, string Name) x, (object Source, string Name) y)
            => ReferenceEquals(x.Source, y.Source) &&
               string.Equals(x.Name, y.Name, StringComparison.Ordinal);

        public int GetHashCode((object Source, string Name) obj)
            => unchecked(RuntimeHelpers.GetHashCode(obj.Source) * 397 ^
                         (obj.Name?.GetHashCode() ?? 0));
    }

    private void RestoreExpandState()
    {
        if (_preSearchExpandState == null) return;

        try
        {
            foreach (var kvp in _preSearchExpandState)
            {
                if (!kvp.Value && kvp.Key.IsExpanded)
                    kvp.Key.IsExpanded = false;
            }
        }
        finally
        {
            _preSearchExpandState = null;
        }
    }

    // ==================== REBUILD ====================

    private static void OnSelectedObjectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((PropertyGrid)d).Rebuild((object?)e.NewValue);

    private void Rebuild(object? obj)
    {
        CancelPendingSearch();
        _preSearchExpandState = null;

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