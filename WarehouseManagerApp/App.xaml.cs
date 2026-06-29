using System.Windows;
using Warehouse.Data;

namespace WarehouseManagerApp
{
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                using var context = new AppDbContext();

#if DEBUG
                // Debug: InMemory database - always create and seed
                await context.Database.EnsureCreatedAsync();
                await DataSeeder.SeedAsync(context, (a, b) => { });
#else
                // Release: SQL Server - create if needed, seed if empty
                await context.Database.EnsureCreatedAsync();
                
                if (!await context.Products.AnyAsync())
                {
                    await DataSeeder.SeedAsync(context);
                }
#endif
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка инициализации базы данных:\n\n{ex.Message}\n\nПриложение будет закрыто.",
                    "Ошибка базы данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Shutdown();
            }
        }
    }
}