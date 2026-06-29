using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace WarehouseManagerApp.Converters
{
    /// <summary>
    /// Преобразует строку в видимость элемента.
    /// Если строка пустая или null — Collapsed, иначе Visible.
    /// </summary>
    public class StringToVisibilityConverter : IValueConverter
    {
        /// <summary>
        /// Преобразует строку в Visibility.
        /// </summary>
        /// <param name="value">Строковое значение.</param>
        /// <param name="targetType">Тип целевого свойства.</param>
        /// <param name="parameter">Параметр конвертера.</param>
        /// <param name="culture">Язык и региональные параметры.</param>
        /// <returns>Visible, если строка не пустая; иначе Collapsed.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return string.IsNullOrEmpty(value as string) ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>
        /// Обратное преобразование не поддерживается.
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}