using Azure;
using Azure.Security.KeyVault.Secrets;
using Bunit;
using KeyVaultLocal.Application;
using KeyVaultLocal.Components.Pages;
using KeyVaultLocal.Domain;
using KeyVaultLocal.Infrastructure.Azure;
using Microsoft.Extensions.DependencyInjection;

namespace KeyVaultLocal.Tests;

public sealed class SecretDeletionTests
{
    [Fact]
    public async Task Workspace_DeletesOnlyNamedSecretUsingSelectedConnection()
    {
        var registry = new TestRegistry();
        var client = new TestSecretClient();
        var workspace = new KeyVaultWorkspace(registry, client);
        using var cancellation = new CancellationTokenSource();

        await workspace.DeleteSecretAsync(registry.Connection.Profile.Id, "api-key", cancellation.Token);

        Assert.Equal("api-key", Assert.Single(client.DeletedNames));
        Assert.Same(registry.Connection, client.DeletedConnection);
        Assert.Equal(cancellation.Token, client.DeleteCancellation);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("bad/name")]
    [InlineData("chave-á")]
    public async Task Workspace_InvalidNameNeverCallsAzure(string name)
    {
        var registry = new TestRegistry();
        var client = new TestSecretClient();
        await Assert.ThrowsAsync<KeyVaultOperationException>(() => new KeyVaultWorkspace(registry, client).DeleteSecretAsync(registry.Connection.Profile.Id, name));
        Assert.Empty(client.DeletedNames);
    }

    [Fact]
    public async Task Workspace_MissingVaultNeverCallsAzure()
    {
        var client = new TestSecretClient();
        await Assert.ThrowsAsync<KeyVaultOperationException>(() => new KeyVaultWorkspace(new TestRegistry(), client).DeleteSecretAsync(Guid.NewGuid(), "api-key"));
        Assert.Empty(client.DeletedNames);
    }

