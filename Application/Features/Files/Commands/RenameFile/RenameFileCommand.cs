using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.RenameFile
{
    public record RenameFileCommand(int File_Id, string New_File_Name, int Company_Id, string Updated_By) : IRequest<bool>;
}
