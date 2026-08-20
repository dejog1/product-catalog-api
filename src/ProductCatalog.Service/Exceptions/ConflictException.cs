namespace ProductCatalog.Service.Exceptions;

/// <summary>
/// Thrown when an operation would violate a business rule (e.g. deleting a
/// category that still has products). Middleware maps this to a 409.
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
