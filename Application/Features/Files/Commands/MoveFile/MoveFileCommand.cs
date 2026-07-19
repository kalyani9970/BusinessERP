using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.MoveFile
{
    public record MoveFileCommand(int File_Id, int? New_Folder_Id, int Company_Id, string Updated_By) : IRequest<bool>;
}
