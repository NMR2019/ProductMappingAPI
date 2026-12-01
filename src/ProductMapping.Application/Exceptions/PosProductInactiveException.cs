
namespace ProductMapping.Application.Exceptions;

public class PosProductInactiveException : Exception
{
    public PosProductInactiveException(string message)
        : base(message)
    {
    }
}
