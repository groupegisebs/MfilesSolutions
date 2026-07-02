using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Application.Services.Management;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EmailCapturePro.Api.Pages.Mailboxes;

public class IndexModel : PageModel
{
    private readonly IMailboxService _mailboxService;

    public IndexModel(IMailboxService mailboxService) => _mailboxService = mailboxService;

    public IReadOnlyList<MailboxResponseDto> Mailboxes { get; private set; } = [];
    public string? Message { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Mailboxes = await _mailboxService.GetAllAsync(cancellationToken);

    public async Task<IActionResult> OnPostTestAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mailboxService.TestConnectionAsync(id, cancellationToken);
        Message = result.Success
            ? $"Connexion OK — {result.UnreadCount} message(s) non lu(s)."
            : $"Échec connexion: {result.Message}";
        Mailboxes = await _mailboxService.GetAllAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostSyncAsync(Guid id, CancellationToken cancellationToken)
    {
        await _mailboxService.SyncNowAsync(id, cancellationToken);
        Message = "Synchronisation terminée.";
        Mailboxes = await _mailboxService.GetAllAsync(cancellationToken);
        return Page();
    }
}
