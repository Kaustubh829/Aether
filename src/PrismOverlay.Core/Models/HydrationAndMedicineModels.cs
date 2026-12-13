namespace PrismOverlay.Core.Models;

public enum HydrationTrackingMode { Glasses, Sips, Bottles, Millilitres, Custom }

public enum HydrationCompletionAnim { Pop, Bounce, Drop, Splash, Shrink, Slide, MinimalFade }

public enum HydrationGaugeStyle { VerticalColumn, HorizontalBar, CircularRing, SegmentedBar, GlassTube, Droplet, MinimalPercent }

public sealed class HydrationSettings
{
    public HydrationTrackingMode DefaultMode { get; set; } = HydrationTrackingMode.Glasses;
    public int DailyGoalMl { get; set; } = 2000;
    public int GlassCapacityMl { get; set; } = 250;
    public int SipSizeMl { get; set; } = 25;
    public int BottleCapacityMl { get; set; } = 500;
    public int CustomIncrementMl { get; set; } = 100;
    public string LiquidColorHex { get; set; } = "#38BDF8";
    public bool BubbleEffects { get; set; } = true;
    public HydrationCompletionAnim CompletionAnimation { get; set; } = HydrationCompletionAnim.Pop;
    public HydrationGaugeStyle GaugeStyle { get; set; } = HydrationGaugeStyle.VerticalColumn;
    public bool ShowPercentage { get; set; } = true;
    public bool ShowRemaining { get; set; } = true;
    public bool ShowCompletedGlasses { get; set; } = true;
    public bool GoalCelebration { get; set; } = true;
}

public sealed class HydrationEntryModel
{
    public long Id { get; set; }
    public string DateKey { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
    public int AmountMl { get; set; }
    public string Mode { get; set; } = "Glasses";
    public DateTime LoggedAt { get; set; } = DateTime.Now;
}

public enum MedicineForm { Capsule, Tablet, Syrup, Drops, Inhaler, Other }

public enum MedicineCompletionAnim { PopAndDisappear, DropDown, SoftDissolve, CapsuleToCheckmark, SlideAway, MinimalFade }

public sealed class MedicineReminderSettings
{
    public bool Enabled { get; set; } = true;
    public MedicineCompletionAnim CompletionAnimation { get; set; } = MedicineCompletionAnim.PopAndDisappear;
    public int SnoozeMinutes { get; set; } = 10;
    public bool ShowDosage { get; set; } = true;
    public bool ShowInstructions { get; set; } = true;
    public bool ShowScheduledTime { get; set; } = true;
    public bool HideTakenMedicines { get; set; } = false;
    public bool HighlightDueMedicines { get; set; } = true;
}

public sealed class MedicineItemModel
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public MedicineForm Form { get; set; } = MedicineForm.Capsule;
    public string ReminderTime { get; set; } = "09:00"; // HH:mm
    public string Schedule { get; set; } = "Daily";
    public string Instructions { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#38BDF8";
    public string SecondaryColorHex { get; set; } = "#F43F5E";
    public bool IsActive { get; set; } = true;
}

public sealed class MedicineIntakeLog
{
    public long Id { get; set; }
    public long MedicineId { get; set; }
    public string DateKey { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
    public string Status { get; set; } = "Taken"; // Taken, Skipped, Snoozed
    public DateTime LoggedAt { get; set; } = DateTime.Now;
}
