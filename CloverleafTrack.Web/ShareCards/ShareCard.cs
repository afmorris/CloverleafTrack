using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CloverleafTrack.Web.ShareCards;

/// <summary>
/// The text on one social share card (og:image / twitter:image). Everything except the kicker and title is optional, so a page with no
/// results yet still gets a valid card. Build with <see cref="ShareCardFactory"/>. issue #46.
/// Drawn like the site in light mode: green bar, light page, white card. <paramref name="Achievement"/> puts the note in a green pill,
/// which is for records and all-time ranks only.
/// </summary>
public record ShareCard(string Kicker, string Title, string? Subtitle = null, string? StatLabel = null, string? Stat = null, string? StatNote = null, bool Achievement = false)
{
    public const int Width = 1200;
    public const int Height = 630;

    // The light-mode colors at the top of wwwroot/css/track.css.
    private const string Green = "#073818";
    private const string OnGreen = "#d3e0d7";
    private const string PageColor = "#f5f5f7";
    private const string Ink = "#1d1d1f";
    private const string Mute = "#5f5f66";
    private const string PillColor = "#dfeee4";

    /// <summary>Faded Colts logo (from coltsathletics.org) in the bottom right corner of every card, as on the site. Made by scripts/fade_logo.py.</summary>
    private static readonly Image Logo = LoadLogo();

    public byte[] ToPng() => RenderPages().Single();

    /// <summary>One PNG per page. Always exactly one: text is clamped to a fixed number of lines and the block scales down if it is still too tall (checked by tests).</summary>
    public List<byte[]> RenderPages() => Document.Create(doc => doc.Page(page =>
    {
        // One point per pixel at 72 DPI.
        page.Size(Width, Height, Unit.Point);
        page.PageColor(PageColor);
        page.DefaultTextStyle(s => s.FontColor(Ink));

        page.Background().AlignBottom().AlignRight().PaddingRight(44).PaddingBottom(36).Width(250).Image(Logo).FitWidth();

        page.Header().Height(88).Background(Green).PaddingHorizontal(64).AlignMiddle().Row(row =>
        {
            row.RelativeItem().Text("Cloverleaf Track").FontSize(32).Bold().FontColor(Colors.White);
            row.AutoItem().AlignMiddle().Text("cloverleaftrack.com").FontSize(26).FontColor(OnGreen);
        });

        // With no result there is room for a bigger title, kept left of the horseshoe.
        var hasStat = !string.IsNullOrWhiteSpace(Stat);
        page.Content().PaddingLeft(64).PaddingRight(hasStat ? 64 : 320).PaddingVertical(30).AlignMiddle().ScaleToFit().Column(col =>
        {
            col.Item().Text(Kicker).FontSize(28).SemiBold().FontColor(Mute).ClampLines(1);
            col.Item().PaddingTop(4).Text(Title).FontSize(hasStat ? TitleSize(Title) : Math.Max(TitleSize(Title), 66)).Bold().LineHeight(1.08f).LetterSpacing(-0.02f).ClampLines(hasStat ? 2 : 3);

            if (!string.IsNullOrWhiteSpace(Subtitle))
                col.Item().PaddingTop(8).Text(Subtitle).FontSize(32).FontColor(Mute).ClampLines(1);

            if (hasStat)
            {
                // Stops short of the horseshoe.
                col.Item().PaddingTop(26).PaddingRight(256).Background(Colors.White).CornerRadius(28).PaddingHorizontal(34).PaddingVertical(24).Column(stat =>
                {
                    if (!string.IsNullOrWhiteSpace(StatLabel))
                        stat.Item().Text(StatLabel).FontSize(28).SemiBold().FontColor(Mute).ClampLines(1);
                    stat.Item().Text(Stat).FontSize(92).Bold().LineHeight(1.1f).LetterSpacing(-0.02f).ClampLines(1);
                    if (string.IsNullOrWhiteSpace(StatNote)) return;
                    if (Achievement)
                        stat.Item().PaddingTop(6).AlignLeft().Background(PillColor).CornerRadius(23).PaddingHorizontal(20).PaddingVertical(7)
                            .Text(StatNote).FontSize(26).SemiBold().FontColor(Green).ClampLines(1);
                    else
                        stat.Item().Text(StatNote).FontSize(28).FontColor(Mute).ClampLines(2);
                });
            }
        });
    })).GenerateImages(new ImageGenerationSettings { ImageFormat = ImageFormat.Png, RasterDpi = 72 }).ToList();

    private static Image LoadLogo()
    {
        using var stream = typeof(ShareCard).Assembly.GetManifestResourceStream("ShareCards.colts-logo-faded.png")
            ?? throw new InvalidOperationException("Share card logo is not embedded.");
        return Image.FromStream(stream);
    }

    private static float TitleSize(string title) => title.Length switch
    {
        <= 20 => 88,
        <= 28 => 72,
        <= 60 => 58,
        _ => 48
    };
}
