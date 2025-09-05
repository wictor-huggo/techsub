namespace TechSub.Shared.Exceptions;

public class BusinessException : Exception
{
    public string Code { get; }
    
    public BusinessException(string message, string? code = null) : base(message)
    {
        Code = code ?? "BUSINESS_ERROR";
    }
    
    public BusinessException(string message, Exception innerException, string? code = null) 
        : base(message, innerException)
    {
        Code = code ?? "BUSINESS_ERROR";
    }
}

public class NotFoundException : BusinessException
{
    public NotFoundException(string message) : base(message, "NOT_FOUND")
    {
    }
}

public class UnauthorizedException : BusinessException
{
    public UnauthorizedException(string message) : base(message, "UNAUTHORIZED")
    {
    }
}

public class ConflictException : BusinessException
{
    public ConflictException(string message) : base(message, "CONFLICT")
    {
    }
}

public class ValidationException : BusinessException
{
    public Dictionary<string, List<string>> Errors { get; }
    
    public ValidationException(Dictionary<string, List<string>> errors) 
        : base("Validation failed", "VALIDATION_ERROR")
    {
        Errors = errors;
    }
    
    public ValidationException(string field, string message) 
        : base("Validation failed", "VALIDATION_ERROR")
    {
        Errors = new Dictionary<string, List<string>>
        {
            { field, new List<string> { message } }
        };
    }
}
