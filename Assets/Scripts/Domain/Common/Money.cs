namespace TinyTailsCafe.Assets.Scripts.Domain.Common
{
    /// <summary>
    /// Tiền Piyo Coin là đơn vị tiền tệ trong game Tiny Tails Cafe.
    /// </summary>
    public static class Money
    {
        /// <summary>Làm tròn số tiền ở lần cuối cùng, không làm tròn từng hệ số.</summary>
        public static decimal Round(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);

        public static int ToCoins(decimal value) => (int)Round(value);

        /// <summary>Lấy phần trăm của một số tiền, ví dụ 10% của 1000 là 100. Dùng cho hệ số nhân doanh thu/sự kiện ăn trộm/mấy sự kiện tăng giảm tiền được</summary>
        public static decimal Percent(decimal amount, decimal rate) => Round(amount * rate);

        /// <summary>Chuyển double từ Resource sang decimal mà KHÔNG làm tròn hệ số (0.8 phải giữ là 0.8). Godot chỉ cho phép nhập double trong khi code hầu hết dùng decimal</summary>
        public static decimal FromConfig(double value) => (decimal)value;
    }
}
