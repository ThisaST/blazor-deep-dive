using System;
using System.Collections.Generic;

namespace BlazorServer.DeepDive.Services
{
    /// <summary>
    /// Application-wide state container demonstrating the State Container pattern.
    /// This service is registered as Scoped, meaning one instance per circuit in Blazor Server.
    /// </summary>
    public class AppState
    {
        private string _userName = "Guest";
        private int _notificationCount = 0;
        private string _theme = "light";
        private readonly List<StateChange> _stateHistory = new();
        
        // Events for state change notifications
        public event Action? OnChange;
        public event Action<string>? OnUserNameChanged;
        public event Action<int>? OnNotificationCountChanged;
        public event Action<string>? OnThemeChanged;
        
        public string UserName
        {
            get => _userName;
            set
            {
                if (_userName != value)
                {
                    var oldValue = _userName;
                    _userName = value;
                    RecordChange("UserName", oldValue, value);
                    OnUserNameChanged?.Invoke(value);
                    NotifyStateChanged();
                }
            }
        }
        
        public int NotificationCount
        {
            get => _notificationCount;
            set
            {
                if (_notificationCount != value)
                {
                    var oldValue = _notificationCount;
                    _notificationCount = value;
                    RecordChange("NotificationCount", oldValue.ToString(), value.ToString());
                    OnNotificationCountChanged?.Invoke(value);
                    NotifyStateChanged();
                }
            }
        }
        
        public string Theme
        {
            get => _theme;
            set
            {
                if (_theme != value)
                {
                    var oldValue = _theme;
                    _theme = value;
                    RecordChange("Theme", oldValue, value);
                    OnThemeChanged?.Invoke(value);
                    NotifyStateChanged();
                }
            }
        }
        
        public IReadOnlyList<StateChange> StateHistory => _stateHistory.AsReadOnly();
        
        public void IncrementNotifications()
        {
            NotificationCount++;
        }
        
        public void ClearNotifications()
        {
            NotificationCount = 0;
        }
        
        public void ResetState()
        {
            UserName = "Guest";
            NotificationCount = 0;
            Theme = "light";
            _stateHistory.Clear();
            RecordChange("ResetState", "All", "Default");
            NotifyStateChanged();
        }
        
        private void RecordChange(string propertyName, string oldValue, string newValue)
        {
            _stateHistory.Add(new StateChange
            {
                Timestamp = DateTime.Now,
                PropertyName = propertyName,
                OldValue = oldValue,
                NewValue = newValue
            });
            
            // Keep only last 50 changes
            if (_stateHistory.Count > 50)
            {
                _stateHistory.RemoveAt(0);
            }
        }
        
        private void NotifyStateChanged()
        {
            OnChange?.Invoke();
        }
    }
    
    public class StateChange
    {
        public DateTime Timestamp { get; set; }
        public string PropertyName { get; set; } = "";
        public string OldValue { get; set; } = "";
        public string NewValue { get; set; } = "";
    }
}

