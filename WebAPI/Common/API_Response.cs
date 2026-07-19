namespace WebAPI.Common
{
    public class API_Response<T>
    {
        public bool Status { get; set; }
        public string Message { get; set; } = string.Empty;
        public T? Data { get; set; }
        public object? Error { get; set; }

        public static API_Response<T> Success(T data, string message = "Success")
            => new() { Status = true, Message = message, Data = data };

        public static API_Response<T> Failure(object error, string message = "Failure")
            => new() { Status = false, Message = message, Error = error };
    }
}
