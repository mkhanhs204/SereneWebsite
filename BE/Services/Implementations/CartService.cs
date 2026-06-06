using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Services.Interfaces;

namespace Services.Implementations
{
    public class CartService : ICartService
    {
        private readonly AppDbContext _context;

        public CartService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<Cart>> GetCartByUserIdAsync(int userId)
        {
            var cart = await _context.Carts
                .Include(c => c.CartItems)
                    .ThenInclude(i => i.Variant)
                        .ThenInclude(v => v.Product)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null)
            {
                cart = new Cart { UserId = userId, CreatedAt = DateTime.UtcNow };
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }

            return ServiceResult<Cart>.Ok(cart);
        }

        public async Task<ServiceResult<bool>> AddToCartAsync(int userId, int productId, int quantity, string? size = null, string? color = null)
        {
            if (quantity <= 0)
                return ServiceResult<bool>.Fail("Số lượng phải lớn hơn 0.");

            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null)
            {
                cart = new Cart { UserId = userId, CreatedAt = DateTime.UtcNow };
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }

            var variantQuery = _context.ProductVariants
                .Include(v => v.Product)
                .Where(v =>
                    v.ProductId == productId &&
                    v.IsActive &&
                    !v.IsDeleted &&
                    !v.Product.IsDeleted &&
                    v.Product.Status == ProductStatus.Active);

            if (!string.IsNullOrWhiteSpace(size))
                variantQuery = variantQuery.Where(v => v.Size == size);

            if (!string.IsNullOrWhiteSpace(color))
                variantQuery = variantQuery.Where(v => v.Color == color);

            var variant = await variantQuery.FirstOrDefaultAsync();
            if (variant == null)
                return ServiceResult<bool>.Fail("Không tìm thấy biến thể sản phẩm phù hợp.");

            if (variant.StockQuantity < quantity)
                return ServiceResult<bool>.Fail("Số lượng tồn kho không đủ.");

            var existingItem = cart.CartItems.FirstOrDefault(i => i.VariantId == variant.VariantId);

            if (existingItem != null)
            {
                if (existingItem.Quantity + quantity > variant.StockQuantity)
                    return ServiceResult<bool>.Fail("Số lượng trong giỏ vượt quá tồn kho.");

                existingItem.Quantity += quantity;
            }
            else
            {
                cart.CartItems.Add(new CartItem
                {
                    VariantId = variant.VariantId,
                    Quantity = quantity,
                    UnitPrice = variant.PriceOverride ?? variant.Product.Price,
                    AddedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();
            return ServiceResult<bool>.Ok(true, "Đã thêm vào giỏ hàng.");
        }

        public async Task<ServiceResult<bool>> UpdateCartItemAsync(int userId, int cartItemId, int quantity)
        {
            var item = await _context.CartItems
                .Include(i => i.Cart)
                .Include(i => i.Variant)
                    .ThenInclude(v => v.Product)
                .FirstOrDefaultAsync(i => i.CartItemId == cartItemId && i.Cart.UserId == userId);

            if (item == null) return ServiceResult<bool>.Fail("Không tìm thấy sản phẩm trong giỏ hàng.");

            if (quantity <= 0)
            {
                _context.CartItems.Remove(item);
            }
            else
            {
                if (!item.Variant.IsActive || item.Variant.IsDeleted || item.Variant.Product.IsDeleted || item.Variant.Product.Status != ProductStatus.Active)
                    return ServiceResult<bool>.Fail("Sản phẩm này hiện không còn được bán.");

                if (quantity > item.Variant.StockQuantity)
                    return ServiceResult<bool>.Fail("Số lượng trong giỏ vượt quá tồn kho.");

                item.Quantity = quantity;
                item.UnitPrice = item.Variant.PriceOverride ?? item.Variant.Product.Price;
            }

            await _context.SaveChangesAsync();
            return ServiceResult<bool>.Ok(true);
        }

        public async Task<ServiceResult<bool>> RemoveFromCartAsync(int userId, int cartItemId)
        {
            var item = await _context.CartItems
                .Include(i => i.Cart)
                .FirstOrDefaultAsync(i => i.CartItemId == cartItemId && i.Cart.UserId == userId);

            if (item == null) return ServiceResult<bool>.Fail("Không tìm thấy sản phẩm trong giỏ hàng.");

            _context.CartItems.Remove(item);
            await _context.SaveChangesAsync();
            return ServiceResult<bool>.Ok(true);
        }

        public async Task<ServiceResult<bool>> ClearCartAsync(int userId)
        {
            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart != null)
            {
                _context.CartItems.RemoveRange(cart.CartItems);
                await _context.SaveChangesAsync();
            }

            return ServiceResult<bool>.Ok(true);
        }
    }
}
