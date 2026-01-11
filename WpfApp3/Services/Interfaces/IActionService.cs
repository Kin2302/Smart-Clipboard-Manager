using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WpfApp3.Models;

namespace WpfApp3.Services.Interfaces
{
    public interface IActionService
    {
        void ExecuteAction(ClipboardItem item);
    }
}
