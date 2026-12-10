using Domain.Common;

namespace Domain.Entities;

public sealed class PropertyAreaItem : EntityBase
{
    public int PropertyId { get; set; }
    public string RoomName { get; set; } = string.Empty;
    public decimal? Width { get; set; }
    public decimal? Length { get; set; }
    public decimal Area { get; set; }
    public int SortOrder { get; set; }
    public Property Property { get; set; } = null!;
}
