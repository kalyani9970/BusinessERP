using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Queries.GetFolderTree
{
    public class FolderNodeDto
    {
        public int Id { get; set; }
        public string Folder_Name { get; set; } = null!;
        public int? Parent_Folder_Id { get; set; }
        public List<FolderNodeDto> Children { get; set; } = new();
    }
    public record GetFolderTreeQuery(int Company_Id) : IRequest<List<FolderNodeDto>>;
}
