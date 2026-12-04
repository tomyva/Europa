using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FreightCore.Desktop.Learning;

/// <summary>Manual counterpart to ToolkitCounterViewModel; intentionally explicit for learning.</summary>
public sealed class ManualCounterViewModel : INotifyPropertyChanged
{
    private int _count;

    public int Count
    {
        get => _count;
        private set
        {
            if (_count == value)
                return;

            _count = value;
            OnPropertyChanged();
        }
    }

    public ManualRelayCommand IncrementCommand { get; }

    public ManualCounterViewModel()
    {
        IncrementCommand = new ManualRelayCommand(_ => Count++);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
