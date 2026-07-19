using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.GetFolderTree
{
    public class GetFolderTreeQueryHandler: IRequestHandler<GetFolderTreeQuery, List<FolderNodeDto>>
    {
        private readonly IApplicationDbContext _context;
        public GetFolderTreeQueryHandler(IApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<List<FolderNodeDto>> Handle(GetFolderTreeQuery request, CancellationToken cancellationToken)
        {
            // 1. Fetch all active folders for the tenant company
            var flatFolders = await _context.Folders
                .Where(f => f.Company_Id == request.Company_Id && f.Status == "Active")
                .Select(f => new FolderNodeDto
                {
                    Id = f.Id,
                    Folder_Name = f.Folder_Name,
                    Parent_Folder_Id = f.Parent_Folder_Id
                })
                .ToListAsync(cancellationToken);

            // 2. Create a lookup directory map for instantaneous parent routing
            var folderMap = flatFolders.ToDictionary(f => f.Id);
            var rootNodes = new List<FolderNodeDto>();

            // 3. Thread the parent-child node relationships together
            foreach (var node in flatFolders)
            {
                if (node.Parent_Folder_Id.HasValue && folderMap.ContainsKey(node.Parent_Folder_Id.Value))
                {
                    // Snag the parent item out of the lookup dictionary and drop this current node into its children list
                    folderMap[node.Parent_Folder_Id.Value].Children.Add(node);
                }
                else
                {
                    // No valid parent means it's a root tier directory node
                    rootNodes.Add(node);
                }
            }
            return rootNodes;
        }
    }
}
