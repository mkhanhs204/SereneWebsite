namespace BusinessObjects.Enums
{
    public enum NotificationType
    {
        OrderUpdate = 1,          // Cập nhật đơn hàng
        PromotionAlert = 2,       // Thông báo khuyến mãi
        CouponExpiring = 3,       // Mã giảm giá sắp hết hạn
        NewProduct = 4,           // Sản phẩm mới
        SystemAnnouncement = 5,   // Thông báo hệ thống
        ReviewReply = 6           // Admin trả lời đánh giá
    }
}
