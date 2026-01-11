using System.Threading.Tasks;
using WpfApp3.Models; 

namespace WpfApp3.Services.Interfaces
{
    public interface IUrlSafetyService
    {
        Task<SafetyStatus> CheckUrlAsync(ClipboardItem item);
        


    }
}