using CELD.Application.Equipment;
using CELD.Application.Lending;
using CELD.Application.User;
using Microsoft.EntityFrameworkCore;

namespace CELD.Infrastructure.Persistence;

public sealed class CELDDbContext : DbContext
{
    public CELDDbContext(
        DbContextOptions<CELDDbContext> options)
        : base(options)
    {
    }

    public DbSet<EquipmentCategory>
        EquipmentCategories => Set<EquipmentCategory>();

    public DbSet<EquipmentItem>
        EquipmentItems => Set<EquipmentItem>();

    public DbSet<Student>
        Students => Set<Student>();

    public DbSet<Reservation>
        Reservations => Set<Reservation>();

    public DbSet<LendingTransaction>
        LendingTransactions => Set<LendingTransaction>();

    public DbSet<User> Users => Set<User>();

    public DbSet<UserSession> UserSessions => Set<UserSession>();

    public DbSet<ReservationEvent> ReservationEvents => Set<ReservationEvent>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ReservationEvent>(builder =>
        {
            builder.ToTable("ReservationEvents");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.EventType)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            builder.Property(x => x.PreviousStatus)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Property(x => x.NewStatus)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            builder.Property(x => x.OccurredAtUtc)
                .IsRequired();

            builder.HasOne<Reservation>()
                .WithMany()
                .HasForeignKey(x => x.ReservationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.ActorUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => new
            {
                x.ReservationId,
                x.OccurredAtUtc
            });
        });

