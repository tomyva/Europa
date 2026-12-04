using System.Globalization;
using System.Windows.Data;
using FreightCore.Domain.Entities;

namespace FreightCore.Desktop.Converters;

public sealed class ShipmentStatusDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is ShipmentStatus status ? ToDisplayName(status) : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;

    public static string ToDisplayName(ShipmentStatus status) => status switch
    {
        ShipmentStatus.AtOriginDepot => "At Origin Depot",
        ShipmentStatus.InTransit => "In Transit",
        ShipmentStatus.AtDestinationDepot => "At Destination Depot",
        ShipmentStatus.OutForDelivery => "Out for Delivery",
        ShipmentStatus.CustomsHold => "Customs Hold",
        ShipmentStatus.FailedDelivery => "Failed Delivery",
        _ => status.ToString()
    };
}
