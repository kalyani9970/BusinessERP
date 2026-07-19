using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.DeleteFolder
{
    public class DeleteFolderCommandHandler: IRequestHandler<DeleteFolderCommand, bool>
    {
        private readonly IApplicationDbContext _context;

        public DeleteFolderCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(DeleteFolderCommand request, CancellationToken cancellationToken)
        {
            var folder = await _context.Folders
                .FirstOrDefaultAsync(f => f.Id == request.Id && f.Company_Id == request.Company_Id && f.Status == "Active", cancellationToken);

            if (folder == null)
            {
                throw new KeyNotFoundException("Folder not found or already deleted.");
            }

            // Soft delete adjustment
            folder.Status = "Inactive";
            folder.Updated_By = request.Deleted_By;
            folder.Updated_Date = DateTime.UtcNow;

            // Optional: If you want to soft delete immediate subfolders and files inside it cascadingly, 
            // you can query them here and set their statuses to "Inactive" as well.

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
