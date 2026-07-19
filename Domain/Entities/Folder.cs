using Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class Folder:BaseEntity
    {
        public int? Parent_Folder_Id { get; set; }
        public string Folder_Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public int Level { get; set; }
        public bool Is_System_Folder { get; set; }
        public string Status { get; set; } = "Active";

        // Navigation properties
        public Folder? Parent_Folder { get; set; }
        public ICollection<Folder> Sub_Folders { get; set; } = new List<Folder>();
        public ICollection<FileEntity> Files { get; set; } = new List<FileEntity>();
    }
}
