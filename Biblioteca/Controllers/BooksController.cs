using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Biblioteca.Models;

public class BooksController : Controller
{
    private readonly LibraryContext _context;
    private readonly ILogger<BooksController> _logger;

    public BooksController(LibraryContext context, ILogger<BooksController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: BOOKS
    public async Task<IActionResult> Index(string? sortOrder, string? currentFilter, string? searchString, int? pageNumber, int? publisherId)
    {
        ViewData["CurrentSort"] = sortOrder;
        ViewData["TitleSort"] = sortOrder == "title" ? "title_desc" : "title";
        ViewData["AuthorSort"] = sortOrder == "author" ? "author_desc" : "author";
        ViewData["PriceSort"] = sortOrder == "price" ? "price_desc" : "price";
        ViewData["OrdersSort"] = (string.IsNullOrEmpty(sortOrder) || sortOrder == "orders_desc") ? "orders" : "orders_desc";

        // la o căutare/filtrare nouă revenim pe pagina 1; altfel păstrăm filtrul vechi
        if (searchString != null)
        {
            pageNumber = 1;
        }
        else
        {
            searchString = currentFilter;
        }
        ViewData["CurrentFilter"] = searchString;
        ViewData["CurrentPublisher"] = publisherId;
        ViewData["PublisherList"] = new SelectList(
            _context.Publisher.OrderBy(p => p.Name), "ID", "Name", publisherId);

        var books = _context.Book.AsNoTracking().AsQueryable();

        if (!string.IsNullOrEmpty(searchString))
        {
            books = books.Where(b => b.Title.Contains(searchString)
                || (b.Author != null && b.Author.LastName.Contains(searchString))
                || (b.Author != null && b.Author.FirstName.Contains(searchString)));
        }

        // [V3] filtru după editură
        if (publisherId != null)
        {
            books = books.Where(b => b.Publishers.Any(p => p.ID == publisherId));
        }

        // implicit (sortOrder gol sau "orders_desc"): după numărul de comenzi, descrescător
        books = sortOrder switch
        {
            "title" => books.OrderBy(b => b.Title),
            "title_desc" => books.OrderByDescending(b => b.Title),
            "author" => books.OrderBy(b => b.Author!.LastName).ThenBy(b => b.Author!.FirstName),
            "author_desc" => books.OrderByDescending(b => b.Author!.LastName).ThenByDescending(b => b.Author!.FirstName),
            "price" => books.OrderBy(b => b.Price),
            "price_desc" => books.OrderByDescending(b => b.Price),
            "orders" => books.OrderBy(b => b.Orders.Count()).ThenBy(b => b.Title),
            _ => books.OrderByDescending(b => b.Orders.Count()).ThenBy(b => b.Title)
        };

        var items = books.Select(b => new BookListItem(
            b.ID,
            b.Title,
            b.Author != null ? b.Author.FirstName + " " + b.Author.LastName : "",
            b.Genre != null ? b.Genre.Name : "",
            b.Price,
            b.Orders.Count()));

        int pageSize = 6;
        return View(await PaginatedList<BookListItem>.CreateAsync(items, pageNumber ?? 1, pageSize));
    }

    // GET: BOOKS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var book = await _context.Book
            .Include(b => b.Author)
            .Include(b => b.Genre)
            .Include(b => b.Orders).ThenInclude(o => o.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ID == id);
        if (book == null)
        {
            return NotFound();
        }

        return View(book);
    }

    // GET: BOOKS/Create
    public IActionResult Create()
    {
        ViewData["AuthorID"] = new SelectList(_context.Author.OrderBy(a => a.LastName), "ID", "FullName");
        ViewData["GenreID"] = new SelectList(_context.Genre.OrderBy(g => g.Name), "ID", "Name");
        return View();
    }

    // POST: BOOKS/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ID,Title,Year,Price,Description,AuthorID,GenreID")] Book book)
    {
        if (ModelState.IsValid)
        {
            _context.Add(book);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        ViewData["AuthorID"] = new SelectList(_context.Author.OrderBy(a => a.LastName), "ID", "FullName", book.AuthorID);
        ViewData["GenreID"] = new SelectList(_context.Genre.OrderBy(g => g.Name), "ID", "Name", book.GenreID);
        return View(book);
    }

    // GET: BOOKS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var book = await _context.Book.FindAsync(id);
        if (book == null) return NotFound();

        var vm = new BookEditViewModel
        {
            ID = book.ID,
            Title = book.Title,
            Year = book.Year,
            Price = book.Price,
            Description = book.Description,
            AuthorID = book.AuthorID,
            GenreID = book.GenreID
        };
        ViewData["AuthorID"] = new SelectList(_context.Author.OrderBy(a => a.LastName), "ID", "FullName", vm.AuthorID);
        ViewData["GenreID"] = new SelectList(_context.Genre.OrderBy(g => g.Name), "ID", "Name", vm.GenreID);
        return View(vm);
    }

    // POST: BOOKS/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookEditViewModel vm)
    {
        if (id != vm.ID) return NotFound();

        if (!ModelState.IsValid)
        {
            ViewData["AuthorID"] = new SelectList(_context.Author.OrderBy(a => a.LastName), "ID", "FullName", vm.AuthorID);
            ViewData["GenreID"] = new SelectList(_context.Genre.OrderBy(g => g.Name), "ID", "Name", vm.GenreID);
            return View(vm);
        }

        var book = await _context.Book.FindAsync(id);
        if (book is null) return NotFound();

        book.Title = vm.Title;
        book.Year = vm.Year;
        book.Price = vm.Price;
        book.Description = vm.Description;
        book.AuthorID = vm.AuthorID;
        book.GenreID = vm.GenreID;

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }


    // POST: BOOKS/Edit/5
    //[HttpPost, ActionName("Edit"), ValidateAntiForgeryToken]
    //public async Task<IActionResult> EditPost(int? id)
    //{
    //    if (id == null) return NotFound();

    //    var bookToUpdate = await _context.Book.FirstOrDefaultAsync(b => b.ID == id);
    //    if (bookToUpdate == null) return NotFound();

    //    if (await TryUpdateModelAsync(bookToUpdate, "",
    //            b => b.Title, b => b.Year, b => b.Price,
    //            b => b.Description, b => b.AuthorID, b => b.GenreID))
    //    {
    //        await _context.SaveChangesAsync();
    //        return RedirectToAction(nameof(Index));
    //    }

    //    ViewData["AuthorID"] = new SelectList(_context.Author.OrderBy(a => a.LastName), "ID", "FullName", bookToUpdate.AuthorID);
    //    ViewData["GenreID"] = new SelectList(_context.Genre.OrderBy(g => g.Name), "ID", "Name", bookToUpdate.GenreID);
    //    return View(bookToUpdate);
    //}

    // POST: BOOKS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var book = await _context.Book.FindAsync(id);
        if (book != null)
        {
            _context.Book.Remove(book);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool BookExists(int? id)
    {
        return _context.Book.Any(e => e.ID == id);
    }
}
