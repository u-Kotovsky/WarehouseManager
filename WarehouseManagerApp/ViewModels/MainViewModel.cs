using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using Warehouse.Business;
using Warehouse.Data;
using Warehouse.Domain.Entities;
using WarehouseManagerApp.Helpers;

namespace WarehouseManagerApp.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly InventoryManager _inventoryManager;
        private readonly ReportService _reportService;
        private readonly AutoOrderService _autoOrderService;

        public MainViewModel()
        {
            _inventoryManager = new InventoryManager();
            _reportService = new ReportService();

            InitializeCommands();
            GenerateNewSupplyNumber();
        }

        // ====================================================================
        // КОМАНДЫ
        // ====================================================================
        public ICommand LoadDataCommand { get; private set; } = null!;
        public ICommand SearchByArticleCommand { get; private set; } = null!;
        public ICommand SupplyProductCommand { get; private set; } = null!;
        public ICommand ReturnProductCommand { get; private set; } = null!;
        public ICommand SellProductCommand { get; private set; } = null!;
        public ICommand PerformInventoryCommand { get; private set; } = null!;
        public ICommand LoadCriticalStockCommand { get; private set; } = null!;
        public ICommand ExportCriticalStockXmlCommand { get; private set; } = null!;
        public ICommand GenerateSupplierOrderCommand { get; private set; } = null!;
        public ICommand LoadSuppliesCommand { get; private set; } = null!;
        public ICommand LoadSalesCommand { get; private set; } = null!;
        public ICommand ClearFormCommand { get; private set; } = null!;
        public ICommand MoveProductCommand { get; private set; } = null!;
        public ICommand RefreshAllCommand { get; private set; } = null!;

        private void InitializeCommands()
        {
            LoadDataCommand = new RelayCommand(async _ => await LoadAllDataAsync());
            SearchByArticleCommand = new RelayCommand(async _ => await SearchByArticleAsync());
            SupplyProductCommand = new RelayCommand(async _ => await SupplyProductAsync(), _ => CanSupply());
            ReturnProductCommand = new RelayCommand(async _ => await ReturnProductAsync(), _ => CanReturn());
            SellProductCommand = new RelayCommand(async _ => await SellProductAsync(), _ => CanSell());
            PerformInventoryCommand = new RelayCommand(async _ => await PerformInventoryAsync(), _ => CanInventory());
            LoadCriticalStockCommand = new RelayCommand(async _ => await LoadCriticalStockAsync());
            ExportCriticalStockXmlCommand = new RelayCommand(async _ => await ExportCriticalStockXmlAsync());
            GenerateSupplierOrderCommand = new RelayCommand(async _ => await GenerateSupplierOrderAsync());
            LoadSuppliesCommand = new RelayCommand(async _ => await LoadSuppliesAsync());
            LoadSalesCommand = new RelayCommand(async _ => await LoadSalesAsync());
            ClearFormCommand = new RelayCommand(_ => ClearForm());
            MoveProductCommand = new RelayCommand(async _ => await MoveProductAsync(), _ => CanMove());
            RefreshAllCommand = new RelayCommand(async _ => await LoadAllDataAsync());
        }

        // ====================================================================
        // КОЛЛЕКЦИИ ДЛЯ UI
        // ====================================================================
        public ObservableCollection<ProductViewModel> Products { get; } = new();
        public ObservableCollection<ProductViewModel> FilteredProducts { get; } = new();
        public ObservableCollection<ProductMovementViewModel> Movements { get; } = new();
        public ObservableCollection<CriticalStockItemViewModel> CriticalStockItems { get; } = new();
        public ObservableCollection<SupplyViewModel> Supplies { get; } = new();
        public ObservableCollection<SaleViewModel> Sales { get; } = new();
        public ObservableCollection<WarehouseCellViewModel> Cells { get; } = new();
        public ObservableCollection<ProductViewModel> ProductList { get; } = new();

        // ====================================================================
        // ПОИСК
        // ====================================================================
        private string _searchArticle = string.Empty;
        public string SearchArticle
        {
            get => _searchArticle;
            set
            {
                _searchArticle = value;
                OnPropertyChanged();
                FilterProducts();
            }
        }

        // ====================================================================
        // ВЫБРАННЫЕ ЭЛЕМЕНТЫ
        // ====================================================================
        private ProductViewModel? _selectedProduct;
        public ProductViewModel? SelectedProduct
        {
            get => _selectedProduct;
            set
            {
                _selectedProduct = value;
                OnPropertyChanged();
                if (value != null)
                {
                    SelectedProductId = value.Id;
                    SelectedProductArticle = value.Article;
                }
                else
                {
                    SelectedProductId = 0;
                    SelectedProductArticle = string.Empty;
                }
                _ = RefreshCurrentStockAsync();
            }
        }

        private WarehouseCellViewModel? _selectedCell;
        public WarehouseCellViewModel? SelectedCell
        {
            get => _selectedCell;
            set
            {
                _selectedCell = value;
                OnPropertyChanged();
                if (value != null)
                {
                    SelectedCellId = value.Id;
                    SelectedCellCode = value.Code;
                }
                else
                {
                    SelectedCellId = 0;
                    SelectedCellCode = string.Empty;
                }
                _ = RefreshCurrentStockAsync();
            }
        }

        private WarehouseCellViewModel? _selectedTargetCell;
        public WarehouseCellViewModel? SelectedTargetCell
        {
            get => _selectedTargetCell;
            set
            {
                _selectedTargetCell = value;
                OnPropertyChanged();
                TargetCellId = value?.Id ?? 0;
            }
        }

        // ====================================================================
        // ID И КОДЫ
        // ====================================================================
        private int _selectedProductId;
        public int SelectedProductId
        {
            get => _selectedProductId;
            set { _selectedProductId = value; OnPropertyChanged(); }
        }

        private string _selectedProductArticle = string.Empty;
        public string SelectedProductArticle
        {
            get => _selectedProductArticle;
            set { _selectedProductArticle = value; OnPropertyChanged(); }
        }

        private int _selectedCellId;
        public int SelectedCellId
        {
            get => _selectedCellId;
            set { _selectedCellId = value; OnPropertyChanged(); }
        }

        private string _selectedCellCode = string.Empty;
        public string SelectedCellCode
        {
            get => _selectedCellCode;
            set { _selectedCellCode = value; OnPropertyChanged(); }
        }

        private int _targetCellId;
        public int TargetCellId
        {
            get => _targetCellId;
            set { _targetCellId = value; OnPropertyChanged(); }
        }

        // ====================================================================
        // ТЕКУЩИЙ ОСТАТОК В ВЫБРАННОЙ ЯЧЕЙКЕ
        // ====================================================================
        private int _currentStock;
        public int CurrentStock
        {
            get => _currentStock;
            set { _currentStock = value; OnPropertyChanged(); }
        }

        // ====================================================================
        // ПОЛЯ ПОСТАВКИ
        // ====================================================================
        private string _supplyNumber = string.Empty;
        public string SupplyNumber
        {
            get => _supplyNumber;
            set { _supplyNumber = value; OnPropertyChanged(); }
        }

        private string _supplierName = string.Empty;
        public string SupplierName
        {
            get => _supplierName;
            set { _supplierName = value; OnPropertyChanged(); }
        }

        private int _supplyQuantity;
        public int SupplyQuantity
        {
            get => _supplyQuantity;
            set { _supplyQuantity = value; OnPropertyChanged(); }
        }

        private decimal _unitCost;
        public decimal UnitCost
        {
            get => _unitCost;
            set { _unitCost = value; OnPropertyChanged(); }
        }

        // ====================================================================
        // ПОЛЯ ПРОДАЖИ
        // ====================================================================
        private int _saleQuantity;
        public int SaleQuantity
        {
            get => _saleQuantity;
            set { _saleQuantity = value; OnPropertyChanged(); }
        }

        private decimal _salePrice;
        public decimal SalePrice
        {
            get => _salePrice;
            set { _salePrice = value; OnPropertyChanged(); }
        }

        // ====================================================================
        // ПОЛЯ ИНВЕНТАРИЗАЦИИ
        // ====================================================================
        private int _actualQuantity;
        public int ActualQuantity
        {
            get => _actualQuantity;
            set { _actualQuantity = value; OnPropertyChanged(); }
        }

        // ====================================================================
        // ПОЛЯ ПЕРЕМЕЩЕНИЯ
        // ====================================================================
        private int _moveQuantity;
        public int MoveQuantity
        {
            get => _moveQuantity;
            set { _moveQuantity = value; OnPropertyChanged(); }
        }

        // ====================================================================
        // СТАТИСТИКА
        // ====================================================================
        private int _totalCriticalProducts;
        public int TotalCriticalProducts
        {
            get => _totalCriticalProducts;
            set { _totalCriticalProducts = value; OnPropertyChanged(); }
        }

        private int _totalShortage;
        public int TotalShortage
        {
            get => _totalShortage;
            set { _totalShortage = value; OnPropertyChanged(); }
        }

        private decimal _criticalPercentage;
        public decimal CriticalPercentage
        {
            get => _criticalPercentage;
            set { _criticalPercentage = value; OnPropertyChanged(); }
        }

        private int _totalProducts;
        public int TotalProducts
        {
            get => _totalProducts;
            set { _totalProducts = value; OnPropertyChanged(); }
        }

        private string _statusMessage = "Загрузка...";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        private int _newReorderLevel;
        public int NewReorderLevel
        {
            get => _newReorderLevel;
            set { _newReorderLevel = value; OnPropertyChanged(); }
        }

        // ====================================================================
        // ВАЛИДАЦИЯ
        // ====================================================================
        private bool CanSupply() =>
            SelectedProductId > 0 && SelectedCellId > 0 && SupplyQuantity > 0 && UnitCost > 0;

        private bool CanReturn() =>
            SelectedProductId > 0 && SelectedCellId > 0 && SupplyQuantity > 0;

        private bool CanSell() =>
            SelectedProductId > 0 && SelectedCellId > 0 && SaleQuantity > 0;

        private bool CanInventory() =>
            SelectedProductId > 0 && SelectedCellId > 0 && ActualQuantity >= 0;

        private bool CanMove() =>
            SelectedProductId > 0 && SelectedCellId > 0 && TargetCellId > 0
            && MoveQuantity > 0 && SelectedCellId != TargetCellId;

        // ====================================================================
        // ЗАГРУЗКА ДАННЫХ
        // ====================================================================
        public async Task LoadAllDataAsync()
        {
            IsLoading = true;
            StatusMessage = "Загрузка данных...";

            try
            {
                await LoadProductsAsync();
                await LoadCellsAsync();
                await LoadProductListAsync();
                await LoadMovementsAsync();

                TotalProducts = Products.Count;
                StatusMessage = $"Загружено: {Products.Count} товаров, {Cells.Count} ячеек";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка загрузки: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadProductsAsync()
        {
            using var context = new AppDbContext();
            var dbProducts = await context.Products
                .Include(p => p.Category)
                .ToListAsync();

            var tempList = new List<ProductViewModel>();
            foreach (var p in dbProducts)
            {
                int stock = await _inventoryManager.GetTotalStockAsync(p.Id);
                tempList.Add(new ProductViewModel
                {
                    Id = p.Id,
                    Article = p.Article,
                    Name = p.Name,
                    Category = p.Category?.Name ?? "Без категории",
                    Stock = stock,
                    ReorderLevel = p.ReorderLevel
                });
            }

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                Products.Clear();
                FilteredProducts.Clear();
                foreach (var item in tempList)
                {
                    Products.Add(item);
                    FilteredProducts.Add(item);
                }
                TotalProducts = tempList.Count;
            });
        }

        private async Task LoadCellsAsync()
        {
            using var context = new AppDbContext();
            var cells = await context.Cells.ToListAsync();

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                Cells.Clear();
                foreach (var c in cells)
                    Cells.Add(new WarehouseCellViewModel
                    {
                        Id = c.Id,
                        Code = c.Code,
                        Name = c.Name ?? c.Code
                    });
            });
        }

        private async Task LoadProductListAsync()
        {
            using var context = new AppDbContext();
            var products = await context.Products
                .Include(p => p.Category)
                .ToListAsync();

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                ProductList.Clear();
                foreach (var p in products)
                    ProductList.Add(new ProductViewModel
                    {
                        Id = p.Id,
                        Article = p.Article,
                        Name = p.Name,
                        Category = p.Category?.Name ?? "Без категории"
                    });
            });
        }

        private async Task LoadMovementsAsync()
        {
            using var context = new AppDbContext();
            var movements = await context.Movements
                .Include(m => m.Product)
                .Include(m => m.Cell)
                .OrderByDescending(m => m.MovementDate)
                .Take(50)
                .ToListAsync();

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                Movements.Clear();
                foreach (var m in movements)
                    Movements.Add(new ProductMovementViewModel(m));
            });
        }

        // ====================================================================
        // ОБНОВЛЕНИЕ ТЕКУЩЕГО ОСТАТКА
        // ====================================================================
        private async Task RefreshCurrentStockAsync()
        {
            if (SelectedProductId > 0 && SelectedCellId > 0)
            {
                CurrentStock = await _inventoryManager.GetProductStockAsync(SelectedProductId, SelectedCellId);
            }
            else
            {
                CurrentStock = 0;
            }
        }

        // ====================================================================
        // ФИЛЬТРАЦИЯ
        // ====================================================================
        private void FilterProducts()
        {
            if (string.IsNullOrWhiteSpace(SearchArticle))
            {
                FilteredProducts.Clear();
                foreach (var p in Products)
                    FilteredProducts.Add(p);
                return;
            }

            var search = SearchArticle.ToLower();
            var filtered = Products.Where(p =>
                p.Article.ToLower().Contains(search) ||
                p.Name.ToLower().Contains(search) ||
                p.Category.ToLower().Contains(search)
            ).ToList();

            FilteredProducts.Clear();
            foreach (var p in filtered)
                FilteredProducts.Add(p);

            StatusMessage = $"Найдено: {FilteredProducts.Count} поз.";
        }

        private async Task SearchByArticleAsync()
        {
            FilterProducts();
            await Task.CompletedTask;
        }

        // ====================================================================
        // ОПЕРАЦИЯ: ПОСТАВКА
        // ====================================================================
        private async Task SupplyProductAsync()
        {
            try
            {
                StatusMessage = "Оприходование...";
                await _inventoryManager.CreateSupplyAsync(
                    SupplyNumber, SupplierName,
                    new()
                    {
                        new()
                        {
                            ProductId = SelectedProductId,
                            CellId = SelectedCellId,
                            Quantity = SupplyQuantity,
                            UnitCost = UnitCost
                        }
                    },
                    "Поставка");

                await LoadAllDataAsync();
                GenerateNewSupplyNumber();
                ClearForm();
                StatusMessage = $"Оприходовано: {SupplyQuantity} шт.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ====================================================================
        // ОПЕРАЦИЯ: ВОЗВРАТ
        // ====================================================================
        private async Task ReturnProductAsync()
        {
            try
            {
                StatusMessage = "Оформление возврата...";
                int currentStock = await _inventoryManager.GetProductStockAsync(SelectedProductId, SelectedCellId);
                await _inventoryManager.AdjustStockAsync(
                    SelectedProductId, SelectedCellId,
                    currentStock + SupplyQuantity,
                    "Возврат от покупателя");

                await LoadAllDataAsync();
                ClearForm();
                StatusMessage = $"Возврат оформлен: +{SupplyQuantity} шт.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ====================================================================
        // ОПЕРАЦИЯ: ПРОДАЖА
        // ====================================================================
        private async Task SellProductAsync()
        {
            try
            {
                await RefreshCurrentStockAsync();

                if (CurrentStock < SaleQuantity)
                {
                    string message = $"Недостаточно товара для продажи!\n\n" +
                                     $"Товар: {SelectedProductArticle}\n" +
                                     $"Ячейка: {SelectedCellCode}\n" +
                                     $"Доступно: {CurrentStock} шт.\n" +
                                     $"Запрошено: {SaleQuantity} шт.";

                    StatusMessage = $"Недостаточно товара! Остаток: {CurrentStock}";
                    MessageBox.Show(message, "Недостаточно товара", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                StatusMessage = "Продажа...";
                await _inventoryManager.CreateSaleAsync(
                    $"SALE-{DateTime.Now:yyyyMMdd-HHmmss}",
                    "Розничный покупатель",
                    new()
                    {
                        new()
                        {
                            ProductId = SelectedProductId,
                            CellId = SelectedCellId,
                            Quantity = SaleQuantity,
                            SalePrice = SalePrice
                        }
                    },
                    "Продажа");

                await LoadAllDataAsync();
                ClearForm();
                CurrentStock = 0;
                StatusMessage = $"Продано: {SaleQuantity} шт.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
                MessageBox.Show(ex.Message, "Ошибка продажи", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            // Проверка автоматического заказа после продажи
            try
            {
                var autoOrder = await _autoOrderService.CheckAndCreateOrderAsync(SelectedProductId);
                if (autoOrder != null)
                {
                    StatusMessage += $" | Создан автозаказ на {autoOrder.OrderQuantity} шт.";
                }
            }
            catch (Exception ex)
            {
                // Ошибка автозаказа не должна прерывать основную операцию
                System.Diagnostics.Debug.WriteLine($"AutoOrder error: {ex.Message}");
            }
        }

        // ====================================================================
        // ОПЕРАЦИЯ: ИНВЕНТАРИЗАЦИЯ
        // ====================================================================
        private async Task PerformInventoryAsync()
        {
            try
            {
                await RefreshCurrentStockAsync();

                int difference = ActualQuantity - CurrentStock;

                if (difference == 0)
                {
                    StatusMessage = "Расхождений нет";
                    MessageBox.Show(
                        $"Расхождений нет.\nУчётный остаток совпадает с фактическим: {CurrentStock} шт.",
                        "Инвентаризация", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                string message = difference > 0
                    ? $"Обнаружен ИЗЛИШЕК: +{difference} шт.\n\nУчётный остаток: {CurrentStock} шт.\nФактический остаток: {ActualQuantity} шт.\n\nЗафиксировать излишек?"
                    : $"Обнаружена НЕДОСТАЧА: {difference} шт.\n\nУчётный остаток: {CurrentStock} шт.\nФактический остаток: {ActualQuantity} шт.\n\nЗафиксировать недостачу?";

                var result = MessageBox.Show(message, "Инвентаризация",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    StatusMessage = "Инвентаризация...";
                    await _inventoryManager.AdjustStockAsync(SelectedProductId, SelectedCellId, ActualQuantity);
                    await LoadAllDataAsync();
                    ClearForm();
                    CurrentStock = 0;
                    StatusMessage = $"Инвентаризация завершена. {(difference > 0 ? "Излишек" : "Недостача")}: {Math.Abs(difference)} шт.";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
                MessageBox.Show(ex.Message, "Ошибка инвентаризации", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ====================================================================
        // ОПЕРАЦИЯ: ПЕРЕМЕЩЕНИЕ
        // ====================================================================
        private async Task MoveProductAsync()
        {
            try
            {
                if (SelectedCellId == TargetCellId)
                {
                    StatusMessage = "Исходная и целевая ячейки должны различаться";
                    MessageBox.Show("Выберите разные ячейки для перемещения.", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int sourceStock = await _inventoryManager.GetProductStockAsync(SelectedProductId, SelectedCellId);
                if (sourceStock < MoveQuantity)
                {
                    StatusMessage = $"Недостаточно товара! Остаток: {sourceStock}";
                    MessageBox.Show(
                        $"Недостаточно товара в исходной ячейке!\n\nОстаток: {sourceStock} шт.\nЗапрошено: {MoveQuantity} шт.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                StatusMessage = "Перемещение...";
                await _inventoryManager.MoveProductAsync(SelectedProductId, SelectedCellId, TargetCellId, MoveQuantity);
                await LoadAllDataAsync();
                ClearForm();
                CurrentStock = 0;
                StatusMessage = $"Перемещено {MoveQuantity} шт.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
                MessageBox.Show(ex.Message, "Ошибка перемещения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ====================================================================
        // ОТЧЁТЫ
        // ====================================================================
        public async Task LoadCriticalStockAsync()
        {
            try
            {
                StatusMessage = "Формирование отчёта...";
                var report = await _inventoryManager.GetCriticalStockReportAsync();

                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    CriticalStockItems.Clear();
                    foreach (var item in report.Items)
                        CriticalStockItems.Add(new CriticalStockItemViewModel(item));

                    TotalCriticalProducts = report.CriticalProductsCount;
                    TotalShortage = report.TotalShortage;
                    CriticalPercentage = report.CriticalPercentage;
                });

                StatusMessage = report.CriticalProductsCount == 0
                    ? "Критических остатков нет"
                    : $"Критических позиций: {TotalCriticalProducts}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
            }
        }

        private async Task ExportCriticalStockXmlAsync()
        {
            var xml = await _reportService.ExportCriticalStockToXmlAsync();
            SaveXmlFile(xml, "CriticalStockReport");
        }

        private async Task GenerateSupplierOrderAsync()
        {
            var xml = await _reportService.GenerateSupplierOrderXmlAsync();
            SaveXmlFile(xml, "SupplierOrder");
        }

        private void SaveXmlFile(string content, string defaultName)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "XML|*.xml",
                DefaultExt = "xml",
                FileName = $"{defaultName}_{DateTime.Now:yyyyMMdd-HHmmss}.xml"
            };
            if (dlg.ShowDialog() == true)
            {
                File.WriteAllText(dlg.FileName, content);
                StatusMessage = $"Сохранено: {dlg.FileName}";
            }
        }

        public async Task LoadSuppliesAsync()
        {
            using var context = new AppDbContext();
            var supplies = await context.Supplies
                .Include(s => s.Movements)
                .OrderByDescending(s => s.SupplyDate)
                .ToListAsync();

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                Supplies.Clear();
                foreach (var s in supplies)
                    Supplies.Add(new SupplyViewModel(s));
            });

            StatusMessage = $"Загружено поставок: {Supplies.Count}";
        }

        public async Task LoadSalesAsync()
        {
            using var context = new AppDbContext();
            var sales = await context.Sales
                .Include(s => s.Movements)
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                Sales.Clear();
                foreach (var s in sales)
                    Sales.Add(new SaleViewModel(s));
            });

            StatusMessage = $"Загружено продаж: {Sales.Count}";
        }

        // ====================================================================
        // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ
        // ====================================================================
        private void GenerateNewSupplyNumber()
        {
            SupplyNumber = $"SUP-{DateTime.Now:yyyyMMdd-HHmmss}";
        }

        private void ClearForm()
        {
            SelectedProduct = null;
            SelectedCell = null;
            SelectedTargetCell = null;
            SupplyQuantity = 0;
            UnitCost = 0;
            SaleQuantity = 0;
            SalePrice = 0;
            ActualQuantity = 0;
            MoveQuantity = 0;
            SupplierName = string.Empty;
            GenerateNewSupplyNumber();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    // ========== VIEWMODELS ==========
    public class ProductViewModel
    {
        public int Id { get; set; }
        public string Article { get; set; } = "";
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public int Stock { get; set; }
        public int ReorderLevel { get; set; }
        public bool IsOutOfStock => Stock == 0;
        public bool IsBelowReorder => Stock < ReorderLevel && Stock > 0;
        public string StockStatus => Stock == 0 ? "Нет в наличии" : Stock < ReorderLevel ? "Ниже нормы" : "В норме";
        public string DisplayText => $"[{Article}] {Name}";
    }

    public class WarehouseCellViewModel
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string DisplayText => $"[{Code}] {Name}";
    }

    public class ProductMovementViewModel
    {
        public int Id { get; set; }
        public string ProductName { get; set; } = "";
        public string CellCode { get; set; } = "";
        public int Quantity { get; set; }
        public string Type { get; set; } = "";
        public decimal? UnitCost { get; set; }
        public DateTime Date { get; set; }
        public string? Comment { get; set; }
        public string TypeDisplay => Type switch
        {
            "Supply" => "Приход",
            "Sale" => "Расход",
            "Adjustment" => "Корректировка",
            "Transfer" => "Перемещение",
            _ => Type
        };

        public ProductMovementViewModel() { }
        public ProductMovementViewModel(ProductMovement m)
        {
            Id = m.Id;
            ProductName = m.Product?.Name ?? "?";
            CellCode = m.Cell?.Code ?? "?";
            Quantity = m.Quantity;
            Type = m.MovementType;
            UnitCost = m.UnitCost;
            Date = m.MovementDate;
            Comment = m.Comment;
        }
    }

    public class CriticalStockItemViewModel
    {
        public int ProductId { get; set; }
        public string Article { get; set; } = "";
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public int CurrentStock { get; set; }
        public int ReorderLevel { get; set; }
        public int Shortage { get; set; }
        public decimal PercentageOfReorder { get; set; }
        public string Status => CurrentStock == 0 ? "Отсутствует" : CurrentStock < ReorderLevel / 4 ? "Критично" : "Ниже нормы";
        public bool IsNearlyOutOfStock => CurrentStock > 0 && CurrentStock <= ReorderLevel / 4;
        public bool IsOutOfStock => CurrentStock == 0;

        public CriticalStockItemViewModel() { }
        public CriticalStockItemViewModel(InventoryManager.CriticalStockReportItem item)
        {
            ProductId = item.ProductId;
            Article = item.Article;
            Name = item.Name;
            Category = item.Category;
            CurrentStock = item.CurrentStock;
            ReorderLevel = item.ReorderLevel;
            Shortage = item.Shortage;
            PercentageOfReorder = item.PercentageOfReorder;
        }
    }

    public class SupplyViewModel
    {
        public int Id { get; set; }
        public string SupplyNumber { get; set; } = "";
        public string SupplierName { get; set; } = "";
        public DateTime SupplyDate { get; set; }
        public decimal TotalAmount { get; set; }
        public int ItemsCount { get; set; }
        public string Status { get; set; } = "";

        public SupplyViewModel() { }
        public SupplyViewModel(Supply s)
        {
            Id = s.Id;
            SupplyNumber = s.SupplyNumber;
            SupplierName = s.SupplierName ?? "-";
            SupplyDate = s.SupplyDate;
            TotalAmount = s.TotalAmount ?? 0;
            ItemsCount = s.Movements?.Count ?? 0;
            Status = s.Status;
        }
    }

    public class SaleViewModel
    {
        public int Id { get; set; }
        public string SaleNumber { get; set; } = "";
        public string CustomerName { get; set; } = "";
        public DateTime SaleDate { get; set; }
        public decimal TotalAmount { get; set; }
        public int ItemsCount { get; set; }
        public string Status { get; set; } = "";

        public SaleViewModel() { }
        public SaleViewModel(Sale s)
        {
            Id = s.Id;
            SaleNumber = s.SaleNumber;
            CustomerName = s.CustomerName ?? "-";
            SaleDate = s.SaleDate;
            TotalAmount = s.TotalAmount ?? 0;
            ItemsCount = s.Movements?.Count ?? 0;
            Status = s.Status;
        }
    }
}