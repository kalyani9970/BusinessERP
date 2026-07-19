using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.DownloadFile
{
    public class DownloadFileQueryHandler: IRequestHandler<DownloadFileQuery, DownloadFileFileResponse>
    {
        private readonly IApplicationDbContext _context;
        private readonly IStorageService _storageService;
        private readonly IFileAuditService _auditService;

        public DownloadFileQueryHandler(IApplicationDbContext context, IStorageService storageService, IFileAuditService auditService)
        {
            _context = context;
            _storageService = storageService;
            _auditService = auditService;
        }

        public async Task<DownloadFileFileResponse> Handle(DownloadFileQuery request, CancellationToken cancellationToken)
        {
            // Find the record and enforce company ownership security boundaries
            var fileMetadata = await _context.Files
                .FirstOrDefaultAsync(f => f.Id == request.Id && f.Company_Id == request.Company_Id && f.Status == "Active", cancellationToken);

            if (fileMetadata == null)
            {
                throw new KeyNotFoundException("File not found or you do not have permission to access it.");
            }

            // Stream the bytes from Local, AWS, or Azure dynamically
            Stream fileStream = await _storageService.DownloadFileAsync(fileMetadata.Path, fileMetadata.Storage_Type);

            await _auditService.LogActionAsync(
                companyId: request.Company_Id,
                fileId: fileMetadata.Id,
                actionType: "DOWNLOAD",
                details: $"File '{fileMetadata.File_Name}' was successfully downloaded by {fileMetadata.Created_By}.",
                performedBy: "SystemUser"
            );

            return new DownloadFileFileResponse(fileStream, fileMetadata.File_Name, fileMetadata.Mime_Type);
        }
    }
}
