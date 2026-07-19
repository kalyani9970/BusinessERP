using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class FileLog
    {
        public int Id { get; set; }
        public int Company_Id { get; set; }
        public int? File_Id { get; set; }        // Nullable if the action is a general search
        public string Action_Type { get; set; } = null!; // UPLOAD, DOWNLOAD, SEARCH, DELETE
        public string Details { get; set; } = null!;     // E.g., "File invoice.pdf downloaded successfully"
        public string Performed_By { get; set; } = null!;
        public DateTime Performed_Date { get; set; }
    }
}
