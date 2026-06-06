using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Services.Interfaces;
using Services.Models;

namespace Services.Implementations
{
    public class VnPayService : IVnPayService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<VnPayService> _logger;

        public VnPayService(AppDbContext context, IConfiguration configuration, ILogger<VnPayService> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<ServiceResult<string>> CreatePaymentUrlAsync(int orderId, int userId, string ipAddress, string returnUrl)
        {
            if (!IsConfigured(out var tmnCode, out var hashSecret, out var paymentUrl))
                return ServiceResult<string>.Fail("VNPay is not configured. Set Payments:VNPay=true, VnPay:TmnCode and VnPay:HashSecret.");

            var order = await _context.Orders
                .Include(o => o.PaymentTransaction)
                .FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId);

            if (order == null)
                return ServiceResult<string>.Fail("Order not found.");

            if (order.PaymentMethod != PaymentMethod.VNPay)
                return ServiceResult<string>.Fail("This order does not use VNPay.");

            if (order.PaymentTransaction == null)
                return ServiceResult<string>.Fail("Payment transaction not found.");

            if (order.PaymentTransaction.Status == PaymentStatus.Paid)
                return ServiceResult<string>.Fail("This order has already been paid.");

            if (order.Status != OrderStatus.PendingPayment)
                return ServiceResult<string>.Fail($"Only {OrderStatus.PendingPayment} orders can be paid online.");

            var now = GetVietnamNow();
            var expireAt = now.AddMinutes(GetConfigInt("VnPay:ExpireMinutes", 15));
            var txnRef = order.OrderId.ToString(CultureInfo.InvariantCulture);
            var amount = ((long)Math.Round(order.TotalPrice, 0, MidpointRounding.AwayFromZero) * 100).ToString(CultureInfo.InvariantCulture);

            var parameters = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["vnp_Version"] = _configuration["VnPay:Version"] ?? "2.1.0",
                ["vnp_Command"] = _configuration["VnPay:Command"] ?? "pay",
                ["vnp_TmnCode"] = tmnCode,
                ["vnp_Amount"] = amount,
                ["vnp_CreateDate"] = now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
                ["vnp_CurrCode"] = _configuration["VnPay:CurrCode"] ?? "VND",
                ["vnp_IpAddr"] = string.IsNullOrWhiteSpace(ipAddress) ? "127.0.0.1" : ipAddress,
                ["vnp_Locale"] = _configuration["VnPay:Locale"] ?? "vn",
                ["vnp_OrderInfo"] = $"Thanh toan don hang {order.OrderId}",
                ["vnp_OrderType"] = _configuration["VnPay:OrderType"] ?? "other",
                ["vnp_ReturnUrl"] = returnUrl,
                ["vnp_TxnRef"] = txnRef,
                ["vnp_ExpireDate"] = expireAt.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)
            };

            var queryString = BuildQueryString(parameters);
            var secureHash = ComputeHmacSha512(hashSecret, queryString);
            var redirectUrl = $"{paymentUrl}?{queryString}&vnp_SecureHash={secureHash}";

            order.PaymentTransaction.Status = PaymentStatus.Pending;
            order.PaymentTransaction.GatewayTransactionId = txnRef;
            order.PaymentTransaction.PaymentUrl = redirectUrl;
            order.PaymentTransaction.ResponseCode = null;
            order.PaymentTransaction.ResponseMessage = "VNPay payment URL created.";
            await _context.SaveChangesAsync();

            return ServiceResult<string>.Ok(redirectUrl);
        }

        public async Task<VnPayPaymentResult> ProcessGatewayResponseAsync(IDictionary<string, string> queryParameters)
        {
            if (!IsConfigured(out _, out var hashSecret, out _))
                return Fail("99", "VNPay is not configured.");

            if (!queryParameters.TryGetValue("vnp_SecureHash", out var receivedHash) || string.IsNullOrWhiteSpace(receivedHash))
                return Fail("97", "Missing VNPay secure hash.");

            var signedParameters = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in queryParameters.Where(p =>
                         !string.Equals(p.Key, "vnp_SecureHash", StringComparison.OrdinalIgnoreCase) &&
                         !string.Equals(p.Key, "vnp_SecureHashType", StringComparison.OrdinalIgnoreCase)))
            {
                signedParameters[pair.Key] = pair.Value;
            }

            var computedHash = ComputeHmacSha512(hashSecret, BuildQueryString(signedParameters));
            if (!FixedTimeEquals(computedHash, receivedHash))
            {
                _logger.LogWarning("VNPay signature validation failed for TxnRef {TxnRef}.", GetValue(queryParameters, "vnp_TxnRef"));
                return Fail("97", "Invalid VNPay signature.");
            }

            if (!int.TryParse(GetValue(queryParameters, "vnp_TxnRef"), out var orderId))
                return Fail("01", "Invalid order reference.");

            var order = await _context.Orders
                .Include(o => o.PaymentTransaction)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null)
                return Fail("01", "Order not found.", orderId);

            if (order.PaymentTransaction == null)
                return Fail("01", "Payment transaction not found.", orderId);

            var amountText = GetValue(queryParameters, "vnp_Amount");
            if (!long.TryParse(amountText, out var vnpAmount) || vnpAmount / 100m != Math.Round(order.TotalPrice, 0, MidpointRounding.AwayFromZero))
                return Fail("04", "Invalid payment amount.", orderId, order);

            if (order.PaymentTransaction.Status == PaymentStatus.Paid)
                return Ok("02", "Order already confirmed.", order);

            var responseCode = GetValue(queryParameters, "vnp_ResponseCode");
            var transactionStatus = GetValue(queryParameters, "vnp_TransactionStatus");
            var transactionNo = GetValue(queryParameters, "vnp_TransactionNo");
            var bankCode = GetValue(queryParameters, "vnp_BankCode");
            var payDate = GetValue(queryParameters, "vnp_PayDate");
            var rawResponse = string.Join("&", signedParameters.Select(p => $"{p.Key}={p.Value}"));

            order.PaymentTransaction.GatewayTransactionId = string.IsNullOrWhiteSpace(transactionNo)
                ? order.PaymentTransaction.GatewayTransactionId
                : transactionNo;
            order.PaymentTransaction.ResponseCode = responseCode;
            order.PaymentTransaction.ResponseMessage = $"VNPay response {responseCode}, transaction status {transactionStatus}, bank {bankCode}. {rawResponse}";

            if (responseCode == "00" && transactionStatus == "00")
            {
                var oldStatus = order.Status;
                var paidAt = TryParseVnPayDate(payDate) ?? DateTime.UtcNow;

                order.PaymentTransaction.Status = PaymentStatus.Paid;
                order.PaymentTransaction.PaidAt = paidAt;
                order.PaidAt = paidAt;
                order.Status = OrderStatus.Confirmed;
                order.UpdatedAt = DateTime.UtcNow;

                if (oldStatus != OrderStatus.Confirmed)
                {
                    _context.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        OrderId = order.OrderId,
                        OldStatus = oldStatus,
                        NewStatus = OrderStatus.Confirmed,
                        Note = "VNPay payment confirmed.",
                        CreatedAt = DateTime.UtcNow
                    });
                }

                await _context.SaveChangesAsync();
                return Ok("00", "VNPay payment confirmed.", order);
            }

            order.PaymentTransaction.Status = PaymentStatus.Failed;
            order.PaymentTransaction.PaidAt = null;
            order.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Fail("00", "VNPay payment failed or was cancelled.", order.OrderId, order);
        }

        private bool IsConfigured(out string tmnCode, out string hashSecret, out string paymentUrl)
        {
            var enabled = bool.TryParse(_configuration["Payments:VNPay"], out var isEnabled) && isEnabled;
            tmnCode = _configuration["VnPay:TmnCode"] ?? string.Empty;
            hashSecret = _configuration["VnPay:HashSecret"] ?? string.Empty;
            paymentUrl = _configuration["VnPay:PaymentUrl"] ?? "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";

            return enabled &&
                   !string.IsNullOrWhiteSpace(tmnCode) &&
                   !string.IsNullOrWhiteSpace(hashSecret) &&
                   !string.IsNullOrWhiteSpace(paymentUrl);
        }

        private static string BuildQueryString(IEnumerable<KeyValuePair<string, string>> parameters)
        {
            return string.Join("&", parameters
                .Where(p => !string.IsNullOrWhiteSpace(p.Value))
                .Select(p => $"{WebUtility.UrlEncode(p.Key)}={WebUtility.UrlEncode(p.Value)}"));
        }

        private static string ComputeHmacSha512(string secret, string data)
        {
            var keyBytes = Encoding.UTF8.GetBytes(secret);
            var dataBytes = Encoding.UTF8.GetBytes(data);
            using var hmac = new HMACSHA512(keyBytes);
            return Convert.ToHexString(hmac.ComputeHash(dataBytes)).ToLowerInvariant();
        }

        private static bool FixedTimeEquals(string left, string right)
        {
            var leftBytes = Encoding.UTF8.GetBytes(left);
            var rightBytes = Encoding.UTF8.GetBytes(right);
            return leftBytes.Length == rightBytes.Length && CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
        }

        private static string GetValue(IDictionary<string, string> queryParameters, string key)
        {
            return queryParameters.TryGetValue(key, out var value) ? value : string.Empty;
        }

        private static DateTime GetVietnamNow()
        {
            try
            {
                var timeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);
            }
            catch
            {
                return DateTime.UtcNow.AddHours(7);
            }
        }

        private static DateTime? TryParseVnPayDate(string value)
        {
            if (DateTime.TryParseExact(value, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                return parsed.AddHours(-7);

            return null;
        }

        private int GetConfigInt(string key, int fallback)
        {
            return int.TryParse(_configuration[key], out var value) ? value : fallback;
        }

        private static VnPayPaymentResult Ok(string code, string message, Order order)
        {
            return new VnPayPaymentResult
            {
                Success = true,
                Code = code,
                Message = message,
                OrderId = order.OrderId,
                Order = order
            };
        }

        private static VnPayPaymentResult Fail(string code, string message, int? orderId = null, Order? order = null)
        {
            return new VnPayPaymentResult
            {
                Success = false,
                Code = code,
                Message = message,
                OrderId = orderId,
                Order = order
            };
        }
    }
}
