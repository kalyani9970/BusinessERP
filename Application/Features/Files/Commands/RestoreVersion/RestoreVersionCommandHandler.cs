using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.RestoreVersion
{
    public class RestoreVersionCommandHandler: IRequestHandler<RestoreVersionCommand, bool>
    {
        private readonly IApplicationDbContext _context;

        public RestoreVersionCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(RestoreVersionCommand request, CancellationToken cancellationToken)
        {
            // 1. Fetch core file target context
            var file = await _context.Files
                .FirstOrDefaultAsync(f => f.Id == request.File_Id && f.Company_Id == request.Company_Id && f.Status == "Active", cancellationToken);

            if (file == null)
            {
                throw new KeyNotFoundException("Active base file entity could not be found.");
            }

            // 2. Extract historical source parameters
            var historicalVersion = await _context.FileVersions
                .FirstOrDefaultAsync(v => v.File_Id == request.File_Id && v.Version_No == request.Version_No, cancellationToken);

            if (historicalVersion == null)
            {
                throw new KeyNotFoundException($"Version {request.Version_No} of this file does not exist in history registry.");
            }

            // 3. Roll back core pointer configurations to match the historical version data
            file.Path = historicalVersion.Path;
            file.File_Size = historicalVersion.Size;
            file.Updated_By = request.Performed_By;
            file.Updated_Date = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
