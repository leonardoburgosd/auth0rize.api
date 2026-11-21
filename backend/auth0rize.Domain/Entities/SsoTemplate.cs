namespace Auth0rize.Domain.Entities;

public class SsoTemplate
{
    public long Id { get; set; }
    public long SsoPageId { get; set; }
    public long? ParentTemplateId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Version { get; set; }
    public string HtmlTemplate { get; set; } = string.Empty;
    public string CssTemplate { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
}
