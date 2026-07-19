using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.MoveFile
{
    public class MoveFileCommandHandler: IRequestHandler<MoveFileCommand, bool>
    {
        private readonly IApplicationDbContext _context;

        public MoveFileCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(MoveFileCommand request, CancellationToken cancellationToken)
        {
            var file = await _context.Files
                .FirstOrDefaultAsync(f => f.Id == request.File_Id && f.Company_Id == request.Company_Id && f.Status == "Active", cancellationToken);

            if (file == null)
            {
                throw new KeyNotFoundException("File record not found.");
            }

            // Verify target folder exists if moving into a folder
            if (request.New_Folder_Id.HasValue)
            {
                var folderExists = await _context.Folders
                    .AnyAsync(f => f.Id == request.New_Folder_Id.Value && f.Company_Id == request.Company_Id && f.Status == "Active", cancellationToken);

                if (!folderExists)
                {
                    throw new KeyNotFoundException("Target folder does not exist.");
                }
            }

            file.Folder_Id = request.New_Folder_Id;
            file.Updated_By = request.Updated_By;
            file.Updated_Date = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
