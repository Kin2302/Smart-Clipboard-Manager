using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using WpfApp3.Models;
using WpfApp3.Services.Interfaces; // Thêm using
using System.Configuration; // <-- THÊM DÒNG NÀY
namespace WpfApp3.Services
{
    public class OcrService : IOcrService
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        private readonly string _apiKey = ConfigurationManager.AppSettings["OcrApiKey"]; // Key của bạn

        public async Task<string> GetOcrTextAsync(ClipboardItem item)
        {
            if (item == null || item.Type != ItemType.Image || item.ImageContent == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(item.OcrText) && !item.OcrText.StartsWith("Đang"))
            {
                return item.OcrText;
            }

            if (item.OcrText == "Đang phân tích ảnh...")
            {
                return item.OcrText;
            }

            item.OcrText = "Đang phân tích ảnh...";
            string finalResult;

            try
            {
                byte[] imageBytes;
                using (var ms = new MemoryStream())
                {
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(item.ImageContent));
                    encoder.Save(ms);
                    imageBytes = ms.ToArray();
                }

                var form = new MultipartFormDataContent();
                form.Add(new StringContent(_apiKey), "apikey");
                form.Add(new StringContent("2"), "OCREngine");
                form.Add(new StringContent("true"), "isOverlayRequired");
                form.Add(new ByteArrayContent(imageBytes), "file", "clipboard_image.png");

                var response = await _httpClient.PostAsync("https://api.ocr.space/parse/image", form);
                response.EnsureSuccessStatusCode();
                var jsonResponse = await response.Content.ReadAsStringAsync();

                using (JsonDocument document = JsonDocument.Parse(jsonResponse))
                {
                    if (document.RootElement.TryGetProperty("IsErroredOnProcessing", out JsonElement isErrored) && isErrored.GetBoolean())
                    {
                        string errorMessage = document.RootElement.TryGetProperty("ErrorMessage", out JsonElement err)
                                            ? err.GetString() : "Lỗi không xác định";
                        finalResult = $"Lỗi OCR: {errorMessage}";
                    }
                    else if (document.RootElement.TryGetProperty("ParsedResults", out JsonElement parsedResults) && parsedResults.GetArrayLength() > 0)
                    {
                        finalResult = parsedResults[0].GetProperty("ParsedText").GetString()?.Trim();
                        if (string.IsNullOrEmpty(finalResult))
                        {
                            finalResult = "[Không tìm thấy văn bản]";
                        }
                    }
                    else
                    {
                        finalResult = "[Lỗi: Không tìm thấy ParsedResults]";
                    }
                }
            }
            catch (Exception ex)
            {
                finalResult = $"Lỗi hệ thống: {ex.Message}";
            }

            item.OcrText = finalResult;
            return finalResult;
        }
    }
}