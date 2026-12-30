using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using TabControl = System.Windows.Controls.TabControl;

namespace ModernPropertyGrid;

public class FlatTabControl : TabControl
{
    public Thickness TabPanelMargin
    {
        get { return (Thickness)GetValue(TabPanelMarginProperty); }
        set { SetValue(TabPanelMarginProperty, value); }
    }

    // Using a DependencyProperty as the backing store for TabPanelMargin.  This enables animation, styling, binding, etc...
    public static readonly DependencyProperty TabPanelMarginProperty =
        DependencyProperty.Register("TabPanelMargin", typeof(Thickness), typeof(FlatTabControl), new PropertyMetadata(default));



    public bool IsTabPanelWindowChromeHitVisible
    {
        get { return (bool)GetValue(IsTabPanelWindowChromeHitVisibleProperty); }
        set { SetValue(IsTabPanelWindowChromeHitVisibleProperty, value); }
    }

    // Using a DependencyProperty as the backing store for IsTabPanelWindowChromeHitVisible.  This enables animation, styling, binding, etc...
    public static readonly DependencyProperty IsTabPanelWindowChromeHitVisibleProperty =
        DependencyProperty.Register("IsTabPanelWindowChromeHitVisible", typeof(bool), typeof(FlatTabControl), new PropertyMetadata(default));


}
