using BudgetPortal.Web.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BudgetPortal.Web.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    private readonly IHttpContextAccessor? _http;

    public AppDbContext(DbContextOptions<AppDbContext> options, IHttpContextAccessor? http = null) : base(options)
    {
        _http = http;
    }

    public DbSet<FinancialYear> FinancialYears => Set<FinancialYear>();
    public DbSet<District> Districts => Set<District>();
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<VendorContract> VendorContracts => Set<VendorContract>();
    public DbSet<SanctionLetter> SanctionLetters => Set<SanctionLetter>();
    public DbSet<SanctionLetterService> SanctionLetterServices => Set<SanctionLetterService>();
    public DbSet<Allotment> Allotments => Set<Allotment>();
    public DbSet<FacilityPayment> FacilityPayments => Set<FacilityPayment>();
    public DbSet<VendorStatement> VendorStatements => Set<VendorStatement>();
    public DbSet<MonthlyReturn> MonthlyReturns => Set<MonthlyReturn>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<FinancialYear>().HasIndex(x => x.Name).IsUnique();
        b.Entity<District>().HasIndex(x => x.Code).IsUnique();

        // Letter mein "02-सहारनपुर-2662" yahi natural key hai.
        b.Entity<Facility>().HasIndex(x => new { x.DistrictId, x.DdoCode }).IsUnique();
        b.Entity<Facility>().HasOne(x => x.District).WithMany(d => d.Facilities)
            .HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<ApplicationUser>().HasOne(x => x.Facility).WithMany()
            .HasForeignKey(x => x.FacilityId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ApplicationUser>().HasOne(x => x.Vendor).WithMany()
            .HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<VendorContract>().HasOne(x => x.Vendor).WithMany(v => v.Contracts)
            .HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<VendorContract>().HasOne(x => x.Facility).WithMany()
            .HasForeignKey(x => x.FacilityId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<SanctionLetter>().HasIndex(x => new { x.FinancialYearId, x.LetterNo }).IsUnique();
        b.Entity<SanctionLetter>().HasOne(x => x.FinancialYear).WithMany()
            .HasForeignKey(x => x.FinancialYearId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<SanctionLetterService>().HasKey(x => new { x.SanctionLetterId, x.Service });
        b.Entity<SanctionLetterService>().HasOne(x => x.SanctionLetter).WithMany(l => l.Services)
            .HasForeignKey(x => x.SanctionLetterId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<Allotment>().HasIndex(x => new { x.SanctionLetterId, x.FacilityId }).IsUnique();
        b.Entity<Allotment>().HasOne(x => x.SanctionLetter).WithMany(l => l.Allotments)
            .HasForeignKey(x => x.SanctionLetterId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Allotment>().HasOne(x => x.Facility).WithMany()
            .HasForeignKey(x => x.FacilityId).OnDelete(DeleteBehavior.Restrict);

        // Payment ho jaane ke baad allotment delete nahi hona chahiye.
        b.Entity<FacilityPayment>().HasOne(x => x.Allotment).WithMany(a => a.Payments)
            .HasForeignKey(x => x.AllotmentId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<FacilityPayment>().HasOne(x => x.VendorContract).WithMany()
            .HasForeignKey(x => x.VendorContractId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<FacilityPayment>().HasIndex(x => x.BillMonth);

        b.Entity<VendorStatement>().HasIndex(x => new { x.VendorContractId, x.BillMonth }).IsUnique();
        b.Entity<VendorStatement>().HasOne(x => x.VendorContract).WithMany()
            .HasForeignKey(x => x.VendorContractId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<VendorStatement>().HasOne(x => x.FinancialYear).WithMany()
            .HasForeignKey(x => x.FinancialYearId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<MonthlyReturn>().HasIndex(x => new { x.FacilityId, x.Month }).IsUnique();
        b.Entity<MonthlyReturn>().HasOne(x => x.Facility).WithMany()
            .HasForeignKey(x => x.FacilityId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<MonthlyReturn>().HasOne(x => x.FinancialYear).WithMany()
            .HasForeignKey(x => x.FinancialYearId).OnDelete(DeleteBehavior.Restrict);

        // SQLite (sirf local demo) decimal ko SUM/ORDER nahi kar pata, isliye wahan double mein store karo.
        if (Database.IsSqlite())
        {
            foreach (var entity in b.Model.GetEntityTypes())
                foreach (var p in entity.GetProperties().Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
                    p.SetValueConverter(p.ClrType == typeof(decimal)
                        ? new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<decimal, double>(v => (double)v, v => (decimal)v)
                        : new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<decimal?, double?>(v => (double?)v, v => (decimal?)v));
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var user = _http?.HttpContext?.User?.Identity?.Name ?? "system";
        var now = DateTime.Now;
        foreach (var e in ChangeTracker.Entries<AuditableEntity>())
        {
            if (e.State == EntityState.Added)
            {
                e.Entity.CreatedOn = now;
                e.Entity.CreatedBy = user;
            }
            else if (e.State == EntityState.Modified)
            {
                e.Entity.UpdatedOn = now;
                e.Entity.UpdatedBy = user;
            }
        }
        return base.SaveChangesAsync(ct);
    }
}
