namespace Ordinal.Api.Exceptions;

// 409
public class ConflictException(string message) : Exception(message) { }
