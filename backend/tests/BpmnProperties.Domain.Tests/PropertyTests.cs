using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using BpmnProperties.Application;
using BpmnProperties.Domain;
using BpmnProperties.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BpmnProperties.Domain.Tests;

public sealed class PropertyTests
{
    [Fact]
    public void BpmnXmlParsesTasksAndRoundTripsIo()
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("""
            <definitions xmlns="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:vendor="urn:vendor">
              <process id="Process_1" name="Order"><task id="Task_1" name="Review"><extensionElements><vendor:custom /></extensionElements></task></process>
            </definitions>
            """));

        var parsed = BpmnXml.Parse(stream, "order.bpmn");
        Assert.Equal("order", parsed.Name);
        Assert.Equal("Process_1", parsed.ExternalKey);
        Assert.Single(parsed.Tasks);
        Assert.Equal("Task_1", parsed.Tasks[0].ExternalElementId);

        BpmnXml.ApplyTaskValues(parsed.Xml, new Dictionary<string, (string?, string?)>
        {
            ["Task_1"] = ("Check order", "Approved")
        });

        var text = BpmnXml.Serialize(parsed.Xml);
        Assert.Contains("vendor:custom", text);
        Assert.Contains("Check order", text);
        Assert.Contains("Approved", text);
        Assert.DoesNotContain("encoding=\"utf-16\"", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void BpmnXmlParsesGatewaysAndEventsAsEditableElements()
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("""
            <definitions xmlns="http://www.omg.org/spec/BPMN/20100524/MODEL">
              <process id="Process_1" name="Order">
                <startEvent id="Start_1" name="Start" />
                <exclusiveGateway id="Gateway_1" name="Decision" />
                <endEvent id="End_1" name="End" />
              </process>
            </definitions>
            """));

        var parsed = BpmnXml.Parse(stream, "order.bpmn");

        Assert.Empty(parsed.Tasks);
        Assert.Contains(parsed.Elements, element => element.ElementType == "startEvent");
        Assert.Contains(parsed.Elements, element => element.ElementType == "exclusiveGateway");
        Assert.Contains(parsed.Elements, element => element.ElementType == "endEvent");
        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "Start_1_label" && element.ElementType == "label");
    }

    [Fact]
    public void BpmnXmlParsesLanesAndParticipantsAsEditableElements()
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("""
            <definitions xmlns="http://www.omg.org/spec/BPMN/20100524/MODEL">
              <collaboration id="Collaboration_1">
                <participant id="Pool_Main" name="Unidade" processRef="Process_1" />
                <participant id="Pool_Audit" name="Auditoria" />
              </collaboration>
              <process id="Process_1" name="Order">
                <laneSet id="LaneSet_1">
                  <lane id="Lane_A" name="Atendimento">
                    <flowNodeRef>Task_1</flowNodeRef>
                    <childLaneSet id="LaneSet_2">
                      <lane id="Lane_A1" name="Triagem" />
                    </childLaneSet>
                  </lane>
                  <lane id="Lane_B" name="Analise" />
                </laneSet>
                <task id="Task_1" name="Review" />
              </process>
            </definitions>
            """));

        var parsed = BpmnXml.Parse(stream, "order.bpmn");

        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "Pool_Main" && element.ElementType == "participant");
        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "Pool_Audit" && element.Name == "Auditoria");
        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "Lane_A" && element.ElementType == "lane");
        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "Lane_A1" && element.Name == "Triagem");
        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "Lane_B");
        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "LaneSet_1" && element.ElementType == "laneSet");
        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "LaneSet_2" && element.ElementType == "childLaneSet");
        Assert.Single(parsed.Tasks);
    }

    [Fact]
    public void BpmnXmlParsesFlowsAnnotationsGroupsAndLabels()
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("""
            <definitions xmlns="http://www.omg.org/spec/BPMN/20100524/MODEL">
              <collaboration id="Collaboration_1">
                <participant id="Pool_Main" processRef="Process_1" />
                <messageFlow id="Message_1" name="Aviso" sourceRef="Task_1" targetRef="Task_1" />
                <textAnnotation id="Note_1">
                  <text>Observacao</text>
                </textAnnotation>
                <association id="Assoc_1" sourceRef="Task_1" targetRef="Note_1" />
                <group id="Group_1" />
              </collaboration>
              <process id="Process_1" name="Order">
                <task id="Task_1" name="Review" />
                <sequenceFlow id="Flow_1" name="Segue" sourceRef="Task_1" targetRef="Task_1" />
              </process>
            </definitions>
            """));

        var parsed = BpmnXml.Parse(stream, "order.bpmn");

        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "Flow_1" && element.ElementType == "sequenceFlow");
        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "Message_1" && element.ElementType == "messageFlow");
        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "Assoc_1" && element.ElementType == "association");
        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "Note_1" && element.ElementType == "textAnnotation");
        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "Group_1" && element.ElementType == "group");
        Assert.Contains(parsed.Elements, element => element.ExternalElementId == "Flow_1_label" && element.ElementType == "label");
        Assert.DoesNotContain(parsed.Elements, element => element.ElementType is "collaboration" or "process" or "definitions");
    }

    [Fact]
    public void BpmnXmlRejectsDtd()
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("""
            <!DOCTYPE definitions [<!ENTITY xxe SYSTEM "file:///etc/passwd">]>
            <definitions><process id="p" name="x"><task id="t" name="&xxe;" /></process></definitions>
            """));

        Assert.Throws<XmlException>(() => BpmnXml.Parse(stream));
    }

    [Fact]
    public void BpmnXmlUsesFileNameAsProcessNameWhenXmlHasOnlyId()
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("""
            <definitions xmlns="http://www.omg.org/spec/BPMN/20100524/MODEL">
              <process id="Process_1"><task id="Task_1" name="Review" /></process>
            </definitions>
            """));

        var parsed = BpmnXml.Parse(stream, @"C:\uploads\Fluxo de Compras.bpmn");

        Assert.Equal("Fluxo de Compras", parsed.Name);
        Assert.Equal("Process_1", parsed.ExternalKey);
    }

    [Fact]
    public void ElementIdsAreScopedByProcess()
    {
        var first = new BpmnElement(Guid.NewGuid(), "Task_1", "task", "First");
        var second = new BpmnElement(Guid.NewGuid(), "Task_1", "task", "Second");

        Assert.Equal(first.ExternalElementId, second.ExternalElementId);
        Assert.NotEqual(first.ProcessId, second.ProcessId);
    }

    [Fact]
    public void OrganizationalEntitiesRequireValidNamesAndPreserveHierarchy()
    {
        var organization = new Organization("  Saúde  ", "SAUDE");
        var suborganization = new Suborganization(organization.Id, "  Vigilância  ", "VIG");

        Assert.Equal("Saúde", organization.Name);
        Assert.Equal("SAUDE", organization.Code);
        Assert.Equal(organization.Id, suborganization.OrganizationId);
        Assert.Equal("Vigilância", suborganization.Name);
    }

    [Fact]
    public void ElementMetadataNormalizesOptionalFields()
    {
        var element = new BpmnElement(Guid.NewGuid(), "Task_1", "task", "Review");

        element.UpdateMetadata("  Description  ", "  People and system  ", "  Follow the checklist  ");

        Assert.Equal("Description", element.Description);
        Assert.Equal("People and system", element.Resources);
        Assert.Equal("Follow the checklist", element.Instructions);
        element.UpdateMetadata(" ", null, "");
        Assert.Null(element.Description);
        Assert.Null(element.Resources);
        Assert.Null(element.Instructions);
    }

    [Fact]
    public void RequiredPropertyRejectsNull()
    {
        var definition = new PropertyDefinition(null, "description", "Description", PropertyDataType.Text);
        definition.Configure(null, true, 0, null);

        var error = PropertyValueValidation.Validate(definition, JsonDocument.Parse("null").RootElement);

        Assert.NotNull(error);
    }

    [Fact]
    public void IntegerPropertyRejectsString()
    {
        var definition = new PropertyDefinition(null, "count", "Count", PropertyDataType.Integer);
        var error = PropertyValueValidation.Validate(definition, JsonDocument.Parse("\"1\"").RootElement);

        Assert.NotNull(error);
    }

    [Fact]
    public void UserCreationNormalizesUsernameAndUpdatesProfile()
    {
        var hash = PasswordHasher.Hash("secret123");
        var user = new User("  Admin.User  ", "  Admin User  ", hash, UserRole.Admin);

        Assert.Equal("admin.user", user.Username);
        Assert.Equal("Admin User", user.DisplayName);
        Assert.Equal(UserRole.Admin, user.Role);
        Assert.Null(user.AvatarObjectKey);

        user.UpdateProfile("  Novo Nome  ");
        Assert.Equal("Novo Nome", user.DisplayName);

        user.SetAvatar("avatars/123", "image/png");
        Assert.Equal("avatars/123", user.AvatarObjectKey);
        Assert.Equal("image/png", user.AvatarContentType);
    }

    [Fact]
    public void PasswordHasherVerifiesAndRejectsInvalidPasswords()
    {
        var hash = PasswordHasher.Hash("admin123");

        Assert.True(PasswordHasher.Verify("admin123", hash));
        Assert.False(PasswordHasher.Verify("wrongpass", hash));
        Assert.False(PasswordHasher.Verify("", hash));

        var user = new User("guest", "Convidado", hash, UserRole.Guest);
        var newHash = PasswordHasher.Hash("novaSenha456");
        user.SetPasswordHash(newHash);

        Assert.False(PasswordHasher.Verify("admin123", user.PasswordHash));
        Assert.True(PasswordHasher.Verify("novaSenha456", user.PasswordHash));
    }

    [Fact]
    public void LoginAttemptNormalizesUsernameAndTruncates()
    {
        var longName = new string('A', 120);
        var attempt = new LoginAttempt("  10.0.0.1  ", longName, false, 401);

        Assert.Equal("10.0.0.1", attempt.Ip);
        Assert.Equal(new string('a', 100), attempt.Username);
        Assert.False(attempt.Success);
        Assert.Equal(401, attempt.HttpStatus);

        var empty = new LoginAttempt(null, "  ", true, 200);
        Assert.Null(empty.Ip);
        Assert.Equal(string.Empty, empty.Username);
        Assert.True(empty.Success);
    }

    [Fact]
    public void BlockedIpRecordsHitsAndMergesSource()
    {
        var blocked = new BlockedIp("1.2.3.4", "unknown", null, null);
        Assert.Equal("1.2.3.4", blocked.Ip);
        Assert.Equal(BlockedIpSources.Manual, blocked.Source);
        Assert.Equal(1, blocked.HitCount);
        Assert.Equal(string.Empty, blocked.LastUri);
        Assert.Equal(string.Empty, blocked.LastUserAgent);

        blocked.RecordHit("firehol", "/api/v1/auth/login", "agent");
        Assert.Equal(2, blocked.HitCount);
        Assert.Equal(BlockedIpSources.Ambos, blocked.Source);
        Assert.Equal("/api/v1/auth/login", blocked.LastUri);
        Assert.Equal("agent", blocked.LastUserAgent);

        blocked.RecordHit("firehol", "/x", "y");
        Assert.Equal(3, blocked.HitCount);
        Assert.Equal(BlockedIpSources.Ambos, blocked.Source);
    }

    [Fact]
    public void SecurityAccessHelpersMatchTokensAndFormatStatus()
    {
        Assert.False(SecurityAccess.TokensMatch("", "secret"));
        Assert.False(SecurityAccess.TokensMatch(null, "secret"));
        Assert.True(SecurityAccess.TokensMatch("token", "token"));
        Assert.False(SecurityAccess.TokensMatch("token", "other"));
        Assert.Equal("10.1.2.3", SecurityAccess.NormalizeIp("10.1.2.3, 10.0.0.1"));
        Assert.Equal("401 -- Unauthorized", SecurityAccess.HttpStatusLabel(401));
        Assert.Equal("429 -- Too Many Requests", SecurityAccess.HttpStatusLabel(429));
        var (page, pageSize) = SecurityAccess.ClampPaging(0, 500);
        Assert.Equal(1, page);
        Assert.Equal(100, pageSize);
    }

    [Fact]
    public void AddingNewElementToExistingProcessTracksElementAsAdded()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=bpmn_properties_test")
            .Options;
        using var db = new AppDbContext(options);
        var process = new Process("Process_1", "Gerenciamento de Problemas");
        db.Processes.Attach(process);

        var element = new BpmnElement(process.Id, "Task_1_label", "label", "Revisar");
        process.Elements.Add(element);
        db.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Added, db.Entry(element).State);
    }

    [Fact]
    public void BpmnXmlIgnoresBlankIdsAndTruncatesLongElementNames()
    {
        var longName = new string('A', 350);
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes($"""
            <definitions xmlns="http://www.omg.org/spec/BPMN/20100524/MODEL">
              <process id="Process_1">
                <task id="   " name="Blank" />
                <task id=" Task_1 " name="{longName}" />
                <task id="Task_1" name="Duplicate" />
              </process>
            </definitions>
            """));

        var parsed = BpmnXml.Parse(stream, "test.bpmn");

        Assert.Single(parsed.Tasks);
        Assert.Equal("Task_1", parsed.Tasks[0].ExternalElementId);
        var entity = new BpmnElement(Guid.NewGuid(), parsed.Tasks[0].ExternalElementId, parsed.Tasks[0].ElementType, parsed.Tasks[0].Name);
        Assert.Equal(300, entity.Name?.Length);
    }
}
