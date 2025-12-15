using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DesktopNotes.Models
{
    public class AuthResponseModel
    {
        [JsonProperty("message")]
        public string Message { get; set; }

        [JsonProperty("author")]
        public AuthorModel Author { get; set; }
    }
}
