namespace Deskizr.Test.Integration;

/// <summary>A database on the tests' SQL Server: its name and when it was created, in UTC.</summary>
public sealed record TestDatabase(string Name, DateTime CreatedUtc);
