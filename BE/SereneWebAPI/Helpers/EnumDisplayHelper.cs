using BusinessObjects.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SereneWebAPI.Helpers
{
    public static class EnumDisplayHelper
    {
        public static List<SelectListItem> GetSelectList<TEnum>() where TEnum : struct, Enum
        {
            return Enum.GetValues<TEnum>()
                .Select(value => new SelectListItem
                {
                    Value = Convert.ToInt32(value).ToString(),
                    Text = ToVietnameseLabel(value)
                })
                .ToList();
        }

        public static string ToVietnameseLabel<TEnum>(this TEnum value) where TEnum : struct, Enum
        {
            return value switch
            {
                Gender.Male => "Nam",
                Gender.Female => "Nữ",
                Gender.Other => "Khác",

                PreferredFit.Fitted => "Ôm vừa người",
                PreferredFit.Regular => "Vừa tiêu chuẩn",
                PreferredFit.Relaxed => "Rộng thoải mái",
                PreferredFit.Oversized => "Rộng oversize",

                ProductFitType.Slim => "Form ôm gọn",
                ProductFitType.Regular => "Form tiêu chuẩn",
                ProductFitType.Relaxed => "Form rộng thoải mái",
                ProductFitType.Oversize => "Form oversize",

                FabricStretch.None => "Không co giãn",
                FabricStretch.Low => "Co giãn nhẹ",
                FabricStretch.Medium => "Co giãn vừa",
                FabricStretch.High => "Co giãn tốt",

                FabricThickness.Thin => "Mỏng",
                FabricThickness.Light => "Nhẹ",
                FabricThickness.Medium => "Vừa",
                FabricThickness.Thick => "Dày",

                FabricDrape.Structured => "Đứng form",
                FabricDrape.Normal => "Rũ vừa",
                FabricDrape.Flowy => "Rũ mềm",

                GarmentType.PajamaSet => "Bộ đồ ngủ",
                GarmentType.NightDress => "Váy ngủ",
                GarmentType.Robe => "Áo choàng",
                GarmentType.CamiSet => "Bộ hai dây",
                GarmentType.Top => "Áo",
                GarmentType.Bottom => "Quần",

                FitFeedbackValue.TooTight => "Quá chật",
                FitFeedbackValue.SlightlyTight => "Hơi chật",
                FitFeedbackValue.JustRight => "Vừa đẹp",
                FitFeedbackValue.SlightlyLoose => "Hơi rộng",
                FitFeedbackValue.TooLoose => "Quá rộng",

                ProductStatus.Active => "Đang bán",
                ProductStatus.OutOfStock => "Hết hàng",
                ProductStatus.Hidden => "Đang ẩn",
                ProductStatus.Deleted => "Đã xóa",

                Season.AllSeason => "Bốn mùa",
                Season.Summer => "Mùa hè",
                Season.Winter => "Mùa đông",
                Season.SpringAutumn => "Xuân/thu",

                TryOnSegmentationType.Auto => "Tự động",
                TryOnSegmentationType.Tops => "Áo",
                TryOnSegmentationType.Bottoms => "Quần",
                TryOnSegmentationType.OnePieces => "Đồ liền thân",

                OrderStatus.Pending => "Chờ xác nhận",
                OrderStatus.Confirmed => "Đã xác nhận",
                OrderStatus.Processing => "Đang xử lý",
                OrderStatus.Shipping => "Đang giao",
                OrderStatus.Delivered => "Đã giao",
                OrderStatus.Completed => "Hoàn tất",
                OrderStatus.Cancelled => "Đã hủy",
                OrderStatus.Refunded => "Đã hoàn tiền",
                OrderStatus.PendingPayment => "Chờ thanh toán",

                UserRole.Admin => "Quản trị viên",
                UserRole.Customer => "Khách hàng",
                UserRole.Staff => "Nhân viên/Quản lý",

                CouponType.Percentage => "Giảm theo phần trăm",
                CouponType.FixedAmount => "Giảm số tiền cố định",

                ReviewStatus.Pending => "Chờ duyệt",
                ReviewStatus.Approved => "Đã duyệt",
                ReviewStatus.Rejected => "Đã từ chối",

                _ => SplitPascalCase(value.ToString())
            };
        }

        private static string SplitPascalCase(string value)
        {
            return string.Concat(value.Select((character, index) =>
                index > 0 && char.IsUpper(character) ? $" {character}" : character.ToString()));
        }
    }
}
