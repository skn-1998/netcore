namespace Server.Exceptions;

public sealed class NotFoundException(Guid id)
    : Exception($"指定された日記 (id={id}) は存在しません。")
{
    public Guid ResourceId { get; } = id;
}
