using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PrismOverlay.Core.Models;

namespace PrismOverlay.App.Controls;

public partial class TaskItemRow : UserControl
{
    private TaskItemModel _task;
    private readonly Action<TaskItemModel, bool> _onToggle;
    private readonly Action<TaskItemModel> _onDelete;

    public TaskItemRow(TaskItemModel task, Action<TaskItemModel, bool> onToggle, Action<TaskItemModel> onDelete)
    {
        _task = task;
        _onToggle = onToggle;
        _onDelete = onDelete;

        InitializeComponent();
        TitleText.Text = task.Title;
        Loaded += (_, _) => ApplyVisualState(task.IsCompleted, animate: false);
    }

    private void Circle_Click(object sender, MouseButtonEventArgs e)
    {
        _task.IsCompleted = !_task.IsCompleted;
        ApplyVisualState(_task.IsCompleted, animate: true);
        _onToggle(_task, _task.IsCompleted);
    }

    private void ApplyVisualState(bool completed, bool animate)
    {
        double targetTextWidth = TitleText.ActualWidth > 0 ? TitleText.ActualWidth : 160;
        var dur = animate ? TimeSpan.FromMilliseconds(220) : TimeSpan.Zero;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        if (completed)
        {
            CircleFill.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, dur) { EasingFunction = ease });
            FillScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, dur) { EasingFunction = ease });
            FillScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, dur) { EasingFunction = ease });
            CheckmarkPath.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, dur));
            StrikeLine.BeginAnimation(WidthProperty, new DoubleAnimation(targetTextWidth, dur) { EasingFunction = ease });
            TitleText.BeginAnimation(OpacityProperty, new DoubleAnimation(0.48, dur));
        }
        else
        {
            CircleFill.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, dur) { EasingFunction = ease });
            FillScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.2, dur) { EasingFunction = ease });
            FillScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.2, dur) { EasingFunction = ease });
            CheckmarkPath.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, dur));
            StrikeLine.BeginAnimation(WidthProperty, new DoubleAnimation(0.0, dur) { EasingFunction = ease });
            TitleText.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, dur));
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e) => _onDelete(_task);

    private void RowRoot_MouseEnter(object sender, MouseEventArgs e) =>
        DeleteBtn.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(120)));

    private void RowRoot_MouseLeave(object sender, MouseEventArgs e) =>
        DeleteBtn.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(120)));
}
