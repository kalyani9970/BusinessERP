using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.MoveFolder
{
    public class MoveFolderCommandHandler: IRequestHandler<MoveFolderCommand, bool>
    {
        private readonly IApplicationDbContext _context;
        public MoveFolderCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<bool> Handle(MoveFolderCommand request, CancellationToken cancellationToken)
        {
            // 1. Fetch the target folder to move
            var targetFolder = await _context.Folders
                .FirstOrDefaultAsync(f => f.Id == request.Folder_Id
                            && f.Company_Id == request.Company_Id
                            && f.Status == "Active", cancellationToken);

            if (targetFolder == null)
            {
                throw new KeyNotFoundException("Target folder not found.");
            }

            // 2. Simple Guard: Can't move a folder into itself
            if (request.Folder_Id == request.New_Parent_Folder_Id)
            {
                throw new InvalidOperationException("You cannot move a folder inside itself.");
            }

            // 3. Cyclic Dependency Guard: Can't move into its own nested subfolders
            if (request.New_Parent_Folder_Id.HasValue)
            {
                // Verify the destination folder actually exists and belongs to the same tenant
                var destinationExists = await _context.Folders
                    .AnyAsync(f => f.Id == request.New_Parent_Folder_Id.Value
                                && f.Company_Id == request.Company_Id
                                && f.Status == "Active", cancellationToken);

                if (!destinationExists)
                {
                    throw new KeyNotFoundException("Destination folder not found.");
                }

                // Crawl upward from the destination choice to see if it ever hits the targetFolder ID
                int? currentCheckId = request.New_Parent_Folder_Id;

                // Pull active folder map to avoid iterative DB roundtrips during traversal
                var folderLookup = await _context.Folders
                    .Where(f => f.Company_Id == request.Company_Id && f.Status == "Active")
                    .Select(f => new { f.Id, f.Parent_Folder_Id })
                    .ToDictionaryAsync(f => f.Id, cancellationToken);

                while (currentCheckId.HasValue)
                {
                    if (currentCheckId.Value == request.Folder_Id)
                    {
                        throw new InvalidOperationException("Cyclic target error: You cannot move a parent folder inside one of its own subfolders.");
                    }

                    // Move up one level in the tree branch
                    if (folderLookup.TryGetValue(currentCheckId.Value, out var parentFolder))
                    {
                        currentCheckId = parentFolder.Parent_Folder_Id;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            // 4. Update parent structural routing linkage
            targetFolder.Parent_Folder_Id = request.New_Parent_Folder_Id;
            targetFolder.Updated_By = request.Updated_By;
            targetFolder.Updated_Date = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
