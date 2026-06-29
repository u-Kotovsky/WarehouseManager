using System;
using System.Globalization;
using System.Windows.Data;

namespace WarehouseManagerApp.Converters
{
    /// <summary>
    /// Проверяет, что значение не равно null.
    /// Используется для управления доступностью элементов интерфейса.
    /// </summary>
    public class NotNullConverter : IValueConverter
    {
        /// <summary>
        /// Возвращает true, если значение не равно null.
        /// </summary>
        /// <param name="value">Проверяемое значение.</param>
        /// <param name="targetType">Тип целевого свойства.</param>
        /// <param name="parameter">Параметр конвертера.</param>
        /// <param name="culture">Язык и региональные параметры.</param>
        /// <returns>true, если значение не null; иначе false.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value != null;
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