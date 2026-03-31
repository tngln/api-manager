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
            var normalizedValue = value ?? string.Empty;
            if (_name == normalizedValue)
            {
                return;
            }

            _name = normalizedValue;
            OnPropertyChanged();
        }
    }

    public string ApiKey
    {
        get => _apiKey;
        set
        {
            var normalizedValue = value ?? string.Empty;
            if (_apiKey == normalizedValue)
            {
                return;
            }

            _apiKey = normalizedValue;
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
            var normalizedValue = value ?? string.Empty;
            if (_notes == normalizedValue)
            {
                return;
            }

            _notes = normalizedValue;
            OnPropertyChanged();
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
