using BOMCraft.Api.Models;
using BOMCraft.Api.Services;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BOMCraft.Api.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    private readonly Guid? _workspaceId;

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public AppDbContext(DbContextOptions<AppDbContext> options, IWorkspaceContext workspaceContext)
        : base(options)
    {
        _workspaceId = workspaceContext.WorkspaceId;
    }

    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMember> WorkspaceMembers => Set<WorkspaceMember>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<PurchasedPart> PurchasedParts => Set<PurchasedPart>();
    public DbSet<PurchasedPartListing> PurchasedPartListings => Set<PurchasedPartListing>();
    public DbSet<PurchasedPartListingPriceTier> PurchasedPartListingPriceTiers => Set<PurchasedPartListingPriceTier>();
    public DbSet<ManufacturedPart> ManufacturedParts => Set<ManufacturedPart>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<MaterialListing> MaterialListings => Set<MaterialListing>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<Subassembly> Subassemblies => Set<Subassembly>();
    public DbSet<BomNode> BomNodes => Set<BomNode>();
    public DbSet<ProductionConfiguration> ProductionConfigurations => Set<ProductionConfiguration>();
    public DbSet<ConfigurationLine> ConfigurationLines => Set<ConfigurationLine>();
    public DbSet<MachineProfile> MachineProfiles => Set<MachineProfile>();
    public DbSet<MaterialUsage> MaterialUsages => Set<MaterialUsage>();
    public DbSet<PrintJobCost> PrintJobCosts => Set<PrintJobCost>();
    public DbSet<ManufacturedPartMachineUsage> ManufacturedPartMachineUsages => Set<ManufacturedPartMachineUsage>();
    public DbSet<LaborStep> LaborSteps => Set<LaborStep>();
    public DbSet<ConsumableRule> ConsumableRules => Set<ConsumableRule>();
    public DbSet<WasteMargin> WasteMargins => Set<WasteMargin>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<WorkspaceMember>()
            .HasIndex(m => new { m.WorkspaceId, m.UserId })
            .IsUnique();

        builder.Entity<PurchasedPartListing>()
            .HasOne(s => s.PurchasedPart)
            .WithMany(c => c.Listings)
            .HasForeignKey(s => s.PurchasedPartId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<PurchasedPartListingPriceTier>()
            .HasOne(t => t.Listing)
            .WithMany(l => l.PriceTiers)
            .HasForeignKey(t => t.PurchasedPartListingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MaterialListing>()
            .HasOne(s => s.Material)
            .WithMany(c => c.Listings)
            .HasForeignKey(s => s.MaterialId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ProductVariant>()
            .HasOne(v => v.Product)
            .WithMany(p => p.Variants)
            .HasForeignKey(v => v.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<BomNode>()
            .HasOne(n => n.Parent)
            .WithMany(n => n.Children)
            .HasForeignKey(n => n.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<MaterialUsage>()
            .HasOne(m => m.BomNode)
            .WithMany(n => n.MaterialUsages)
            .HasForeignKey(m => m.BomNodeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MaterialUsage>()
            .HasOne(m => m.ManufacturedPart)
            .WithMany()
            .HasForeignKey(m => m.ManufacturedPartId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MaterialUsage>()
            .HasOne(m => m.Material)
            .WithMany()
            .HasForeignKey(m => m.MaterialId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<PrintJobCost>()
            .HasOne(p => p.BomNode)
            .WithOne(n => n.PrintJobCost)
            .HasForeignKey<PrintJobCost>(p => p.BomNodeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ManufacturedPartMachineUsage>()
            .HasOne(u => u.ManufacturedPart)
            .WithMany()
            .HasForeignKey(u => u.ManufacturedPartId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ManufacturedPartMachineUsage>()
            .HasOne(u => u.MachineProfile)
            .WithMany()
            .HasForeignKey(u => u.MachineProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        ApplyWorkspaceFilter<PurchasedPart>(builder);
        ApplyWorkspaceFilter<ManufacturedPart>(builder);
        ApplyWorkspaceFilter<Material>(builder);
        ApplyWorkspaceFilter<Product>(builder);
        ApplyWorkspaceFilter<Subassembly>(builder);
        ApplyWorkspaceFilter<BomNode>(builder);
        ApplyWorkspaceFilter<ProductionConfiguration>(builder);
        ApplyWorkspaceFilter<MachineProfile>(builder);
        ApplyWorkspaceFilter<ConsumableRule>(builder);
        ApplyWorkspaceFilter<WasteMargin>(builder);
    }

    private void ApplyWorkspaceFilter<T>(ModelBuilder builder) where T : class, IWorkspaceEntity
    {
        builder.Entity<T>().HasQueryFilter(e => _workspaceId == null || e.WorkspaceId == _workspaceId);
    }
}
