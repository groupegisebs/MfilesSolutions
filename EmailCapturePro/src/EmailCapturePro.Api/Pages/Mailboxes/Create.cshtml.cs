using System.ComponentModel.DataAnnotations;
using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Application.Services.Management;
using EmailCapturePro.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EmailCapturePro.Api.Pages.Mailboxes;

public class CreateModel : PageModel
{
    private readonly IMailboxService _mailboxService;

    public CreateModel(IMailboxService mailboxService) => _mailboxService = mailboxService;

    [BindProperty]
    public CreateImapInput Input { get; set; } = new();

    public string? ErrorMessage { get; private set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return Page();

        try
        {
            var request = new CreateMailboxRequest(
                EmailProvider.Imap,
                Input.EmailAddress,
                Input.DisplayName,
                Input.PollingIntervalMinutes,
                Input.DefaultMFilesVault,
                Input.ImapHost,
                Input.ImapPort,
                Input.ImapUsername,
                Input.ImapPassword,
                Input.UseSsl);

            var created = await _mailboxService.CreateAsync(request, cancellationToken);
            return RedirectToPage("Index", new { message = $"Boîte {created.EmailAddress} créée." });
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            return Page();
        }
    }

    public class CreateImapInput
    {
        [Required, EmailAddress]
        public string EmailAddress { get; set; } = string.Empty;

        public string? DisplayName { get; set; }

        [Required]
        public string ImapHost { get; set; } = string.Empty;

        public int ImapPort { get; set; } = 993;

        [Required]
        public string ImapUsername { get; set; } = string.Empty;

        [Required]
        public string ImapPassword { get; set; } = string.Empty;

        public bool UseSsl { get; set; } = true;

        public string DefaultMFilesVault { get; set; } = "default-vault";

        public int PollingIntervalMinutes { get; set; } = 5;
    }
}
