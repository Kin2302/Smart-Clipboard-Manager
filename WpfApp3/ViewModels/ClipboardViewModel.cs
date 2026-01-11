using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using WpfApp3.Models;
using WpfApp3.Services.Interfaces; // Quan trọng: Dùng Interface

namespace WpfApp3.ViewModels
{
    public class ClipboardViewModel : INotifyPropertyChanged
    {
        // THAY ĐỔI: Chỉ phụ thuộc vào Interface
        private readonly IPersistenceService _persistenceService;
        private readonly IOcrService _ocrService;
        private readonly IActionService _actionService;
        private readonly IUrlSafetyService _urlSafetyService;

        public event PropertyChangedEventHandler? PropertyChanged;

        private ObservableCollection<ClipboardItem> _clipboardHistory;
        public ObservableCollection<ClipboardItem> ClipboardHistory
        {
            get { return _clipboardHistory; }
            set { _clipboardHistory = value; OnPropertyChanged(); ApplyFilter(); }
        }

        private ObservableCollection<ClipboardItem> _filteredClipboardHistory;
        public ObservableCollection<ClipboardItem> FilteredClipboardHistory
        {
            get { return _filteredClipboardHistory; }
            set { _filteredClipboardHistory = value; OnPropertyChanged(); }
        }

        private string _searchText;
        public string SearchText
        {
            get { return _searchText; }
            set
            {
                _searchText = value;
                OnPropertyChanged();
                ApplyFilter();
            }
        }

        private bool _isUpdatingFromApp = false;
        private string _lastSetContent = null;
        private DateTime _lastSetTime = DateTime.MinValue;

        // THAY ĐỔI: Constructor nhận vào Interface
        public ClipboardViewModel(
            IPersistenceService persistenceService,
            IOcrService ocrService,
            IActionService actionService,
            IUrlSafetyService urlSafetyService)
        {
            _persistenceService = persistenceService;
            _ocrService = ocrService;
            _actionService = actionService;

            ClipboardHistory = new ObservableCollection<ClipboardItem>();
            FilteredClipboardHistory = new ObservableCollection<ClipboardItem>();
            _urlSafetyService = urlSafetyService;
        }

        public void LoadHistory()
        {
            ClipboardHistory = _persistenceService.LoadHistory();
            HandleClipboardUpdate(); // Kiểm tra clipboard khi vừa tải
        }

        public void SaveHistory()
        {
            _persistenceService.SaveHistory(ClipboardHistory);
        }

