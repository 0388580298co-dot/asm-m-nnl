using Microsoft.AspNetCore.Authorization;using Microsoft.AspNetCore.Mvc;using Microsoft.EntityFrameworkCore;using ShopMaster.Web.Data;using ShopMaster.Web.Models;
namespace ShopMaster.Web.Areas.Admin.Controllers;
[Area("Admin"),Authorize(Roles="Admin")]public class AdminController(ApplicationDbContext db):Controller{
public async Task<IActionResult> Dashboard()
{
var today=DateTime.UtcNow.Date;var from=today.AddDays(-6);
ViewBag.Products=await db.Products.CountAsync();ViewBag.Categories=await db.Categories.CountAsync();ViewBag.Orders=await db.Orders.CountAsync();
ViewBag.Revenue=await db.Orders.Where(x=>x.Status==OrderStatus.Completed).SumAsync(x=>(decimal?)x.TotalAmount)??0;
ViewBag.PendingOrders=await db.Orders.CountAsync(x=>x.Status==OrderStatus.Pending);
ViewBag.LowStock=await db.Products.CountAsync(x=>x.IsActive&&x.Stock>0&&x.Stock<=5);
ViewBag.OutOfStock=await db.Products.CountAsync(x=>x.IsActive&&x.Stock==0);
ViewBag.TodayRevenue=await db.Orders.Where(x=>x.CreatedAt>=today&&x.Status==OrderStatus.Completed).SumAsync(x=>(decimal?)x.TotalAmount)??0;
ViewBag.RecentOrders=await db.Orders.OrderByDescending(x=>x.CreatedAt).Take(6).ToListAsync();
var daily=await db.Orders.Where(x=>x.CreatedAt>=from&&x.Status==OrderStatus.Completed).GroupBy(x=>x.CreatedAt.Date).Select(g=>new{Date=g.Key,Revenue=g.Sum(x=>x.TotalAmount)}).ToListAsync();
var labels=Enumerable.Range(0,7).Select(i=>from.AddDays(i).ToString("dd/MM")).ToArray();
var values=Enumerable.Range(0,7).Select(i=>daily.FirstOrDefault(x=>x.Date==from.AddDays(i))?.Revenue??0m).ToArray();
ViewBag.RevenueLabels=System.Text.Json.JsonSerializer.Serialize(labels);ViewBag.RevenueValues=System.Text.Json.JsonSerializer.Serialize(values);
return View();
}
public async Task<IActionResult> Products()=>View(await db.Products.Include(x=>x.Category).ToListAsync());
[HttpGet]public async Task<IActionResult> ProductCreate(){ViewBag.Categories=await db.Categories.ToListAsync();return View(new Product());}
[HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> ProductCreate(Product m){if(!ModelState.IsValid){ViewBag.Categories=await db.Categories.ToListAsync();return View(m);}db.Products.Add(m);await db.SaveChangesAsync();return RedirectToAction(nameof(Products));}
[HttpGet]public async Task<IActionResult> ProductEdit(int id){var p=await db.Products.FindAsync(id);if(p==null)return NotFound();ViewBag.Categories=await db.Categories.ToListAsync();return View(p);}
[HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> ProductEdit(int id,Product m){if(id!=m.Id)return BadRequest();if(!ModelState.IsValid){ViewBag.Categories=await db.Categories.ToListAsync();return View(m);}db.Products.Update(m);await db.SaveChangesAsync();return RedirectToAction(nameof(Products));}
[HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> ProductDelete(int id){var p=await db.Products.FindAsync(id);if(p!=null){db.Products.Remove(p);await db.SaveChangesAsync();}return RedirectToAction(nameof(Products));}
public async Task<IActionResult> Categories()=>View(await db.Categories.Include(x=>x.Products).ToListAsync());
[HttpGet]public IActionResult CategoryCreate()=>View(new Category());
[HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> CategoryCreate(Category m){if(!ModelState.IsValid)return View(m);db.Categories.Add(m);try{await db.SaveChangesAsync();return RedirectToAction(nameof(Categories));}catch(DbUpdateException){ModelState.AddModelError("Name","Tên danh mục đã tồn tại.");return View(m);}}
[HttpGet]public async Task<IActionResult> CategoryEdit(int id){var c=await db.Categories.FindAsync(id);return c==null?NotFound():View(c);}
[HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> CategoryEdit(int id,Category m){if(id!=m.Id)return BadRequest();if(!ModelState.IsValid)return View(m);db.Categories.Update(m);try{await db.SaveChangesAsync();return RedirectToAction(nameof(Categories));}catch(DbUpdateException){ModelState.AddModelError("Name","Tên danh mục đã tồn tại.");return View(m);}}
[HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> CategoryDelete(int id){var c=await db.Categories.Include(x=>x.Products).FirstOrDefaultAsync(x=>x.Id==id);if(c==null)return NotFound();if(c.Products.Any()){TempData["Error"]="Danh mục còn sản phẩm, không thể xóa.";return RedirectToAction(nameof(Categories));}db.Categories.Remove(c);await db.SaveChangesAsync();return RedirectToAction(nameof(Categories));}
public async Task<IActionResult> Orders()=>View(await db.Orders.OrderByDescending(x=>x.CreatedAt).ToListAsync());
[HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> SetOrderStatus(int id,OrderStatus status){if(!Enum.IsDefined(status))return BadRequest();await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var o=await db.Orders.Include(x=>x.Items).FirstOrDefaultAsync(x=>x.Id==id);if(o==null)return NotFound();if(o.Status==OrderStatus.Cancelled&&status!=OrderStatus.Cancelled){TempData["Error"]="Đơn đã hủy không thể chuyển lại trạng thái khác.";return RedirectToAction(nameof(Orders));}if(o.Status!=OrderStatus.Cancelled&&status==OrderStatus.Cancelled){foreach(var item in o.Items){var product=await db.Products.FindAsync(item.ProductId);if(product!=null)product.Stock+=item.Quantity;}}o.Status=status;await db.SaveChangesAsync();await tx.CommitAsync();return RedirectToAction(nameof(Orders));}
[HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> OrderDelete(int id){var o=await db.Orders.Include(x=>x.Items).FirstOrDefaultAsync(x=>x.Id==id);if(o==null)return NotFound();if(o.Status!=OrderStatus.Cancelled){foreach(var line in o.Items){var p=await db.Products.FindAsync(line.ProductId);if(p!=null)p.Stock+=line.Quantity;}}db.Orders.Remove(o);await db.SaveChangesAsync();return RedirectToAction(nameof(Orders));}
}