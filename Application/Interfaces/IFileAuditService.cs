using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces
{
    public interface IFileAuditService
    {
        Task LogActionAsync(int companyId, int? fileId, string actionType, string details, string performedBy);
    }
}
