using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.GetTrashedFileDetails
{
    public class GetTrashedFileDetailsQueryHandler : IRequestHandler<GetTrashedFileDetailsQuery, TrashedFileDetailDto>
    {
        private readonly IApplicationDbContext _context;

        public GetTrashedFileDetailsQueryHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<TrashedFileDetailDto> Handle(
            GetTrashedFileDetailsQuery request,
            CancellationToken cancellationToken)
        {
            var result = await _context.Files
                .Where(f => f.Id == request.File_Id
                         && f.Company_Id == request.Company_Id
                         && f.Status == "Deleted")
                .Join(
                    _context.DeleteFiles,
                    f => f.Id,
                    d => d.File_Id,
                    (f, d) => new { File = f, Trash = d }
                )
                .GroupJoin(
                    _context.Folders,
                    fd => fd.File.Folder_Id,
                    folder => folder.Id,
                    (fd, folders) => new { fd.File, fd.Trash, Folders = folders }
                )
                .SelectMany(
                    x => x.Folders.DefaultIfEmpty(),
                    (x, folder) => new TrashedFileDetailDto(
                        x.File.Id,
                        x.File.Folder_Id,
                        folder != null ? folder.Folder_Name : null,
                        x.File.File_Name,
                        x.File.Original_Name,
                        x.File.Extension,
                        x.File.Mime_Type,
                        x.File.File_Size,
                        x.File.Storage_Type,
                        x.File.Path,
                        x.File.Updated_By ?? x.Trash.Created_By,
                        x.File.Updated_Date,
                        x.File.Created_By,
                        x.File.Created_Date,
                        x.File.Company_Id,
                        x.Trash.Id,
                        x.Trash.Created_Date
                    )
                )
                .FirstOrDefaultAsync(cancellationToken);

            if (result is null)
                throw new KeyNotFoundException(
                    $"Trashed file with ID {request.File_Id} was not found or is not accessible.");

            return result;
        }
    }
}
