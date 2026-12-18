namespace Ordinal.Api.Exceptions;

public class PreconditionRequiredException(string message) : Exception(message) { }
