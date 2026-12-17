namespace ReiMacroRunner.Data
{
    public enum QueueItemStatus
    {
        Pending,
        Running,
        Succeeded,
        Failed,
    }

    public sealed record QueueItem(Guid ItemId, string MacroId, string DisplayName)
    {
        public QueueItemStatus Status { get; init; } = QueueItemStatus.Pending;

        public static QueueItem For(Macro macro) => new(Guid.NewGuid(), macro.Id, macro.Name);
    }
}
