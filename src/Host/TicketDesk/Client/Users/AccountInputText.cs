using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>
/// A text field of the account forms that takes what is typed as it is typed (<c>oninput</c>), where Blazor's own takes it when the
/// field loses the focus (<c>onchange</c>). The field's message then comes while the user types: on the button's press the page does
/// not move under the pointer, so the click is not lost, as on the original, whose script never validates on that loss of focus.
/// </summary>
public sealed class AccountInputText : InputText
{
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "input");
        builder.AddMultipleAttributes(1, AdditionalAttributes);
        builder.AddAttribute(2, "name", NameAttributeValue);
        builder.AddAttribute(3, "class", CssClass);
        builder.AddAttribute(4, "value", CurrentValueAsString);
        builder.AddAttribute(5, "oninput", EventCallback.Factory.CreateBinder<string?>(this, value => CurrentValueAsString = value, CurrentValueAsString));
        builder.SetUpdatesAttributeName("value");
        builder.AddElementReferenceCapture(6, element => Element = element);
        builder.CloseElement();
    }
}
