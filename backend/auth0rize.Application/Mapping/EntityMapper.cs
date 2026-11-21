using Auth0rize.Application.DTOs.Responses;

namespace Auth0rize.Application.Mapping;

public static class EntityMapper
{
    public static UserResponse MapUser(dynamic u) => new()
    {
        Id = u.Id, UserTypeId = u.UserTypeId, UserTypeCode = u.UserTypeCode ?? "", UserTypeName = u.UserTypeName ?? "",
        Email = u.Email, UserName = u.UserName, FirstName = u.FirstName, LastName = u.LastName,
        IsActive = u.IsActive, IsConfirmed = u.IsConfirmed, IsDoubleFactorActive = u.IsDoubleFactorActive,
        IsSystemOwner = u.IsSystemOwner, LastLoginDate = u.LastLoginDate, RegistrationDate = u.RegistrationDate
    };

    public static DomainResponse MapDomain(dynamic d) => new()
    {
        Id = d.Id, Code = d.Code, Name = d.Name, Description = d.Description ?? "",
        EmailDomain = d.EmailDomain, LogoUrl = d.LogoUrl ?? "", IsActive = d.IsActive, RegistrationDate = d.RegistrationDate
    };

    public static CompanyResponse MapCompany(dynamic c) => new()
    {
        Id = c.Id, Code = c.Code, DomainId = c.DomainId, Name = c.Name,
        Description = c.Description ?? "", IsActive = c.IsActive, RegistrationDate = c.RegistrationDate
    };

    public static ApplicationResponse MapApplication(dynamic a) => new()
    {
        Id = a.Id, Code = a.Code, Name = a.Name, Description = a.Description ?? "",
        ClientId = a.ClientId, IsConfidential = a.IsConfidential, IsActive = a.IsActive, RegistrationDate = a.RegistrationDate
    };

    public static RoleResponse MapRole(dynamic r) => new()
    {
        Id = r.Id, Code = r.Code, Name = r.Name, Scope = r.Scope,
        IsSystemRole = r.IsSystemRole, IsActive = r.IsActive
    };

    public static PermissionResponse MapPermission(dynamic p) => new()
    {
        Id = p.Id, Code = p.Code, Name = p.Name, Resource = p.Resource, Action = p.Action
    };

    public static SessionResponse MapSession(dynamic s) => new()
    {
        Id = s.Id, UserId = s.UserId, ApplicationId = s.ApplicationId, IpAddress = s.IpAddress,
        UserAgent = s.UserAgent, CreatedDate = s.CreatedDate, LastActivityDate = s.LastActivityDate,
        ExpirationDate = s.ExpirationDate, IsActive = s.IsActive
    };

    public static TransferResponse MapTransfer(dynamic t) => new()
    {
        Id = t.Id, FromUserId = t.FromUserId, ToUserId = t.ToUserId, Status = t.Status,
        RequestedDate = t.RequestedDate, FromUserConfirmedDate = t.FromUserConfirmedDate,
        ToUserConfirmedDate = t.ToUserConfirmedDate, ExpirationDate = t.ExpirationDate,
        CompletedDate = t.CompletedDate, Reason = t.Reason
    };

    public static AuditEventResponse MapAuditEvent(dynamic e) => new()
    {
        Id = e.Id, UserId = e.UserId, ApplicationId = e.ApplicationId, DomainId = e.DomainId,
        CompanyId = e.CompanyId, EventType = e.EventType, Success = e.Success,
        IpAddress = (string?)e.IpAddress ?? "", UserAgent = (string?)e.UserAgent ?? "",
        FailureReason = e.FailureReason, RegistrationDate = e.RegistrationDate,
        UserEmail = (string?)e.UserEmail ?? "",
        UserName = (string?)e.UserName ?? "",
        UserFullName = (string?)e.UserFullName ?? "",
        ApplicationName = (string?)e.ApplicationName ?? "",
        ApplicationClientId = (string?)e.ApplicationClientId ?? "",
        DomainName = (string?)e.DomainName ?? "",
        CompanyName = (string?)e.CompanyName ?? "",
        Source = (string?)e.Source ?? "UNKNOWN"
    };

    public static AdministrativeEventResponse MapAdministrativeEvent(dynamic e) => new()
    {
        Id = e.Id, UserId = e.UserId, DomainId = e.DomainId, CompanyId = e.CompanyId,
        ApplicationId = e.ApplicationId, TargetUserId = e.TargetUserId, EventType = e.EventType,
        EntityType = e.EntityType, EntityId = e.EntityId, Description = e.Description,
        IpAddress = e.IpAddress, UserAgent = e.UserAgent, RegistrationDate = e.RegistrationDate
    };

    public static SsoPageResponse MapSsoPage(dynamic p) => new()
    {
        Id = p.Id, DomainId = p.DomainId, Code = p.Code, Name = p.Name,
        PageType = p.PageType, IsActive = p.IsActive, RegistrationDate = p.RegistrationDate
    };

    public static SsoPageResponse MapSsoPageWithBranding(dynamic p) => new()
    {
        Id = p.Id, DomainId = p.DomainId, Code = p.Code, Name = p.Name,
        PageType = p.PageType, IsActive = p.IsActive, RegistrationDate = p.RegistrationDate,
        DomainName = p.DomainName ?? "", DomainLogoUrl = p.DomainLogoUrl ?? ""
    };

    public static SsoTemplateResponse MapSsoTemplate(dynamic t) => new()
    {
        Id = t.Id, SsoPageId = t.SsoPageId, ParentTemplateId = t.ParentTemplateId,
        Name = t.Name, Version = t.Version, HtmlTemplate = t.HtmlTemplate,
        CssTemplate = t.CssTemplate, IsDefault = t.IsDefault, IsActive = t.IsActive, RegistrationDate = t.RegistrationDate
    };

    public static RedirectUriResponse MapRedirectUri(dynamic r) => new()
    {
        Id = r.Id, ApplicationId = r.ApplicationId, RedirectUri = r.RedirectUri, IsActive = r.IsActive
    };

    public static ScopeResponse MapScope(dynamic s) => new()
    {
        Id = s.Id, Code = s.Code, Name = s.Name, Description = s.Description ?? "", IsSystemScope = s.IsSystemScope
    };

    public static MfaStatusResponse MapMfaStatus(dynamic m) => new()
    {
        IsEnabled = m.IsActive, IsVerified = m.IsVerified, MfaType = m.MfaType, SetupDate = m.RegistrationDate
    };

    public static SetupStatusResponse MapSetupStatus(dynamic c) => new()
    {
        IsInitialized = c.IsInitialized, InitializationDate = c.InitializationDate,
        SystemOwnerId = c.SystemOwnerId, RequireOwnerMfa = c.RequireOwnerMfa,
        RequireEmailConfirmation = c.RequireEmailConfirmation
    };
}
