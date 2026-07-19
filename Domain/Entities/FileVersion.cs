using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class FileVersion
    {
        public int Id { get; set; }
        public int File_Id { get; set; }
        public int Version_No { get; set; }
        public string Path { get; set; } = null!;
        public long Size { get; set; }
        public string Created_By { get; set; } = null!;
        public DateTime Created_Date { get; set; } = DateTime.Now;
    }
}
