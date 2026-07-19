using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.GetFolders
{
    public class GetFoldersQueryHandler: IRequestHandler<GetFoldersQuery, List<FolderDto>>
    {
        private readonly IApplicationDbContext _context;

        public GetFoldersQueryHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<FolderDto>> Handle(GetFoldersQuery request, CancellationToken cancellationToken)
        {
            return await _context.Folders
                .Where(f => f.Company_Id == request.Company_Id
                            && f.Parent_Folder_Id == request.Parent_Folder_Id
                            && f.Status == "Active")
                .OrderBy(f => f.Folder_Name)
                .Select(f => new FolderDto(f.Id, f.Folder_Name, f.Parent_Folder_Id))
                .ToListAsync(cancellationToken);
        }
    }
}
