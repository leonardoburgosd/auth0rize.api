namespace Auth0rize.Domain.Entities;

public class Scope
{
    public short Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsSystemScope { get; set; }
    public bool IsActive { get; set; }
}
