namespace ProductCatalog.Service.Exceptions;

/// <summary>
/// Thrown by the service layer when a requested entity doesn't exist.
/// The WebApi's exception handling middleware translates this into a 404.
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }
}
