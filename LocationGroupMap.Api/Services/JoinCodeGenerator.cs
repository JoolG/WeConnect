namespace LocationGroupMap.Api.Services;

public class JoinCodeGenerator
{
    private static readonly Random Random = new();
    private const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    public string GenerateCode(int length = 6)
    {
        return new string(Enumerable.Range(0, length)
            .Select(_ => Chars[Random.Next(Chars.Length)])
            .ToArray());
    }
}
