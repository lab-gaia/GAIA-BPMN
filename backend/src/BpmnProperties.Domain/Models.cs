namespace BpmnProperties.Domain;

public enum PropertyDataType
{
    Text,
    MultilineText,
    Integer,
    Decimal,
    Boolean,
    Date,
    DateTime,
    SingleSelect,
    MultiSelect,
    FileReference
}

public sealed class Process
{
    private Process() { }

    public Process(string externalKey, string name)
    {
        if (string.IsNullOrWhiteSpace(externalKey)) throw new ArgumentException("External key is required.", nameof(externalKey));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        ExternalKey = externalKey.Trim();
        Name = name.Trim();
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid SuborganizationId { get; private set; }
    public Suborganization Suborganization { get; private set; } = null!;
    public string ExternalKey { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? DiagramObjectKey { get; private set; }
    public string? FileName { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public List<BpmnElement> Elements { get; private set; } = [];
    public List<PropertyDefinition> PropertyDefinitions { get; private set; } = [];

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        Name = name.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void AttachDiagram(string key, string fileName)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Diagram key is required.", nameof(key));
        if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("File name is required.", nameof(fileName));
        DiagramObjectKey = key.Trim();
        FileName = fileName.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void AssignToSuborganization(Guid suborganizationId)
    {
        if (suborganizationId == Guid.Empty) throw new ArgumentException("Suborganization is required.", nameof(suborganizationId));
        SuborganizationId = suborganizationId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public sealed class Organization
{
    private Organization() { }

    public Organization(string name, string? code = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Organization name is required.", nameof(name));
        Id = Guid.NewGuid();
        Name = name.Trim();
        Code = string.IsNullOrWhiteSpace(code) ? null : code.Trim();
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Code { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public List<Suborganization> Suborganizations { get; private set; } = [];

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Organization name is required.", nameof(name));
        Name = name.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public sealed class Suborganization
{
    private Suborganization() { }

    public Suborganization(Guid organizationId, string name, string? code = null)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("Organization is required.", nameof(organizationId));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Suborganization name is required.", nameof(name));
        Id = Guid.NewGuid();
        OrganizationId = organizationId;
        Name = name.Trim();
        Code = string.IsNullOrWhiteSpace(code) ? null : code.Trim();
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; }
    public Organization Organization { get; private set; } = null!;
    public string Name { get; private set; } = string.Empty;
    public string? Code { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public List<Process> Processes { get; private set; } = [];

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Suborganization name is required.", nameof(name));
        Name = name.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public sealed class BpmnElement
{
    private BpmnElement() { }

    public BpmnElement(Guid processId, string externalElementId, string? elementType, string? name)
    {
        if (string.IsNullOrWhiteSpace(externalElementId)) throw new ArgumentException("External element ID is required.", nameof(externalElementId));
        ProcessId = processId;
        ExternalElementId = Truncate(externalElementId.Trim(), 200)!;
        ElementType = Truncate(elementType?.Trim(), 200);
        Name = Truncate(name?.Trim(), 300);
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ProcessId { get; private set; }
    public string ExternalElementId { get; private set; } = string.Empty;
    public string? ElementType { get; private set; }
    public string? Name { get; private set; }
    public string? Description { get; private set; }
    public string? Resources { get; private set; }
    public string? Instructions { get; private set; }
    public List<PropertyValue> PropertyValues { get; private set; } = [];
    public List<ElementAttachment> Attachments { get; private set; } = [];

    public void Rename(string? name, string? elementType)
    {
        Name = Truncate(name?.Trim(), 300);
        ElementType = Truncate(elementType?.Trim(), 200);
    }

    public void UpdateMetadata(string? description, string? resources, string? instructions)
    {
        Description = Normalize(description);
        Resources = Normalize(resources);
        Instructions = Normalize(instructions);
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string? Truncate(string? value, int maxLength) => value is null || value.Length <= maxLength ? value : value[..maxLength];
}

public sealed class ElementAttachment
{
    private ElementAttachment() { }

    public ElementAttachment(Guid elementId, string objectKey, string fileName, string contentType, long size)
    {
        if (string.IsNullOrWhiteSpace(objectKey)) throw new ArgumentException("Object key is required.", nameof(objectKey));
        if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("File name is required.", nameof(fileName));
        Id = Guid.NewGuid();
        ElementId = elementId;
        ObjectKey = objectKey.Trim();
        FileName = fileName.Trim();
        ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim();
        Size = size;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid ElementId { get; private set; }
    public string ObjectKey { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = "application/octet-stream";
    public long Size { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}

public sealed class PropertyDefinition
{
    private PropertyDefinition() { }

    public PropertyDefinition(Guid? processId, string key, string displayName, PropertyDataType dataType)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Key is required.", nameof(key));
        if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Display name is required.", nameof(displayName));
        Id = Guid.NewGuid();
        ProcessId = processId;
        Key = key.Trim();
        DisplayName = displayName.Trim();
        DataType = dataType;
    }

    public Guid Id { get; private set; }
    public Guid? ProcessId { get; private set; }
    public string Key { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public PropertyDataType DataType { get; private set; }
    public bool IsRequired { get; private set; }
    public bool IsActive { get; private set; } = true;
    public int DisplayOrder { get; private set; }
    public string? DefaultValueJson { get; private set; }
    public List<PropertyOption> Options { get; private set; } = [];

    public void Configure(string? description, bool isRequired, int displayOrder, string? defaultValueJson)
    {
        Description = description?.Trim();
        IsRequired = isRequired;
        DisplayOrder = displayOrder;
        DefaultValueJson = defaultValueJson;
    }
}

public sealed class PropertyOption
{
    private PropertyOption() { }

    public PropertyOption(Guid propertyDefinitionId, string value, string label, int displayOrder)
    {
        Id = Guid.NewGuid();
        PropertyDefinitionId = propertyDefinitionId;
        Value = value.Trim();
        Label = label.Trim();
        DisplayOrder = displayOrder;
    }

    public Guid Id { get; private set; }
    public Guid PropertyDefinitionId { get; private set; }
    public string Value { get; private set; } = string.Empty;
    public string Label { get; private set; } = string.Empty;
    public int DisplayOrder { get; private set; }
}

public sealed class PropertyValue
{
    private PropertyValue() { }

    public PropertyValue(Guid elementId, Guid propertyDefinitionId, string valueJson)
    {
        Id = Guid.NewGuid();
        ElementId = elementId;
        PropertyDefinitionId = propertyDefinitionId;
        ValueJson = valueJson;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid ElementId { get; private set; }
    public Guid PropertyDefinitionId { get; private set; }
    public string ValueJson { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; private set; }
    public byte[] Version { get; private set; } = Guid.NewGuid().ToByteArray();

    public void Update(string valueJson)
    {
        ValueJson = valueJson;
        UpdatedAt = DateTimeOffset.UtcNow;
        Version = Guid.NewGuid().ToByteArray();
    }
}

public enum UserRole
{
    Admin,
    Guest
}

public sealed class User
{
    private User() { }

    public User(string username, string displayName, string passwordHash, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(username)) throw new ArgumentException("Username is required.", nameof(username));
        if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Display name is required.", nameof(displayName));
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        Id = Guid.NewGuid();
        Username = username.Trim().ToLowerInvariant();
        DisplayName = displayName.Trim();
        PasswordHash = passwordHash;
        Role = role;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public string? AvatarObjectKey { get; private set; }
    public string? AvatarContentType { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public void UpdateProfile(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Display name is required.", nameof(displayName));
        DisplayName = displayName.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        PasswordHash = passwordHash;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SetAvatar(string? key, string? contentType)
    {
        AvatarObjectKey = string.IsNullOrWhiteSpace(key) ? null : key.Trim();
        AvatarContentType = string.IsNullOrWhiteSpace(contentType) ? null : contentType.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public sealed class LoginAttempt
{
    private LoginAttempt() { }

    public LoginAttempt(string? ip, string? username, bool success, int? httpStatus)
    {
        Id = Guid.NewGuid();
        OccurredAt = DateTimeOffset.UtcNow;
        Ip = Truncate(string.IsNullOrWhiteSpace(ip) ? null : ip.Trim(), 45);
        Username = Truncate((username ?? string.Empty).Trim().ToLowerInvariant(), 100) ?? string.Empty;
        Success = success;
        HttpStatus = httpStatus;
    }

    public Guid Id { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public string? Ip { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public bool Success { get; private set; }
    public int? HttpStatus { get; private set; }

    private static string? Truncate(string? value, int maxLength)
    {
        if (value is null) return null;
        return value.Length <= maxLength ? value : value[..maxLength];
    }
}

public static class BlockedIpSources
{
    public const string Manual = "manual";
    public const string Firehol = "firehol";
    public const string Ambos = "ambos";
}

public sealed class BlockedIp
{
    private BlockedIp() { }

    public BlockedIp(string ip, string source, string? lastUri, string? lastUserAgent)
    {
        if (string.IsNullOrWhiteSpace(ip)) throw new ArgumentException("IP is required.", nameof(ip));
        Id = Guid.NewGuid();
        Ip = Truncate(ip.Trim(), 45);
        Source = NormalizeSource(source);
        HitCount = 1;
        FirstSeenAt = DateTimeOffset.UtcNow;
        LastSeenAt = FirstSeenAt;
        LastUri = Truncate(lastUri, 512);
        LastUserAgent = Truncate(lastUserAgent, 512);
    }

    public Guid Id { get; private set; }
    public string Ip { get; private set; } = string.Empty;
    public string Source { get; private set; } = BlockedIpSources.Manual;
    public int HitCount { get; private set; }
    public DateTimeOffset FirstSeenAt { get; private set; }
    public DateTimeOffset LastSeenAt { get; private set; }
    public string LastUri { get; private set; } = string.Empty;
    public string LastUserAgent { get; private set; } = string.Empty;

    public void RecordHit(string source, string? lastUri, string? lastUserAgent)
    {
        HitCount++;
        Source = MergeSource(Source, source);
        LastSeenAt = DateTimeOffset.UtcNow;
        LastUri = Truncate(lastUri, 512);
        LastUserAgent = Truncate(lastUserAgent, 512);
    }

    public static string NormalizeSource(string? source)
    {
        var value = (source ?? string.Empty).Trim().ToLowerInvariant();
        return value is BlockedIpSources.Manual or BlockedIpSources.Firehol or BlockedIpSources.Ambos
            ? value
            : BlockedIpSources.Manual;
    }

    public static string MergeSource(string existing, string incoming)
    {
        var current = NormalizeSource(existing);
        var next = NormalizeSource(incoming);
        return current == next ? current : BlockedIpSources.Ambos;
    }

    private static string Truncate(string? value, int maxLength)
    {
        var text = value ?? string.Empty;
        return text.Length <= maxLength ? text : text[..maxLength];
    }
}
