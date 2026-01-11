using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using WpfApp3.Models;
using WpfApp3.Services;
using WpfApp3.ViewModels;


namespace WpfApp3
{
    public partial class MainWindow : Window
    {
        private readonly ClipboardViewModel _viewModel;
        private readonly ClipboardMonitorService _monitorService;

        public MainWindow(ClipboardViewModel viewModel, ClipboardMonitorService monitorService)
        {
            InitializeComponent();

            _viewModel = viewModel;
            _monitorService = monitorService;

            this.DataContext = _viewModel;

            this.Loaded += OnLoaded;
            this.Closing += OnClosing;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            IntPtr windowHandle = new WindowInteropHelper(this).Handle;
            _monitorService.StartMonitoring(windowHandle);
            _monitorService.OnClipboardUpdate += OnClipboardUpdate;
            _viewModel.LoadHistory();
        }

        private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            _monitorService.OnClipboardUpdate -= OnClipboardUpdate;
            _monitorService.StopMonitoring();
            _viewModel.SaveHistory();
        }

        private void OnClipboardUpdate()
        {
            _viewModel.HandleClipboardUpdate();
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _viewModel.SearchText = SearchTextBox.Text;

            // Hiển thị/ẩn nút Clear
            ClearSearchButton.Visibility = string.IsNullOrEmpty(SearchTextBox.Text)
        ? Visibility.Collapsed
        : Visibility.Visible;
        }

        private void ClearSearchButton_Click(object sender, RoutedEventArgs e)
        {
            SearchTextBox.Clear();
            SearchTextBox.Focus();
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as Button)?.DataContext as ClipboardItem;
            if (item == null) return;

            var result = MessageBox.Show(
                    "Bạn có chắc chắn muốn xóa mục này?",
                    "Xác nhận xóa",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                _viewModel.DeleteItem(item);
            }
        }

        private void ClearAllButton_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.ClipboardHistory.Count == 0)
            {
                MessageBox.Show(
                   "Lịch sử clipboard đã trống!",
                    "Thông báo",
                  MessageBoxButton.OK,
              MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
              $"Bạn có chắc chắn muốn xóa tất cả {_viewModel.ClipboardHistory.Count} mục trong lịch sử?",
                 "Xác nhận xóa tất cả",
         MessageBoxButton.YesNo,
               MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                _viewModel.ClearAllHistory();
                MessageBox.Show(
             "Đã xóa tất cả lịch sử clipboard!",
                "Thành công",
               MessageBoxButton.OK,
                MessageBoxImage.Information);
            }
        }

        private void PinButton_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as Button)?.DataContext as ClipboardItem;
            if (item == null) return;

            _viewModel.TogglePin(item);
        }

        private void ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.AddedItems.Count > 0)
            {
                var selectedItem = e.AddedItems[0] as ClipboardItem;
                _viewModel.SetClipboardFromItem(selectedItem);
            }
        }

        private void ActionButton_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as Button)?.DataContext as ClipboardItem;
            _viewModel.HandleActionClick(item);
        }

        private void CopyImageButton_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as Button)?.DataContext as ClipboardItem;
            _viewModel.HandleCopyImageClick(item);
        }

        private async void SmartCopyButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var item = button?.DataContext as ClipboardItem;
            if (item == null) return;

            try
            {
                button.IsEnabled = false;
                var originalContent = button.Content;

                bool isOcrDone = !string.IsNullOrEmpty(item.OcrText)
                      && !item.OcrText.StartsWith("Đang")
                   && !item.OcrText.StartsWith("Lỗi");

                if (!isOcrDone)
                {
                    button.Content = "Đang xử lý... ⏳";
                }

                string result = await _viewModel.HandleSmartCopyClick(item);
                Debug.WriteLine(result);
 
                button.Content = originalContent;
                button.IsEnabled = true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Lỗi UI SmartCopy: {ex.Message}");
                button.Content = "Copy Text 📝";
                button.IsEnabled = true;
            }
        }
    }
}