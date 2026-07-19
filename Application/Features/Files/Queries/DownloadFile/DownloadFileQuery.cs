using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.DownloadFile
{
    public record DownloadFileFileResponse(Stream FileStream, string FileName, string MimeType);

    // Multi-tenant protection requires passing both File ID and Company ID
    public record DownloadFileQuery(int Id, int Company_Id) : IRequest<DownloadFileFileResponse>;
}
