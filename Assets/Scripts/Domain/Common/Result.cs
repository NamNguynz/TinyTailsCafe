namespace TinyTailsCafe.Assets.Scripts.Domain.Common
{
    /// <summary>
    /// Trả về kết quả của một thao tác, bao gồm thông tin về thành công hay thất bại và mã lỗi nếu có.
    /// </summary>
    public readonly record struct Result
    {
        public bool Ok { get; }
        public string Code { get; }

        private Result(bool ok, string code)
        {
            Ok = ok;
            Code = code;
        }

        public static Result Success()
        {
            return new Result(true, string.Empty);
        }
        public static Result Failure(string code)
        {
            return new Result(false, code);
        }
    }

    public readonly record struct Result<T>
    {
        public bool Ok { get; }
        public string Code { get; }
        public T? Value { get; }

        private Result(bool ok, T? value, string code)
        {
            Ok = ok;
            Value = value;
            Code = code;
        }

        public static Result<T> Success(T value) 
        {
            return new Result<T>(true, value, string.Empty);
        }
        public static Result<T> Failure(string code) 
        {
            return new Result<T>(false, default, code);
        }
    }
}
