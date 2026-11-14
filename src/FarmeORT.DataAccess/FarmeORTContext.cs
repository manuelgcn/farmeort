using FarmeORT.Domain;
using FarmeORT.Exceptions;

using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FarmeORT.DataAccess;

public sealed class FarmeORTContext(DbContextOptions<FarmeORTContext> options) : DbContext(options)
{
    // Tournament expone sus rondas por método (GetRounds), así que EF las mapea por el campo.
    public const string RoundsField = "rounds";

    private const string BattleIdColumn = "BattleId";
    private const string IdColumn = "Id";
    private const string PlayerIdColumn = "PlayerId";
    private const string RegistrationIdColumn = "RegistrationId";
    private const string RoundIdColumn = "RoundId";
    private const string SkillIdColumn = "SkillId";
    private const string TournamentIdColumn = "TournamentId";
    private const string UserIdColumn = "UserId";
    private const string WinnerParticipantIdColumn = "WinnerParticipantId";

    // datetime2 no guarda la zona: las fechas con hora se escriben en UTC y se marcan como UTC al leerlas.
    private static readonly ValueConverter<DateTime, DateTime> UtcDateTime =
        new(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public DbSet<User> Users => Set<User>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<PlayerSkill> PlayerSkills => Set<PlayerSkill>();
    public DbSet<Tournament> Tournaments => Set<Tournament>();
    public DbSet<Registration> Registrations => Set<Registration>();
    public DbSet<Round> Rounds => Set<Round>();
    public DbSet<Battle> Battles => Set<Battle>();
    public DbSet<BattleParticipant> BattleParticipants => Set<BattleParticipant>();
    public DbSet<BattleTurn> BattleTurns => Set<BattleTurn>();
    public DbSet<EloRule> EloRules => Set<EloRule>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        RenewUserConcurrencyTokens();
        try
        {
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrentModificationException();
        }
        catch (DbUpdateException exception) when (IsDuplicateAcceptedRegistration(exception))
        {
            throw new PlayerAlreadyRegisteredException("El jugador ya tiene una inscripción aceptada en el torneo.");
        }
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        RenewUserConcurrencyTokens();
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrentModificationException();
        }
        catch (DbUpdateException exception) when (IsDuplicateAcceptedRegistration(exception))
        {
            throw new PlayerAlreadyRegisteredException("El jugador ya tiene una inscripción aceptada en el torneo.");
        }
    }

    private static bool IsDuplicateAcceptedRegistration(DbUpdateException exception)
    {
        return exception.InnerException switch
        {
            SqlException sql => sql.Errors.Cast<SqlError>().Any(error => error.Number is 2601 or 2627
                && error.Message.Contains("'dbo.Registrations'", StringComparison.Ordinal)
                && error.Message.Contains("'IX_Registrations_TournamentId_PlayerId'", StringComparison.Ordinal)),
            SqliteException sqlite => sqlite.SqliteErrorCode == 19 && sqlite.SqliteExtendedErrorCode == 2067
                && sqlite.Message == "SQLite Error 19: 'UNIQUE constraint failed: Registrations.TournamentId, Registrations.PlayerId'.",
            _ => false,
        };
    }

    private void RenewUserConcurrencyTokens()
    {
        ChangeTracker.DetectChanges();
        foreach (var entry in ChangeTracker.Entries<User>().Where(entry => entry.State == EntityState.Modified))
        {
            // Solo cambia el valor actual; EF compara el token original leído o adjuntado.
            entry.Property(user => user.ConcurrencyToken).CurrentValue = Guid.NewGuid();
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Role>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<SkillCategory>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<TournamentStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<RegistrationStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<BattleStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<AuditEntityType>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.ConcurrencyToken).IsConcurrencyToken().ValueGeneratedNever();
            user.Property(u => u.Name).IsRequired();
            user.Property(u => u.LastName).HasMaxLength(25);
            user.Property(u => u.Email).HasMaxLength(254);
            user.Property(u => u.Nickname).HasMaxLength(20);
            user.Property(u => u.PasswordHash).HasMaxLength(512).IsRequired();
            user.HasIndex(u => u.Email).IsUnique();
            user.HasIndex(u => u.Nickname).IsUnique();
        });

        modelBuilder.Entity<Session>(session =>
        {
            session.HasKey(s => s.Token);
            session.Property(s => s.Token).HasMaxLength(100);
            session.HasOne(s => s.User).WithMany().HasForeignKey(UserIdColumn).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Skill>(skill =>
        {
            skill.Property(s => s.Code).HasMaxLength(20);
            skill.Property(s => s.Name).HasMaxLength(40);
            skill.Property(s => s.Description).HasMaxLength(300);
            skill.HasIndex(s => s.Code).IsUnique();
        });

        modelBuilder.Entity<EloRule>(rule =>
        {
            rule.Property(r => r.Name).HasMaxLength(30);
            rule.HasIndex(r => r.Name).IsUnique();

            // La regla del Ob1 va en la migración para que exista también en la base vacía.
            rule.HasData(new EloRule { Id = 1, Name = "Estándar", KFactor = 32 });
        });

        modelBuilder.Entity<AuditLog>()
            .Property(log => log.OccurredAt)
            .HasConversion(UtcDateTime);

        modelBuilder.Entity<AuditLog>()
            .HasIndex(log => new { log.EntityType, log.EntityId, log.OccurredAt });

        modelBuilder.Entity<PlayerSkill>(playerSkill =>
        {
            playerSkill.Property(ps => ps.Level);
            playerSkill.Property(ps => ps.DeclarationDate);
            playerSkill.HasOne(ps => ps.Player).WithMany().HasForeignKey(PlayerIdColumn).OnDelete(DeleteBehavior.Cascade);
            playerSkill.HasOne(ps => ps.Skill).WithMany().HasForeignKey(SkillIdColumn).OnDelete(DeleteBehavior.Restrict);
            playerSkill.HasKey(PlayerIdColumn, SkillIdColumn);
        });

        modelBuilder.Entity<Tournament>(tournament =>
        {
            tournament.Property(t => t.ConcurrencyToken).IsConcurrencyToken().ValueGeneratedNever();
            tournament.Property(t => t.Code).HasMaxLength(20);
            tournament.Property(t => t.Name).HasMaxLength(60);
            tournament.Property(t => t.Description).HasMaxLength(500);
            tournament.Property(t => t.SuspensionReason).HasMaxLength(200);
            tournament.Property(t => t.RequiredSkillIds);
            tournament.HasIndex(t => t.Code).IsUnique();
            tournament.HasOne<User>().WithMany().HasForeignKey(t => t.OrganizerId).OnDelete(DeleteBehavior.Restrict);
            tournament.HasOne<User>().WithMany().HasForeignKey(t => t.ChampionId).OnDelete(DeleteBehavior.Restrict);
            tournament.HasOne(t => t.EloRule).WithMany().HasForeignKey(t => t.EloRuleId).OnDelete(DeleteBehavior.Restrict);
            tournament.HasMany(t => t.Registrations).WithOne().HasForeignKey(TournamentIdColumn).OnDelete(DeleteBehavior.Cascade);
            tournament.HasMany<Round>(RoundsField).WithOne().HasForeignKey(TournamentIdColumn).IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Registration>(registration =>
        {
            registration.Property(r => r.RegisteredAt).HasConversion(UtcDateTime);
            registration.HasOne(r => r.Player).WithMany().HasForeignKey(PlayerIdColumn).OnDelete(DeleteBehavior.Restrict);
            registration.HasIndex(TournamentIdColumn);
            registration.HasIndex(TournamentIdColumn, PlayerIdColumn).IsUnique()
                .HasFilter("[Status] = 'Accepted' AND [TournamentId] IS NOT NULL");
        });

        modelBuilder.Entity<Round>(round =>
        {
            round.HasMany(r => r.Battles).WithOne().HasForeignKey(RoundIdColumn).IsRequired().OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Battle>(battle =>
        {
            battle.Property(b => b.VerdictComment).HasMaxLength(500);
            battle.Property(b => b.FinishedAt).HasConversion(UtcDateTime);
            battle.HasMany(b => b.Participants).WithOne().HasForeignKey(BattleIdColumn).IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            battle.HasMany(b => b.Turns).WithOne().HasForeignKey(BattleIdColumn).IsRequired().OnDelete(DeleteBehavior.Cascade);

            // El ganador es uno de los participantes de la batalla: se cargan con ella y EF resuelve la referencia.
            battle.HasOne(b => b.Winner).WithMany().HasForeignKey(WinnerParticipantIdColumn).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BattleTurn>(turn =>
        {
            turn.Property<int>(IdColumn);
            turn.HasKey(IdColumn);
            turn.Property(t => t.CastAt).HasConversion(UtcDateTime);
            turn.HasOne(t => t.Player).WithMany().HasForeignKey(PlayerIdColumn).OnDelete(DeleteBehavior.Restrict);
            turn.HasOne(t => t.Skill).WithMany().HasForeignKey(SkillIdColumn).OnDelete(DeleteBehavior.Restrict);
        });

        // Participantes y turnos no tienen identidad en el dominio: la clave es una propiedad sombra.
        modelBuilder.Entity<BattleParticipant>(participant =>
        {
            participant.Property<int>(IdColumn);
            participant.HasKey(IdColumn);
            participant.HasOne(p => p.Registration).WithMany().HasForeignKey(RegistrationIdColumn).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
