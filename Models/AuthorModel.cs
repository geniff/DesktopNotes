using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DesktopNotes.Models
{
    public class AuthorModel
    {
        // Сервер может вернуть любое из этих полей
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("authorId")]
        public int AuthorId { get; set; }

        [JsonProperty("userId")]
        public int UserId { get; set; }

        [JsonProperty("author_id")]
        public int Author_Id { get; set; }

        [JsonProperty("login")]
        public string Login { get; set; }

        [JsonProperty("rights")]
        public string Rights { get; set; }

        // Метод для получения правильного ID
        public int GetCorrectId()
        {
            if (AuthorId > 0) return AuthorId;
            if (Id > 0) return Id;
            if (UserId > 0) return UserId;
            if (Author_Id > 0) return Author_Id;
            return 0;
        }
    }
}
