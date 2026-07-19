using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.CreateFolder
{
    public class CreateFolderCommandHandler: IRequestHandler<CreateFolderCommand, int>
    {
        private readonly IApplicationDbContext _context;

        public CreateFolderCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<int> Handle(CreateFolderCommand request, CancellationToken cancellationToken)
        {
            // 1. Guard Check: Ensure a folder with the same name doesn't already exist at this specific level
            bool folderExists = await _context.Folders
                .AnyAsync(f => f.Folder_Name == request.Folder_Name
                            && f.Company_Id == request.Company_Id
                            && f.Parent_Folder_Id == request.Parent_Folder_Id
                            && f.Status == "Active", cancellationToken);

            if (folderExists)
            {
                throw new InvalidOperationException($"A folder named '{request.Folder_Name}' already exists in this directory.");
            }

            // 2. Map command properties to your Folder entity
            var folderEntity = new Folder
            {
                Folder_Name = request.Folder_Name,
                Parent_Folder_Id = request.Parent_Folder_Id,
                Company_Id = request.Company_Id,
                Status = "Active",
                Created_By = request.Created_By,
                Created_Date = DateTime.UtcNow
            };

            _context.Folders.Add(folderEntity);
            await _context.SaveChangesAsync(cancellationToken);

            return folderEntity.Id;
        }
    }
}
