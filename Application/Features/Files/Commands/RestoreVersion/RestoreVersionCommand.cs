using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.RestoreVersion
{
    public record RestoreVersionCommand(int File_Id, int Version_No, int Company_Id, string Performed_By) : IRequest<bool>;
}
