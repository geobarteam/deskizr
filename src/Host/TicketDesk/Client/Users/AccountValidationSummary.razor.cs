using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Deskizr.Host.TicketDesk.Client.Users;

public sealed partial class AccountValidationSummary
{
    private EditContext? _ordered;

    [Parameter, EditorRequired]
    public EditContext Form { get; set; } = default!;

    [Parameter, EditorRequired]
    public IReadOnlyList<string> Errors { get; set; } = [];

    protected override void OnParametersSet()
    {
        if (_ordered != Form)
        {
            _ordered = Form;
            OrderMessages(Form);
        }
    }

    /// <summary>
    /// The form gives its messages in the order in which it first heard of each field, which is the order the user typed in. Named here
    /// once in the order of the model's fields, before anything is typed, its summary lists them as the original's script does.
    /// </summary>
    private static void OrderMessages(EditContext form)
    {
        var messages = new ValidationMessageStore(form);
        foreach (var property in form.Model.GetType().GetProperties())
        {
            messages.Add(new FieldIdentifier(form.Model, property.Name), string.Empty);
        }

        messages.Clear();
    }
}
