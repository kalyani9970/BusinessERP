using Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class FileEntity:BaseEntity
    {
        public int? Folder_Id { get; set; }
        public string File_Name { get; set; } = string.Empty;
        public string Original_Name { get; set; } = string.Empty;
        public string Extension { get; set; } = string.Empty;
        public string Mime_Type { get; set; } = string.Empty;
        public long File_Size { get; set; }
        public string Path { get; set; } = string.Empty;
        public string Storage_Type { get; set; } = string.Empty; // e.g., Local, AWS, Azure
        public string Status { get; set; } = "Active";
        public Folder? Folder { get; set; } = null!;
    }
}
