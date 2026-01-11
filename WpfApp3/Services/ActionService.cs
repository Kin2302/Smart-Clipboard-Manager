using System.Diagnostics;
using WpfApp3.Models;
using WpfApp3.Services.Interfaces; // Thêm using

namespace WpfApp3.Services
{
    // "ActionService" cam kết thực thi "IActionService"
    public class ActionService : IActionService
    {
        public void  ExecuteAction(ClipboardItem item)
        {
            if (item == null) return;

            try
            {
                string target = item.Content;

                if (item.Type == ItemType.Email)
                {
                    target = "mailto:" + target;
                }
                else if (item.Type == ItemType.Url)
                {
                    // Nếu URL không có protocol (http/https), tự động thêm https://
                    if (!target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                        !target.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                        !target.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase))
                    {
                        target = "https://" + target;
                    }
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = target,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Error performing action: " + ex.Message);
            }
        }
    }
}