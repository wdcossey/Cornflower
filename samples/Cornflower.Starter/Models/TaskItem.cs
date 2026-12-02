namespace Cornflower.Starter.Models;

/// <summary>A task, as it is saved: what to do, a note, when it's due, and whether it's done.</summary>
public sealed class TaskItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title { get; set; } = "";

    public string Notes { get; set; } = "";

    /// <summary>The day it's due, or null for none.</summary>
    public DateTimeOffset? Due { get; set; }

    public bool IsDone { get; set; }

    /// <summary>When it was added: the lists show the newest first.</summary>
    public DateTimeOffset Created { get; set; } = DateTimeOffset.Now;
}
