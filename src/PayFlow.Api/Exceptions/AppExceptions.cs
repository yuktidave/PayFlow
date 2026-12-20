namespace PayFlow.Api.Exceptions;

/// <summary>Maps to HTTP 404.</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>The request is valid but clashes with current data (HTTP 409).</summary>
public class ConflictException(string message) : Exception(message);

/// <summary>The request breaks a business rule (HTTP 400).</summary>
public class BusinessRuleException(string message) : Exception(message);

/// <summary>Bad credentials (HTTP 401).</summary>
public class AuthenticationFailedException(string message) : Exception(message);
