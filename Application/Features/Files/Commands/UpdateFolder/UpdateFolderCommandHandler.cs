using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.UpdateFolder
{
    public class UpdateFolderCommandHandler: IRequestHandler<UpdateFolderCommand, bool>
    {
        private readonly IApplicationDbContext _context;

        public UpdateFolderCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(UpdateFolderCommand request, CancellationToken cancellationToken)
        {
            // 1. Fetch target folder
            var folder = await _context.Folders
                .FirstOrDefaultAsync(f => f.Id == request.Id && f.Company_Id == request.Company_Id && f.Status == "Active", cancellationToken);

            if (folder == null)
            {
                throw new KeyNotFoundException("Folder not found or has been removed.");
            }

            // 2. Guard Check: Ensure name uniqueness under the same parent hierarchy level
            bool nameConflict = await _context.Folders
                .AnyAsync(f => f.Id != request.Id
                            && f.Company_Id == request.Company_Id
                            && f.Parent_Folder_Id == folder.Parent_Folder_Id
                            && f.Folder_Name == request.New_Folder_Name
                            && f.Status == "Active", cancellationToken);

            if (nameConflict)
            {
                throw new InvalidOperationException($"A directory named '{request.New_Folder_Name}' already exists at this level.");
            }

            // 3. Apply updates
            folder.Folder_Name = request.New_Folder_Name;
            folder.Updated_By = request.Updated_By;
            folder.Updated_Date = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
