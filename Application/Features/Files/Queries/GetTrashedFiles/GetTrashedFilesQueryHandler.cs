using Application.Common;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.GetTrashedFiles
{
    public class GetTrashedFilesQueryHandler : IRequestHandler<GetTrashedFilesQuery, PagedResult<TrashedFileDto>>
    {
        private readonly IApplicationDbContext _context;

        public GetTrashedFilesQueryHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<TrashedFileDto>> Handle(
            GetTrashedFilesQuery request,
            CancellationToken cancellationToken)
        {
            // Defensive clamp — controller already validates, but handlers must be self-contained
            int pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
            int pageSize = Math.Clamp(request.PageSize, 1, 100);

            // Base: files marked Deleted for this company that have a DeleteFiles tracker row
            var query = _context.Files
                .Where(f => f.Company_Id == request.Company_Id && f.Status == "Deleted")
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
                    (x, folder) => new { x.File, x.Trash, Folder = folder }
                );

            // --- Dynamic filters ---

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.ToLower();
                query = query.Where(x =>
                    x.File.File_Name.ToLower().Contains(term) ||
                    x.File.Original_Name.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(request.Extension))
            {
                var ext = request.Extension.StartsWith('.') ? request.Extension : "." + request.Extension;
                query = query.Where(x => x.File.Extension == ext);
            }

            if (!string.IsNullOrWhiteSpace(request.Deleted_By))
            {
                query = query.Where(x => x.File.Updated_By == request.Deleted_By);
            }

            if (request.FromDate.HasValue)
            {
                query = query.Where(x => x.File.Updated_Date >= request.FromDate.Value);
            }

            if (request.ToDate.HasValue)
            {
                // End-of-day boundary so "ToDate = today" includes everything deleted today
                var endOfDay = request.ToDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(x => x.File.Updated_Date <= endOfDay);
            }

            if (request.Folder_Id.HasValue)
            {
                query = query.Where(x => x.File.Folder_Id == request.Folder_Id.Value);
            }

            // COUNT before paging — single extra roundtrip that keeps paging metadata accurate
            int totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(x => x.File.Updated_Date)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new TrashedFileDto(
                    x.File.Id,
                    x.File.Folder_Id,
                    x.Folder != null ? x.Folder.Folder_Name : null,
                    x.File.File_Name,
                    x.File.Original_Name,
                    x.File.Extension,
                    x.File.Mime_Type,
                    x.File.File_Size,
                    x.File.Storage_Type,
                    x.File.Updated_By ?? x.Trash.Created_By,   // Deleted_By
                    x.File.Updated_Date,                         // Deleted_Date
                    x.File.Created_By,
                    x.File.Created_Date
                ))
                .ToListAsync(cancellationToken);

            return new PagedResult<TrashedFileDto>(items, totalCount, pageNumber, pageSize);
        }
    }
}
