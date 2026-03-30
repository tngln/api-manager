using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace APIMgr.Models;

public sealed class ApiEntry : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private string _apiKey = string.Empty;
    private DateTime? _expiryDate;
    private string _notes = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Name
    {
        get => _name;
        set
        {
            if (_name == value)
            {
                return;
            }

            _name = value;
            OnPropertyChanged();
        }
    }

    public string ApiKey
    {
        get => _apiKey;
        set
        {
            if (_apiKey == value)
            {
                return;
            }

            _apiKey = value;
            OnPropertyChanged();
        }
    }

    public DateTime? ExpiryDate
    {
        get => _expiryDate;
        set
        {
            if (_expiryDate == value)
            {
                return;
            }

            _expiryDate = value;
            OnPropertyChanged();
        }
    }

    public string Notes
    {
        get => _notes;
        set
        {
            if (_notes == value)
            {
                return;
            }

            _notes = value;
            OnPropertyChanged();
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
