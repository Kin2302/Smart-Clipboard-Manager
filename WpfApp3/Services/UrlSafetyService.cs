using VirusTotalNet; // Thư viện chính
using VirusTotalNet.Results; // Chứa các lớp kết quả như UrlReport
using VirusTotalNet.ResponseCodes; // Chứa các mã phản hồi
using System.Threading.Tasks;
using WpfApp3.Models;
using WpfApp3.Services.Interfaces;
using System.Configuration; // <-- THÊM DÒNG NÀY

namespace WpfApp3.Services
{


    public class UrlSafetyService : IUrlSafetyService
    {
        private readonly string _apiKey = ConfigurationManager.AppSettings["VirusTotalApiKey"];
        private readonly VirusTotal _virusTotal; 

        public UrlSafetyService()
        {
            _virusTotal = new VirusTotal(_apiKey);
            _virusTotal.UseTLS = true; 
        }


        public async Task<SafetyStatus> CheckUrlAsync(ClipboardItem item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.Content) || item.Type != ItemType.Url)
            {
                return SafetyStatus.Unknown;
            }

            // Gán trạng thái Checking
            item.UrlSafetyStatus = SafetyStatus.Checking;

            try
            {
                // --- Gọi thư viện VirusTotal ---
                // GetUrlReportAsync nhận URL và tùy chọn quét nếu chưa có (scanIfNeeded = true)
                UrlReport urlReport = await _virusTotal.GetUrlReportAsync(item.Content, true);

                // --- Phân tích kết quả từ thư viện ---
                if (urlReport == null || urlReport.ResponseCode != UrlReportResponseCode.Present)
                {
                    // Có thể là chưa quét xong, đang chờ, hoặc lỗi API
                    // Tạm thời coi là Unknown hoặc Checking
                    item.UrlSafetyStatus = SafetyStatus.Checking; // Hoặc Unknown
                }
                else if (urlReport.Positives > 0) // Số engine phát hiện độc hại/đáng ngờ
                {
                    // Phân loại kỹ hơn nếu cần (VirusTotal không phân biệt rõ Suspicious/Malicious như API v3)
                    // Tạm thời: Nếu có bất kỳ phát hiện nào > 0 thì coi là Malicious
                    item.UrlSafetyStatus = SafetyStatus.Malicious;
                }
                else // Positives == 0
                {
                    item.UrlSafetyStatus = SafetyStatus.Safe;
                }
            }
            // VirusTotal.NET có thể ném Exception riêng, hoặc Exception chung
            catch (Exception ex)
            {
                Console.WriteLine($"Lỗi VirusTotal.NET: {ex.Message}");
                item.UrlSafetyStatus = SafetyStatus.Error;
            }

            return item.UrlSafetyStatus;
        }
    }
}
