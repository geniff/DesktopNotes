using System;

namespace DesktopNotes.Models
{
    public class NoteItem
    {
        public string ShortArticle { get; set; }
        public string CreatedString { get; set; }
        public bool IsMyNote { get; set; }
        public int NoteId { get; set; }
        public string Title { get; set; }
        public string Article { get; set; }
        public string Author { get; set; }
        public int AuthorId { get; set; }
        public DateTime Created { get; set; }
    }

    public class AuthorObject
    {
        public int AuthorId { get; set; }
        public string Login { get; set; }
    }
}