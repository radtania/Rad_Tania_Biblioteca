namespace Biblioteca.Models;

public record AuthorBookItem(int ID, string Title, string Genre, decimal Price, int Orders);

public class AuthorDetailsViewModel
{
    public int ID { get; set; }
    public string FullName { get; set; } = "";
    public int? FirstYear { get; set; }
    public int? LastYear { get; set; }
    public int TotalOrders { get; set; }
    public List<AuthorBookItem> Books { get; set; } = new();
}