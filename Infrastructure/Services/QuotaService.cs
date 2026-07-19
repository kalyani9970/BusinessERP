using Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services
{
    public class QuotaService: IQuotaService
    {
        private readonly IApplicationDbContext _context;
        // Setting an enterprise limit baseline of 10 GB per tenant profile
        private const long MaxCompanyQuotaBytes = 10L * 1024 * 1024 * 1024;

        public QuotaService(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> HasAvailableSpaceAsync(int companyId, long incomingFileSizeInBytes)
        {
            // Summarize the absolute file size usage across active assets
            long totalUsedBytes = await _context.Files
                .Where(f => f.Company_Id == companyId && f.Status == "Active")
                .SumAsync(f => f.File_Size);

            return (totalUsedBytes + incomingFileSizeInBytes) <= MaxCompanyQuotaBytes;
        }
    }
}
