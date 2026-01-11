using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using WpfApp3.Models;
using WpfApp3.Services.Interfaces; // Thêm using

namespace WpfApp3.Services
{
    public class PersistenceService : IPersistenceService
    {
        private const string SAVE_FILE_NAME = "clipboard_history.json";
        private readonly string _saveFilePath;

        public PersistenceService()
        {
            try
            {
                string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string appFolder = Path.Combine(appDataPath, "MyClipboardManager");
                Directory.CreateDirectory(appFolder);
                _saveFilePath = Path.Combine(appFolder, SAVE_FILE_NAME);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to create save directory: {ex.Message}");
                _saveFilePath = string.Empty;
            }
        }

        public ObservableCollection<ClipboardItem> LoadHistory()
        {
            if (string.IsNullOrEmpty(_saveFilePath) || !File.Exists(_saveFilePath))
            {
                return new ObservableCollection<ClipboardItem>();
            }

            try
            {
                string json = File.ReadAllText(_saveFilePath);
                var list = JsonSerializer.Deserialize<List<ClipboardItem>>(json);

                if (list != null)
                {
                    return new ObservableCollection<ClipboardItem>(list);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to load history: {ex.Message}");
            }
            return new ObservableCollection<ClipboardItem>();
        }

        public void SaveHistory(ObservableCollection<ClipboardItem> history)
        {
            if (string.IsNullOrEmpty(_saveFilePath) || history == null)
            {
                return;
            }

            try
            {
                string json = JsonSerializer.Serialize(history);
                File.WriteAllText(_saveFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to save history: {ex.Message}");
            }
        }
    }
}