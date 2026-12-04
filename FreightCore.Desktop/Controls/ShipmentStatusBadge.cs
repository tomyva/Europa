using System.Windows;
using System.Windows.Controls;
using FreightCore.Domain.Entities;

namespace FreightCore.Desktop.Controls;

/// <summary>A reusable status display whose value participates in WPF dependency-property styling.</summary>
public sealed class ShipmentStatusBadge : Control
{
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status), typeof(ShipmentStatus), typeof(ShipmentStatusBadge),
        new FrameworkPropertyMetadata(ShipmentStatus.Booked));

    public ShipmentStatus Status
    {
        get => (ShipmentStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }
}
