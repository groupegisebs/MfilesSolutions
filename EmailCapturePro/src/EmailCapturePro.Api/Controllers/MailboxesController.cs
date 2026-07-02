using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Application.Services.Management;
using Microsoft.AspNetCore.Mvc;

namespace EmailCapturePro.Api.Controllers;

[ApiController]
[Route("api/mailboxes")]
public class MailboxesController : ControllerBase
{
    private readonly IMailboxService _mailboxService;

    public MailboxesController(IMailboxService mailboxService) => _mailboxService = mailboxService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MailboxResponseDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await _mailboxService.GetAllAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MailboxResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var mailbox = await _mailboxService.GetByIdAsync(id, cancellationToken);
        return mailbox is null ? NotFound() : Ok(mailbox);
    }

    [HttpPost]
    public async Task<ActionResult<MailboxResponseDto>> Create([FromBody] CreateMailboxRequest request, CancellationToken cancellationToken)
    {
        var created = await _mailboxService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MailboxResponseDto>> Update(Guid id, [FromBody] UpdateMailboxRequest request, CancellationToken cancellationToken)
    {
        var updated = await _mailboxService.UpdateAsync(id, request, cancellationToken);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await _mailboxService.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpPost("{id:guid}/test-connection")]
    public async Task<ActionResult<ConnectionTestResponseDto>> TestConnection(Guid id, CancellationToken cancellationToken) =>
        Ok(await _mailboxService.TestConnectionAsync(id, cancellationToken));

    [HttpPost("{id:guid}/sync-now")]
    public async Task<IActionResult> SyncNow(Guid id, CancellationToken cancellationToken)
    {
        await _mailboxService.SyncNowAsync(id, cancellationToken);
        return Accepted(new { message = "Synchronization started/completed." });
    }
}