    [Fact]
    public async Task Workspace_CancelledRequestNeverCallsAzure()
    {
        var registry = new TestRegistry();
        var client = new TestSecretClient();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new KeyVaultWorkspace(registry, client).DeleteSecretAsync(registry.Connection.Profile.Id, "api-key", new CancellationToken(true)));
        Assert.Empty(client.DeletedNames);
    }

    [Fact]
    public async Task AzureAdapter_StartsDeleteWithoutPollingOrPurging()
    {
        var sdk = new RecordingAzureClient();
        var connection = new TestRegistry().Connection;
        using var cancellation = new CancellationTokenSource();
        var adapter = new AzureSecretVaultClient(selected => { Assert.Same(connection, selected); return sdk; });

        await adapter.DeleteAsync(connection, "api-key", cancellation.Token);

        Assert.Equal("api-key", sdk.DeletedName);
        Assert.Equal(cancellation.Token, sdk.DeleteCancellation);
    }

    [Theory]
    [InlineData(403, "permissão suficiente")]
    [InlineData(404, "não foi encontrado")]
    [InlineData(0, "Verifique rede")]
    public async Task AzureAdapter_TranslatesDeleteFailures(int status, string expected)
    {
        var sdk = new RecordingAzureClient { Failure = new RequestFailedException(status, "synthetic") };
        var adapter = new AzureSecretVaultClient(_ => sdk);

        var exception = await Assert.ThrowsAsync<KeyVaultOperationException>(() => adapter.DeleteAsync(new TestRegistry().Connection, "api-key"));

        Assert.Contains(expected, exception.Message);
    }

    [Fact]
    public async Task Confirmation_CancelAndWrongNameNeverDelete()
    {
        await using var context = new BunitContext();
        var client = new TestSecretClient();
        var component = Render(context, client);
        DeleteButton(component).Click();
        Assert.Contains("Todas as versões", component.Markup);
        Assert.True(component.Find(".button-danger:not(.button-compact)").HasAttribute("disabled"));
        component.Find("#delete-secret-name").Input("API-KEY");
        Assert.True(component.Find(".button-danger:not(.button-compact)").HasAttribute("disabled"));
        component.FindAll("button").Single(button => button.TextContent == "Cancelar exclusão").Click();
        Assert.Empty(component.FindAll("#delete-secret-name"));
        Assert.Empty(client.DeletedNames);
        Assert.Single(component.FindAll("tbody tr"));
    }

    [Fact]
    public async Task Confirmation_SuccessRemovesLastSecretAndClearsRevealedValue()
    {
        await using var context = new BunitContext();
        var client = new TestSecretClient();
        var component = Render(context, client);
        component.FindAll("button").Single(button => button.TextContent == "Revelar").Click();
        Assert.Contains("synthetic-value", component.Markup);
        DeleteButton(component).Click();
        Assert.DoesNotContain("synthetic-value", component.Markup);
        component.Find("#delete-secret-name").Input("api-key");
        component.Find(".button-danger:not(.button-compact)").Click();

        Assert.Equal("api-key", Assert.Single(client.DeletedNames));
        Assert.Empty(component.FindAll("tbody tr"));
        Assert.Contains("0 Secrets", component.Markup);
        Assert.Contains("Este vault ainda não possui Secrets", component.Markup);
        Assert.Contains("incluindo todas as versões", component.Markup);
    }

    [Fact]
    public async Task Confirmation_HidesEditorAndDiscardsEnteredValue()
    {
        await using var context = new BunitContext();
        var component = Render(context, new TestSecretClient());
        component.FindAll("button").Single(button => button.TextContent == "Atualizar").Click();
        component.Find("#secret-value").Change("synthetic-value");
        DeleteButton(component).Click();
        Assert.Empty(component.FindAll("#secret-value"));
        Assert.DoesNotContain("synthetic-value", component.Markup);
    }

    [Fact]
    public async Task Confirmation_DeletesOnlySelectedRowAndKeepsOtherSecrets()
    {
        await using var context = new BunitContext();
        var client = new TestSecretClient { Secrets = [new("api-key", true, null, null, null), new("other-key", true, null, null, null)] };
        var component = Render(context, client);
        component.FindAll("tbody tr")[1].QuerySelector(".button-danger")!.Click();
        component.Find("#delete-secret-name").Input("other-key");
        component.Find(".button-danger:not(.button-compact)").Click();

        Assert.Equal("other-key", Assert.Single(client.DeletedNames));
        Assert.Contains("api-key", Assert.Single(component.FindAll("tbody tr")).TextContent);
        Assert.Contains("1 Secret", component.Markup);
    }

    [Fact]
    public async Task Confirmation_FailurePreservesSecretAndAllowsRetry()
    {
        await using var context = new BunitContext();
        var client = new TestSecretClient { Failure = new KeyVaultOperationException("Sem permissão de exclusão.") };
        var component = Render(context, client);
        DeleteButton(component).Click();
        component.Find("#delete-secret-name").Input("api-key");
        component.Find(".button-danger:not(.button-compact)").Click();

        Assert.Single(component.FindAll("tbody tr"));
        Assert.Contains("Sem permissão de exclusão.", component.Find("[role=alert]").TextContent);
        Assert.False(component.Find(".button-danger:not(.button-compact)").HasAttribute("disabled"));
        Assert.Empty(component.FindAll("[role=status]"));
    }

    [Fact]
    public async Task Confirmation_InFlightDeleteBlocksDuplicateAndOtherMutations()
    {
        await using var context = new BunitContext();
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new TestSecretClient { Completion = completion.Task };
        var component = Render(context, client);
        DeleteButton(component).Click();
        component.Find("#delete-secret-name").Input("api-key");
        var confirm = component.Find(".button-danger:not(.button-compact)");
        var deletion = confirm.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        component.WaitForAssertion(() => Assert.True(component.Find("#delete-secret-name").HasAttribute("disabled")));
        await confirm.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        Assert.Single(client.DeletedNames);
        Assert.All(component.FindAll("tbody button"), button => Assert.True(button.HasAttribute("disabled")));
        Assert.True(component.FindAll("button").Single(button => button.TextContent == "Novo Secret").HasAttribute("disabled"));
        completion.SetResult();
        await deletion;
        component.WaitForAssertion(() => Assert.Empty(component.FindAll("tbody tr")));
    }

    private static AngleSharp.Dom.IElement DeleteButton(IRenderedComponent<VaultDetails> component) => component.Find("tbody .button-danger");

    private static IRenderedComponent<VaultDetails> Render(BunitContext context, TestSecretClient client)
    {
        var registry = new TestRegistry();
        context.Services.AddSingleton(new KeyVaultWorkspace(registry, client));
        return context.Render<VaultDetails>(parameters => parameters.Add(component => component.Id, registry.Connection.Profile.Id));
    }

    private sealed class TestRegistry : IVaultRegistry
    {
        public VaultConnection Connection { get; } = new(new VaultProfile(Guid.NewGuid(), "Synthetic vault", new Uri("https://example.vault.azure.net/"), "tenant", "client", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow), "synthetic-credential");
        public Task<IReadOnlyList<VaultProfile>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<VaultProfile>>([Connection.Profile]);
        public Task<VaultProfile?> GetAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(id == Connection.Profile.Id ? Connection.Profile : null);
        public Task<VaultConnection?> GetConnectionAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(id == Connection.Profile.Id ? Connection : null);
        public Task<VaultProfile> SaveAsync(VaultConnection connection, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class TestSecretClient : ISecretVaultClient
    {
        public List<string> DeletedNames { get; } = [];
        public VaultConnection? DeletedConnection { get; private set; }
        public CancellationToken DeleteCancellation { get; private set; }
        public Exception? Failure { get; init; }
        public Task Completion { get; init; } = Task.CompletedTask;
        public IReadOnlyList<SecretSummary> Secrets { get; init; } = [new("api-key", true, null, null, null)];
        public async Task DeleteAsync(VaultConnection connection, string name, CancellationToken cancellationToken = default)
        {
            DeletedNames.Add(name);
            DeletedConnection = connection;
            DeleteCancellation = cancellationToken;
            await Completion;
            if (Failure is not null) throw Failure;
        }
        public Task ValidateAccessAsync(VaultConnection connection, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<SecretSummary>> ListAsync(VaultConnection connection, CancellationToken cancellationToken = default) => Task.FromResult(Secrets);
        public Task<RevealedSecret> RevealAsync(VaultConnection connection, string name, CancellationToken cancellationToken = default) => Task.FromResult(new RevealedSecret(name, "synthetic-value", "version", null, null));
        public Task<SecretSummary> SetAsync(VaultConnection connection, string name, string value, string? contentType, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class RecordingAzureClient : SecretClient
    {
        public string? DeletedName { get; private set; }
        public CancellationToken DeleteCancellation { get; private set; }
        public Exception? Failure { get; init; }
        public override Task<DeleteSecretOperation> StartDeleteSecretAsync(string name, CancellationToken cancellationToken = default)
        {
            DeletedName = name;
            DeleteCancellation = cancellationToken;
            return Failure is null ? Task.FromResult<DeleteSecretOperation>(null!) : Task.FromException<DeleteSecretOperation>(Failure);
        }
    }
}
