namespace Deskizr.Contracts.Tickets;

/// <summary>One suggestion of the tag picker, in the shape select2 reads: the tag name as its id and as its text.</summary>
public sealed record TagSuggestionDto(string Id, string Text);