        public void HandleClipboardUpdate()
        {
            if (_isUpdatingFromApp) return;

            // Kiểm tra nếu nội dung vừa được set từ app trong vòng 500ms
            if ((DateTime.Now - _lastSetTime).TotalMilliseconds < 500)
            {
                return;
            }

            try
            {
                if (Clipboard.ContainsText())
                {
                    var text = Clipboard.GetText();

                    // Kiểm tra nếu text này vừa được set từ app
                    if (text == _lastSetContent && (DateTime.Now - _lastSetTime).TotalMilliseconds < 1000)
                    {
                        return;
                    }

                    AddToHistory(text);
                }
                else if (Clipboard.ContainsImage())
                {
                    var img = Clipboard.GetImage();
                    if (img != null)
                    {
                        AddToHistory(img);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading clipboard: {ex.Message}");
            }
        }

        public void SetClipboardFromItem(ClipboardItem item)
        {
            if (item == null || item.Type == ItemType.Image) return;

            try
            {
                _isUpdatingFromApp = true;
                _lastSetContent = item.Content;
                _lastSetTime = DateTime.Now;
                Clipboard.SetText(item.Content);

                // Giữ flag trong một khoảng thời gian để chắc chắn event được bỏ qua
                Task.Delay(500).ContinueWith(_ => _isUpdatingFromApp = false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error setting clipboard: {ex.Message}");
                _isUpdatingFromApp = false;
            }
        }

        public void HandleActionClick(ClipboardItem item)
        {
            _actionService.ExecuteAction(item);
        }

        public void HandleCopyImageClick(ClipboardItem item)
        {
            if (item?.ImageContent == null) return;

            try
            {
                _isUpdatingFromApp = true;
                _lastSetTime = DateTime.Now;
                Clipboard.SetImage(item.ImageContent);

                // Giữ flag trong một khoảng thời gian
                Task.Delay(500).ContinueWith(_ => _isUpdatingFromApp = false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error copying image: {ex.Message}");
                _isUpdatingFromApp = false;
            }
        }

        public void DeleteItem(ClipboardItem item)
        {
            if (item == null) return;

            ClipboardHistory.Remove(item);
            ApplyFilter();
        }

        public void ClearAllHistory()
        {
            ClipboardHistory.Clear();
            ApplyFilter();
        }

        public void TogglePin(ClipboardItem item)
        {
            if (item == null) return;

            item.IsPinned = !item.IsPinned;
            ApplyFilter();
        }

        public async Task<string> HandleSmartCopyClick(ClipboardItem item)
        {
            if (item == null || item.Type != ItemType.Image) return null;

            bool isOcrDone = !string.IsNullOrEmpty(item.OcrText)
       && !item.OcrText.StartsWith("Đang")
      && !item.OcrText.StartsWith("Lỗi");

            if (isOcrDone)
            {
                SetClipboardFromOcrText(item.OcrText);
                return "Đã copy text OCR.";
            }

            string ocrResult = await _ocrService.GetOcrTextAsync(item);

            if (!string.IsNullOrEmpty(ocrResult) && !ocrResult.StartsWith("Lỗi"))
            {
                SetClipboardFromOcrText(ocrResult);
                return "Đã OCR và copy text.";
            }
            return ocrResult;
        }

        private void SetClipboardFromOcrText(string text)
        {
            try
            {
                _isUpdatingFromApp = true;
                _lastSetContent = text;
                _lastSetTime = DateTime.Now;
                Clipboard.SetText(text);

                // Giữ flag trong một khoảng thời gian
                Task.Delay(500).ContinueWith(_ => _isUpdatingFromApp = false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error copying OCR text: {ex.Message}");
                _isUpdatingFromApp = false;
            }
        }

        private void AddToHistory(string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            string cleanedText = CleanUpText(text);

            // Kiểm tra trùng lặp với item đầu tiên (không phải ghim)
            var firstUnpinnedItem = ClipboardHistory.FirstOrDefault(x => !x.IsPinned);
            if (firstUnpinnedItem != null && firstUnpinnedItem.Content == cleanedText)
            {
                return;
            }

            var newItem = new ClipboardItem
            {
                Content = cleanedText,
                Type = DetectContentType(cleanedText)
            };

            if (newItem.Type == ItemType.Url)
            {
                _ = CheckUrlSafetyAndUpdateItem(newItem);
            }

            // Chèn sau các item đã ghim
            int insertIndex = ClipboardHistory.Count(x => x.IsPinned);
            ClipboardHistory.Insert(insertIndex, newItem);

            TrimHistory();
            ApplyFilter();
        }

        private void AddToHistory(BitmapSource image)
        {
            if (image == null) return;

            var newItem = new ClipboardItem
            {
                Content = "[Image data]",
                ImageContent = image,
                Type = ItemType.Image
            };

            // Chèn sau các item đã ghim
            int insertIndex = ClipboardHistory.Count(x => x.IsPinned);
            ClipboardHistory.Insert(insertIndex, newItem);

            TrimHistory();
            ApplyFilter();
        }

        private void TrimHistory()
        {
            // Không xóa các item đã ghim
            var unpinnedItems = ClipboardHistory.Where(x => !x.IsPinned).ToList();
            while (unpinnedItems.Count > 50)
            {
                var itemToRemove = unpinnedItems[unpinnedItems.Count - 1];
                ClipboardHistory.Remove(itemToRemove);
                unpinnedItems.RemoveAt(unpinnedItems.Count - 1);
            }
        }

        private void ApplyFilter()
        {
            IEnumerable<ClipboardItem> items;

            if (string.IsNullOrWhiteSpace(SearchText))
            {
                items = ClipboardHistory;
            }
            else
            {
                var searchLower = SearchText.ToLower();
                items = ClipboardHistory.Where(item =>
                 {
                     // Tìm trong Content
                     if (item.Content != null && item.Content.ToLower().Contains(searchLower))
                         return true;

                     // Tìm trong OcrText
                     if (item.OcrText != null && item.OcrText.ToLower().Contains(searchLower))
                         return true;

                     // Tìm theo Type
                     if (item.Type.ToString().ToLower().Contains(searchLower))
                         return true;

                     return false;
                 });
            }

            // Sắp xếp: items đã ghim lên đầu
            var sorted = items.OrderByDescending(x => x.IsPinned).ToList();
            FilteredClipboardHistory = new ObservableCollection<ClipboardItem>(sorted);
        }

        private ItemType DetectContentType(string text)
        {
            text = text.Trim();
            if (string.IsNullOrEmpty(text))
            {
                return ItemType.Text;
            }

            // 1. Ưu tiên kiểm tra Email trước
            var emailRegex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
            if (emailRegex.IsMatch(text))
            {
                return ItemType.Email;
            }

            // 2. Kiểm tra URL đầy đủ
            if (Uri.TryCreate(text, UriKind.Absolute, out Uri uriResult)
            && (uriResult.Scheme == Uri.UriSchemeHttp
              || uriResult.Scheme == Uri.UriSchemeHttps
             || uriResult.Scheme == Uri.UriSchemeFtp))
            {
                return ItemType.Url;
            }

            // 3. Kiểm tra các chuỗi "giống" URL
            var simpleUrlRegex = new Regex(@"^(?!.*@)(www\.)?[-a-zA-Z0-9@:%._\+~#=]{1,256}\.[a-zA-Z]{2,}\b([-a-zA-Z0-9()@:%_\+.~#?&//=]*)");
            if (simpleUrlRegex.IsMatch(text))
            {
                return ItemType.Url;
            }

            // 4. Mặc định là Text
            return ItemType.Text;
        }

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private async Task CheckUrlSafetyAndUpdateItem(ClipboardItem item)
        {
            if (item == null || item.Type != ItemType.Url) return;

            // Gán trạng thái Checking (UI sẽ cập nhật)
            item.UrlSafetyStatus = SafetyStatus.Checking;
            try
            {
                // Gọi service và chờ kết quả
                SafetyStatus result = await _urlSafetyService.CheckUrlAsync(item);
                // Service đã tự cập nhật item, nhưng chúng ta có thể gán lại cho chắc
                item.UrlSafetyStatus = result;
            }
            catch (Exception ex)
            {
                // Xử lý lỗi nếu service ném ra exception
                Console.WriteLine($"Error checking URL safety: {ex.Message}");
                item.UrlSafetyStatus = SafetyStatus.Error;
            }
        }

        private string CleanUpText(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            string cleanedText = text;

            // 1. Xử lý các dấu chấm bị thay thế (TRƯỚC khi xóa khoảng trắng)
            // Biến "www [.] facebook [.] com" -> "www . facebook . com"
            cleanedText = cleanedText.Replace("[.]", ".");

            // Biến "www (.) facebook (.) com" -> "www . facebook . com"
            cleanedText = cleanedText.Replace("(.)", ".");

            // Biến "www [dot] facebook" -> "www . facebook"
            cleanedText = cleanedText.Replace("[dot]", ".", StringComparison.OrdinalIgnoreCase);
            cleanedText = cleanedText.Replace("(dot)", ".", StringComparison.OrdinalIgnoreCase);

            // Biến "www dot facebook" -> "www . facebook"
            cleanedText = cleanedText.Replace(" dot ", ".", StringComparison.OrdinalIgnoreCase);


            // 2. Xóa tất cả các khoảng trắng còn lại
            // Biến "www . facebook . com" -> "www.facebook.com"
            cleanedText = Regex.Replace(cleanedText, @"\s+", "");

            return cleanedText;
        }
    }
}