using BusinessObjects.Enums;
using BusinessObjects.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace DataAccessObjects
{
    public static class DbInitializer
    {
        public static void Seed(AppDbContext context)
        {
            if (context.Users.IgnoreQueryFilters().Any())
            {
                SeedFitMvpDataIfMissing(context);
                return;
            }

            var now = DateTime.UtcNow;
            var strategy = context.Database.CreateExecutionStrategy();

            strategy.Execute(() =>
            {
                using var transaction = context.Database.BeginTransaction();

                var users = new List<User>
                {
                    NewUser(1, "admin@serene.vn", "Admin@123", "Serene Owner", "0901000001", UserRole.Admin, Gender.Female, now.AddDays(-120)),
                    NewUser(2, "manager.lan@serene.vn", "Staff@123", "Nguyen Lan - Store Manager", "0901000002", UserRole.Staff, Gender.Female, now.AddDays(-110)),
                    NewUser(3, "staff.minh@serene.vn", "Staff@123", "Tran Minh - Order Staff", "0901000003", UserRole.Staff, Gender.Male, now.AddDays(-100)),
                    NewUser(4, "mai.anh@gmail.com", "User@123", "Mai Anh", "0912000004", UserRole.Customer, Gender.Female, now.AddDays(-90)),
                    NewUser(5, "hoang.nam@gmail.com", "User@123", "Hoang Nam", "0912000005", UserRole.Customer, Gender.Male, now.AddDays(-86)),
                    NewUser(6, "linh.chi@gmail.com", "User@123", "Linh Chi", "0912000006", UserRole.Customer, Gender.Female, now.AddDays(-82)),
                    NewUser(7, "tuan.kiet@gmail.com", "User@123", "Tuan Kiet", "0912000007", UserRole.Customer, Gender.Male, now.AddDays(-78)),
                    NewUser(8, "bao.ngoc@gmail.com", "User@123", "Bao Ngoc", "0912000008", UserRole.Customer, Gender.Female, now.AddDays(-74)),
                    NewUser(9, "minh.thu@gmail.com", "User@123", "Minh Thu", "0912000009", UserRole.Customer, Gender.Female, now.AddDays(-70)),
                    NewUser(10, "duc.anh@gmail.com", "User@123", "Duc Anh", "0912000010", UserRole.Customer, Gender.Male, now.AddDays(-66)),
                    NewUser(11, "yen.nhi@gmail.com", "User@123", "Yen Nhi", "0912000011", UserRole.Customer, Gender.Female, now.AddDays(-62)),
                    NewUser(12, "quang.huy@gmail.com", "User@123", "Quang Huy", "0912000012", UserRole.Customer, Gender.Male, now.AddDays(-58)),
                    NewUser(13, "thao.vy@gmail.com", "User@123", "Thao Vy", "0912000013", UserRole.Customer, Gender.Female, now.AddDays(-54)),
                    NewUser(14, "phuong.trang@gmail.com", "User@123", "Phuong Trang", "0912000014", UserRole.Customer, Gender.Female, now.AddDays(-50)),
                    NewUser(15, "locked.customer@gmail.com", "User@123", "Locked Customer", "0912000015", UserRole.Customer, Gender.Male, now.AddDays(-46), false)
                };
                InsertWithIdentity(context, "Users", users, c => c.Users);

                var measurements = new List<UserBodyMeasurement>
                {
                    NewMeasurement(1, 4, 160, 50, 84, 64, 88, Gender.Female, "S", now),
                    NewMeasurement(2, 5, 174, 70, 96, 82, 94, Gender.Male, "L", now),
                    NewMeasurement(3, 6, 164, 54, 88, 68, 92, Gender.Female, "M", now),
                    NewMeasurement(4, 7, 180, 78, 101, 86, 99, Gender.Male, "XL", now),
                    NewMeasurement(5, 8, 158, 48, 82, 62, 86, Gender.Female, "S", now),
                    NewMeasurement(6, 9, 166, 56, 90, 70, 94, Gender.Female, "M", now),
                    NewMeasurement(7, 10, 170, 66, 94, 78, 92, Gender.Male, "M", now),
                    NewMeasurement(8, 11, 168, 58, 91, 72, 96, Gender.Female, "M", now),
                    NewMeasurement(9, 12, 176, 74, 100, 84, 98, Gender.Male, "L", now),
                    NewMeasurement(10, 13, 162, 52, 86, 66, 90, Gender.Female, "S", now),
                    NewMeasurement(11, 14, 165, 55, 89, 68, 92, Gender.Female, "M", now),
                    NewMeasurement(12, 15, 172, 69, 97, 81, 95, Gender.Male, "L", now)
                };
                InsertWithIdentity(context, "UserBodyMeasurements", measurements, c => c.UserBodyMeasurements);

                var addresses = new List<Address>
                {
                    NewAddress(1, 4, "Mai Anh", "0912000004", "Ho Chi Minh", "District 1", "Ben Nghe", "12 Le Loi", true, now),
                    NewAddress(2, 5, "Hoang Nam", "0912000005", "Ha Noi", "Ba Dinh", "Doi Can", "25 Doi Can", true, now),
                    NewAddress(3, 6, "Linh Chi", "0912000006", "Da Nang", "Hai Chau", "Thach Thang", "88 Bach Dang", true, now),
                    NewAddress(4, 7, "Tuan Kiet", "0912000007", "Can Tho", "Ninh Kieu", "An Cu", "41 Nguyen Trai", true, now),
                    NewAddress(5, 8, "Bao Ngoc", "0912000008", "Ho Chi Minh", "District 7", "Tan Phong", "15 Nguyen Luong Bang", true, now),
                    NewAddress(6, 9, "Minh Thu", "0912000009", "Da Lat", "Ward 1", "Ward 1", "10 Tran Phu", true, now),
                    NewAddress(7, 10, "Duc Anh", "0912000010", "Hai Phong", "Hong Bang", "Minh Khai", "70 Tran Hung Dao", true, now),
                    NewAddress(8, 11, "Yen Nhi", "0912000011", "Binh Duong", "Thu Dau Mot", "Phu Cuong", "33 Binh Duong Avenue", true, now),
                    NewAddress(9, 12, "Quang Huy", "0912000012", "Dong Nai", "Bien Hoa", "Tan Mai", "92 Vo Thi Sau", true, now),
                    NewAddress(10, 13, "Thao Vy", "0912000013", "Hue", "Hue City", "Phu Nhuan", "16 Hung Vuong", true, now),
                    NewAddress(11, 14, "Phuong Trang", "0912000014", "Nha Trang", "Loc Tho", "Loc Tho", "5 Tran Phu", true, now),
                    NewAddress(12, 4, "Mai Anh Office", "0912000004", "Ho Chi Minh", "District 3", "Vo Thi Sau", "200 Nam Ky Khoi Nghia", false, now)
                };
                InsertWithIdentity(context, "Addresses", addresses, c => c.Addresses);

                var categories = new List<Category>
                {
                    NewCategory(1, "Women Pajamas", "Soft pajama sets for women.", null, true, now),
                    NewCategory(2, "Men Pajamas", "Classic and modern pajama sets for men.", null, true, now),
                    NewCategory(3, "Night Dresses", "Elegant silk and modal night dresses.", null, true, now),
                    NewCategory(4, "Robes", "Bath robes and sleep robes.", null, true, now),
                    NewCategory(5, "Loungewear", "Comfortable homewear for daily rest.", null, true, now),
                    NewCategory(6, "Couple Sets", "Matching sleepwear for couples.", null, true, now),
                    NewCategory(7, "Accessories", "Sleep masks, slippers and socks.", null, true, now),
                    NewCategory(8, "Summer Sleepwear", "Light and breathable items.", null, true, now),
                    NewCategory(9, "Winter Sleepwear", "Warm fleece and velvet sleepwear.", null, true, now),
                    NewCategory(10, "Premium Silk", "High-end silk collection.", null, true, now)
                };
                InsertWithIdentity(context, "Categories", categories, c => c.Categories);

                var coupons = new List<Coupon>
                {
                    NewCoupon(1, "WELCOME10", "10 percent for first order.", CouponType.Percentage, 10, 100000, 300000, 100, 1, now.AddDays(-30), now.AddMonths(6), true, now),
                    NewCoupon(2, "SERENE50K", "Fixed 50k discount.", CouponType.FixedAmount, 50000, null, 400000, 200, 2, now.AddDays(-20), now.AddMonths(3), true, now),
                    NewCoupon(3, "SILK15", "Premium silk discount.", CouponType.Percentage, 15, 250000, 1000000, 80, 1, now.AddDays(-10), now.AddMonths(2), true, now),
                    NewCoupon(4, "FREESHIP30", "Shipping support.", CouponType.FixedAmount, 30000, null, 0, 500, 3, now.AddDays(-5), now.AddMonths(12), true, now),
                    NewCoupon(5, "COUPLE12", "Couple collection discount.", CouponType.Percentage, 12, 180000, 800000, 120, 1, now.AddDays(-3), now.AddMonths(3), true, now),
                    NewCoupon(6, "NIGHT20", "Night dress flash sale.", CouponType.Percentage, 20, 150000, 600000, 50, 1, now.AddDays(-2), now.AddDays(14), true, now),
                    NewCoupon(7, "VIP200K", "VIP fixed discount.", CouponType.FixedAmount, 200000, null, 2000000, 30, 1, now.AddDays(-1), now.AddMonths(2), true, now),
                    NewCoupon(8, "WINTER10", "Winter collection discount.", CouponType.Percentage, 10, 120000, 700000, 90, 2, now, now.AddMonths(4), true, now),
                    NewCoupon(9, "EXPIRED30", "Expired campaign sample.", CouponType.Percentage, 30, 300000, 900000, 20, 1, now.AddMonths(-3), now.AddMonths(-1), false, now),
                    NewCoupon(10, "STAFFTEST", "Internal testing coupon.", CouponType.FixedAmount, 10000, null, 100000, 10, 10, now, now.AddMonths(1), false, now)
                };
                InsertWithIdentity(context, "Coupons", coupons, c => c.Coupons);

                var products = new List<Product>
                {
                    NewProduct(1, "Serene Silk Pajama Set", 890000, 1, ProductStatus.Active, true, "Silk satin", Season.AllSeason, "serene-silk-pajama-set", now),
                    NewProduct(2, "Rose Lace Night Dress", 620000, 3, ProductStatus.Active, true, "Silk blend", Season.Summer, "rose-lace-night-dress", now),
                    NewProduct(3, "Men Navy Cotton Pajama", 540000, 2, ProductStatus.Active, false, "Organic cotton", Season.AllSeason, "men-navy-cotton-pajama", now),
                    NewProduct(4, "Velvet Bath Robe Cream", 790000, 4, ProductStatus.Active, true, "Velvet", Season.Winter, "velvet-bath-robe-cream", now),
                    NewProduct(5, "Modal Homewear Set", 480000, 5, ProductStatus.Active, false, "Modal", Season.Summer, "modal-homewear-set", now),
                    NewProduct(6, "Couple Striped Pajama Set", 1180000, 6, ProductStatus.Active, true, "Cotton poplin", Season.AllSeason, "couple-striped-pajama-set", now),
                    NewProduct(7, "Cloud Sleep Mask", 150000, 7, ProductStatus.Active, false, "Mulberry silk", Season.AllSeason, "cloud-sleep-mask", now),
                    NewProduct(8, "Fleece Winter Pajama", 680000, 9, ProductStatus.Active, false, "Fleece", Season.Winter, "fleece-winter-pajama", now),
                    NewProduct(9, "Mint Short Sleeve Pajama", 420000, 8, ProductStatus.Active, false, "Cotton", Season.Summer, "mint-short-sleeve-pajama", now),
                    NewProduct(10, "Premium Mulberry Silk Robe", 1290000, 10, ProductStatus.Active, true, "Mulberry silk", Season.AllSeason, "premium-mulberry-silk-robe", now),
                    NewProduct(11, "Men Charcoal Lounge Set", 590000, 5, ProductStatus.Active, false, "Bamboo cotton", Season.SpringAutumn, "men-charcoal-lounge-set", now),
                    NewProduct(12, "Ivory Slip Dress", 690000, 3, ProductStatus.Active, true, "Satin", Season.Summer, "ivory-slip-dress", now),
                    NewProduct(13, "Warm Plush Slippers", 220000, 7, ProductStatus.Active, false, "Plush", Season.Winter, "warm-plush-slippers", now),
                    NewProduct(14, "Black Classic Pajama", 730000, 2, ProductStatus.Hidden, false, "Rayon", Season.AllSeason, "black-classic-pajama", now),
                    NewProduct(15, "Limited Red Silk Set", 980000, 10, ProductStatus.OutOfStock, true, "Silk satin", Season.SpringAutumn, "limited-red-silk-set", now)
                };
                InsertWithIdentity(context, "Products", products, c => c.Products);

                var productImages = Enumerable.Range(1, 15)
                    .Select(id => new ProductImage
                    {
                        ProductImageId = id,
                        ProductId = id,
                        ImageUrl = $"https://example.com/images/sleepwear/product-{id}.jpg",
                        AltText = $"Sleepwear product {id}",
                        IsPrimary = true,
                        DisplayOrder = 0
                    })
                    .ToList();
                InsertWithIdentity(context, "ProductImages", productImages, c => c.ProductImages);

                var variants = new List<ProductVariant>
                {
                    NewVariant(1, 1, "S", "Champagne", 18, null, "SW-SILK-CHA-S", now),
                    NewVariant(2, 1, "M", "Champagne", 22, null, "SW-SILK-CHA-M", now),
                    NewVariant(3, 2, "S", "Rose", 12, null, "ND-ROSE-S", now),
                    NewVariant(4, 2, "M", "Rose", 10, null, "ND-ROSE-M", now),
                    NewVariant(5, 3, "L", "Navy", 16, null, "MN-NAVY-L", now),
                    NewVariant(6, 3, "XL", "Navy", 9, 570000, "MN-NAVY-XL", now),
                    NewVariant(7, 4, "F", "Cream", 7, null, "RB-CREAM-F", now),
                    NewVariant(8, 5, "M", "Sage", 25, null, "LW-SAGE-M", now),
                    NewVariant(9, 6, "M", "Blue Stripe", 8, null, "CP-BLUE-M", now),
                    NewVariant(10, 7, "F", "Cloud White", 40, null, "AC-MASK-WHT", now),
                    NewVariant(11, 8, "L", "Cocoa", 6, null, "FW-COCOA-L", now),
                    NewVariant(12, 9, "S", "Mint", 20, null, "SS-MINT-S", now),
                    NewVariant(13, 10, "F", "Pearl", 4, null, "PR-PEARL-F", now),
                    NewVariant(14, 11, "L", "Charcoal", 14, null, "ML-CHAR-L", now),
                    NewVariant(15, 15, "M", "Red", 0, null, "LS-RED-M", now, false)
                };
                InsertWithIdentity(context, "ProductVariants", variants, c => c.ProductVariants);

                var productFitProfiles = BuildProductFitProfiles(now);
                InsertWithIdentity(context, "ProductFitProfiles", productFitProfiles, c => c.ProductFitProfiles);

                var sizeMeasurements = BuildProductSizeMeasurements(now);
                InsertWithIdentity(context, "ProductSizeMeasurements", sizeMeasurements, c => c.ProductSizeMeasurements);

                var userFitPreferences = BuildUserFitPreferences(now);
                InsertWithIdentity(context, "UserFitPreferences", userFitPreferences, c => c.UserFitPreferences);

                var carts = Enumerable.Range(1, 12)
                    .Select(id => new Cart { CartId = id, UserId = id + 3, CreatedAt = now.AddDays(-id), UpdatedAt = now.AddHours(-id) })
                    .ToList();
                InsertWithIdentity(context, "Carts", carts, c => c.Carts);

                var cartItems = new List<CartItem>
                {
                    NewCartItem(1, 1, 1, 1, 890000, now),
                    NewCartItem(2, 1, 10, 2, 150000, now),
                    NewCartItem(3, 2, 5, 1, 540000, now),
                    NewCartItem(4, 3, 3, 1, 620000, now),
                    NewCartItem(5, 4, 9, 1, 1180000, now),
                    NewCartItem(6, 5, 12, 2, 420000, now),
                    NewCartItem(7, 6, 7, 1, 790000, now),
                    NewCartItem(8, 7, 8, 1, 480000, now),
                    NewCartItem(9, 8, 13, 1, 1290000, now),
                    NewCartItem(10, 9, 14, 1, 590000, now),
                    NewCartItem(11, 10, 11, 1, 680000, now),
                    NewCartItem(12, 11, 2, 1, 890000, now)
                };
                InsertWithIdentity(context, "CartItems", cartItems, c => c.CartItems);

                var orders = new List<Order>
                {
                    NewOrder(1, 4, 1190000, 30000, 50000, OrderStatus.Pending, PaymentMethod.COD, "Mai Anh", "0912000004", "12 Le Loi, District 1, Ho Chi Minh", now.AddHours(-8), null),
                    NewOrder(2, 5, 540000, 30000, 0, OrderStatus.Confirmed, PaymentMethod.VNPay, "Hoang Nam", "0912000005", "25 Doi Can, Ba Dinh, Ha Noi", now.AddDays(-1), null),
                    NewOrder(3, 6, 620000, 30000, 30000, OrderStatus.Processing, PaymentMethod.Momo, "Linh Chi", "0912000006", "88 Bach Dang, Da Nang", now.AddDays(-2), null),
                    NewOrder(4, 7, 1180000, 0, 100000, OrderStatus.Shipping, PaymentMethod.Banking, "Tuan Kiet", "0912000007", "41 Nguyen Trai, Can Tho", now.AddDays(-3), null),
                    NewOrder(5, 8, 840000, 30000, 0, OrderStatus.Delivered, PaymentMethod.COD, "Bao Ngoc", "0912000008", "15 Nguyen Luong Bang, Ho Chi Minh", now.AddDays(-5), null),
                    NewOrder(6, 9, 790000, 30000, 0, OrderStatus.Completed, PaymentMethod.VNPay, "Minh Thu", "0912000009", "10 Tran Phu, Da Lat", now.AddDays(-10), null),
                    NewOrder(7, 10, 480000, 30000, 0, OrderStatus.Completed, PaymentMethod.COD, "Duc Anh", "0912000010", "70 Tran Hung Dao, Hai Phong", now.AddDays(-12), null),
                    NewOrder(8, 11, 1290000, 0, 200000, OrderStatus.Completed, PaymentMethod.Banking, "Yen Nhi", "0912000011", "33 Binh Duong Avenue, Binh Duong", now.AddDays(-15), 7),
                    NewOrder(9, 12, 590000, 30000, 0, OrderStatus.Cancelled, PaymentMethod.COD, "Quang Huy", "0912000012", "92 Vo Thi Sau, Dong Nai", now.AddDays(-18), null, "Customer changed size request."),
                    NewOrder(10, 13, 680000, 30000, 68000, OrderStatus.Refunded, PaymentMethod.VNPay, "Thao Vy", "0912000013", "16 Hung Vuong, Hue", now.AddDays(-21), 8, "Refunded after fabric defect report."),
                    NewOrder(11, 14, 890000, 30000, 0, OrderStatus.Completed, PaymentMethod.Momo, "Phuong Trang", "0912000014", "5 Tran Phu, Nha Trang", now.AddDays(-25), null),
                    NewOrder(12, 4, 620000, 30000, 0, OrderStatus.Completed, PaymentMethod.COD, "Mai Anh Office", "0912000004", "200 Nam Ky Khoi Nghia, Ho Chi Minh", now.AddDays(-30), null),
                    NewOrder(13, 5, 1180000, 0, 141600, OrderStatus.Completed, PaymentMethod.VNPay, "Hoang Nam", "0912000005", "25 Doi Can, Ha Noi", now.AddDays(-36), 5),
                    NewOrder(14, 6, 150000, 30000, 0, OrderStatus.Completed, PaymentMethod.COD, "Linh Chi", "0912000006", "88 Bach Dang, Da Nang", now.AddDays(-40), null),
                    NewOrder(15, 8, 420000, 30000, 50000, OrderStatus.Completed, PaymentMethod.Banking, "Bao Ngoc", "0912000008", "15 Nguyen Luong Bang, Ho Chi Minh", now.AddDays(-45), 2)
                };
                InsertWithIdentity(context, "Orders", orders, c => c.Orders);

                var orderDetails = new List<OrderDetail>
                {
                    NewOrderDetail(1, 1, 1, 1, 890000, "Serene Silk Pajama Set", "S", "Champagne"),
                    NewOrderDetail(2, 1, 10, 2, 150000, "Cloud Sleep Mask", "F", "Cloud White"),
                    NewOrderDetail(3, 2, 5, 1, 540000, "Men Navy Cotton Pajama", "L", "Navy"),
                    NewOrderDetail(4, 3, 3, 1, 620000, "Rose Lace Night Dress", "S", "Rose"),
                    NewOrderDetail(5, 4, 9, 1, 1180000, "Couple Striped Pajama Set", "M", "Blue Stripe"),
                    NewOrderDetail(6, 5, 12, 2, 420000, "Mint Short Sleeve Pajama", "S", "Mint"),
                    NewOrderDetail(7, 6, 7, 1, 790000, "Velvet Bath Robe Cream", "F", "Cream"),
                    NewOrderDetail(8, 7, 8, 1, 480000, "Modal Homewear Set", "M", "Sage"),
                    NewOrderDetail(9, 8, 13, 1, 1290000, "Premium Mulberry Silk Robe", "F", "Pearl"),
                    NewOrderDetail(10, 9, 14, 1, 590000, "Men Charcoal Lounge Set", "L", "Charcoal"),
                    NewOrderDetail(11, 10, 11, 1, 680000, "Fleece Winter Pajama", "L", "Cocoa"),
                    NewOrderDetail(12, 11, 2, 1, 890000, "Serene Silk Pajama Set", "M", "Champagne"),
                    NewOrderDetail(13, 12, 4, 1, 620000, "Rose Lace Night Dress", "M", "Rose"),
                    NewOrderDetail(14, 13, 9, 1, 1180000, "Couple Striped Pajama Set", "M", "Blue Stripe"),
                    NewOrderDetail(15, 14, 10, 1, 150000, "Cloud Sleep Mask", "F", "Cloud White"),
                    NewOrderDetail(16, 15, 12, 1, 420000, "Mint Short Sleeve Pajama", "S", "Mint")
                };
                InsertWithIdentity(context, "OrderDetails", orderDetails, c => c.OrderDetails);

                var payments = new List<PaymentTransaction>
                {
                    NewPayment(1, 1, PaymentMethod.COD, 1170000, PaymentStatus.Pending, "COD-0001", now.AddHours(-8), null),
                    NewPayment(2, 2, PaymentMethod.VNPay, 570000, PaymentStatus.Paid, "VNP-0002", now.AddDays(-1), now.AddDays(-1)),
                    NewPayment(3, 3, PaymentMethod.Momo, 620000, PaymentStatus.Paid, "MOMO-0003", now.AddDays(-2), now.AddDays(-2)),
                    NewPayment(4, 4, PaymentMethod.Banking, 1080000, PaymentStatus.Paid, "BANK-0004", now.AddDays(-3), now.AddDays(-3)),
                    NewPayment(5, 5, PaymentMethod.COD, 870000, PaymentStatus.Pending, "COD-0005", now.AddDays(-5), null),
                    NewPayment(6, 6, PaymentMethod.VNPay, 820000, PaymentStatus.Paid, "VNP-0006", now.AddDays(-10), now.AddDays(-10)),
                    NewPayment(7, 7, PaymentMethod.COD, 510000, PaymentStatus.Paid, "COD-0007", now.AddDays(-12), now.AddDays(-11)),
                    NewPayment(8, 8, PaymentMethod.Banking, 1090000, PaymentStatus.Paid, "BANK-0008", now.AddDays(-15), now.AddDays(-15)),
                    NewPayment(9, 9, PaymentMethod.COD, 620000, PaymentStatus.Failed, "COD-0009", now.AddDays(-18), null),
                    NewPayment(10, 10, PaymentMethod.VNPay, 642000, PaymentStatus.Refunded, "VNP-0010", now.AddDays(-21), now.AddDays(-21)),
                    NewPayment(11, 11, PaymentMethod.Momo, 920000, PaymentStatus.Paid, "MOMO-0011", now.AddDays(-25), now.AddDays(-25)),
                    NewPayment(12, 12, PaymentMethod.COD, 650000, PaymentStatus.Paid, "COD-0012", now.AddDays(-30), now.AddDays(-29)),
                    NewPayment(13, 13, PaymentMethod.VNPay, 1038400, PaymentStatus.Paid, "VNP-0013", now.AddDays(-36), now.AddDays(-36)),
                    NewPayment(14, 14, PaymentMethod.COD, 180000, PaymentStatus.Paid, "COD-0014", now.AddDays(-40), now.AddDays(-39)),
                    NewPayment(15, 15, PaymentMethod.Banking, 400000, PaymentStatus.Paid, "BANK-0015", now.AddDays(-45), now.AddDays(-45))
                };
                InsertWithIdentity(context, "PaymentTransactions", payments, c => c.PaymentTransactions);

                var reviews = new List<Review>
                {
                    NewReview(1, 1, 4, 12, 5, "Silk feels cool and smooth. Size S fits me well.", ReviewStatus.Approved, now.AddDays(-28)),
                    NewReview(2, 2, 6, 12, 5, "Elegant lace, good for summer nights.", ReviewStatus.Approved, now.AddDays(-27)),
                    NewReview(3, 6, 5, 13, 5, "Couple set looks cute and comfortable.", ReviewStatus.Approved, now.AddDays(-26)),
                    NewReview(4, 7, 6, 14, 4, "Sleep mask blocks light nicely.", ReviewStatus.Approved, now.AddDays(-25)),
                    NewReview(5, 9, 8, 15, 4, "Mint color is fresh and soft.", ReviewStatus.Approved, now.AddDays(-24)),
                    NewReview(6, 4, 9, 6, 5, "Robe is warm and premium.", ReviewStatus.Approved, now.AddDays(-9)),
                    NewReview(7, 5, 10, 7, 4, "Good daily loungewear.", ReviewStatus.Approved, now.AddDays(-8)),
                    NewReview(8, 10, 11, 8, 5, "Luxury robe, worth the price.", ReviewStatus.Approved, now.AddDays(-7)),
                    NewReview(9, 11, 12, 9, 3, "Comfortable but color is darker than expected.", ReviewStatus.Pending, now.AddDays(-6)),
                    NewReview(10, 8, 13, 10, 2, "One sleeve seam had a defect.", ReviewStatus.Rejected, now.AddDays(-5)),
                    NewReview(11, 1, 14, 11, 5, "Bought for a gift, packaging was neat.", ReviewStatus.Approved, now.AddDays(-4)),
                    NewReview(12, 3, 5, 2, 4, "Cotton is breathable for men.", ReviewStatus.Approved, now.AddDays(-3))
                };
                InsertWithIdentity(context, "Reviews", reviews, c => c.Reviews);

                var tryOns = new List<TryOnResult>
                {
                    NewTryOn(1, 4, 1, TryOnStatus.Completed, "S", 0.94, 6400, now.AddDays(-20)),
                    NewTryOn(2, 6, 2, TryOnStatus.Completed, "S", 0.91, 7200, now.AddDays(-19)),
                    NewTryOn(3, 8, 12, TryOnStatus.Completed, "M", 0.87, 6900, now.AddDays(-18)),
                    NewTryOn(4, 9, 10, TryOnStatus.Processing, null, null, null, now.AddHours(-2)),
                    NewTryOn(5, 11, 4, TryOnStatus.Completed, "M", 0.82, 8100, now.AddDays(-14)),
                    NewTryOn(6, 13, 15, TryOnStatus.Failed, null, null, 3000, now.AddDays(-13), "Uploaded image was too dark."),
                    NewTryOn(7, 14, 1, TryOnStatus.Completed, "M", 0.89, 7600, now.AddDays(-12)),
                    NewTryOn(8, 5, 3, TryOnStatus.Completed, "L", 0.86, 7000, now.AddDays(-11)),
                    NewTryOn(9, 10, 11, TryOnStatus.Completed, "M", 0.83, 6800, now.AddDays(-10)),
                    NewTryOn(10, 12, 8, TryOnStatus.Processing, null, null, null, now.AddHours(-1))
                };
                InsertWithIdentity(context, "TryOnResults", tryOns, c => c.TryOnResults);

                var fitRecommendations = BuildSeedFitRecommendations(now);
                InsertWithIdentity(context, "FitRecommendationResults", fitRecommendations, c => c.FitRecommendationResults);

                var refreshTokens = Enumerable.Range(1, 10)
                    .Select(id => new RefreshToken
                    {
                        RefreshTokenId = id,
                        UserId = id + 3,
                        TokenHash = $"seed-refresh-token-{id:D2}",
                        ExpiresAt = now.AddDays(-id),
                        RevokedAt = now.AddDays(-id + 1),
                        CreatedAt = now.AddDays(-id - 30),
                        CreatedByIp = "127.0.0.1",
                        RevokedByIp = "127.0.0.1"
                    })
                    .ToList();
                InsertWithIdentity(context, "RefreshTokens", refreshTokens, c => c.RefreshTokens);

                var emailTokens = Enumerable.Range(1, 10)
                    .Select(id => new EmailVerificationToken
                    {
                        EmailVerificationTokenId = id,
                        UserId = id + 3,
                        TokenHash = $"seed-email-token-{id:D2}",
                        ExpiresAt = now.AddDays(-id),
                        UsedAt = now.AddDays(-id),
                        CreatedAt = now.AddDays(-id - 20)
                    })
                    .ToList();
                InsertWithIdentity(context, "EmailVerificationTokens", emailTokens, c => c.EmailVerificationTokens);

                var passwordTokens = Enumerable.Range(1, 10)
                    .Select(id => new PasswordResetToken
                    {
                        PasswordResetTokenId = id,
                        UserId = id + 3,
                        TokenHash = $"seed-password-token-{id:D2}",
                        ExpiresAt = now.AddDays(-id),
                        UsedAt = id % 2 == 0 ? now.AddDays(-id) : null,
                        CreatedAt = now.AddDays(-id - 10)
                    })
                    .ToList();
                InsertWithIdentity(context, "PasswordResetTokens", passwordTokens, c => c.PasswordResetTokens);

                transaction.Commit();
            });
        }

        private static User NewUser(int id, string email, string password, string fullName, string phone, UserRole role, Gender gender, DateTime createdAt, bool isActive = true)
        {
            return new User
            {
                UserId = id,
                Email = email,
                Password = HashPassword(password),
                FullName = fullName,
                Phone = phone,
                Role = role,
                Gender = gender,
                IsActive = isActive,
                IsEmailVerified = true,
                EmailVerifiedAt = createdAt.AddDays(1),
                SecurityStamp = Guid.NewGuid().ToString("N"),
                LastLoginAt = isActive ? DateTime.UtcNow.AddDays(-id) : null,
                CreatedAt = createdAt
            };
        }

        private static UserBodyMeasurement NewMeasurement(int id, int userId, decimal height, decimal weight, decimal chest, decimal waist, decimal hip, Gender gender, string size, DateTime now)
        {
            return new UserBodyMeasurement
            {
                MeasurementId = id,
                UserId = userId,
                Height = height,
                Weight = weight,
                Chest = chest,
                Waist = waist,
                Hip = hip,
                Gender = gender,
                SuggestedSize = size,
                UpdatedAt = now
            };
        }

        private static Address NewAddress(int id, int userId, string receiver, string phone, string province, string district, string ward, string detail, bool isDefault, DateTime now)
        {
            return new Address
            {
                AddressId = id,
                UserId = userId,
                ReceiverName = receiver,
                Phone = phone,
                Province = province,
                District = district,
                Ward = ward,
                DetailAddress = detail,
                IsDefault = isDefault,
                CreatedAt = now
            };
        }

        private static Category NewCategory(int id, string name, string description, int? parentId, bool isActive, DateTime now)
        {
            return new Category
            {
                CategoryId = id,
                CategoryName = name,
                Description = description,
                ImageUrl = $"https://example.com/images/categories/category-{id}.jpg",
                ParentCategoryId = parentId,
                IsActive = isActive,
                CreatedAt = now
            };
        }

        private static Coupon NewCoupon(int id, string code, string description, CouponType type, decimal value, decimal? maxDiscount, decimal? minOrder, int? maxUsage, int maxPerUser, DateTime start, DateTime end, bool isActive, DateTime now)
        {
            return new Coupon
            {
                CouponId = id,
                Code = code,
                Description = description,
                Type = type,
                DiscountValue = value,
                MaxDiscountAmount = maxDiscount,
                MinOrderValue = minOrder,
                MaxUsageCount = maxUsage,
                MaxUsagePerUser = maxPerUser,
                StartDate = start,
                EndDate = end,
                IsActive = isActive,
                CreatedAt = now
            };
        }

        private static Product NewProduct(int id, string name, decimal price, int categoryId, ProductStatus status, bool featured, string material, Season season, string slug, DateTime now)
        {
            return new Product
            {
                ProductId = id,
                Name = name,
                Description = $"{name} for comfortable sleepwear shopping demo flow.",
                Price = price,
                ThumbnailUrl = $"https://example.com/images/sleepwear/product-{id}.jpg",
                CategoryId = categoryId,
                Status = status,
                Brand = "Serene",
                Slug = slug,
                MaterialName = material,
                IsFeatured = featured,
                CareInstructions = "Gentle wash below 30C. Do not bleach. Air dry in shade.",
                Style = "Relaxed fit",
                Pattern = id % 2 == 0 ? "Solid" : "Soft pattern",
                Thickness = season == Season.Winter ? 4 : 2,
                Season = season,
                TryOnImageUrl = $"https://example.com/images/tryon/product-{id}.png",
                CreatedAt = now.AddDays(-id)
            };
        }

        private static ProductVariant NewVariant(int id, int productId, string size, string color, int stock, decimal? priceOverride, string sku, DateTime now, bool isActive = true)
        {
            return new ProductVariant
            {
                VariantId = id,
                ProductId = productId,
                Size = size,
                Color = color,
                StockQuantity = stock,
                PriceOverride = priceOverride,
                ImageUrl = $"https://example.com/images/sleepwear/variant-{id}.jpg",
                SKU = sku,
                IsActive = isActive,
                CreatedAt = now
            };
        }

        private static CartItem NewCartItem(int id, int cartId, int variantId, int quantity, decimal unitPrice, DateTime now)
        {
            return new CartItem
            {
                CartItemId = id,
                CartId = cartId,
                VariantId = variantId,
                Quantity = quantity,
                UnitPrice = unitPrice,
                AddedAt = now.AddHours(-id)
            };
        }

        private static Order NewOrder(int id, int userId, decimal subTotal, decimal shippingFee, decimal discount, OrderStatus status, PaymentMethod method, string receiver, string phone, string address, DateTime orderDate, int? couponId, string? cancelReason = null)
        {
            return new Order
            {
                OrderId = id,
                UserId = userId,
                SubTotal = subTotal,
                ShippingFee = shippingFee,
                DiscountAmount = discount,
                TotalPrice = subTotal + shippingFee - discount,
                Status = status,
                PaymentMethod = method,
                ReceiverName = receiver,
                ReceiverPhone = phone,
                ShippingAddress = address,
                OrderDate = orderDate,
                PaidAt = status is OrderStatus.Delivered or OrderStatus.Completed or OrderStatus.Refunded ? orderDate.AddMinutes(10) : null,
                ShippedAt = status is OrderStatus.Shipping or OrderStatus.Delivered or OrderStatus.Completed ? orderDate.AddDays(1) : null,
                DeliveredAt = status is OrderStatus.Delivered or OrderStatus.Completed ? orderDate.AddDays(3) : null,
                CancelledAt = status == OrderStatus.Cancelled ? orderDate.AddDays(1) : null,
                CancelReason = cancelReason,
                CouponId = couponId,
                CreatedAt = orderDate
            };
        }

        private static OrderDetail NewOrderDetail(int id, int orderId, int variantId, int quantity, decimal unitPrice, string productName, string size, string color)
        {
            return new OrderDetail
            {
                OrderDetailId = id,
                OrderId = orderId,
                VariantId = variantId,
                Quantity = quantity,
                UnitPrice = unitPrice,
                TotalPrice = quantity * unitPrice,
                ProductName = productName,
                Size = size,
                Color = color
            };
        }

        private static PaymentTransaction NewPayment(int id, int orderId, PaymentMethod method, decimal amount, PaymentStatus status, string gatewayId, DateTime createdAt, DateTime? paidAt)
        {
            return new PaymentTransaction
            {
                PaymentTransactionId = id,
                OrderId = orderId,
                PaymentMethod = method,
                Amount = amount,
                Status = status,
                GatewayTransactionId = gatewayId,
                ResponseCode = status == PaymentStatus.Failed ? "FAILED" : "00",
                ResponseMessage = status.ToString(),
                PaymentUrl = method == PaymentMethod.COD ? null : $"https://example.com/payments/{gatewayId}",
                CreatedAt = createdAt,
                PaidAt = paidAt
            };
        }

        private static Review NewReview(int id, int productId, int userId, int orderId, int rating, string comment, ReviewStatus status, DateTime createdAt)
        {
            return new Review
            {
                ReviewId = id,
                ProductId = productId,
                UserId = userId,
                OrderId = orderId,
                Rating = rating,
                Comment = comment,
                Status = status,
                AdminReply = status == ReviewStatus.Approved ? "Thank you for shopping with Serene." : null,
                RepliedAt = status == ReviewStatus.Approved ? createdAt.AddDays(1) : null,
                CreatedAt = createdAt
            };
        }

        private static TryOnResult NewTryOn(int id, int userId, int productId, TryOnStatus status, string? size, double? confidence, long? processingMs, DateTime createdAt, string? error = null)
        {
            return new TryOnResult
            {
                TryOnResultId = id,
                UserId = userId,
                ProductId = productId,
                UserImageUrl = $"https://example.com/images/users/user-{userId}-tryon.jpg",
                ResultImageUrl = status == TryOnStatus.Completed ? $"https://example.com/images/tryon/results/result-{id}.jpg" : null,
                RecommendedSize = size,
                ConfidenceScore = confidence,
                ProcessingTimeMs = processingMs,
                ErrorMessage = error,
                Status = status,
                CreatedAt = createdAt
            };
        }

        private static void SeedFitMvpDataIfMissing(AppDbContext context)
        {
            var now = DateTime.UtcNow;
            var strategy = context.Database.CreateExecutionStrategy();

            strategy.Execute(() =>
            {
                using var transaction = context.Database.BeginTransaction();

                if (!context.ProductFitProfiles.IgnoreQueryFilters().Any() && context.Products.IgnoreQueryFilters().Any())
                    InsertWithIdentity(context, "ProductFitProfiles", BuildProductFitProfiles(now), c => c.ProductFitProfiles);

                if (!context.ProductSizeMeasurements.IgnoreQueryFilters().Any() && context.Products.IgnoreQueryFilters().Any())
                    InsertWithIdentity(context, "ProductSizeMeasurements", BuildProductSizeMeasurements(now), c => c.ProductSizeMeasurements);

                if (!context.UserFitPreferences.IgnoreQueryFilters().Any() && context.Users.IgnoreQueryFilters().Any(u => u.Role == UserRole.Customer))
                    InsertWithIdentity(context, "UserFitPreferences", BuildUserFitPreferences(now), c => c.UserFitPreferences);

                if (!context.FitRecommendationResults.IgnoreQueryFilters().Any() &&
                    context.TryOnResults.IgnoreQueryFilters().Any() &&
                    context.ProductFitProfiles.IgnoreQueryFilters().Any())
                {
                    InsertWithIdentity(context, "FitRecommendationResults", BuildSeedFitRecommendations(now), c => c.FitRecommendationResults);
                }

                transaction.Commit();
            });
        }

        private static List<ProductFitProfile> BuildProductFitProfiles(DateTime now)
        {
            return new List<ProductFitProfile>
            {
                NewFitProfile(1, 1, GarmentType.PajamaSet, ProductFitType.Regular, FabricStretch.Low, FabricThickness.Light, FabricDrape.Flowy, 9, 6, 3, 3, "Silk satin regular pajama with cool touch and low stretch.", now),
                NewFitProfile(2, 2, GarmentType.NightDress, ProductFitType.Slim, FabricStretch.Low, FabricThickness.Thin, FabricDrape.Flowy, 8, 7, 2, 2, "Slim lace night dress, choose safer size when between sizes.", now),
                NewFitProfile(3, 3, GarmentType.PajamaSet, ProductFitType.Regular, FabricStretch.Medium, FabricThickness.Light, FabricDrape.Normal, 8, 9, 4, 6, "Breathable cotton pajama for regular comfort.", now),
                NewFitProfile(4, 4, GarmentType.Robe, ProductFitType.Relaxed, FabricStretch.Low, FabricThickness.Thick, FabricDrape.Structured, 9, 4, 9, 2, "Warm relaxed robe with generous wrap fit.", now),
                NewFitProfile(5, 5, GarmentType.PajamaSet, ProductFitType.Relaxed, FabricStretch.High, FabricThickness.Light, FabricDrape.Flowy, 9, 9, 3, 8, "Soft modal homewear with high stretch and relaxed sleep comfort.", now),
                NewFitProfile(6, 6, GarmentType.PajamaSet, ProductFitType.Oversize, FabricStretch.Medium, FabricThickness.Light, FabricDrape.Normal, 8, 8, 4, 5, "Oversize couple pajama, size down for neater fit.", now),
                NewFitProfile(7, 7, GarmentType.Top, ProductFitType.Relaxed, FabricStretch.None, FabricThickness.Light, FabricDrape.Normal, 10, 7, 3, 1, "Accessory item, size analysis is not required.", now),
                NewFitProfile(8, 8, GarmentType.PajamaSet, ProductFitType.Relaxed, FabricStretch.Medium, FabricThickness.Thick, FabricDrape.Structured, 9, 5, 9, 5, "Warm fleece pajama with relaxed winter comfort.", now),
                NewFitProfile(9, 9, GarmentType.PajamaSet, ProductFitType.Regular, FabricStretch.Medium, FabricThickness.Light, FabricDrape.Normal, 8, 9, 2, 6, "Short sleeve summer pajama with easy regular fit.", now),
                NewFitProfile(10, 10, GarmentType.Robe, ProductFitType.Relaxed, FabricStretch.Low, FabricThickness.Light, FabricDrape.Flowy, 10, 7, 3, 2, "Premium silk robe with relaxed drape.", now),
                NewFitProfile(11, 11, GarmentType.PajamaSet, ProductFitType.Regular, FabricStretch.Medium, FabricThickness.Medium, FabricDrape.Normal, 8, 8, 5, 6, "Men lounge set with balanced regular fit.", now),
                NewFitProfile(12, 12, GarmentType.NightDress, ProductFitType.Slim, FabricStretch.Low, FabricThickness.Thin, FabricDrape.Flowy, 8, 7, 2, 2, "Satin slip dress, low stretch and body-skimming silhouette.", now),
                NewFitProfile(13, 13, GarmentType.Bottom, ProductFitType.Regular, FabricStretch.Medium, FabricThickness.Thick, FabricDrape.Structured, 9, 4, 8, 5, "Accessory item, comfort mainly depends on foot size.", now),
                NewFitProfile(14, 14, GarmentType.PajamaSet, ProductFitType.Regular, FabricStretch.Low, FabricThickness.Medium, FabricDrape.Normal, 7, 7, 4, 3, "Classic pajama with low-stretch rayon.", now),
                NewFitProfile(15, 15, GarmentType.PajamaSet, ProductFitType.Oversize, FabricStretch.Low, FabricThickness.Light, FabricDrape.Flowy, 9, 6, 3, 2, "Limited silk set with intentionally roomy silhouette.", now)
            };
        }

        private static ProductFitProfile NewFitProfile(
            int id,
            int productId,
            GarmentType garmentType,
            ProductFitType fitType,
            FabricStretch stretch,
            FabricThickness thickness,
            FabricDrape drape,
            int softness,
            int breathability,
            int warmth,
            int stretchScore,
            string notes,
            DateTime now)
        {
            return new ProductFitProfile
            {
                ProductFitProfileId = id,
                ProductId = productId,
                GarmentType = garmentType,
                FitType = fitType,
                FabricStretch = stretch,
                FabricThickness = thickness,
                FabricDrape = drape,
                SoftnessScore = softness,
                BreathabilityScore = breathability,
                WarmthScore = warmth,
                StretchScore = stretchScore,
                Notes = notes,
                CreatedAt = now
            };
        }

        private static List<ProductSizeMeasurement> BuildProductSizeMeasurements(DateTime now)
        {
            var id = 1;
            var measurements = new List<ProductSizeMeasurement>();

            AddSizeSet(measurements, ref id, 1, now, new[]
            {
                Size("S", 92, 38, 55, 62, 62, 82, 96, 56, 92, 66, "Regular silk pajama size S."),
                Size("M", 98, 40, 56, 64, 66, 88, 102, 58, 94, 68, "Regular silk pajama size M."),
                Size("L", 104, 42, 57, 66, 70, 94, 108, 60, 96, 70, "Regular silk pajama size L."),
                Size("XL", 110, 44, 58, 68, 74, 100, 114, 62, 98, 72, "Regular silk pajama size XL.")
            });

            AddSizeSet(measurements, ref id, 2, now, new[]
            {
                Size("S", 86, 34, null, 88, 64, 78, 92, null, null, null, "Slim satin night dress size S."),
                Size("M", 92, 36, null, 90, 68, 84, 98, null, null, null, "Slim satin night dress size M."),
                Size("L", 98, 38, null, 92, 72, 90, 104, null, null, null, "Slim satin night dress size L."),
                Size("XL", 104, 40, null, 94, 76, 96, 110, null, null, null, "Slim satin night dress size XL.")
            });

            AddSizeSet(measurements, ref id, 3, now, new[]
            {
                Size("M", 100, 43, 57, 70, 72, 90, 100, 60, 98, 73, "Men cotton pajama size M."),
                Size("L", 106, 45, 58, 72, 78, 96, 106, 63, 100, 75, "Men cotton pajama size L."),
                Size("XL", 112, 47, 59, 74, 84, 102, 112, 66, 102, 77, "Men cotton pajama size XL."),
                Size("XXL", 118, 49, 60, 76, 90, 108, 118, 69, 104, 79, "Men cotton pajama size XXL.")
            });

            AddSizeSet(measurements, ref id, 4, now, new[]
            {
                Size("F", 120, 48, 58, 105, null, null, 120, null, null, null, "Free-size relaxed robe wrap fit.")
            });

            AddSizeSet(measurements, ref id, 5, now, new[]
            {
                Size("S", 90, 37, 20, 58, 62, 84, 96, 56, 88, 62, "Stretch modal homewear size S."),
                Size("M", 96, 39, 21, 60, 66, 90, 102, 58, 90, 64, "Stretch modal homewear size M."),
                Size("L", 102, 41, 22, 62, 70, 96, 108, 60, 92, 66, "Stretch modal homewear size L."),
                Size("XL", 108, 43, 23, 64, 74, 102, 114, 62, 94, 68, "Stretch modal homewear size XL.")
            });

            AddSizeSet(measurements, ref id, 6, now, new[]
            {
                Size("S", 104, 43, 56, 66, 66, 90, 104, 62, 94, 68, "Oversize couple pajama size S."),
                Size("M", 112, 46, 57, 69, 72, 98, 112, 66, 98, 71, "Oversize couple pajama size M."),
                Size("L", 120, 49, 58, 72, 78, 106, 120, 70, 102, 74, "Oversize couple pajama size L."),
                Size("XL", 128, 52, 59, 75, 84, 114, 128, 74, 106, 77, "Oversize couple pajama size XL.")
            });

            AddSizeSet(measurements, ref id, 7, now, new[]
            {
                Size("F", null, null, null, null, null, null, null, null, null, null, "Accessory free size.")
            });

            AddSizeSet(measurements, ref id, 8, now, new[]
            {
                Size("M", 100, 41, 57, 66, 68, 90, 104, 62, 96, 70, "Warm fleece pajama size M."),
                Size("L", 108, 44, 58, 69, 74, 98, 112, 66, 100, 73, "Warm fleece pajama size L."),
                Size("XL", 116, 47, 59, 72, 80, 106, 120, 70, 104, 76, "Warm fleece pajama size XL.")
            });

            AddSizeSet(measurements, ref id, 9, now, new[]
            {
                Size("S", 92, 38, 20, 60, 62, 84, 96, 58, 42, 15, "Summer short pajama size S."),
                Size("M", 98, 40, 21, 62, 66, 90, 102, 60, 44, 16, "Summer short pajama size M."),
                Size("L", 104, 42, 22, 64, 70, 96, 108, 62, 46, 17, "Summer short pajama size L."),
                Size("XL", 110, 44, 23, 66, 74, 102, 114, 64, 48, 18, "Summer short pajama size XL.")
            });

            AddSizeSet(measurements, ref id, 10, now, new[]
            {
                Size("F", 118, 46, 56, 110, null, null, 118, null, null, null, "Premium silk robe free size.")
            });

            AddSizeSet(measurements, ref id, 11, now, new[]
            {
                Size("M", 100, 43, 57, 70, 72, 90, 100, 60, 98, 73, "Men lounge set size M."),
                Size("L", 106, 45, 58, 72, 78, 96, 106, 63, 100, 75, "Men lounge set size L."),
                Size("XL", 112, 47, 59, 74, 84, 102, 112, 66, 102, 77, "Men lounge set size XL.")
            });

            AddSizeSet(measurements, ref id, 12, now, new[]
            {
                Size("S", 84, 33, null, 86, 62, 76, 90, null, null, null, "Low-stretch satin slip dress size S."),
                Size("M", 90, 35, null, 88, 66, 82, 96, null, null, null, "Low-stretch satin slip dress size M."),
                Size("L", 96, 37, null, 90, 70, 88, 102, null, null, null, "Low-stretch satin slip dress size L."),
                Size("XL", 102, 39, null, 92, 74, 94, 108, null, null, null, "Low-stretch satin slip dress size XL.")
            });

            AddSizeSet(measurements, ref id, 13, now, new[]
            {
                Size("F", null, null, null, null, null, null, null, null, null, null, "Accessory free size.")
            });

            AddSizeSet(measurements, ref id, 14, now, new[]
            {
                Size("M", 98, 40, 56, 66, 68, 88, 102, 60, 96, 70, "Classic low-stretch pajama size M."),
                Size("L", 104, 42, 57, 68, 72, 94, 108, 62, 98, 72, "Classic low-stretch pajama size L."),
                Size("XL", 110, 44, 58, 70, 76, 100, 114, 64, 100, 74, "Classic low-stretch pajama size XL.")
            });

            AddSizeSet(measurements, ref id, 15, now, new[]
            {
                Size("S", 104, 42, 56, 66, 66, 88, 104, 62, 94, 68, "Limited oversize silk set size S."),
                Size("M", 112, 45, 57, 69, 72, 96, 112, 66, 98, 71, "Limited oversize silk set size M."),
                Size("L", 120, 48, 58, 72, 78, 104, 120, 70, 102, 74, "Limited oversize silk set size L.")
            });

            return measurements;
        }

        private static void AddSizeSet(List<ProductSizeMeasurement> measurements, ref int id, int productId, DateTime now, IEnumerable<SizeSeed> sizes)
        {
            foreach (var size in sizes)
            {
                measurements.Add(new ProductSizeMeasurement
                {
                    ProductSizeMeasurementId = id++,
                    ProductId = productId,
                    Size = size.Size,
                    Chest = size.Chest,
                    Shoulder = size.Shoulder,
                    SleeveLength = size.SleeveLength,
                    TopLength = size.TopLength,
                    WaistRelaxed = size.WaistRelaxed,
                    WaistStretched = size.WaistStretched,
                    Hip = size.Hip,
                    Thigh = size.Thigh,
                    PantsLength = size.PantsLength,
                    Inseam = size.Inseam,
                    MeasurementNote = size.Note,
                    CreatedAt = now
                });
            }
        }

        private static SizeSeed Size(
            string size,
            decimal? chest,
            decimal? shoulder,
            decimal? sleeveLength,
            decimal? topLength,
            decimal? waistRelaxed,
            decimal? waistStretched,
            decimal? hip,
            decimal? thigh,
            decimal? pantsLength,
            decimal? inseam,
            string note)
        {
            return new SizeSeed(size, chest, shoulder, sleeveLength, topLength, waistRelaxed, waistStretched, hip, thigh, pantsLength, inseam, note);
        }

        private static UserFitPreference NewUserFitPreference(
            int id,
            int userId,
            PreferredFit preferredFit,
            bool likesOversize,
            bool avoidTightChest,
            bool avoidTightWaist,
            bool avoidTightHip,
            bool sensitiveSkin,
            string? preferredMaterials,
            string? dislikedMaterials,
            DateTime now)
        {
            return new UserFitPreference
            {
                UserFitPreferenceId = id,
                UserId = userId,
                PreferredFit = preferredFit,
                LikesOversize = likesOversize,
                AvoidTightChest = avoidTightChest,
                AvoidTightWaist = avoidTightWaist,
                AvoidTightHip = avoidTightHip,
                SensitiveSkin = sensitiveSkin,
                PreferredMaterials = preferredMaterials,
                DislikedMaterials = dislikedMaterials,
                CreatedAt = now
            };
        }

        private static List<UserFitPreference> BuildUserFitPreferences(DateTime now)
        {
            return new List<UserFitPreference>
            {
                NewUserFitPreference(1, 4, PreferredFit.Relaxed, true, false, true, true, false, "Cotton, modal, silk", "Thick fleece", now),
                NewUserFitPreference(2, 5, PreferredFit.Regular, false, false, true, false, false, "Cotton, bamboo cotton", "Low-stretch satin", now),
                NewUserFitPreference(3, 6, PreferredFit.Relaxed, false, true, true, true, true, "Modal, cotton", "Rough lace", now),
                NewUserFitPreference(4, 7, PreferredFit.Oversized, true, false, false, false, false, "Cotton poplin", null, now),
                NewUserFitPreference(5, 8, PreferredFit.Fitted, false, false, false, true, false, "Silk, satin", "Heavy fleece", now),
                NewUserFitPreference(6, 9, PreferredFit.Relaxed, true, true, true, true, true, "Modal, bamboo cotton", "Wool blend", now),
                NewUserFitPreference(7, 10, PreferredFit.Regular, false, false, true, false, false, "Cotton", null, now),
                NewUserFitPreference(8, 11, PreferredFit.Relaxed, false, true, true, true, false, "Silk, modal", "Stiff fabric", now),
                NewUserFitPreference(9, 12, PreferredFit.Regular, false, false, true, false, false, "Bamboo cotton", null, now),
                NewUserFitPreference(10, 13, PreferredFit.Fitted, false, false, false, false, false, "Satin, silk", "Fleece", now),
                NewUserFitPreference(11, 14, PreferredFit.Relaxed, true, true, true, true, true, "Cotton, modal", "Low breathability fabric", now),
                NewUserFitPreference(12, 15, PreferredFit.Regular, false, false, true, true, false, "Cotton", null, now)
            };
        }

        private static FitRecommendationResult NewFitRecommendation(
            int id,
            int userId,
            int productId,
            int? tryOnResultId,
            int? recommendedVariantId,
            int? recommendedSizeMeasurementId,
            string recommendedSize,
            string? alternativeSize,
            string fitType,
            int confidenceScore,
            int comfortScore,
            string explanation,
            string? warning,
            DateTime createdAt)
        {
            var zoneJson = $$"""
                {"chest":"perfect","waist":"relaxed","hip":"perfect","length":"slightly_long"}
                """;
            var comparisonJson = $$"""
                [{"size":"{{recommendedSize}}","comfortScore":{{comfortScore}},"fit":"{{fitType}}"},{"size":"{{alternativeSize ?? recommendedSize}}","comfortScore":{{Math.Max(comfortScore - 8, 0)}},"fit":"alternative"}]
                """;
            var inputJson = $$"""
                {"source":"seed","userId":{{userId}},"productId":{{productId}},"recommendedSizeMeasurementId":{{recommendedSizeMeasurementId?.ToString() ?? "null"}}}
                """;

            return new FitRecommendationResult
            {
                FitRecommendationResultId = id,
                UserId = userId,
                ProductId = productId,
                TryOnResultId = tryOnResultId,
                RecommendedVariantId = recommendedVariantId,
                RecommendedSize = recommendedSize,
                AlternativeSize = alternativeSize,
                FitType = fitType,
                ConfidenceScore = confidenceScore,
                ComfortScore = comfortScore,
                ZoneAnalysisJson = zoneJson,
                SizeComparisonJson = comparisonJson,
                Explanation = explanation,
                WarningMessage = warning,
                InputSnapshotJson = inputJson,
                CreatedAt = createdAt
            };
        }

        private static List<FitRecommendationResult> BuildSeedFitRecommendations(DateTime now)
        {
            return new List<FitRecommendationResult>
            {
                NewFitRecommendation(1, 4, 1, 1, 2, 1, "M", "S", "Regular", 88, 91, "Size M gives relaxed chest and hip room for sleep comfort.", null, now.AddDays(-20)),
                NewFitRecommendation(2, 6, 2, 2, 3, 3, "S", "M", "Regular", 82, 86, "Size S follows the slim night dress shape while keeping hip ease acceptable.", "Choose M if you prefer a looser night dress.", now.AddDays(-19)),
                NewFitRecommendation(3, 8, 12, 3, null, null, "M", "L", "Regular", 74, 80, "Size M is estimated from body profile, but variant-level size data is limited.", "Add exact bust and hip measurements for better confidence.", now.AddDays(-18))
            };
        }

        private sealed record SizeSeed(
            string Size,
            decimal? Chest,
            decimal? Shoulder,
            decimal? SleeveLength,
            decimal? TopLength,
            decimal? WaistRelaxed,
            decimal? WaistStretched,
            decimal? Hip,
            decimal? Thigh,
            decimal? PantsLength,
            decimal? Inseam,
            string Note);

        private static void InsertWithIdentity<T>(AppDbContext context, string tableName, List<T> entities, Func<AppDbContext, DbSet<T>> getDbSet) where T : class
        {
            if (entities.Count == 0)
                return;

#pragma warning disable EF1002
            context.Database.ExecuteSqlRaw($"SET IDENTITY_INSERT [dbo].[{tableName}] ON");
            getDbSet(context).AddRange(entities);
            context.SaveChanges();
            context.Database.ExecuteSqlRaw($"SET IDENTITY_INSERT [dbo].[{tableName}] OFF");
#pragma warning restore EF1002
        }

        private static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 100000, HashAlgorithmName.SHA256);
            byte[] hash = pbkdf2.GetBytes(32);
            byte[] hashBytes = new byte[48];
            Array.Copy(salt, 0, hashBytes, 0, 16);
            Array.Copy(hash, 0, hashBytes, 16, 32);
            return Convert.ToBase64String(hashBytes);
        }
    }
}
