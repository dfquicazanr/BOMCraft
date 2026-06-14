namespace BOMCraft.Api.Models;

public class ProductionConfiguration : IWorkspaceEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkspaceId { get; set; }
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public Guid? VariantId { get; set; }
    public ProductVariant? Variant { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal BuildQuantity { get; set; } = 1;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<ConfigurationLine> Lines { get; set; } = new List<ConfigurationLine>();
}

public class ConfigurationLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConfigurationId { get; set; }
    public ProductionConfiguration Configuration { get; set; } = null!;
    public Guid BomNodeId { get; set; }
    public BomNode BomNode { get; set; } = null!;
    public bool? Include { get; set; }
    public decimal? QuantityOverride { get; set; }
}
