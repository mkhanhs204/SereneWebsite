using BusinessObjects.Common;
using Services.Models;

namespace Services.Interfaces
{
    public interface IVnPayService
    {
        Task<ServiceResult<string>> CreatePaymentUrlAsync(int orderId, int userId, string ipAddress, string returnUrl);
        Task<VnPayPaymentResult> ProcessGatewayResponseAsync(IDictionary<string, string> queryParameters);
    }
}
