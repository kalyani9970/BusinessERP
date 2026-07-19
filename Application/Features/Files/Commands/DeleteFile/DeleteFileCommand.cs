using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.DeleteFile
{
    public record DeleteFileCommand(int File_Id, int Company_Id, string Performed_By) : IRequest<bool>;
}
