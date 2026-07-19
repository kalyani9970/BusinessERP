using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.GetFilePreview
{
    public class PreviewStreamResult
    {
        public Stream FileStream { get; set; } = null!;
        public string MimeType { get; set; } = null!;
        public string FileName { get; set; } = null!;
    }

    public record GetFilePreviewQuery(int File_Id, int Company_Id) : IRequest<PreviewStreamResult>;
}
