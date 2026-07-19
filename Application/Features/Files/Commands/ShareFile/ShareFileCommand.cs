using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.ShareFile
{
    public record ShareFileCommand(
        int File_Id,
        int User_Id,
        bool Can_View,
        bool Can_Download,
        bool Can_Edit,
        bool Can_Delete,
        int Company_Id
    ) : IRequest<bool>;
}
