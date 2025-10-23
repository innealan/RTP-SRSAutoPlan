using OutcomesStatsLibrary;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace AutoPlan_VMs
{

    public class RxDose_Converter: IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            double result;
            double.TryParse(value.ToString(), out result);

            if (result != -1)
                return value.ToString();

            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            double result;
            if (!double.TryParse((string)value, out result))
            {
                return -1;
            }

            return Math.Round(result,1);
        }
    }


    public class combobox_selectedindex_Converter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if ((int)value == 1) return 0;
            if ((int)value == 3) return 1;
            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if ((int)value == 0) return 1;
            if ((int)value == 1) return 3;
            return null;
        }
    }

    public class con_ToString3_justTypeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is constraint)
            {
                var con = (constraint)value;
                return con.ToString3_justType();
            };

            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            return null;
        }
    }


}
