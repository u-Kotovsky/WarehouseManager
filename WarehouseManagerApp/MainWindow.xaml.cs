using System.Windows;
using System.Windows.Controls;

namespace WarehouseManagerApp
{
    /// <summary>
    /// Главное окно приложения системы управления складом.
    /// Обрабатывает события загрузки окна и переключения вкладок.
    /// </summary>
    public partial class MainWindow : Window
    {
        /// <summary>
        /// Флаг первого запуска для предотвращения повторной загрузки данных.
        /// </summary>
        private bool _isFirstLoad = true;

        /// <summary>
        /// Инициализирует компоненты окна.
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Обработчик загрузки окна. Выполняет первичную загрузку всех данных.
        /// </summary>
        /// <param name="sender">Источник события.</param>
        /// <param name="e">Аргументы события.</param>
        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (!_isFirstLoad) return;
            _isFirstLoad = false;

            if (DataContext is ViewModels.MainViewModel vm)
            {
                await vm.LoadAllDataAsync();
            }
        }

        /// <summary>
        /// Обработчик переключения вкладок. Автоматически загружает данные для выбранной вкладки.
        /// </summary>
        /// <param name="sender">Источник события.</param>
        /// <param name="e">Аргументы события, содержащие выбранную вкладку.</param>
        private async void TabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Пропускаем загрузку до завершения первичной инициализации
            if (_isFirstLoad) return;
            if (DataContext is not ViewModels.MainViewModel vm) return;
            if (e.AddedItems.Count == 0) return;
            if (e.AddedItems[0] is not TabItem tabItem) return;

            // Загружаем данные в зависимости от выбранной вкладки
            switch (tabItem.Header?.ToString())
            {
                case "Критические остатки":
                    await vm.LoadCriticalStockAsync();
                    break;
                case "Поставки":
                    await vm.LoadSuppliesAsync();
                    break;
                case "Продажи":
                    await vm.LoadSalesAsync();
                    break;
            }
        }
    }
}