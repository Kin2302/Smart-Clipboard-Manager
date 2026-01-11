using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

using WpfApp3.Models;

namespace WpfApp3.Services.Interfaces
{
    public interface IPersistenceService
    {
        ObservableCollection<ClipboardItem> LoadHistory();
        void SaveHistory(ObservableCollection<ClipboardItem> history);
    }
}
