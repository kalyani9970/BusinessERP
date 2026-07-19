using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.RestoreFromTrash
{
    public class RestoreFromTrashCommandHandler: IRequestHandler<RestoreFromTrashCommand, bool>
    {
        private readonly IApplicationDbContext _context;

        public RestoreFromTrashCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(RestoreFromTrashCommand request, CancellationToken cancellationToken)
        {
            // 1. Locate the target item including inactive/soft-deleted file configurations
            var file = await _context.Files
                .FirstOrDefaultAsync(f => f.Id == request.File_Id && f.Company_Id == request.Company_Id, cancellationToken);

            if (file == null)
            {
                throw new KeyNotFoundException("File registry block record missing.");
            }

            if (file.Status != "Inactive" && file.Status != "Deleted")
            {
                throw new InvalidOperationException("This asset file is already active outside the recycle trash bin environment.");
            }

            // 2. Clear state properties and restore to the primary filesystem grid views
            file.Status = "Active";
            file.Updated_By = request.Restored_By;
            file.Updated_Date = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
