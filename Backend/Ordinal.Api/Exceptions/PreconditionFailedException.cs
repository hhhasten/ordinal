namespace Ordinal.Api.Exceptions;

public class PreconditionFailedException(string message) : Exception(message) { }
