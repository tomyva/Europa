using FreightCore.Application.Services;
using FreightCore.Desktop.ViewModels;
using FreightCore.Infrastructure.Services;
using FreightCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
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
        services.AddSingleton<IDbContextFactory<FreightDbContext>>(new FreightDbContextFactory());
        services.AddSingleton<DatabaseSeeder>();
        services.AddSingleton<IShipmentService, SqlShipmentService>();
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<ShipmentListViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        _serviceProvider = services.BuildServiceProvider();
        try
        {
            _serviceProvider.GetRequiredService<DatabaseSeeder>().Initialize();
            MainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            MainWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"FreightCore could not initialize LocalDB.\n{ex.Message}", "FreightCore startup", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
