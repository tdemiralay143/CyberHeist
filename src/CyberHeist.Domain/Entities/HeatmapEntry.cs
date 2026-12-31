namespace CyberHeist.Domain.Entities;

public sealed class HeatmapEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = string.Empty;
    public string MapKey { get; set; } = string.Empty;
    public int X { get; set; }
    public int Y { get; set; }
    public int VisitCount { get; set; }
    public DateTime LastVisitedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; }
}
