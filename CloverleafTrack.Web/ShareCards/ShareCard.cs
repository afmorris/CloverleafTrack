using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CloverleafTrack.Web.ShareCards;

/// <summary>
/// The text on one social share card (og:image / twitter:image). Everything except the kicker and title is optional, so a page with no
/// results yet still gets a valid card. Build with <see cref="ShareCardFactory"/>. issue #46.
/// </summary>
public record ShareCard(string Kicker, string Title, string? Subtitle = null, string? StatLabel = null, string? Stat = null, string? StatNote = null)
{
    public const int Width = 1200;
    public const int Height = 630;

    private const string Nav = "#233625";
    private const string Accent = "#7ac943";
    private const string Soft = "#d1d5db";

    /// <summary>Faded Colts logo (from coltsathletics.org) behind the right side of every card. Made by scripts/fade_logo.py.</summary>
    private static readonly Image Logo = LoadLogo();

    public byte[] ToPng() => RenderPages().Single();

    /// <summary>One PNG per page. Always exactly one: text is clamped to a fixed number of lines and the block scales down if it is still too tall (checked by tests).</summary>
    public List<byte[]> RenderPages() => Document.Create(doc => doc.Page(page =>
    {
        // One point per pixel at 72 DPI.
        page.Size(Width, Height, Unit.Point);
        page.PageColor(Nav);
        page.DefaultTextStyle(t => t.FontColor(Colors.White));

        page.Background().PaddingTop(82).PaddingRight(40).AlignRight().Width(470).Image(Logo).FitWidth();

        page.Header().Height(14).Background(Accent);

        page.Content().PaddingHorizontal(70).PaddingVertical(24).AlignMiddle().ScaleToFit().Column(col =>
        {
            col.Item().Text(Kicker.ToUpperInvariant()).FontSize(26).Bold().FontColor(Accent).LetterSpacing(0.12f).ClampLines(1);
            col.Item().PaddingTop(10).Text(Title).FontSize(TitleSize(Title)).Bold().LineHeight(1.1f).ClampLines(2);

            if (!string.IsNullOrWhiteSpace(Subtitle))
                col.Item().PaddingTop(10).Text(Subtitle).FontSize(32).FontColor(Soft).ClampLines(1);

            if (!string.IsNullOrWhiteSpace(Stat))
            {
                col.Item().PaddingTop(32).BorderLeft(8).BorderColor(Accent).PaddingLeft(24).Column(stat =>
                {
                    if (!string.IsNullOrWhiteSpace(StatLabel))
                        stat.Item().Text(StatLabel).FontSize(28).SemiBold().FontColor(Soft).ClampLines(1);
                    stat.Item().Text(Stat).FontSize(96).Bold().LineHeight(1.1f).ClampLines(1);
                    if (!string.IsNullOrWhiteSpace(StatNote))
                        stat.Item().Text(StatNote).FontSize(28).FontColor(Accent).ClampLines(2);
                });
            }
        });

        page.Footer().Height(66).Background("#1a291c").PaddingHorizontal(70).AlignMiddle().Row(row =>
        {
            row.RelativeItem().Text("Cloverleaf Track & Field").FontSize(24).Bold();
            row.AutoItem().Text("cloverleaftrack.com").FontSize(24).FontColor(Soft);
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
