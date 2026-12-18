using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using SurveyCat.Frontend.Repositories;
using SurveyCat.Shared.DTOs;

namespace SurveyCat.Frontend.Components.Pages.Auth;

public partial class ChangePassword
{
    private EditForm? editForm;
    private ChangePasswordDTO changePasswordDTO = new();
    private bool loading;

    [Inject] private NavigationManager NavigationManager { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;
    [Inject] private ISnackbar Snackbar { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; } = null!;

    private async Task SubmitAsync()
    {
        if (editForm is not null && !editForm.EditContext!.Validate())
        {
            return;
        }

        await ChangePasswordAsync();
    }

    private async Task ChangePasswordAsync()
    {
        loading = true;
        var responseHttp = await Repository.PostAsync("/api/accounts/changePassword", changePasswordDTO);
        loading = false;
        if (responseHttp.Error)
        {
            var message = await responseHttp.GetErrorMessageAsync();
            Snackbar.Add(message!, Severity.Error);
            return;
        }

        MudDialog.Close(DialogResult.Ok(true));
        NavigationManager.NavigateTo("/users");
        Snackbar.Add("Contraseña Modificada con éxito.", Severity.Success);
    }

    private void Cancel()
    {
        MudDialog.Cancel();
    }
}