using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace WarehouseManagerApp.Converters
{
    /// <summary>
    /// Преобразует количество критических позиций в цвет для индикации.
    /// 0 — зелёный, 1-5 — оранжевый, больше 5 — красный.
    /// </summary>
    public class CriticalColorConverter : IValueConverter
    {
        /// <summary>
        /// Преобразует целое число в кисть соответствующего цвета.
        /// </summary>
        /// <param name="value">Количество критических позиций.</param>
        /// <param name="targetType">Тип целевого свойства.</param>
        /// <param name="parameter">Параметр конвертера.</param>
        /// <param name="culture">Язык и региональные параметры.</param>
        /// <returns>Кисть цвета в зависимости от количества.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int count)
            {
                return count switch
                {
                    0 => new SolidColorBrush(Color.FromRgb(16, 137, 62)),    // Зелёный — всё в порядке
                    <= 5 => new SolidColorBrush(Color.FromRgb(255, 140, 0)), // Оранжевый — есть проблемы
                    _ => new SolidColorBrush(Color.FromRgb(216, 59, 1))      // Красный — много проблем
                };
            }

            return new SolidColorBrush(Color.FromRgb(0, 0, 0));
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