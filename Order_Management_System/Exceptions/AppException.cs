namespace Order_Management_System.Exceptions
{
    /// <summary>Base type for errors that map to a specific HTTP status code.</summary>
    public abstract class AppException : Exception
    {
        protected AppException(int statusCode, string title, string message) : base(message)
        {
            StatusCode = statusCode;
            Title = title;
        }

        public int StatusCode { get; }

        public string Title { get; }
    }

    /// <summary>404 - the requested product / order / invoice / customer does not exist.</summary>
    public class NotFoundException : AppException
    {
        public NotFoundException(string message) : base(StatusCodes.Status404NotFound, "Not Found", message) { }
    }

    /// <summary>409 - insufficient stock, concurrent update, invalid status transition.</summary>
    public class ConflictException : AppException
    {
        public ConflictException(string message) : base(StatusCodes.Status409Conflict, "Conflict", message) { }
    }

    /// <summary>400 - the request is well-formed but violates a business rule.</summary>
    public class BadRequestException : AppException
    {
        public BadRequestException(string message, IDictionary<string, string[]>? errors = null)
            : base(StatusCodes.Status400BadRequest, "Bad Request", message)
        {
            Errors = errors;
        }

        public IDictionary<string, string[]>? Errors { get; }
    }

    /// <summary>403 - the caller is authenticated but not allowed to do this.</summary>
    public class ForbiddenException : AppException
    {
        public ForbiddenException(string message) : base(StatusCodes.Status403Forbidden, "Forbidden", message) { }
    }
}
