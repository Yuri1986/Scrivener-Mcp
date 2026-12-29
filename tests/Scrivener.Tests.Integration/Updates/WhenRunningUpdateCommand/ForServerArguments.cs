using Scrivener.Mcp.Updates.Models;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Common.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenRunningUpdateCommand;

public sealed class ForServerArguments : UpdateTestBase
{
    [Test]
    public async Task LeavesThemAlone()
    {
        await Assert.That(Command().IsRequested).IsFalse();
        await Assert.That(Command("--AllowWrites=true").IsRequested).IsFalse();

        UpdateCommand Command(params string[] args) =>
            new(args, new FixedUpdateSettings(UpdateOptions.Default), new ScriptedUpdaterFactory(options => CreateUpdater(options)), new NoPreload());
    }
}