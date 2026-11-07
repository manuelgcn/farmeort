using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class SkillService(ISkillRepository repository, ITransactionRunner transactions, IAuditLogger auditLogger) : ISkillService
{
    // Dueño de la transacción de cada skill: quien importa un lote no abre otra alrededor (bitácora OD2-112).
    public Skill Create(SkillCreation creation, User responsibleUser, string? importerName) =>
        transactions.Execute(() =>
        {
            var newSkill = new Skill
            {
                Code = creation.Code!,
                Name = creation.Name!,
                Description = creation.Description!,
                Category = creation.Category.GetValueOrDefault(),
                Difficulty = creation.Difficulty.GetValueOrDefault(),
            };
            EnsureCodeIsAvailable(newSkill.Code);

            var skill = repository.Add(newSkill);
            auditLogger.Record(
                AuditEntityType.Skill,
                skill.Id,
                importerName is null
                    ? $"Se creó la skill '{skill.Code}'."
                    : $"Se importó la skill '{skill.Code}' con el importador '{importerName}'.",
                responsibleUser);

            return skill;
        });

    public Skill Update(int id, Skill changes, User responsibleUser) =>
        transactions.Execute(() =>
        {
            var skill = GetById(id);
            EnsureCodeIsAvailable(changes.Code, excludeSkillId: id);
            var differences = new List<string>();
            DescribeChange(differences, "Código", skill.Code, changes.Code);
            DescribeChange(differences, "Nombre", skill.Name, changes.Name);
            DescribeChange(differences, "Descripción", skill.Description, changes.Description);
            DescribeChange(differences, "Categoría", skill.Category, changes.Category);
            DescribeChange(differences, "Dificultad", skill.Difficulty, changes.Difficulty);
            ReplaceAttributes(skill, changes);
            repository.Update(skill);
            if (differences.Count > 0)
            {
                auditLogger.Record(AuditEntityType.Skill, skill.Id,
                    $"Se modificó la skill: {string.Join("; ", differences)}.", responsibleUser);
            }

            return skill;
        });

    private static void DescribeChange<T>(List<string> differences, string field, T before, T after)
    {
        if (!EqualityComparer<T>.Default.Equals(before, after))
        {
            differences.Add($"{field}: '{before}' → '{after}'");
        }
    }

    public Skill SetActive(int id, bool isActive, User responsibleUser) =>
        transactions.Execute(() =>
        {
            var skill = GetById(id);
            var before = skill.IsActive;
            if (isActive) skill.Activate();
            else skill.Deactivate();
            repository.Update(skill);
            if (before != skill.IsActive)
            {
                auditLogger.Record(AuditEntityType.Skill, skill.Id,
                    $"Se cambió el estado de la skill: {ActivityLabel(before)} → {ActivityLabel(skill.IsActive)}.", responsibleUser);
            }

            return skill;
        });

    private static string ActivityLabel(bool active) => active ? "Activa" : "Inactiva";

    public Skill GetById(int id) =>
        repository.GetById(id) ?? throw new SkillNotFoundException($"No existe una skill con id {id}.");

    public IEnumerable<Skill> GetAll(SkillFilter filter) => repository.GetAll(MatchesFilter(filter));

    // Un filtro nulo no restringe. ToUpper en vez de StringComparison porque EF Core no traduce este último.
    private static Expression<Func<Skill, bool>> MatchesFilter(SkillFilter filter) => skill =>
        (filter.IsActive == null || skill.IsActive == filter.IsActive) &&
        (filter.Category == null || skill.Category == filter.Category) &&
        (filter.Difficulty == null || skill.Difficulty == filter.Difficulty) &&
        (filter.Name == null || skill.Name.ToUpper().Contains(filter.Name.ToUpper()));

    private void EnsureCodeIsAvailable(string code, int? excludeSkillId = null)
    {
        if (repository.ExistsByCode(code, excludeSkillId))
        {
            throw new SkillCodeAlreadyExistsException($"Ya existe una skill con el código '{code}'.");
        }
    }

    private static void ReplaceAttributes(Skill skill, Skill changes)
    {
        skill.Code = changes.Code;
        skill.Name = changes.Name;
        skill.Description = changes.Description;
        skill.Category = changes.Category;
        skill.Difficulty = changes.Difficulty;
    }
}