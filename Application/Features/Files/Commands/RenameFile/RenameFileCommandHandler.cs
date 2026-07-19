using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.RenameFile
{
    public class RenameFileCommandHandler: IRequestHandler<RenameFileCommand, bool>
    {
        private readonly IApplicationDbContext _context;

        public RenameFileCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(RenameFileCommand request, CancellationToken cancellationToken)
        {
            var file = await _context.Files
                .FirstOrDefaultAsync(f => f.Id == request.File_Id && f.Company_Id == request.Company_Id && f.Status == "Active", cancellationToken);

            if (file == null)
            {
                throw new KeyNotFoundException("File targets do not exist.");
            }

            file.File_Name = request.New_File_Name;
            file.Updated_By = request.Updated_By;
            file.Updated_Date = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
