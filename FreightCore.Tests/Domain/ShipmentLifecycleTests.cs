using FreightCore.Domain.Entities;
using Xunit;

namespace FreightCore.Tests.Domain;

public sealed class ShipmentLifecycleTests
{
    [Fact]
    public void StandardRoute_RequiresEachOperationalMilestone_AndRecordsHistory()
    {
        var booked = CreateShipment();
        var collected = booked.TransitionTo(ShipmentStatus.Collected, DateTime.Today.AddHours(7));
        var origin = collected.TransitionTo(ShipmentStatus.AtOriginDepot, DateTime.Today.AddHours(9));
        var transit = origin.TransitionTo(ShipmentStatus.InTransit, DateTime.Today.AddHours(12));
        var destination = transit.TransitionTo(ShipmentStatus.AtDestinationDepot, DateTime.Today.AddDays(1));
        var outForDelivery = destination.TransitionTo(ShipmentStatus.OutForDelivery, DateTime.Today.AddDays(1).AddHours(8));
        var delivered = outForDelivery.TransitionTo(ShipmentStatus.Delivered, DateTime.Today.AddDays(1).AddHours(11));

        Assert.Equal(ShipmentStatus.Delivered, delivered.Status);
        Assert.Equal(7, delivered.StatusHistory.Count);
        Assert.Empty(delivered.GetAllowedTransitions());
    }

    [Fact]
    public void InvalidTransition_IsRejected()
    {
        var shipment = CreateShipment();

        Assert.Throws<InvalidOperationException>(() => shipment.TransitionTo(ShipmentStatus.Delivered, DateTime.Now));
    }

    [Fact]
    public void CustomsHold_RequiresReason_AndCanResumePreviousOperationalStatus()
    {
        var shipment = CreateShipment()
            .TransitionTo(ShipmentStatus.Collected, DateTime.Now)
            .TransitionTo(ShipmentStatus.AtOriginDepot, DateTime.Now)
            .TransitionTo(ShipmentStatus.InTransit, DateTime.Now);

        Assert.Throws<InvalidOperationException>(() => shipment.TransitionTo(ShipmentStatus.CustomsHold, DateTime.Now));
        var held = shipment.TransitionTo(ShipmentStatus.CustomsHold, DateTime.Now, "Declaration reference missing");
        var resumed = held.TransitionTo(ShipmentStatus.InTransit, DateTime.Now, "Documents accepted");

        Assert.Equal(ShipmentStatus.InTransit, resumed.Status);
        Assert.Null(resumed.StatusBeforeCustomsHold);
        Assert.Equal("Declaration reference missing", resumed.StatusHistory[^2].Note);
    }

    [Fact]
    public void FailedDelivery_RequiresReason_AndAllowsAnotherAttempt()
    {
        var shipment = CreateShipment()
            .TransitionTo(ShipmentStatus.Collected, DateTime.Now)
            .TransitionTo(ShipmentStatus.AtOriginDepot, DateTime.Now)
            .TransitionTo(ShipmentStatus.InTransit, DateTime.Now)
            .TransitionTo(ShipmentStatus.AtDestinationDepot, DateTime.Now)
            .TransitionTo(ShipmentStatus.OutForDelivery, DateTime.Now);

        var failed = shipment.TransitionTo(ShipmentStatus.FailedDelivery, DateTime.Now, "Customer unavailable");
        var retry = failed.TransitionTo(ShipmentStatus.OutForDelivery, DateTime.Now, "Rebooked delivery slot");

        Assert.Equal(ShipmentStatus.OutForDelivery, retry.Status);
        Assert.Equal("Customer unavailable", retry.StatusHistory[^2].Note);
    }

    private static Shipment CreateShipment() => Shipment.Book(
        "FC-LIFECYCLE-001", "Meridian Components", "Coventry, UK", "Lyon, FR", DateTime.Today,
        new ShipmentAddress("Dispatch", "1 Coventry Road", null, "Coventry", null, "CV1 1AA", "GB"),
        new ShipmentAddress("Goods In", "4 Rue de Lyon", null, "Lyon", null, "69001", "FR"),
        new ShipmentPackage("Euro pallet", 36, 2, "Machine parts", 900m));
}
