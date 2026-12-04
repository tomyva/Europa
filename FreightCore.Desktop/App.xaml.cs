using FreightCore.Application.Services;
using FreightCore.Desktop.ViewModels;
using FreightCore.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace FreightCore.Desktop;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        services.AddSingleton<IShipmentService, InMemoryShipmentService>();
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<ShipmentListViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        _serviceProvider = services.BuildServiceProvider();
        MainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
