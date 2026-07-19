using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.CopyFile
{
    public record CopyFileCommand(int File_Id, int? Target_Folder_Id, int Company_Id, string Created_By) : IRequest<int>;
}
