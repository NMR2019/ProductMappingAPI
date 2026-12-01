
namespace ProductMapping.Application.Exceptions;

public class PosProductNotFoundException : Exception
{
    public PosProductNotFoundException(string message)
        : base(message)
    {
    }
}
