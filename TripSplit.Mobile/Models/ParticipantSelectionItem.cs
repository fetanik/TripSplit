using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TripSplit.Models;

public class ParticipantSelectionItem : INotifyPropertyChanged
{
    private bool _isSelected;
    private string _shareText = string.Empty;
    private bool _showShare;

    public int ParticipantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            _isSelected = value;
            OnPropertyChanged();
        }
    }

    public string ShareText
    {
        get => _shareText;
        set
        {
            _shareText = value;
            OnPropertyChanged();
        }
    }

    public bool ShowShare
    {
        get => _showShare;
        set
        {
            _showShare = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string propertyName = "") =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
