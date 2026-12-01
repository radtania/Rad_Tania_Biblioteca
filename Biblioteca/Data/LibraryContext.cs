using Biblioteca.Models;
using Microsoft.EntityFrameworkCore;

public class LibraryContext(DbContextOptions<LibraryContext> options) : DbContext(options)
{
    public DbSet<Biblioteca.Models.Book> Book { get; set; } = default!;
    public DbSet<Genre> Genre { get; set; } = default!;
}
