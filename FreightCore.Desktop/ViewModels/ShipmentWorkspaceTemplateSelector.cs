using System.Windows;
using System.Windows.Controls;

namespace FreightCore.Desktop.ViewModels;

/// <summary>Selects the board or editor view for a shipment workspace tab.</summary>
public sealed class ShipmentWorkspaceTemplateSelector : DataTemplateSelector
{
    public DataTemplate? BoardTemplate { get; set; }
    public DataTemplate? EditorTemplate { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container) =>
        item is ShipmentEditorViewModel ? EditorTemplate : BoardTemplate;
}
