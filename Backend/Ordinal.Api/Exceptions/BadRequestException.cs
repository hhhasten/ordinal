namespace Ordinal.Api.Exceptions;

// 409
public class BadRequestException(string message) : Exception(message) { }
