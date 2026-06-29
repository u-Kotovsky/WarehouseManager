using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace WarehouseManagerApp.Converters
{
    /// <summary>
    /// Преобразует логическое значение в видимость элемента.
    /// true — Visible, false — Collapsed.
    /// </summary>
    public class BoolToVisibilityConverter : IValueConverter
    {
        /// <summary>
        /// Преобразует bool в Visibility.
        /// </summary>
        /// <param name="value">Логическое значение.</param>
        /// <param name="targetType">Тип целевого свойства.</param>
        /// <param name="parameter">Параметр конвертера.</param>
        /// <param name="culture">Язык и региональные параметры.</param>
        /// <returns>Visible, если true; иначе Collapsed.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is bool b && b ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// Преобразует Visibility обратно в bool.
        /// </summary>
        /// <param name="value">Значение видимости.</param>
        /// <param name="targetType">Тип целевого свойства.</param>
        /// <param name="parameter">Параметр конвертера.</param>
        /// <param name="culture">Язык и региональные параметры.</param>
        /// <returns>true, если Visible; иначе false.</returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is Visibility v && v == Visibility.Visible;
        }
    }
}