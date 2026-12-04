using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FreightCore.Desktop.Learning;

/// <summary>Equivalent counter using CommunityToolkit.Mvvm source generators.</summary>
public partial class ToolkitCounterViewModel : ObservableObject
{
    [ObservableProperty]
    private int count;

    [RelayCommand]
    private void Increment() => Count++;
}
