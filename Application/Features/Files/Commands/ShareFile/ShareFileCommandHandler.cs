using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.ShareFile
{
    public class ShareFileCommandHandler: IRequestHandler<ShareFileCommand, bool>
    {
        private readonly IApplicationDbContext _context;

        public ShareFileCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(ShareFileCommand request, CancellationToken cancellationToken)
        {
            // 1. Validate that the file exists and belongs to the company tenant
            var fileExists = await _context.Files
                .AnyAsync(f => f.Id == request.File_Id && f.Company_Id == request.Company_Id && f.Status == "Active", cancellationToken);

            if (!fileExists)
            {
                throw new KeyNotFoundException("File not found or access denied.");
            }

            // 2. Check if an explicit permission configuration already exists for this user/file combination
            var existingPermission = await _context.FilePermissions
                .FirstOrDefaultAsync(p => p.File_Id == request.File_Id && p.User_Id == request.User_Id, cancellationToken);

            if (existingPermission != null)
            {
                // Upsert/Update existing weights
                existingPermission.Can_View = request.Can_View;
                existingPermission.Can_Download = request.Can_Download;
                existingPermission.Can_Edit = request.Can_Edit;
                existingPermission.Can_Delete = request.Can_Delete;
            }
            else
            {
                // Insert a brand new granular permission record
                var newPermission = new FilePermission
                {
                    File_Id = request.File_Id,
                    User_Id = request.User_Id,
                    Can_View = request.Can_View,
                    Can_Download = request.Can_Download,
                    Can_Edit = request.Can_Edit,
                    Can_Delete = request.Can_Delete
                };
                _context.FilePermissions.Add(newPermission);
            }

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
