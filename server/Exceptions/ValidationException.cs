namespace Server.Exceptions;

public sealed class ValidationException(string field, string message)
    : Exception(message)
{
    public string Field          { get; } = field;
    public new string Message    { get; } = message;
}
