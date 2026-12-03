using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShopMaster.Web.Data;
using ShopMaster.Web.Models;
using ShopMaster.Web.Services;
using ShopMaster.Web.ViewModels;

namespace ShopMaster.Web.Controllers;

public class StoreController(ApplicationDbContext db, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, CartService cart, WishlistService wishlist) : Controller
{
    public async Task<IActionResult> Index(string? q, int? categoryId, string? sort, int page = 1)
    {
        var products = db.Products.Include(x => x.Category).Where(x => x.IsActive).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) products = products.Where(x => x.Name.Contains(q) || x.Description.Contains(q));
        if (categoryId.HasValue) products = products.Where(x => x.CategoryId == categoryId.Value);
        products = sort switch
        {
            "price-asc" => products.OrderBy(x => x.Price),
            "price-desc" => products.OrderByDescending(x => x.Price),
            "name" => products.OrderBy(x => x.Name),
            _ => products.OrderByDescending(x => x.CreatedAt)
        };
        const int pageSize = 12;
        var totalProducts = await products.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalProducts / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);
        ViewBag.Categories = await db.Categories.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Query = q; ViewBag.CategoryId = categoryId; ViewBag.Sort = sort;
        ViewBag.ProductCount = totalProducts; ViewBag.Page = page; ViewBag.TotalPages = totalPages;
        ViewBag.PageSize = pageSize; ViewBag.WishlistIds = wishlist.Get();
        return View(await products.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await db.Products.Include(x => x.Category).FirstOrDefaultAsync(x => x.Id == id && x.IsActive);
        if (product is null) return NotFound(); ViewBag.IsWishlisted = wishlist.Contains(id); return View(product);
    }


    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public async Task<IActionResult> Wishlist()
    {
        var ids = wishlist.Get();
        var products = await db.Products.Include(x => x.Category).Where(x => ids.Contains(x.Id) && x.IsActive).ToListAsync();
        ViewBag.WishlistIds = ids;
        return View(products);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult ToggleWishlist(int id, string? returnUrl)
    {
        var added = wishlist.Toggle(id);
        TempData[added ? "Success" : "Info"] = added ? "Đã thêm vào danh sách yêu thích." : "Đã xóa khỏi danh sách yêu thích.";
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Wishlist));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult RemoveWishlist(int id)
    {
        wishlist.Remove(id);
        TempData["Success"] = "Đã xóa sản phẩm khỏi danh sách yêu thích.";
        return RedirectToAction(nameof(Wishlist));
    }

    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth"), HttpGet] public IActionResult Login() => View(new LoginViewModel());
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth"), HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await signIn.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, true);
        if (result.Succeeded)
        {
            var user = await users.FindByEmailAsync(model.Email);
            return Redirect(user != null && await users.IsInRoleAsync(user, "Admin") ? "/Admin/Admin/Dashboard" : "/");
        }
        ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
        return View(model);
    }
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth"), HttpGet] public IActionResult Register() => View(new RegisterViewModel());
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth"), HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = new ApplicationUser { UserName = model.Email, Email = model.Email, FullName = model.FullName };
        var result = await users.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            await users.AddToRoleAsync(user, "Customer");
            await signIn.SignInAsync(user, false);
            return RedirectToAction(nameof(Index));
        }
        foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
        return View(model);
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return RedirectToAction(nameof(Index)); }

    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Add(int id, int quantity = 1)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null || !product.IsActive) return NotFound();
        if (product.Stock < 1) { TempData["Error"] = "Sản phẩm đã hết hàng."; return RedirectToAction(nameof(Index)); }
        var lines = cart.Get(); var line = lines.FirstOrDefault(x => x.ProductId == id);
        if (line is null) lines.Add(new CartLine { ProductId = id, Name = product.Name, Price = product.Price, ImageUrl = product.ImageUrl, Quantity = Math.Clamp(quantity, 1, product.Stock) });
        else line.Quantity = Math.Min(product.Stock, line.Quantity + Math.Max(1, quantity));
        cart.Save(lines); TempData["Success"] = "Đã thêm vào giỏ hàng."; return RedirectToAction(nameof(Cart));
    }
    public IActionResult Cart() => View(cart.Get());
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> UpdateCart(int id, int quantity)
    {
        var lines = cart.Get(); var line = lines.FirstOrDefault(x => x.ProductId == id);
        if (line is not null)
        {
            if (quantity <= 0) lines.Remove(line);
            else
            {
                var product = await db.Products.FindAsync(id);
                if (product is null || !product.IsActive || product.Stock < quantity)
                    TempData["Error"] = "Số lượng yêu cầu vượt quá tồn kho hiện tại.";
                else { line.Quantity = quantity; line.Price = product.Price; line.Name = product.Name; line.ImageUrl = product.ImageUrl; }
            }
        }
        cart.Save(lines); return RedirectToAction(nameof(Cart));
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    public async Task<IActionResult> MyOrders()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value;
        var orders = await db.Orders.Include(x => x.Items).Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedAt).ToListAsync();
        return View(orders);
    }
    [Microsoft.AspNetCore.Authorization.Authorize, HttpGet] public IActionResult Checkout() => cart.Get().Count == 0 ? RedirectToAction(nameof(Cart)) : View(new CheckoutViewModel());
    [Microsoft.AspNetCore.Authorization.Authorize, HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        var lines = cart.Get(); if (lines.Count == 0) return RedirectToAction(nameof(Cart));
        if (!ModelState.IsValid) return View(model);
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var order = new Order { UserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value, CustomerName = model.CustomerName, Phone = model.Phone, Address = model.Address, Note = model.Note };
        foreach (var line in lines)
        {
            var product = await db.Products.FirstOrDefaultAsync(x => x.Id == line.ProductId);
            if (product is null || !product.IsActive || product.Stock < line.Quantity)
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError("", "Tồn kho không đủ cho " + line.Name + ". Vui lòng cập nhật giỏ hàng.");
                return View(model);
            }
            product.Stock -= line.Quantity;
            order.Items.Add(new OrderItem { ProductId = product.Id, ProductName = product.Name, Quantity = line.Quantity, UnitPrice = product.Price });
            order.TotalAmount += product.Price * line.Quantity;
        }
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        cart.Clear();
        return RedirectToAction(nameof(Success), new { id = order.Id });
    }
    [Microsoft.AspNetCore.Authorization.Authorize] public async Task<IActionResult> Success(int id)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value;
        var order = await db.Orders.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id && (x.UserId == userId || User.IsInRole("Admin")));
        return order is null ? NotFound() : View(order);
    }
    public IActionResult AccessDenied() => View();
    public IActionResult Error() => View();
}