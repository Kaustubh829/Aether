using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using PrismOverlay.App.Services;
using PrismOverlay.Core.Models;
using PrismOverlay.Platform.Composition;

namespace PrismOverlay.App.Controls;

public partial class MedicineReminderControl : UserControl
{
    private readonly DashboardStateService _state;

    public MedicineReminderControl(DashboardStateService state)
    {
        _state = state;
        InitializeComponent();
        Render();
    }

    private void Render()
    {
        RowsPanel.Children.Clear();
        var ms = _state.Config.Settings.Medicine;
        int takenCount = _state.Medicines.Count(m => _state.TodayMedicineLogs.TryGetValue(m.Id, out var l) && l.Status == "Taken");
        SummaryText.Text = _state.Medicines.Count == 0
            ? "No medicines scheduled"
            : $"{takenCount}/{_state.Medicines.Count} taken today";

        if (_state.Medicines.Count == 0)
        {
            RowsPanel.Children.Add(new TextBlock
            {
                Text = "Click + Add to schedule a local medicine reminder.",
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                TextWrapping = TextWrapping.Wrap
            });
            return;
        }

        foreach (var med in _state.Medicines.Take(4))
        {
            bool hasLog = _state.TodayMedicineLogs.TryGetValue(med.Id, out var log);
            bool isTaken = hasLog && log?.Status == "Taken";
            if (isTaken && ms.HideTakenMedicines) continue;

            var row = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new TextBlock
            {
                Text = med.Name,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = isTaken ? new SolidColorBrush(Color.FromRgb(148, 163, 184)) : Brushes.White
            });

            string meta = $"{(ms.ShowScheduledTime ? med.ReminderTime : "")} {(ms.ShowDosage && !string.IsNullOrWhiteSpace(med.Dosage) ? $"• {med.Dosage}" : "")}".Trim();
            if (!string.IsNullOrEmpty(meta))
            {
                left.Children.Add(new TextBlock { Text = meta, FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(125, 211, 252)) });
            }

            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var illustration = BuildMedicineIllustration(med);
            right.Children.Add(illustration);

            if (isTaken)
            {
                right.Children.Add(new TextBlock { Text = "✓", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = Brushes.LightGreen, Margin = new Thickness(6, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
                var undoBtn = new Button { Content = "Undo", Style = (Style)Application.Current.FindResource("GlassButtonStyle"), Padding = new Thickness(7, 3, 7, 3), FontSize = 11 };
                undoBtn.Click += (_, _) =>
                {
                    _state.WellnessRepo.UndoMedicineLog(med.Id);
                    _state.TodayMedicineLogs.Remove(med.Id);
                    Render();
                };
                right.Children.Add(undoBtn);
            }
            else
            {
                var takeBtn = new Button { Content = "Take", Style = (Style)Application.Current.FindResource("AccentPillButtonStyle"), Padding = new Thickness(10, 4, 10, 4), FontSize = 11, Margin = new Thickness(8, 0, 4, 0) };
                takeBtn.Click += (_, _) => MarkTakenWithAnimation(med, illustration);
                right.Children.Add(takeBtn);
            }

            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 1);
            row.Children.Add(left);
            row.Children.Add(right);
            RowsPanel.Children.Add(row);
        }
    }

    private void MarkTakenWithAnimation(MedicineItemModel med, FrameworkElement illustration)
    {
        // Immediately persist actual taken status
        _state.WellnessRepo.LogMedicineStatus(med.Id, "Taken");
        _state.TodayMedicineLogs[med.Id] = new MedicineIntakeLog { MedicineId = med.Id, Status = "Taken" };

        if (!_state.Config.Settings.AnimationsEnabled || _state.Config.Settings.ReducedMotion)
        {
            Render();
            return;
        }

        var fade = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(220));
        fade.Completed += (_, _) => Render();
        illustration.BeginAnimation(OpacityProperty, fade);
    }

    private static FrameworkElement BuildMedicineIllustration(MedicineItemModel med)
    {
        var c1 = DesktopAcrylicBackdropService.ParseHexColor(med.ColorHex, Color.FromRgb(56, 189, 248));
        var c2 = DesktopAcrylicBackdropService.ParseHexColor(med.SecondaryColorHex, Color.FromRgb(244, 63, 94));
        var canvas = new Canvas { Width = 34, Height = 22, VerticalAlignment = VerticalAlignment.Center };

        switch (med.Form)
        {
            case MedicineForm.Tablet:
                var tablet = new Ellipse
                {
                    Width = 18, Height = 18,
                    Fill = new LinearGradientBrush(c1, Colors.White, 45),
                    Stroke = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)),
                    StrokeThickness = 1
                };
                Canvas.SetLeft(tablet, 8);
                Canvas.SetTop(tablet, 2);
                canvas.Children.Add(tablet);
                break;

            case MedicineForm.Syrup:
            case MedicineForm.Drops:
                var bottle = new Border { Width = 14, Height = 18, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(c1) };
                Canvas.SetLeft(bottle, 10);
                Canvas.SetTop(bottle, 3);
                canvas.Children.Add(bottle);
                break;

            default: // Two-tone 3D-style Capsule
                var leftHalf = new Border { Width = 14, Height = 12, CornerRadius = new CornerRadius(6, 0, 0, 6), Background = new SolidColorBrush(c1) };
                var rightHalf = new Border { Width = 14, Height = 12, CornerRadius = new CornerRadius(0, 6, 6, 0), Background = new SolidColorBrush(c2) };
                Canvas.SetLeft(leftHalf, 3);
                Canvas.SetTop(leftHalf, 5);
                Canvas.SetLeft(rightHalf, 17);
                Canvas.SetTop(rightHalf, 5);
                canvas.Children.Add(leftHalf);
                canvas.Children.Add(rightHalf);
                break;
        }
        return canvas;
    }

    private void ToggleAddForm_Click(object sender, RoutedEventArgs e)
    {
        AddForm.Visibility = AddForm.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        if (AddForm.Visibility == Visibility.Visible) MedNameBox.Focus();
    }

    private void SaveMed_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(MedNameBox.Text)) return;
        var med = _state.WellnessRepo.AddMedicine(new MedicineItemModel
        {
            Name = MedNameBox.Text.Trim(),
            Dosage = MedDosageBox.Text.Trim(),
            ReminderTime = string.IsNullOrWhiteSpace(MedTimeBox.Text) ? "09:00" : MedTimeBox.Text.Trim(),
            Form = (MedicineForm)Math.Max(0, MedFormCombo.SelectedIndex)
        });
        _state.Medicines.Add(med);
        MedNameBox.Text = string.Empty;
        MedDosageBox.Text = string.Empty;
        AddForm.Visibility = Visibility.Collapsed;
        Render();
    }
}
