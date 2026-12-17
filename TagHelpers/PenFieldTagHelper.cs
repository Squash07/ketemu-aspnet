using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Ketemu.TagHelpers;

/// <summary>
/// The "pen field" from the Ketemu design: label above, underlined handwriting input,
/// error in red under the field, typed value kept after a failed submit (except passwords).
/// Usage: &lt;pen-field for="Email" label="Email" type="email" required /&gt;
/// </summary>
[HtmlTargetElement("pen-field", TagStructure = TagStructure.WithoutEndTag)]
public class PenFieldTagHelper : TagHelper
{
    private readonly HtmlEncoder _enc;

    public PenFieldTagHelper(HtmlEncoder enc)
    {
        _enc = enc;
    }

    [HtmlAttributeName("for")] public ModelExpression For { get; set; } = default!;
    public string Label { get; set; } = "";
    public string Type { get; set; } = "text";
    public string? Hint { get; set; }
    public int? Maxlength { get; set; }
    public int Rows { get; set; } = 4;
    public string? Placeholder { get; set; }
    public string? Autocomplete { get; set; }
    public bool Required { get; set; }

    [ViewContext, HtmlAttributeNotBound] public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var name = For.Name;
        var id = "f-" + name;
        var state = ViewContext.ViewData.ModelState.TryGetValue(name, out var e) ? e : null;
        var error = state?.Errors.FirstOrDefault()?.ErrorMessage;
        string? value = Type == "password"
            ? null
            : state?.AttemptedValue ?? For.Model switch
            {
                DateOnly d => d.ToString("yyyy-MM-dd"),
                null => null,
                var m => m.ToString(),
            };

        string Enc(string? s) => _enc.Encode(s ?? "");

        var attrs = $" id=\"{id}\" name=\"{Enc(name)}\"";
        if (Maxlength.HasValue) attrs += $" maxlength=\"{Maxlength}\"";
        if (Placeholder != null) attrs += $" placeholder=\"{Enc(Placeholder)}\"";
        if (Autocomplete != null) attrs += $" autocomplete=\"{Enc(Autocomplete)}\"";
        if (Required) attrs += " required";
        if (error != null) attrs += $" aria-invalid=\"true\" aria-describedby=\"{id}-err\"";
        else if (Hint != null) attrs += $" aria-describedby=\"{id}-hint\"";

        var control = Type == "textarea"
            ? $"<textarea class=\"pen\"{attrs} rows=\"{Rows}\">{Enc(value)}</textarea>"
            : $"<input class=\"pen\"{attrs} type=\"{Enc(Type)}\" value=\"{Enc(value)}\">";

        var html = $"<label class=\"field__label\" for=\"{id}\">{Enc(Label)}</label>{control}";
        if (error != null) html += $"<p class=\"field__error\" id=\"{id}-err\">{Enc(error)}</p>";
        else if (Hint != null) html += $"<p class=\"field__hint\" id=\"{id}-hint\">{Enc(Hint)}</p>";

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", error != null ? "field field--error" : "field");
        output.Content.SetHtmlContent(html);
    }
}
