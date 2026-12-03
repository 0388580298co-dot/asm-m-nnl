using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShopMaster.Web.Models;

namespace ShopMaster.Web.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var db = sp.GetRequiredService<ApplicationDbContext>();

        foreach (var role in new[] { "Admin", "Customer" })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        const string email = "admin@shopmaster.local";
        var admin = await users.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = email, Email = email, FullName = "Quản trị viên", EmailConfirmed = true };
            var result = await users.CreateAsync(admin, "Admin@12345");
            if (result.Succeeded) await users.AddToRoleAsync(admin, "Admin");
        }

        var categoryNames = new[] { "Đồ ăn", "Đồ uống", "Phụ kiện", "Công nghệ", "Gia dụng", "Thời trang", "Chăm sóc cá nhân" };
        foreach (var name in categoryNames)
            if (!await db.Categories.AnyAsync(x => x.Name == name))
                db.Categories.Add(new Category { Name = name, Description = "Sản phẩm " + name.ToLowerInvariant() + " được tuyển chọn." });
        await db.SaveChangesAsync();

        var categoryIds = await db.Categories.ToDictionaryAsync(x => x.Name, x => x.Id);
        var seeds = new (string Name, string Category, string Description, decimal Price, int Stock, string Image)[]
        {
            ("Tai nghe Bluetooth AirBeat", "Công nghệ", "Tai nghe không dây gọn nhẹ, âm thanh rõ, phù hợp học tập và giải trí.", 459000, 35, "photo-1508700115892-45ecd05ae2ad"),
            ("Chuột không dây SilentClick", "Công nghệ", "Chuột quang không dây, thao tác êm và tiết kiệm pin.", 189000, 48, "photo-1527814050087-3793815479db"),
            ("Bàn phím cơ Mini 68", "Công nghệ", "Bàn phím cơ layout nhỏ gọn, phù hợp góc làm việc hiện đại.", 699000, 22, "photo-1587829741301-dc798b83add3"),
            ("Loa Bluetooth Pocket", "Công nghệ", "Loa di động kết nối Bluetooth, thiết kế nhỏ gọn.", 529000, 19, "photo-1608043152269-423dbba4e7e1"),
            ("Đế sạc không dây FastCharge", "Công nghệ", "Đế sạc không dây tiện dụng cho bàn làm việc.", 249000, 30, "photo-1586953208448-b95a79798f07"),
            ("Đèn bàn LED học tập", "Gia dụng", "Đèn LED ánh sáng dịu, nhiều mức điều chỉnh độ sáng.", 319000, 26, "photo-1507473885765-e6ed057f782c"),
            ("Bình giữ nhiệt inox 500ml", "Gia dụng", "Bình giữ nhiệt hai lớp, tiện mang đi học và đi làm.", 159000, 42, "photo-1602143407151-7111542de6e8"),
            ("Ly sứ Minimal", "Gia dụng", "Ly sứ phong cách tối giản dùng cho cà phê và trà.", 89000, 60, "photo-1514228742587-6b1558fcca3d"),
            ("Hộp cơm văn phòng", "Gia dụng", "Hộp cơm nhiều ngăn, tiện chuẩn bị bữa ăn.", 139000, 31, "photo-1543168256-418811576931"),
            ("Kệ để bàn đa năng", "Gia dụng", "Kệ nhỏ gọn giúp sắp xếp bàn học và bàn làm việc.", 219000, 16, "photo-1497366754035-f200968a6e72"),
            ("Áo thun Basic Cotton", "Thời trang", "Áo thun cotton mềm, kiểu dáng cơ bản dễ phối đồ.", 179000, 50, "photo-1521572163474-6864f9cf17ab"),
            ("Áo hoodie Everyday", "Thời trang", "Hoodie form rộng, chất vải mềm phù hợp thời tiết mát.", 389000, 24, "photo-1556821840-3a63f95609a7"),
            ("Balo City Explorer", "Thời trang", "Balo nhiều ngăn, phù hợp đi học và di chuyển hằng ngày.", 429000, 18, "photo-1553062407-98eeb64c6a62"),
            ("Túi tote Canvas", "Thời trang", "Túi tote canvas nhẹ, tiện dụng khi đi học hoặc mua sắm.", 99000, 45, "photo-1544816155-12df9643f363"),
            ("Mũ lưỡi trai Street", "Thời trang", "Mũ lưỡi trai phong cách năng động, dễ phối trang phục.", 129000, 28, "photo-1588850561407-ed78c282e89b"),
            ("Ví mini Everyday", "Thời trang", "Ví nhỏ gọn đựng thẻ và tiền mặt.", 149000, 33, "photo-1627123424574-724758594e93"),
            ("Sữa rửa mặt dịu nhẹ", "Chăm sóc cá nhân", "Sữa rửa mặt làm sạch nhẹ nhàng dùng hằng ngày.", 119000, 40, "photo-1556229010-6c3f2c9ca5f8"),
            ("Kem dưỡng ẩm Daily", "Chăm sóc cá nhân", "Kem dưỡng ẩm chăm sóc da, kết cấu dễ thấm.", 199000, 27, "photo-1608248543803-ba4f8c70ae0b"),
            ("Dầu gội thảo mộc", "Chăm sóc cá nhân", "Dầu gội làm sạch tóc với hương thảo mộc.", 145000, 36, "photo-1608248543803-ba4f8c70ae0b"),
            ("Khăn tắm Cotton mềm", "Chăm sóc cá nhân", "Khăn cotton thấm hút tốt, mềm mại khi sử dụng.", 89000, 55, "photo-1600369671236-e74521d4b6ad"),
            ("Burger gà giòn", "Đồ ăn", "Burger gà giòn cùng rau xanh và sốt đặc biệt.", 49000, 32, "photo-1606755962773-d324e0a13086"),
            ("Sandwich trứng", "Đồ ăn", "Sandwich trứng tiện lợi cho bữa sáng nhanh.", 32000, 40, "photo-1528735602780-2552fd46c7af"),
            ("Mì Ý sốt bò bằm", "Đồ ăn", "Mì Ý sốt bò bằm đậm vị, khẩu phần đầy đủ.", 69000, 21, "photo-1551183053-bf91a1d81141"),
            ("Salad rau củ", "Đồ ăn", "Salad rau củ tươi với nước sốt nhẹ.", 45000, 25, "photo-1512621776951-a57141f2e29e"),
            ("Khoai tây chiên", "Đồ ăn", "Khoai tây chiên vàng giòn, dùng kèm tương.", 29000, 45, "photo-1573080496219-bb080dd4f877"),
            ("Bánh donut socola", "Đồ ăn", "Donut phủ socola, thích hợp ăn nhẹ.", 25000, 38, "photo-1551024506-0bccd828d307"),
            ("Bánh cheesecake", "Đồ ăn", "Cheesecake mềm mịn với lớp kem béo.", 42000, 18, "photo-1578985545062-69928b1d9587"),
            ("Gà rán combo", "Đồ ăn", "Combo gà rán giòn kèm phần ăn phụ.", 85000, 20, "photo-1626082927389-6cd097cdc6ec"),
            ("Cà phê sữa đá", "Đồ uống", "Cà phê đậm vị pha cùng sữa, dùng lạnh.", 29000, 70, "photo-1461023058943-07fcbe16d735"),
            ("Trà sữa trân châu", "Đồ uống", "Trà sữa thơm béo cùng trân châu dai.", 39000, 55, "photo-1558857563-b371033873b8"),
            ("Trà chanh mật ong", "Đồ uống", "Trà chanh thanh mát với mật ong.", 27000, 50, "photo-1513558161293-cfaf765edfd4"),
            ("Nước ép cam tươi", "Đồ uống", "Nước ép cam tươi, vị chua ngọt tự nhiên.", 35000, 42, "photo-1600271886742-f049cd451bba"),
            ("Sinh tố xoài", "Đồ uống", "Sinh tố xoài thơm ngọt, xay mịn.", 39000, 30, "photo-1505252585461-04db1eb84625"),
            ("Nước suối 500ml", "Đồ uống", "Nước uống đóng chai tiện lợi.", 10000, 100, "photo-1523362628745-0c100150b504"),
            ("Ốp lưng điện thoại", "Phụ kiện", "Ốp lưng bảo vệ điện thoại, thiết kế đơn giản.", 99000, 34, "photo-1601593346740-925612772716"),
            ("Giá đỡ điện thoại", "Phụ kiện", "Giá đỡ để bàn điều chỉnh góc nhìn linh hoạt.", 79000, 29, "photo-1512499617640-c74ae3a79d37"),
            ("Dây cáp sạc Type-C", "Phụ kiện", "Cáp sạc Type-C bền chắc, hỗ trợ sạc và truyền dữ liệu.", 69000, 65, "photo-1558618666-fcd25c85cd64"),
            ("Túi đựng phụ kiện", "Phụ kiện", "Túi nhỏ đựng cáp, sạc và vật dụng cá nhân.", 119000, 23, "photo-1622560480654-d96214fdc887"),
            ("Đồng hồ để bàn", "Gia dụng", "Đồng hồ để bàn thiết kế tối giản, dễ quan sát.", 189000, 14, "photo-1508057198894-247b23fe5ade"),
            ("Sổ tay Planner", "Phụ kiện", "Sổ tay ghi chú và lập kế hoạch công việc.", 59000, 75, "photo-1531346878377-a5be20888e57")
        };

        var existingNames = await db.Products.Select(x => x.Name).ToListAsync();
        var newProducts = seeds.Where(x => !existingNames.Contains(x.Name)).Select(x => new Product
        {
            Name = x.Name, CategoryId = categoryIds[x.Category], Description = x.Description,
            Price = x.Price, Stock = x.Stock,
            ImageUrl = $"https://images.unsplash.com/{x.Image}?auto=format&fit=crop&w=900&q=80",
            IsActive = true
        }).ToList();
        if (newProducts.Count > 0)
        {
            db.Products.AddRange(newProducts);
            await db.SaveChangesAsync();
        }
    }
}