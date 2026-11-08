namespace FarmeORT.BusinessLogic;

internal static class AuditDescription
{
    public static void AddChange<T>(List<string> differences, string label, T before, T after)
    {
        if (!EqualityComparer<T>.Default.Equals(before, after))
        {
            differences.Add($"{label}: '{before}' → '{after}'");
        }
    }
}
