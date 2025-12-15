using Newtonsoft.Json;

namespace DesktopNotes.Models
{
    public class LoginModel
    {
        [JsonProperty("username")]
        public string Login { get; set; }

        [JsonProperty("password")]
        public string Password { get; set; }
    }
}