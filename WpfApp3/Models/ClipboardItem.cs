using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace WpfApp3.Models
{
    public class ClipboardItem : INotifyPropertyChanged
    {
        private string _content;
        public string Content
        {
            get { return _content; }
            set
            {
                _content = value;
                OnPropertyChanged(); // Thông báo cho UI biết "Content" vừa thay đổi
            }
        }
        private ItemType _type;
        public ItemType Type { 
            get { return _type; }
            set
            {
                _type = value;
                OnPropertyChanged(); 
            }
        }
        private BitmapSource _imageContent;

        public BitmapSource ImageContent { 
            get { return _imageContent; }
            set
            {
                _imageContent = value;
                OnPropertyChanged();
            }
        }

        private string _ocrText;
        public string OcrText
        {
            get { return _ocrText; }
            set
            {
                _ocrText = value;
                OnPropertyChanged(); // Thông báo cho UI cập nhật!
            }
        }


        private SafetyStatus _urlSafetyStatus;
        public SafetyStatus UrlSafetyStatus { 
            get { return _urlSafetyStatus; }
            set
            {
                _urlSafetyStatus = value;
                OnPropertyChanged();
            }
        }

        private bool _isPinned;
        public bool IsPinned
        {
            get { return _isPinned; }
            set
            {
                _isPinned = value;
                OnPropertyChanged();
            }
        }




        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }


    }

    public enum ItemType
    {
        Text,
        Url,
        Email,
        Image,
        FilePath,
        Unknown
    }

    public enum SafetyStatus
    {
        Unknown, 
        Checking, 
        Safe, 
        Suspicious, 
        Malicious, 
        Error
    }
}
