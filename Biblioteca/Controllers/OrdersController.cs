using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Biblioteca.Models;

public class OrdersController : Controller
{
    private readonly LibraryContext _context;

    public OrdersController(LibraryContext context)
    {
        _context = context;
    }

    // GET: Orders?customerId=3
    public async Task<IActionResult> Index(int? customerId)
    {
        ViewData["CustomerFilter"] = new SelectList(
            _context.Customer.OrderBy(c => c.Name), "CustomerID", "Name", customerId);

        var orders = _context.Order.AsNoTracking().AsQueryable();
        if (customerId != null)
        {
            orders = orders.Where(o => o.CustomerID == customerId);
        }

        var list = await orders
            .OrderByDescending(o => o.OrderDate)
            .Select(o => new OrderListItem(o.OrderID, o.Customer.Name, o.Book.Title, o.OrderDate))
            .ToListAsync();

        return View(list);
    }

    // GET: Orders/Create
    public IActionResult Create()
    {
        LoadDropdowns(null, null);
        return View(new OrderFormViewModel { OrderDate = DateTime.Today });
    }

    // POST: Orders/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OrderFormViewModel vm)
    {
        if (ModelState.IsValid)
        {
            var order = new Order
            {
                CustomerID = vm.CustomerID!.Value,
                BookID = vm.BookID!.Value,
                OrderDate = vm.OrderDate
            };
            _context.Add(order);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        LoadDropdowns(vm.CustomerID, vm.BookID);
        return View(vm);
    }

    // GET: Orders/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var order = await _context.Order.FindAsync(id);
        if (order == null)
        {
            return NotFound();
        }

        LoadDropdowns(order.CustomerID, order.BookID);
        return View(new OrderFormViewModel
        {
            OrderID = order.OrderID,
            CustomerID = order.CustomerID,
            BookID = order.BookID,
            OrderDate = order.OrderDate
        });
    }

    // POST: Orders/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, OrderFormViewModel vm)
    {
        if (id != vm.OrderID)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var order = await _context.Order.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }

            order.CustomerID = vm.CustomerID!.Value;
            order.BookID = vm.BookID!.Value;
            order.OrderDate = vm.OrderDate;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        LoadDropdowns(vm.CustomerID, vm.BookID);
        return View(vm);
    }

    private void LoadDropdowns(int? customerId, int? bookId)
    {
        ViewData["CustomerList"] = new SelectList(
            _context.Customer.OrderBy(c => c.Name), "CustomerID", "Name", customerId);
        ViewData["BookList"] = new SelectList(
            _context.Book.OrderBy(b => b.Title), "ID", "Title", bookId);
    }
}