modelBuilder.Entity<User>(builder =>
        {
                builder.HasOne<Student>()
                    .WithMany()
                    .HasForeignKey(x => x.StudentNumber)
                    .OnDelete(DeleteBehavior.Restrict);


            builder.HasKey(x => x.Id);

            builder.Property(x => x.Username)
                .IsRequired()
                .HasMaxLength(100);

            builder.HasIndex(x => x.Username)
                .IsUnique();

            builder.Property(x => x.PasswordHash)
                .IsRequired();

            builder.Property(x => x.Role)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Property(x => x.StudentNumber)
                .HasMaxLength(50);
        });

        modelBuilder.Entity<UserSession>(builder =>
        {
            builder.HasKey(x => x.Id);

            builder.Property(x => x.TokenHash)
                .IsRequired()
                .HasMaxLength(64);

            builder.HasIndex(x => x.TokenHash)
                .IsUnique();

            builder.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EquipmentCategory>(
            builder =>
            {
                builder.HasKey(x => x.Id);

                builder.Property(x => x.Name)
                    .IsRequired()
                    .HasMaxLength(100);

                builder.HasData(
                    new EquipmentCategory(
                        Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        "Laptop"),

                    new EquipmentCategory(
                        Guid.Parse("22222222-2222-2222-2222-222222222222"),
                        "Camera"));
            });

        modelBuilder.Entity<EquipmentItem>(
            builder =>
            {
                builder.HasOne<EquipmentCategory>()
                    .WithMany()
                    .HasForeignKey(x => x.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);


                builder.HasKey(x => x.Id);

                builder.Property(x => x.AssetTag)
                    .IsRequired()
                    .HasMaxLength(50);

                builder.Property(x => x.Name)
                    .IsRequired()
                    .HasMaxLength(200);

                builder.Property(x => x.Description)
                    .IsRequired()
                    .HasMaxLength(500);

                builder.HasIndex(
                    x => x.AssetTag)
                    .IsUnique();

                builder.HasData(

                    new EquipmentItem(
                        Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                        "LT-001",
                        "Dell Latitude 7450",
                        Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        "Laptop for academic work and productivity."),

                    new EquipmentItem(
                        Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaab"),
                        "LT-002",
                        "Lenovo ThinkPad T14",
                        Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        "Laptop for coursework and research."),

                    new EquipmentItem(
                        Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaac"),
                        "LT-003",
                        "HP EliteBook 840",
                        Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        "Laptop for presentations and academic projects."),

                    new EquipmentItem(
                        Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaad"),
                        "LT-004",
                        "MacBook Air M3",
                        Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        "Laptop for academic and creative projects."),

                    new EquipmentItem(
                        Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaae"),
                        "LT-005",
                        "Dell XPS 13",
                        Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        "Laptop for portable academic work."),

                    new EquipmentItem(
                        Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                        "CAM-001",
                        "Canon EOS R50",
                        Guid.Parse("22222222-2222-2222-2222-222222222222"),
                        "Camera for photography and video projects."),

                    new EquipmentItem(
                        Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbba"),
                        "CAM-002",
                        "Sony Alpha A6400",
                        Guid.Parse("22222222-2222-2222-2222-222222222222"),
                        "Camera for photography and multimedia assignments."),

                    new EquipmentItem(
                        Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbc"),
                        "CAM-003",
                        "Nikon Z30",
                        Guid.Parse("22222222-2222-2222-2222-222222222222"),
                        "Camera for video recording and content creation."),

                    new EquipmentItem(
                        Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbd"),
                        "CAM-004",
                        "GoPro Hero 13",
                        Guid.Parse("22222222-2222-2222-2222-222222222222"),
                        "Action camera for field recording and multimedia projects."),

                    new EquipmentItem(
                        Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbe"),
                        "CAM-005",
                        "DJI Pocket 3",
                        Guid.Parse("22222222-2222-2222-2222-222222222222"),
                        "Compact camera for video and multimedia projects."));
            });

        modelBuilder.Entity<Student>(
            builder =>
            {
                builder.HasKey(
                    x => x.StudentNumber);

                builder.Property(x => x.FirstName)
                    .HasMaxLength(100);

                builder.Property(x => x.LastName)
                    .HasMaxLength(100);

                builder.Property(x => x.Email)
                    .HasMaxLength(200);
            });

        modelBuilder.Entity<Reservation>(
            builder =>
            {
                builder.HasOne<EquipmentItem>()
                    .WithMany()
                    .HasForeignKey(x => x.EquipmentItemId)
                    .OnDelete(DeleteBehavior.Restrict);

                builder.HasOne<Student>()
                    .WithMany()
                    .HasForeignKey(x => x.StudentNumber)
                    .OnDelete(DeleteBehavior.Restrict);


                builder.HasKey(x => x.Id);

                builder.HasIndex(x => x.EquipmentItemId)
                    .HasDatabaseName("UX_Reservations_OneActivePerEquipment")
                    .IsUnique()
                    .HasFilter("\"Status\" IN ('Reserved', 'CheckedOut')");

                builder.Property(x => x.Status)
                    .HasConversion<string>()
                    .HasMaxLength(20)
                    .IsRequired()
                    .IsConcurrencyToken();

                builder.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_Reservations_ValidStatus",
                        "\"Status\" IN ('Reserved', 'CheckedOut', 'Returned', 'Cancelled')");
                });
            });

        modelBuilder.Entity<LendingTransaction>(
            builder =>
            {
                builder.HasOne<EquipmentItem>()
                    .WithMany()
                    .HasForeignKey(x => x.EquipmentItemId)
                    .OnDelete(DeleteBehavior.Restrict);

                builder.HasOne<Student>()
                    .WithMany()
                    .HasForeignKey(x => x.StudentNumber)
                    .OnDelete(DeleteBehavior.Restrict);


                builder.HasKey(x => x.Id);

                builder.HasOne<Reservation>()
                    .WithMany()
                    .HasForeignKey(x => x.ReservationId)
                    .OnDelete(DeleteBehavior.Restrict);

                builder.HasIndex(x => x.ReservationId)
                    .IsUnique();

                builder.HasIndex(x => x.EquipmentItemId)
                    .IsUnique()
                    .HasFilter("\"ReturnedUtc\" IS NULL");

                builder.Property(x => x.ReturnedUtc)
                    .IsConcurrencyToken();
            });
    }
}


