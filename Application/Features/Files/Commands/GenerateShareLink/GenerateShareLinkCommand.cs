using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.GenerateShareLink
{
    public record GenerateShareLinkCommand(
        int File_Id,
        int Company_Id,
        int? Expires_In_Hours = null,
        string? Password = null
    ) : IRequest<string>;
}
