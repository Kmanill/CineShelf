using CineShelf.Domain.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace CineShelf.Wpf.Converters
{
    public class RatingOrAverageConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var movie = value as Movie;
            if (movie == null) return "";
            if (movie.PersonalRating.HasValue)
                return movie.PersonalRating.Value.ToString();
            if (movie.RatingAverage.HasValue)
                return movie.RatingAverage.Value.ToString("F1");
            return "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
