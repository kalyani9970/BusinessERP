using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class FilePermission
    {
        public int Id { get; set; }
        public int File_Id { get; set; }
        public int User_Id { get; set; }
        public bool Can_View { get; set; }
        public bool Can_Download { get; set; }
        public bool Can_Edit { get; set; }
        public bool Can_Delete { get; set; }
    }
}
