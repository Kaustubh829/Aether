using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PrismOverlay.App.Services;
using PrismOverlay.Core.Models;
using PrismOverlay.Core.Services;

namespace PrismOverlay.App.Controls;

public partial class WidgetLibraryView : UserControl
{
    private DashboardStateService? _state;
    private DashboardPageConfig? _activePage;
    private string _selectedCategory = "All";

    public event EventHandler? CloseRequested;
    public event EventHandler? LayoutChanged;

    public WidgetLibraryView()
    {
        InitializeComponent();
    }

    public void Initialize(DashboardStateService state, DashboardPageConfig activePage)
    {
        _state = state;
        _activePage = activePage;
        RenderCatalog();
    }

    private void RenderCatalog()
    {
        if (_state is null || _activePage is null) return;
        CatalogPanel.Children.Clear();
        string q = SearchBox.Text.Trim();

        foreach (var def in WidgetRegistry.All)
        {
            if (_selectedCategory != "All" && def.Category.ToString() != _selectedCategory) continue;
            if (!string.IsNullOrEmpty(q) &&
                !def.Name.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                !def.Description.Contains(q, StringComparison.OrdinalIgnoreCase)) continue;

            bool present = _activePage.Widgets.Any(w => w.WidgetId == def.Id);

            var card = new Border
            {
                Style = (Style)Application.Current.FindResource("GlassTileStyle"),
                Width = 232,
                Padding = new Thickness(14),
                Margin = new Thickness(0, 0, 10, 10)
            };

            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = $"{def.Icon} {def.Name}",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            sp.Children.Add(new TextBlock
            {
                Text = def.Description,
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                TextWrapping = TextWrapping.Wrap,
                Height = 32,
                Margin = new Thickness(0, 4, 0, 8)
            });

            var actionRow = new StackPanel { Orientation = Orientation.Horizontal };
            if (!present || def.AllowMultiple)
            {
                var addBtn = new Button
                {
                    Content = "+ Add",
                    Style = (Style)Application.Current.FindResource("AccentPillButtonStyle"),
                    Padding = new Thickness(10, 4, 10, 4),
                    Margin = new Thickness(0, 0, 6, 0)
                };
                addBtn.Click += (_, _) =>
                {
                    _activePage.Widgets.Add(new WidgetInstanceConfig
                    {
                        WidgetId = def.Id,
                        Size = def.DefaultSize,
                        Order = _activePage.Widgets.Count
                    });
                    _state.Config.SavePages();
                    LayoutChanged?.Invoke(this, EventArgs.Empty);
                    RenderCatalog();
                };
                actionRow.Children.Add(addBtn);
            }

            if (present)
            {
                var remBtn = new Button
                {
                    Content = "Remove",
                    Style = (Style)Application.Current.FindResource("GlassButtonStyle"),
                    Padding = new Thickness(10, 4, 10, 4)
                };
                remBtn.Click += (_, _) =>
                {
                    var existing = _activePage.Widgets.FirstOrDefault(w => w.WidgetId == def.Id);
                    if (existing is not null)
                    {
                        _activePage.Widgets.Remove(existing);
                        _state.Config.SavePages();
                        LayoutChanged?.Invoke(this, EventArgs.Empty);
                        RenderCatalog();
                    }
                };
                actionRow.Children.Add(remBtn);
            }

            sp.Children.Add(actionRow);
            card.Child = sp;
            CatalogPanel.Children.Add(card);
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => RenderCatalog();

    private void Cat_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string cat)
        {
            _selectedCategory = cat;
            RenderCatalog();
        }
    }

    private void RestoreDefaults_Click(object sender, RoutedEventArgs e)
    {
        if (_state is null) return;
        _state.Config.ResetOverviewTo20Defaults();
        LayoutChanged?.Invoke(this, EventArgs.Empty);
        RenderCatalog();
    }

    private void ClearPage_Click(object sender, RoutedEventArgs e)
    {
        if (_state is null || _activePage is null) return;
        if (MessageBox.Show($"Remove all widgets from '{_activePage.Name}'? Your tasks, notes, and personal data will NOT be deleted.", "Clear Page", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
        {
            _activePage.Widgets.Clear();
            _state.Config.SavePages();
            LayoutChanged?.Invoke(this, EventArgs.Empty);
            RenderCatalog();
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => CloseRequested?.Invoke(this, EventArgs.Empty);
}
