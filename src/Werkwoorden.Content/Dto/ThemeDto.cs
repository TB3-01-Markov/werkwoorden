using Werkwoorden.Domain.Verbs;

namespace Werkwoorden.Content.Dto;

/// <summary>JSON shape of one record; converted to the domain model with file and id in error messages.</summary>
internal sealed class ThemeDto
{
    public string? Id { get; set; }
    public string? Icon { get; set; }
    public Dictionary<string, string>? Names { get; set; }

    public Theme ToTheme() => new()
    {
        Id = Id ?? throw new ContentException("themes.json: a theme without id."),
        Names = Names ?? [],
        Icon = string.IsNullOrWhiteSpace(Icon) ? null : Icon,
    };
}
