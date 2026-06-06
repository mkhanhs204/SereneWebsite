using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Services.Interfaces;
using System.Data;

namespace Services.Implementations
{
    public class OrderService : IOrderService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<OrderService> _logger;

        public OrderService(AppDbContext context, ILogger<OrderService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<ServiceResult<Order>> CheckoutAsync(int userId, Order order, string? couponCode = null)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var dbTransaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

                try
                {
                    _logger.LogInformation("Checkout started for user {UserId}.", userId);

                    var cart = await _context.Carts
                        .Include(c => c.CartItems)
                            .ThenInclude(i => i.Variant)
                                .ThenInclude(v => v.Product)
                        .FirstOrDefaultAsync(c => c.UserId == userId);

                    if (cart == null || !cart.CartItems.Any())
                    {
                        _logger.LogWarning("Checkout blocked because cart is empty for user {UserId}.", userId);
                        return ServiceResult<Order>.Fail("Your cart is empty.");
                    }

                    var details = new List<OrderDetail>();

                    foreach (var item in cart.CartItems)
                    {
                        var variant = item.Variant;
                        var product = variant.Product;

                        if (!variant.IsActive || variant.IsDeleted || product.IsDeleted || product.Status != ProductStatus.Active)
                        {
                            _logger.LogWarning("Checkout blocked because variant {VariantId} for product {ProductId} is unavailable.", variant.VariantId, product.ProductId);
                            return ServiceResult<Order>.Fail($"{product.Name} is no longer available.");
                        }

                        if (item.Quantity <= 0)
                        {
                            _logger.LogWarning("Checkout blocked because cart item {CartItemId} has invalid quantity {Quantity}.", item.CartItemId, item.Quantity);
                            return ServiceResult<Order>.Fail($"{product.Name} has invalid quantity.");
                        }

                        if (variant.StockQuantity < item.Quantity)
                        {
                            _logger.LogWarning("Checkout blocked because variant {VariantId} stock {StockQuantity} is below requested quantity {Quantity}.", variant.VariantId, variant.StockQuantity, item.Quantity);
                            return ServiceResult<Order>.Fail($"{product.Name} only has {variant.StockQuantity} item(s) left.");
                        }

                        var unitPrice = variant.PriceOverride ?? product.Price;
                        var beforeQuantity = variant.StockQuantity;
                        variant.StockQuantity -= item.Quantity;
                        AddInventoryLog(
                            variant.VariantId,
                            InventoryAction.Sale,
                            -item.Quantity,
                            beforeQuantity,
                            variant.StockQuantity,
                            userId,
                            $"Sale from checkout for {product.Name}.");

                        details.Add(new OrderDetail
                        {
                            VariantId = variant.VariantId,
                            Quantity = item.Quantity,
                            UnitPrice = unitPrice,
                            TotalPrice = unitPrice * item.Quantity,
                            ProductName = product.Name,
                            Size = variant.Size,
                            Color = variant.Color
                        });
                    }

                    order.UserId = userId;
                    order.OrderDate = DateTime.UtcNow;
                    order.Status = RequiresPrePayment(order.PaymentMethod)
                        ? OrderStatus.PendingPayment
                        : OrderStatus.Pending;
                    order.OrderDetails = details;
                    order.SubTotal = details.Sum(d => d.TotalPrice);
                    order.DiscountAmount = 0;

                    var normalizedCouponCode = couponCode?.Trim().ToUpperInvariant();
                    if (!string.IsNullOrWhiteSpace(normalizedCouponCode))
                    {
                        var couponResult = await ApplyCouponAsync(userId, order, normalizedCouponCode);
                        if (!couponResult.Success)
                            return ServiceResult<Order>.Fail(couponResult.Message);
                    }

                    order.TotalPrice = order.SubTotal + order.ShippingFee - order.DiscountAmount;
                    order.CreatedAt = DateTime.UtcNow;
                    order.PaymentTransaction = new PaymentTransaction
                    {
                        PaymentMethod = order.PaymentMethod,
                        Amount = order.TotalPrice,
                        Status = PaymentStatus.Pending,
                        GatewayTransactionId = CreateInitialGatewayReference(order.PaymentMethod),
                        ResponseMessage = CreateInitialPaymentMessage(order.PaymentMethod),
                        CreatedAt = DateTime.UtcNow
                    };
                    order.StatusHistories.Add(CreateStatusHistory(
                        order.OrderId,
                        null,
                        order.Status,
                        userId,
                        "Order placed by customer."));

                    _context.Orders.Add(order);
                    _context.CartItems.RemoveRange(cart.CartItems);

                    await _context.SaveChangesAsync();
                    await dbTransaction.CommitAsync();

                    _logger.LogInformation("Checkout completed for user {UserId}. Order {OrderId}, payment {PaymentMethod}, total {TotalPrice}.",
                        userId,
                        order.OrderId,
                        order.PaymentMethod,
                        order.TotalPrice);

                    return ServiceResult<Order>.Ok(order, "Order placed successfully.");
                }
                catch (Exception ex)
                {
                    await dbTransaction.RollbackAsync();
                    _logger.LogError(ex, "Checkout failed unexpectedly for user {UserId}.", userId);
                    return ServiceResult<Order>.Fail("Checkout failed. Please try again later.");
                }
            });
        }

        public async Task<ServiceResult<List<Order>>> GetUserOrdersAsync(int userId)
        {
            var orders = await _context.Orders
                .Include(o => o.Coupon)
                .Include(o => o.OrderDetails)
                    .ThenInclude(d => d.Variant)
                        .ThenInclude(v => v.Product)
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .AsNoTracking()
                .ToListAsync();

            return ServiceResult<List<Order>>.Ok(orders);
        }

        public async Task<ServiceResult<Order>> GetOrderByIdAsync(int orderId, int userId)
        {
            var order = await _context.Orders
                .Include(o => o.Coupon)
                .Include(o => o.StatusHistories)
                    .ThenInclude(h => h.ChangedByUser)
                .Include(o => o.OrderDetails)
                    .ThenInclude(d => d.Variant)
                        .ThenInclude(v => v.Product)
                .Include(o => o.PaymentTransaction)
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId);

            if (order == null)
                return ServiceResult<Order>.Fail("Order not found.");

            return ServiceResult<Order>.Ok(order);
        }

        public async Task<ServiceResult<List<Order>>> GetAllOrdersAsync()
        {
            var orders = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Coupon)
                .Include(o => o.OrderDetails)
                .OrderByDescending(o => o.OrderDate)
                .AsNoTracking()
                .ToListAsync();

            return ServiceResult<List<Order>>.Ok(orders);
        }

        public async Task<ServiceResult<PagedResult<Order>>> GetOrdersPageAsync(OrderStatus? status, string? searchTerm, DateTime? dateFrom, DateTime? dateTo, int pageNumber, int pageSize)
        {
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _context.Orders
                .Include(o => o.User)
                .Include(o => o.Coupon)
                .Include(o => o.OrderDetails)
                .AsNoTracking()
                .AsQueryable();

            if (status.HasValue)
                query = query.Where(o => o.Status == status.Value);

            if (dateFrom.HasValue)
                query = query.Where(o => o.OrderDate >= dateFrom.Value.Date);

            if (dateTo.HasValue)
                query = query.Where(o => o.OrderDate < dateTo.Value.Date.AddDays(1));

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(o =>
                    o.OrderId.ToString() == term ||
                    o.ReceiverPhone.Contains(term) ||
                    o.ReceiverName.Contains(term) ||
                    o.User.FullName.Contains(term) ||
                    o.User.Email.Contains(term));
            }

            var totalCount = await query.CountAsync();
            var orders = await query
                .OrderByDescending(o => o.OrderDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return ServiceResult<PagedResult<Order>>.Ok(new PagedResult<Order>
            {
                Items = orders,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            });
        }

        public async Task<ServiceResult<Order>> GetOrderByIdForAdminAsync(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Coupon)
                .Include(o => o.StatusHistories)
                    .ThenInclude(h => h.ChangedByUser)
                .Include(o => o.OrderDetails)
                    .ThenInclude(d => d.Variant)
                        .ThenInclude(v => v.Product)
                .Include(o => o.PaymentTransaction)
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null)
                return ServiceResult<Order>.Fail("Order not found.");

            return ServiceResult<Order>.Ok(order);
        }

        public async Task<ServiceResult<bool>> UpdateOrderStatusAsync(int orderId, int status, int? changedByUserId = null, string? note = null)
        {
            var order = await _context.Orders
                .Include(o => o.PaymentTransaction)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order == null)
                return ServiceResult<bool>.Fail("Order not found.");

            if (!Enum.IsDefined(typeof(OrderStatus), status))
                return ServiceResult<bool>.Fail("Invalid order status.");

            var nextStatus = (OrderStatus)status;
            if (!CanMoveTo(order.Status, nextStatus))
                return ServiceResult<bool>.Fail($"Cannot move order from {order.Status} to {nextStatus}.");

            var oldStatus = order.Status;
            if (oldStatus == nextStatus)
                return ServiceResult<bool>.Ok(true, "Order status unchanged.");

            order.Status = nextStatus;
            order.UpdatedAt = DateTime.UtcNow;

            ApplyStatusSideEffects(order, nextStatus);

            _context.OrderStatusHistories.Add(CreateStatusHistory(
                order.OrderId,
                oldStatus,
                nextStatus,
                changedByUserId,
                note ?? $"Status changed from {oldStatus} to {nextStatus}."));

            await _context.SaveChangesAsync();
            _logger.LogInformation("Order {OrderId} status changed from {OldStatus} to {NewStatus} by user {ChangedByUserId}.",
                orderId,
                oldStatus,
                nextStatus,
                changedByUserId);
            return ServiceResult<bool>.Ok(true, $"Order status updated to {nextStatus}.");
        }

        public async Task<ServiceResult<bool>> CancelOrderAsync(int orderId, int? changedByUserId, string? reason = null, bool managerScope = false)
        {
            var order = await _context.Orders
                .Include(o => o.PaymentTransaction)
                .Include(o => o.OrderDetails)
                    .ThenInclude(d => d.Variant)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null)
                return ServiceResult<bool>.Fail("Order not found.");

            if (managerScope && order.Status is not (OrderStatus.PendingPayment or OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.Processing))
                return ServiceResult<bool>.Fail("Only pending, confirmed, or processing orders can be cancelled by manager.");

            if (order.Status is OrderStatus.Cancelled)
                return ServiceResult<bool>.Ok(true, "Order is already cancelled.");

            if (order.Status is OrderStatus.Completed or OrderStatus.Refunded)
                return ServiceResult<bool>.Fail($"Cannot cancel an order with status {order.Status}.");

            var oldStatus = order.Status;
            var cancelReason = string.IsNullOrWhiteSpace(reason)
                ? (managerScope ? "Cancelled by manager." : "Cancelled by admin.")
                : reason.Trim();
            var shouldReturnInventory = oldStatus is OrderStatus.PendingPayment or OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.Processing;

            order.Status = OrderStatus.Cancelled;
            order.CancelReason = cancelReason;
            ApplyStatusSideEffects(order, OrderStatus.Cancelled);

            if (shouldReturnInventory)
                ReturnInventoryForCancelledOrder(order, changedByUserId, cancelReason);

            _context.OrderStatusHistories.Add(CreateStatusHistory(
                order.OrderId,
                oldStatus,
                OrderStatus.Cancelled,
                changedByUserId,
                cancelReason));

            await _context.SaveChangesAsync();
            _logger.LogWarning("Order {OrderId} cancelled from {OldStatus} by user {ChangedByUserId}. Reason: {Reason}",
                orderId,
                oldStatus,
                changedByUserId,
                cancelReason);
            return ServiceResult<bool>.Ok(true, "Order cancelled.");
        }

        public async Task<ServiceResult<bool>> RefundOrderAsync(int orderId, int? changedByUserId, string? note = null)
        {
            var order = await _context.Orders
                .Include(o => o.PaymentTransaction)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null)
                return ServiceResult<bool>.Fail("Order not found.");

            if (order.Status == OrderStatus.Refunded)
                return ServiceResult<bool>.Ok(true, "Order is already refunded.");

            if (order.Status == OrderStatus.Cancelled)
                return ServiceResult<bool>.Fail("Cancelled orders cannot be marked as refunded.");

            var oldStatus = order.Status;
            order.Status = OrderStatus.Refunded;
            order.UpdatedAt = DateTime.UtcNow;

            if (order.PaymentTransaction != null)
            {
                order.PaymentTransaction.Status = PaymentStatus.Refunded;
                order.PaymentTransaction.ResponseMessage = "Refund marked by admin.";
            }

            _context.OrderStatusHistories.Add(CreateStatusHistory(
                order.OrderId,
                oldStatus,
                OrderStatus.Refunded,
                changedByUserId,
                string.IsNullOrWhiteSpace(note) ? "Refund marked by admin." : note.Trim()));

            await _context.SaveChangesAsync();
            _logger.LogWarning("Order {OrderId} marked as refunded by user {ChangedByUserId}. Previous status: {OldStatus}.",
                orderId,
                changedByUserId,
                oldStatus);
            return ServiceResult<bool>.Ok(true, "Order marked as refunded.");
        }

        public async Task<ServiceResult<bool>> ConfirmManualPaymentAsync(int orderId, int changedByUserId, string? note = null)
        {
            var order = await _context.Orders
                .Include(o => o.PaymentTransaction)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null)
                return ServiceResult<bool>.Fail("Order not found.");

            if (order.PaymentMethod != PaymentMethod.Banking)
            {
                _logger.LogWarning("Manual payment confirmation rejected for order {OrderId} because payment method is {PaymentMethod}.", orderId, order.PaymentMethod);
                return ServiceResult<bool>.Fail("Only banking payments can be manually confirmed here.");
            }

            if (order.Status != OrderStatus.PendingPayment)
            {
                _logger.LogWarning("Manual payment confirmation rejected for order {OrderId} because status is {Status}.", orderId, order.Status);
                return ServiceResult<bool>.Fail($"Only {OrderStatus.PendingPayment} orders can be payment-confirmed.");
            }

            if (order.PaymentTransaction == null)
            {
                _logger.LogError("Manual payment confirmation failed because order {OrderId} has no payment transaction.", orderId);
                return ServiceResult<bool>.Fail("Payment transaction not found.");
            }

            if (order.PaymentTransaction.Status == PaymentStatus.Paid)
                return ServiceResult<bool>.Ok(true, "Payment is already confirmed.");

            var now = DateTime.UtcNow;
            var confirmNote = string.IsNullOrWhiteSpace(note)
                ? "Banking payment confirmed by staff."
                : note.Trim();

            order.PaymentTransaction.Status = PaymentStatus.Paid;
            order.PaymentTransaction.PaidAt = now;
            order.PaymentTransaction.ResponseCode = "MANUAL_BANK_CONFIRMED";
            order.PaymentTransaction.ResponseMessage = confirmNote;
            order.PaidAt = now;

            var oldStatus = order.Status;
            order.Status = OrderStatus.Confirmed;
            order.UpdatedAt = now;

            _context.OrderStatusHistories.Add(CreateStatusHistory(
                order.OrderId,
                oldStatus,
                OrderStatus.Confirmed,
                changedByUserId,
                confirmNote));

            await _context.SaveChangesAsync();
            _logger.LogInformation("Manual banking payment confirmed for order {OrderId} by user {ChangedByUserId}.",
                orderId,
                changedByUserId);
            return ServiceResult<bool>.Ok(true, "Banking payment confirmed. Order moved to confirmed.");
        }

        private static bool CanMoveTo(OrderStatus currentStatus, OrderStatus nextStatus)
        {
            if (currentStatus == nextStatus)
                return true;

            return currentStatus switch
            {
                OrderStatus.PendingPayment => nextStatus == OrderStatus.Cancelled,
                OrderStatus.Pending => nextStatus is OrderStatus.Confirmed or OrderStatus.Cancelled,
                OrderStatus.Confirmed => nextStatus is OrderStatus.Processing or OrderStatus.Cancelled,
                OrderStatus.Processing => nextStatus is OrderStatus.Shipping or OrderStatus.Cancelled,
                OrderStatus.Shipping => nextStatus == OrderStatus.Delivered,
                OrderStatus.Delivered => nextStatus == OrderStatus.Completed,
                _ => false
            };
        }

        private static void ApplyStatusSideEffects(Order order, OrderStatus nextStatus)
        {
            if (nextStatus == OrderStatus.Shipping)
                order.ShippedAt = DateTime.UtcNow;

            if (nextStatus is OrderStatus.Delivered or OrderStatus.Completed)
            {
                order.DeliveredAt ??= DateTime.UtcNow;

                if (order.PaymentMethod == PaymentMethod.COD && order.PaymentTransaction != null && order.PaymentTransaction.Status == PaymentStatus.Pending)
                {
                    order.PaidAt ??= DateTime.UtcNow;
                    order.PaymentTransaction.Status = PaymentStatus.Paid;
                    order.PaymentTransaction.PaidAt = order.PaidAt;
                    order.PaymentTransaction.ResponseMessage = "COD payment collected on delivery.";
                }
            }

            if (nextStatus == OrderStatus.Cancelled)
            {
                order.CancelledAt = DateTime.UtcNow;
                order.CancelReason ??= "Cancelled by status update.";

                if (order.PaymentTransaction != null && order.PaymentTransaction.Status == PaymentStatus.Pending)
                {
                    order.PaymentTransaction.Status = PaymentStatus.Failed;
                    order.PaymentTransaction.ResponseMessage = "Payment cancelled with order.";
                }
            }
        }

        private static bool RequiresPrePayment(PaymentMethod paymentMethod)
        {
            return paymentMethod is PaymentMethod.Banking or PaymentMethod.VNPay or PaymentMethod.Momo;
        }

        private static string? CreateInitialGatewayReference(PaymentMethod paymentMethod)
        {
            return paymentMethod switch
            {
                PaymentMethod.Banking => $"BANK-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}",
                PaymentMethod.VNPay => $"VNPAY-{Guid.NewGuid():N}",
                PaymentMethod.Momo => $"MOMO-{Guid.NewGuid():N}",
                _ => null
            };
        }

        private static string CreateInitialPaymentMessage(PaymentMethod paymentMethod)
        {
            return paymentMethod switch
            {
                PaymentMethod.COD => "COD payment pending on delivery.",
                PaymentMethod.Banking => "Awaiting manual banking transfer confirmation.",
                PaymentMethod.VNPay => "Awaiting VNPay gateway payment.",
                PaymentMethod.Momo => "Online payment request created. Gateway callback integration is pending configuration.",
                _ => "Payment pending."
            };
        }

        private static OrderStatusHistory CreateStatusHistory(int orderId, OrderStatus? oldStatus, OrderStatus newStatus, int? changedByUserId, string? note)
        {
            return new OrderStatusHistory
            {
                OrderId = orderId,
                OldStatus = oldStatus,
                NewStatus = newStatus,
                ChangedByUserId = changedByUserId,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
                CreatedAt = DateTime.UtcNow
            };
        }

        private void ReturnInventoryForCancelledOrder(Order order, int? changedByUserId, string reason)
        {
            foreach (var detail in order.OrderDetails)
            {
                var variant = detail.Variant;
                var beforeQuantity = variant.StockQuantity;
                variant.StockQuantity += detail.Quantity;

                AddInventoryLog(
                    variant.VariantId,
                    InventoryAction.CancelReturn,
                    detail.Quantity,
                    beforeQuantity,
                    variant.StockQuantity,
                    changedByUserId,
                    reason);
            }
        }

        private void AddInventoryLog(int variantId, InventoryAction action, int quantityChange, int beforeQuantity, int afterQuantity, int? createdByUserId, string? reason)
        {
            _context.InventoryLogs.Add(new InventoryLog
            {
                VariantId = variantId,
                Action = action,
                QuantityChange = quantityChange,
                BeforeQuantity = beforeQuantity,
                AfterQuantity = afterQuantity,
                CreatedByUserId = createdByUserId,
                Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
                CreatedAt = DateTime.UtcNow
            });
        }

        private async Task<ServiceResult<bool>> ApplyCouponAsync(int userId, Order order, string couponCode)
        {
            var now = DateTime.UtcNow;
            var coupon = await _context.Coupons
                .FirstOrDefaultAsync(c => c.Code == couponCode);

            if (coupon == null)
                return ServiceResult<bool>.Fail("Coupon code is invalid.");

            if (!coupon.IsActive)
                return ServiceResult<bool>.Fail("Coupon code is inactive.");

            if (coupon.StartDate > now || coupon.EndDate < now)
                return ServiceResult<bool>.Fail("Coupon code is not valid at this time.");

            if (coupon.MinOrderValue.HasValue && order.SubTotal < coupon.MinOrderValue.Value)
                return ServiceResult<bool>.Fail($"Coupon requires a minimum order value of {coupon.MinOrderValue.Value:N0}.");

            if (coupon.MaxUsageCount.HasValue && coupon.CurrentUsageCount >= coupon.MaxUsageCount.Value)
                return ServiceResult<bool>.Fail("Coupon usage limit has been reached.");

            var userUsageCount = await _context.CouponUsages
                .CountAsync(cu => cu.CouponId == coupon.CouponId && cu.UserId == userId);

            if (userUsageCount >= coupon.MaxUsagePerUser)
                return ServiceResult<bool>.Fail("You have already used this coupon the maximum number of times.");

            var discountAmount = CalculateDiscount(coupon, order.SubTotal);
            if (discountAmount <= 0)
                return ServiceResult<bool>.Fail("Coupon discount is not valid for this order.");

            order.CouponId = coupon.CouponId;
            order.DiscountAmount = discountAmount;
            coupon.CurrentUsageCount += 1;

            _context.CouponUsages.Add(new CouponUsage
            {
                CouponId = coupon.CouponId,
                UserId = userId,
                Order = order,
                DiscountAmount = discountAmount,
                UsedAt = now,
                CreatedAt = now
            });

            return ServiceResult<bool>.Ok(true);
        }

        private static decimal CalculateDiscount(Coupon coupon, decimal subTotal)
        {
            var discountAmount = coupon.Type switch
            {
                CouponType.Percentage => subTotal * coupon.DiscountValue / 100m,
                CouponType.FixedAmount => coupon.DiscountValue,
                _ => 0m
            };

            if (coupon.Type == CouponType.Percentage && coupon.MaxDiscountAmount.HasValue)
                discountAmount = Math.Min(discountAmount, coupon.MaxDiscountAmount.Value);

            return Math.Min(Math.Round(discountAmount, 2), subTotal);
        }
    }
}
