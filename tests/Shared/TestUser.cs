using OnlineExamer.Tests;

[assembly: AssemblyFixture(typeof(ExamerApp))]

namespace OnlineExamer.Tests;

public sealed record TestUser(string Id, string Name, string Email, bool IsAdmin);
