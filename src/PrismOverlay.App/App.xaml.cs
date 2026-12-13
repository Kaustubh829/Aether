using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using PrismOverlay.App.Services;
using PrismOverlay.Core.Interfaces;
using PrismOverlay.Core.Models;
using PrismOverlay.Infrastructure.Database;
using PrismOverlay.Infrastructure.Services;
using PrismOverlay.Platform.Audio;
using PrismOverlay.Platform.Composition;
using PrismOverlay.Platform.Display;
using PrismOverlay.Platform.Lifecycle;
using PrismOverlay.Platform.Media;
using PrismOverlay.Platform.Monitoring;
using PrismOverlay.Platform.Services;

namespace PrismOverlay.App;

public partial class App : Application
{
    private readonly SingleInstanceService _singleInstance = new();
    private ServiceProvider? _services;
    private OverlayWindow? _overlayWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (!_singleInstance.TryAcquirePrimary())
        {
            SingleInstanceService.SignalExistingInstance();
            Shutdown();
            return;
        }

        var collection = new ServiceCollection();
        collection.AddSingleton<IMonitorService, MonitorService>();
        collection.AddSingleton<LiveCaptureBackdropService>();
        collection.AddSingleton<IOverlayBackdropService>(sp => sp.GetRequiredService<LiveCaptureBackdropService>());
        collection.AddSingleton<IStartupService, WindowsStartupService>();
        collection.AddSingleton<ProductivityRepository>();
        collection.AddSingleton<ExpandedDataRepository>();
        collection.AddSingleton<WellnessRepository>();
        collection.AddSingleton<ConfigurationService>();
        collection.AddSingleton<CoreAudioService>();
        collection.AddSingleton<AudioSessionAndOutputService>();
        collection.AddSingleton<WasapiLoopbackVisualizerService>();
        collection.AddSingleton<WindowsMediaService>();
        collection.AddSingleton<SystemMonitorService>();
        collection.AddSingleton<HardwareExtendedService>();
        collection.AddSingleton<PerformanceDiagnosticsService>();
        collection.AddSingleton<SystemUtilitiesService>();
        collection.AddSingleton<DashboardStateService>();
        collection.AddSingleton(new OverlayAppearanceConfig());
        _services = collection.BuildServiceProvider();

        var startupService = _services.GetRequiredService<IStartupService>();
        var configService = _services.GetRequiredService<ConfigurationService>();
        if (configService.Settings.StartWithWindows && !startupService.IsStartupEnabled())
        {
            startupService.SetStartupEnabled(true, configService.Settings.StartMinimizedInTray);
        }

        _overlayWindow = new OverlayWindow(
            _services.GetRequiredService<IMonitorService>(),
            _services.GetRequiredService<LiveCaptureBackdropService>(),
            startupService,
            _services.GetRequiredService<DashboardStateService>(),
            _services.GetRequiredService<PerformanceDiagnosticsService>(),
            _services.GetRequiredService<OverlayAppearanceConfig>(),
            ShutdownApplication);

        _singleInstance.SecondInstanceLaunched += (_, _) =>
        {
            Dispatcher.Invoke(() => _overlayWindow.ShowOverlay());
        };

        _overlayWindow.InitializeOverlay();

        bool startInTray = e.Args.Any(a => string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase));
        if (!startInTray)
        {
            _overlayWindow.ShowOverlay();
            _overlayWindow.ShowStartupSplash(isPreview: false);
        }
    }

    private void ShutdownApplication()
    {
        _overlayWindow?.CleanupBeforeExit();
        _singleInstance.Dispose();
        _services?.Dispose();
        Shutdown();
    }
}
