using Application.Interfaces;
using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services
{
    public class FileAuditService: IFileAuditService
    {
        private readonly IApplicationDbContext _context;

        public FileAuditService(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task LogActionAsync(int companyId, int? fileId, string actionType, string details, string performedBy)
        {
            var auditEntry = new FileLog
            {
                Company_Id = companyId,
                File_Id = fileId,
                Action_Type = actionType.ToUpper(),
                Details = details,
                Performed_By = performedBy,
                Performed_Date = DateTime.UtcNow
            };

            _context.FileLogs.Add(auditEntry);
            await _context.SaveChangesAsync(default);
        }
    }
}
