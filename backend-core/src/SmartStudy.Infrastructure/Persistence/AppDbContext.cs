using Microsoft.EntityFrameworkCore;
using SmartStudy.Application.Common.Interfaces;
using SmartStudy.Domain.Entities;

namespace SmartStudy.Infrastructure.Persistence;

/// <summary>
/// Ngữ cảnh cơ sở dữ liệu Entity Framework Core 8 kết nối Microsoft SQL Server.
/// Tự động nạp toàn bộ 12 lớp cấu hình IEntityTypeConfiguration riêng biệt trong thư mục Configurations.
/// </summary>
public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<StudyRoom> StudyRooms => Set<StudyRoom>();
    public DbSet<RoomMember> RoomMembers => Set<RoomMember>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<CourseMaterial> CourseMaterials => Set<CourseMaterial>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<QuizQuestion> QuizQuestions => Set<QuizQuestion>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<QuizAttemptAnswer> QuizAttemptAnswers => Set<QuizAttemptAnswer>();
    public DbSet<FlashcardDeck> FlashcardDecks => Set<FlashcardDeck>();
    public DbSet<Flashcard> Flashcards => Set<Flashcard>();
    public DbSet<AiUsageLog> AiUsageLogs => Set<AiUsageLog>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<EmailVerificationToken> EmailVerificationTokens => Set<EmailVerificationToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Chuẩn hóa kiểu cột đặc thù SQL Server sang SQLite / PostgreSQL khi chạy môi trường Cloud 24/7
        if (Database.IsSqlite())
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    var columnType = property.GetColumnType();
                    if (string.Equals(columnType, "nvarchar(max)", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(columnType, "char(1)", StringComparison.OrdinalIgnoreCase))
                    {
                        property.SetColumnType("TEXT");
                    }
                }
            }
        }
        else if (Database.IsNpgsql())
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    var columnType = property.GetColumnType();
                    if (string.Equals(columnType, "nvarchar(max)", StringComparison.OrdinalIgnoreCase))
                    {
                        property.SetColumnType("text");
                    }
                    else if (string.Equals(columnType, "char(1)", StringComparison.OrdinalIgnoreCase))
                    {
                        property.SetColumnType("character(1)");
                    }
                }

                // PostgreSQL yêu cầu trích dẫn kép "StudentCode" thay vì dấu ngoặc vuông [StudentCode] của SQL Server
                foreach (var index in entityType.GetIndexes())
                {
                    var filter = index.GetFilter();
                    if (!string.IsNullOrEmpty(filter) && filter.Contains('['))
                    {
                        index.SetFilter(filter.Replace("[", "\"").Replace("]", "\""));
                    }
                }
            }
        }
    }
}
