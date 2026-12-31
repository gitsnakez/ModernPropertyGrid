using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace ModernPropertyGrid;

public static class TextBoxBehaviors
{
    public static readonly DependencyProperty CommitOnEnterProperty =
        DependencyProperty.RegisterAttached(
            "CommitOnEnter", typeof(bool), typeof(TextBoxBehaviors),
            new PropertyMetadata(false, OnCommitOnEnterChanged));

    public static bool GetCommitOnEnter(DependencyObject d)
        => (bool)d.GetValue(CommitOnEnterProperty);

    public static void SetCommitOnEnter(DependencyObject d, bool value)
        => d.SetValue(CommitOnEnterProperty, value);

    private static void OnCommitOnEnterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox tb) return;

        if ((bool)e.NewValue)
            tb.KeyDown += OnKeyDown;
        else
            tb.KeyDown -= OnKeyDown;
    }

    private static void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox tb) return;

        BindingOperations.GetBindingExpression(tb, TextBox.TextProperty)?.UpdateSource();
        e.Handled = true;
    }
}
