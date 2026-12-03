using UP.Api.Products;

namespace UP.UnitTests.Products;

public sealed class ProductRichTextHtmlTests
{
    [Fact]
    public void Plan_keeps_only_headings_paragraphs_and_line_breaks()
    {
        string sentPlan = """
            <h1>Day plan</h1><h3 class="time">07:00</h3><p onclick="steal()">Pick-up at the <strong>hotel</strong><br></p>
            <img src="x" onerror="steal()"><script>steal()</script><a href="javascript:steal()">Castle</a>
            """;

        Dictionary<string, string> plan = ProductRichTextHtml.Sanitize(new() { ["en"] = sentPlan });

        plan["en"].ShouldBe("Day plan<h3>07:00</h3><p>Pick-up at the hotel<br></p>\nCastle");
    }

    [Fact]
    public void Language_whose_plan_has_no_text_is_dropped()
    {
        Dictionary<string, string> plan = ProductRichTextHtml.Sanitize(new()
        {
            ["en"] = "<p>Old Town</p>",
            ["de"] = "<p><br></p><script>steal()</script>",
        });

        plan.Keys.ShouldBe(["en"]);
    }
}
