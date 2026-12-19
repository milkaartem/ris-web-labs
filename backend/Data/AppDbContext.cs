using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Data;

/// <summary>
/// Контекст базы данных PostgreSQL для обращений в деканат (EF Core).
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Appeal> Appeals => Set<Appeal>();
    public DbSet<ServiceType> ServiceTypes => Set<ServiceType>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<AppealStatusEntity> AppealStatuses => Set<AppealStatusEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("roles");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").HasColumnType("smallint").ValueGeneratedNever();
            entity.Property(e => e.Code).HasColumnName("code").HasMaxLength(20).IsRequired();
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(60).IsRequired();
            entity.HasIndex(e => e.Code).IsUnique();

            entity.HasData(
                new Role { Id = UserRole.Student, Code = "Student", Title = "Студент" },
                new Role { Id = UserRole.ViceDean, Code = "ViceDean", Title = "Заместитель декана" },
                new Role { Id = UserRole.Staff, Code = "Staff", Title = "Сотрудник деканата" }
            );
        });

        modelBuilder.Entity<AppealStatusEntity>(entity =>
        {
            entity.ToTable("appeal_statuses");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").HasColumnType("smallint").ValueGeneratedNever();
            entity.Property(e => e.Code).HasColumnName("code").HasMaxLength(20).IsRequired();
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(40).IsRequired();
            entity.HasIndex(e => e.Code).IsUnique();

            entity.HasData(
                new AppealStatusEntity { Id = AppealStatus.New, Code = "New", Title = "Поступило" },
                new AppealStatusEntity { Id = AppealStatus.InProgress, Code = "InProgress", Title = "В обработке" },
                new AppealStatusEntity { Id = AppealStatus.Closed, Code = "Closed", Title = "Исполнено" },
                new AppealStatusEntity { Id = AppealStatus.Cancelled, Code = "Cancelled", Title = "Отклонено" }
            );
        });

        modelBuilder.Entity<ServiceType>(entity =>
        {
            entity.ToTable("service_types");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasColumnName("description").HasMaxLength(500).IsRequired().HasDefaultValue("");
            entity.Property(e => e.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValue(true);
            entity.HasIndex(e => e.Name).IsUnique();

            entity.HasData(
                new ServiceType { Id = 1, Name = "Справка об обучении", Description = "Подготовка и выдача справки установленного образца", IsActive = true },
                new ServiceType { Id = 2, Name = "Перевод в другую группу", Description = "Рассмотрение заявления о переводе внутри института", IsActive = true },
                new ServiceType { Id = 3, Name = "Повышенная стипендия", Description = "Вопросы назначения и перерасчёта повышенной стипендии", IsActive = true },
                new ServiceType { Id = 4, Name = "Дубликат студенческого билета", Description = "Оформление дубликата при утере документа", IsActive = true }
            );
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.FullName).HasColumnName("full_name").HasMaxLength(120).IsRequired();
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(120).IsRequired();
            entity.Property(e => e.Role)
                .HasColumnName("role_id")
                .HasColumnType("smallint")
                .IsRequired();
            entity.Property(e => e.PasswordHash).HasColumnName("password_hash").HasMaxLength(200).IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").IsRequired().HasDefaultValueSql("now()");
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.Role).HasDatabaseName("users_role_id_idx");

            entity.HasOne(e => e.RoleRef)
                .WithMany()
                .HasForeignKey(e => e.Role)
                .OnDelete(DeleteBehavior.Restrict);

            var seedDate = new DateTimeOffset(2026, 9, 1, 0, 0, 0, TimeSpan.Zero);
            entity.HasData(
                new User { Id = 1, FullName = "Югин Артем", Email = "artem.yugin@kgeu.ru", Role = UserRole.Student, PasswordHash = "AQAAAAIAAYagAAAAENSesmpgVrTtigB3B7gL2zrDqUy9wrXW8H+dxh1LaRJX/mIR9tVRFncJa/Yi6lY4tg==", CreatedAt = seedDate },
                new User { Id = 2, FullName = "Соколова Елена Сергеевна", Email = "sokolova.es@kgeu.ru", Role = UserRole.Staff, PasswordHash = "AQAAAAIAAYagAAAAEPymA5V1Lt6kxKYIYxeOKVpnuN+Ddtb7h8vXdZReYnR0OcIDqrydR4cQtzCivkYLIw==", CreatedAt = seedDate },
                new User { Id = 3, FullName = "Галеев Марат Рафаэлевич", Email = "galeev.mr@kgeu.ru", Role = UserRole.ViceDean, PasswordHash = "AQAAAAIAAYagAAAAEGs/NxcRE6P3v1EUxuVCDx3qhzIh0hA5BtNetORjuk2q96UPfA1cLLi+cFI04v2mKA==", CreatedAt = seedDate },
                new User { Id = 4, FullName = "Сафина Алина Ильнуровна", Email = "safina.ai@kgeu.ru", Role = UserRole.Student, PasswordHash = "AQAAAAIAAYagAAAAEPEITn+GjIej7tNAdzzIWER4+kfAdvqHIiveghVO3+FuwiqqBoQhaA98fFdd2rz00Q==", CreatedAt = seedDate },
                new User { Id = 5, FullName = "Петров Дмитрий Алексеевич", Email = "petrov.da@kgeu.ru", Role = UserRole.Staff, PasswordHash = "AQAAAAIAAYagAAAAEDrHJNJxfaHH0kE8zipfig0ivhN6YbTiisMdNyzsbIofG6YUpyVa/EKGWkdRFrd/MQ==", CreatedAt = seedDate }
            );
        });

        modelBuilder.Entity<Appeal>(entity =>
        {
            entity.ToTable("appeals", t =>
            {
                t.HasCheckConstraint("appeals_title_check", "char_length(btrim(title)) BETWEEN 5 AND 80");
                t.HasCheckConstraint("appeals_description_check", "char_length(btrim(description)) BETWEEN 10 AND 500");
            });

            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Number).HasColumnName("number").HasMaxLength(40).IsRequired();
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(80).IsRequired();
            entity.Property(e => e.Description).HasColumnName("description").HasMaxLength(500).IsRequired();
            entity.Property(e => e.ServiceTypeId).HasColumnName("service_type_id").IsRequired();
            entity.Property(e => e.Status)
                .HasColumnName("status_id")
                .HasColumnType("smallint")
                .IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").IsRequired().HasDefaultValueSql("now()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").IsRequired().HasDefaultValueSql("now()");
            entity.Property(e => e.CreatedByUserId).HasColumnName("created_by_user_id").IsRequired();
            entity.Property(e => e.AssigneeUserId).HasColumnName("assignee_user_id");

            entity.HasIndex(e => e.Number).IsUnique();
            entity.HasIndex(e => e.Status).HasDatabaseName("appeals_status_id_idx");
            entity.HasIndex(e => e.ServiceTypeId).HasDatabaseName("appeals_service_type_id_idx");
            entity.HasIndex(e => e.CreatedAt).IsDescending().HasDatabaseName("appeals_created_at_idx");
            entity.HasIndex(e => e.CreatedByUserId).HasDatabaseName("appeals_created_by_user_id_idx");
            entity.HasIndex(e => e.AssigneeUserId).HasDatabaseName("appeals_assignee_user_id_idx");

            entity.HasOne(e => e.StatusRef)
                .WithMany()
                .HasForeignKey(e => e.Status)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ServiceType)
                .WithMany()
                .HasForeignKey(e => e.ServiceTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.CreatedByUser)
                .WithMany()
                .HasForeignKey(e => e.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.AssigneeUser)
                .WithMany()
                .HasForeignKey(e => e.AssigneeUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
