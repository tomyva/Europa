using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FreightCore.Desktop.Controls;

/// <summary>Attaches shipment actions to existing WPF controls without coupling the view model to controls.</summary>
public static class ShipmentInteractionAssist
{
    public static readonly DependencyProperty OpenEditorCommandProperty = DependencyProperty.RegisterAttached(
        "OpenEditorCommand", typeof(ICommand), typeof(ShipmentInteractionAssist),
        new PropertyMetadata(null, OnOpenEditorCommandChanged));

    public static readonly DependencyProperty SubmitCommandProperty = DependencyProperty.RegisterAttached(
        "SubmitCommand", typeof(ICommand), typeof(ShipmentInteractionAssist),
        new PropertyMetadata(null, OnSubmitCommandChanged));

    public static void SetOpenEditorCommand(DependencyObject element, ICommand? value) => element.SetValue(OpenEditorCommandProperty, value);
    public static ICommand? GetOpenEditorCommand(DependencyObject element) => (ICommand?)element.GetValue(OpenEditorCommandProperty);
    public static void SetSubmitCommand(DependencyObject element, ICommand? value) => element.SetValue(SubmitCommandProperty, value);
    public static ICommand? GetSubmitCommand(DependencyObject element) => (ICommand?)element.GetValue(SubmitCommandProperty);

    private static void OnOpenEditorCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DataGrid grid)
            return;
        grid.MouseDoubleClick -= OnGridMouseDoubleClick;
        if (e.NewValue is ICommand)
            grid.MouseDoubleClick += OnGridMouseDoubleClick;
    }

    private static void OnSubmitCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox textBox)
            return;
        textBox.PreviewKeyDown -= OnTextBoxPreviewKeyDown;
        if (e.NewValue is ICommand)
            textBox.PreviewKeyDown += OnTextBoxPreviewKeyDown;
    }

    // MouseDoubleClick bubbles from a row/cell through the DataGrid to this handler.
    private static void OnGridMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is DataGrid grid && GetOpenEditorCommand(grid) is { } command)
        {
            var item = grid.SelectedItem;
            if (command.CanExecute(item))
                command.Execute(item);
        }
    }

    // PreviewKeyDown tunnels from the root of the view to the focused TextBox.
    private static void OnTextBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox textBox || GetSubmitCommand(textBox) is not { } command)
            return;

        if (command.CanExecute(null))
        {
            command.Execute(null);
            e.Handled = true;
        }
    }
}
