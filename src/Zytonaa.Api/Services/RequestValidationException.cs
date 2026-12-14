namespace Zytonaa.Api.Services;

// Only intentional public validation messages cross the HTTP trust boundary.
public sealed class RequestValidationException(string message) : InvalidOperationException(message);
