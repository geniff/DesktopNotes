namespace DesktopNotes.Models
{
    public class CommentItem
    {
        public int IdComment { get; set; }
        public int NoteId { get; set; }
        public int AuthorId { get; set; }
        public string Author { get; set; }
        public string Comment { get; set; }
        public string Created { get; set; }
    }
}