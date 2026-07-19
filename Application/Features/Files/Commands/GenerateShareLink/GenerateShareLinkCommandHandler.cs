using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.GenerateShareLink
{
    public class GenerateShareLinkCommandHandler: IRequestHandler<GenerateShareLinkCommand, string>
    {
        private readonly IApplicationDbContext _context;

        public GenerateShareLinkCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<string> Handle(GenerateShareLinkCommand request, CancellationToken cancellationToken)
        {
            // 1. Confirm source asset legitimacy
            var fileExists = await _context.Files
                .AnyAsync(f => f.Id == request.File_Id && f.Company_Id == request.Company_Id && f.Status == "Active", cancellationToken);

            if (!fileExists)
            {
                throw new KeyNotFoundException("Source file asset not found.");
            }

            // 2. Generate a secure, high-entropy unique token
            string uniqueToken = Guid.NewGuid().ToString("N") + Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

            // 3. Compute optional absolute expiration timestamp
            DateTime? expiryDate = request.Expires_In_Hours.HasValue
                ? DateTime.UtcNow.AddHours(request.Expires_In_Hours.Value)
                : null;

            // 4. Save metadata configuration into the database layer
            var shareLinkEntity = new ShareLink
            {
                File_Id = request.File_Id,
                Token = uniqueToken,
                Expiry_Date = expiryDate,
                Password = !string.IsNullOrWhiteSpace(request.Password) ? request.Password : null, // Optional tracking password
                Status = "Active"
            };

            _context.ShareLinks.Add(shareLinkEntity);
            await _context.SaveChangesAsync(cancellationToken);

            return uniqueToken;
        }
    }
}
