using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.GetFilePreview
{
    public class GetFilePreviewQueryHandler: IRequestHandler<GetFilePreviewQuery, PreviewStreamResult>
    {
        private readonly IApplicationDbContext _context;
        private readonly Func<string, IStorageService> _storageResolver;

        public GetFilePreviewQueryHandler(IApplicationDbContext context, Func<string, IStorageService> storageResolver)
        {
            _context = context;
            _storageResolver = storageResolver;
        }

        public async Task<PreviewStreamResult> Handle(GetFilePreviewQuery request, CancellationToken cancellationToken)
        {
            // 1. Locate the file metadata entry
            var file = await _context.Files
                .FirstOrDefaultAsync(f => f.Id == request.File_Id && f.Company_Id == request.Company_Id && f.Status == "Active", cancellationToken);

            if (file == null)
            {
                throw new KeyNotFoundException("The requested file asset does not exist or access is restricted.");
            }

            // 2. Dynamically resolve the correct storage driver (LOCAL vs AWS) based on the file metadata record
            var storageDriver = _storageResolver(file.Storage_Type ?? "LOCAL");

            // 3. Extract the underlying binary data stream from the cloud or local array
            Stream activeStream;
            try
            {
                // Passing companyId as a string to match your verified IStorageService.DownloadFileAsync contract signature
                activeStream = await storageDriver.DownloadFileAsync(file.Path, request.Company_Id.ToString());
            }
            catch (Exception ex)
            {
                throw new FileNotFoundException("Could not retrieve physical byte stream from target storage node.", ex);
            }

            return new PreviewStreamResult
            {
                FileStream = activeStream,
                MimeType = file.Mime_Type,
                FileName = file.File_Name
            };
        }
    }
}
