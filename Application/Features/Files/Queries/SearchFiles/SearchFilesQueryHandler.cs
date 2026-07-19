using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.SearchFiles
{
    public class SearchFilesQueryHandler: IRequestHandler<SearchFilesQuery, List<FileSearchResultDto>>
    {
        private readonly IApplicationDbContext _context;

        public SearchFilesQueryHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<FileSearchResultDto>> Handle(SearchFilesQuery request, CancellationToken cancellationToken)
        {
            // 1. Hard security boundary: Only pull active files belonging to this specific company
            var query = _context.Files
                .Where(f => f.Company_Id == request.Company_Id && f.Status == "Active");

            // 2. Dynamic Filtering based on your spreadsheet criteria
            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                query = query.Where(f => f.File_Name.Contains(request.SearchTerm));
            }

            if (!string.IsNullOrWhiteSpace(request.Extension))
            {
                // Ensures extension checks match smoothly regardless of dot prefixing
                string ext = request.Extension.StartsWith(".") ? request.Extension : "." + request.Extension;
                query = query.Where(f => f.Extension == ext);
            }

            if (!string.IsNullOrWhiteSpace(request.Created_By))
            {
                query = query.Where(f => f.Created_By == request.Created_By);
            }

            if (request.FromDate.HasValue)
            {
                query = query.Where(f => f.Created_Date >= request.FromDate.Value);
            }

            if (request.ToDate.HasValue)
            {
                query = query.Where(f => f.Created_Date <= request.ToDate.Value);
            }

            if (request.Folder_Id.HasValue)
            {
                query = query.Where(f => f.Folder_Id == request.Folder_Id.Value);
            }

            // 3. Project to clean DTOs and execute efficiently against SQL Server
            return await query
                .OrderByDescending(f => f.Created_Date)
                .Select(f => new FileSearchResultDto(
                    f.Id,
                    f.File_Name,
                    f.File_Size,
                    f.Extension,
                    f.Mime_Type,
                    f.Folder_Id,
                    f.Created_By,
                    f.Created_Date
                ))
                .ToListAsync(cancellationToken);
        }
    }
}
